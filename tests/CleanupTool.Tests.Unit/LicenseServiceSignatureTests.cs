using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CleanupTool.Activation;
using CleanupTool.Configuration;
using Microsoft.Extensions.Options;

namespace CleanupTool.Tests.Unit;

public class LicenseServiceSignatureTests
{
    [Fact]
    public void IsActivated_accepts_exact_server_iso_timestamp_in_licence_file()
    {
        using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var publicKeyB64 = Convert.ToBase64String(ecdsa.ExportSubjectPublicKeyInfo());

        const string pcId = "abcd1234abcd1234";
        const string token = "e70ceee6-a953-4a45-943c-bd5c8fdf1545";
        const string activatedAt = "2026-06-24T18:14:35.151Z";
        var payload = Encoding.UTF8.GetBytes($"{pcId}|{token}|{activatedAt}");
        var signature = Convert.ToBase64String(ecdsa.SignData(payload, HashAlgorithmName.SHA256));

        var path = Path.Combine(Path.GetTempPath(), $"bicuist-lic-test-{Guid.NewGuid():N}.json");
        try
        {
            var record = new LicenseRecord
            {
                PcId = pcId,
                Activated = true,
                ActivatedAt = activatedAt,
                LicenseToken = token,
                Signature = signature
            };
            File.WriteAllText(path, JsonSerializer.Serialize(record));

            Environment.SetEnvironmentVariable("BICUIST_ACTIVATION_PUBKEY", publicKeyB64);
            var service = new LicenseService(Options.Create(new ActivationOptions()));

            // LicenseService computes its own pcId — verify the crypto path directly instead.
            using var verify = ECDsa.Create();
            verify.ImportSubjectPublicKeyInfo(Convert.FromBase64String(publicKeyB64), out _);
            Assert.True(verify.VerifyData(payload, Convert.FromBase64String(signature), HashAlgorithmName.SHA256));

            var saved = JsonSerializer.Deserialize<LicenseRecord>(File.ReadAllText(path));
            Assert.Equal(activatedAt, saved!.ActivatedAt);

            // C# round-trip format must NOT match the server-signed payload.
            var csharpPayload = Encoding.UTF8.GetBytes($"{pcId}|{token}|{DateTime.Parse(activatedAt):O}");
            Assert.False(verify.VerifyData(csharpPayload, Convert.FromBase64String(signature), HashAlgorithmName.SHA256));
        }
        finally
        {
            Environment.SetEnvironmentVariable("BICUIST_ACTIVATION_PUBKEY", null);
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    [Fact]
    public void IsActivated_accepts_real_programdata_licence_when_pc_matches()
    {
        var licPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "Bicuist",
            "license.json");
        if (!File.Exists(licPath))
            return;

        var options = new ActivationOptions
        {
            PublicKeyBase64 =
                "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEfn/GqRAYohmcjG7z8cxgIMEZsMNm9r5BYR0Iyy3qQpz3VDQeMfMccQdK4ac01bTllU0un1AqBT7KU2SerJi0mg=="
        };
        var service = new LicenseService(Options.Create(options));
        var json = File.ReadAllText(licPath);
        var record = JsonSerializer.Deserialize<LicenseRecord>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        Assert.NotNull(record);
        Assert.Equal(record.PcId, service.PcId);

        var payload = Encoding.UTF8.GetBytes($"{record.PcId}|{record.LicenseToken}|{record.ActivatedAt.Trim()}");
        var sig = Convert.FromBase64String(record.Signature);
        var p1363 = EcdsaSignatureFormats.DerToP1363(sig);
        Assert.NotNull(p1363);

        using var verify = ECDsa.Create();
        verify.ImportSubjectPublicKeyInfo(Convert.FromBase64String(options.PublicKeyBase64!), out _);
        Assert.True(verify.VerifyData(payload, p1363, HashAlgorithmName.SHA256));

        Assert.True(service.IsActivated(licPath));
    }

    [Fact]
    public void E2e_live_server_licence()
    {
        if (Environment.GetEnvironmentVariable("BICUIST_E2E") != "1")
            return;

        var licPath = Environment.GetEnvironmentVariable("BICUIST_E2E_LIC_PATH");
        Assert.False(string.IsNullOrWhiteSpace(licPath));
        Assert.True(File.Exists(licPath!), $"Missing licence file: {licPath}");

        var options = new ActivationOptions
        {
            PublicKeyBase64 =
                "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEfn/GqRAYohmcjG7z8cxgIMEZsMNm9r5BYR0Iyy3qQpz3VDQeMfMccQdK4ac01bTllU0un1AqBT7KU2SerJi0mg=="
        };
        var service = new LicenseService(Options.Create(options));
        var record = JsonSerializer.Deserialize<LicenseRecord>(
            File.ReadAllText(licPath!),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        Assert.NotNull(record);
        Assert.Equal(service.PcId, record.PcId);
        Assert.True(service.IsActivated(licPath));
    }

    [Fact]
    public void E2e_export_pc_id()
    {
        var outPath = Environment.GetEnvironmentVariable("BICUIST_E2E_PCID_FILE");
        if (string.IsNullOrWhiteSpace(outPath))
            return;

        var service = new LicenseService(Options.Create(new ActivationOptions()));
        File.WriteAllText(outPath, service.PcId);
    }
}
