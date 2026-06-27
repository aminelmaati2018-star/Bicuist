using System.Net.NetworkInformation;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CleanupTool.Configuration;
using Microsoft.Extensions.Options;

namespace CleanupTool.Activation;

public sealed class LicenseService : ILicenseService
{
    private const string EmbeddedPublicKeyB64 = "REPLACE_WITH_PRODUCTION_PUBLIC_KEY_BASE64";

    private static readonly JsonSerializerOptions Json =
        new() { WriteIndented = true, PropertyNameCaseInsensitive = true };

    private readonly ActivationOptions _options;
    private readonly Lazy<ECDsa?> _verifier;
    private readonly Lazy<string> _pcId;

    public LicenseService(IOptions<ActivationOptions> options)
    {
        _options = options.Value;
        _verifier = new Lazy<ECDsa?>(LoadPublicKey);
        _pcId = new Lazy<string>(ComputePcId);
    }

    public string PcId => _pcId.Value;

    public bool IsActivated(string? licensePath = null)
    {
        var path = licensePath ?? _options.LicensePath;
        if (TryReadValidRecord(path, out _)) return true;

        var legacy = _options.LegacyLicensePath;
        if (!string.Equals(path, legacy, StringComparison.OrdinalIgnoreCase)
            && TryReadValidRecord(legacy, out var legacyRecord))
        {
            try
            {
                SaveActivation(
                    legacyRecord!.LicenseToken,
                    legacyRecord.Signature,
                    legacyRecord.ActivatedAt,
                    path);
                return TryReadValidRecord(path, out _);
            }
            catch
            {
                return true;
            }
        }

        return false;
    }

    private bool TryReadValidRecord(string path, out LicenseRecord? record)
    {
        record = null;
        try
        {
            if (!File.Exists(path)) return false;

            record = JsonSerializer.Deserialize<LicenseRecord>(File.ReadAllText(path), Json);
            if (record == null || !record.Activated || record.PcId != PcId) return false;

            return VerifySignature(record);
        }
        catch
        {
            record = null;
            return false;
        }
    }

    public void SaveActivation(string licenseToken, string signature, string activatedAtIso, string? licensePath = null)
    {
        var path = licensePath ?? _options.LicensePath;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        var record = new LicenseRecord
        {
            PcId = PcId,
            Activated = true,
            ActivatedAt = activatedAtIso.Trim(),
            LicenseToken = licenseToken,
            Signature = signature
        };

        File.WriteAllText(path, JsonSerializer.Serialize(record, Json));
    }

    private bool VerifySignature(LicenseRecord record)
    {
        var verifier = _verifier.Value;
        if (verifier == null || string.IsNullOrEmpty(record.Signature)) return false;

        var activatedAt = record.ActivatedAt.Trim();
        if (string.IsNullOrEmpty(activatedAt)) return false;

        try
        {
            var payload = Encoding.UTF8.GetBytes(
                $"{record.PcId}|{record.LicenseToken}|{activatedAt}");
            var signature = Convert.FromBase64String(record.Signature);
            if (VerifyPayload(verifier, payload, signature))
                return true;

            // Node.js crypto.sign used DER before dsaEncoding was set to ieee-p1363.
            var p1363 = EcdsaSignatureFormats.DerToP1363(signature);
            if (p1363 != null && VerifyPayload(verifier, payload, p1363))
                return true;

            // Backward compat: licences saved before the ISO-string fix used C# round-trip format.
            if (DateTime.TryParse(activatedAt, null, System.Globalization.DateTimeStyles.RoundtripKind, out var dt))
            {
                var legacyPayload = Encoding.UTF8.GetBytes(
                    $"{record.PcId}|{record.LicenseToken}|{dt:O}");
                if (VerifyPayload(verifier, legacyPayload, signature))
                    return true;

                if (p1363 != null && VerifyPayload(verifier, legacyPayload, p1363))
                    return true;
            }

            return false;
        }
        catch
        {
            return false;
        }
    }

    private static bool VerifyPayload(ECDsa verifier, byte[] payload, byte[] signature) =>
        verifier.VerifyData(payload, signature, HashAlgorithmName.SHA256);

    private ECDsa? LoadPublicKey()
    {
        try
        {
            var keyB64 = Environment.GetEnvironmentVariable("BICUIST_ACTIVATION_PUBKEY")
                         ?? _options.PublicKeyBase64
                         ?? EmbeddedPublicKeyB64;

            if (keyB64 == EmbeddedPublicKeyB64 || string.IsNullOrWhiteSpace(keyB64))
                return null;

            var ecdsa = ECDsa.Create();
            ecdsa.ImportSubjectPublicKeyInfo(Convert.FromBase64String(keyB64), out _);
            return ecdsa;
        }
        catch
        {
            return null;
        }
    }

    private static string ComputePcId()
    {
        var sb = new StringBuilder(128);
        sb.Append(Environment.MachineName); sb.Append('|');
        sb.Append(Environment.UserDomainName); sb.Append('|');

        try
        {
            var nic = NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.NetworkInterfaceType != NetworkInterfaceType.Loopback
                         && n.NetworkInterfaceType != NetworkInterfaceType.Tunnel
                         && n.OperationalStatus == OperationalStatus.Up)
                .OrderBy(n => n.Name)
                .FirstOrDefault();
            if (nic != null) sb.Append(nic.GetPhysicalAddress().ToString());
        }
        catch { }

        sb.Append('|');
        try { sb.Append(new DriveInfo("C").VolumeLabel); } catch { }

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString())))[..16].ToLowerInvariant();
    }
}
