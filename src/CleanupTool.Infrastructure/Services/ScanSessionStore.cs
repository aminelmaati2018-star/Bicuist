using System.Text.Json;
using CleanupTool.Models;

namespace CleanupTool.Services;

/// <summary>Persists the last completed safe scan so reopening the app does not start from zero.</summary>
public static class ScanSessionStore
{
    private static readonly JsonSerializerOptions Json =
        new() { WriteIndented = true, PropertyNameCaseInsensitive = true };

    public static string FilePath => Path.Combine(ProductMetadata.LocalDataRoot, "last-scan.json");

    public sealed class Record
    {
        public DateTime SavedAtUtc { get; set; }
        public SystemSnapshot Snapshot { get; set; } = new();
        public DiagnosisSummary? Diagnosis { get; set; }
        public string DetectedLabel { get; set; } = "";
    }

    public static void Save(SystemSnapshot snapshot, DiagnosisResult? diagnosis, string detectedLabel)
    {
        try
        {
            Directory.CreateDirectory(ProductMetadata.LocalDataRoot);
            var record = new Record
            {
                SavedAtUtc = DateTime.UtcNow,
                Snapshot = snapshot,
                Diagnosis = diagnosis == null ? null : DiagnosisSummary.FromResult(diagnosis),
                DetectedLabel = detectedLabel
            };
            File.WriteAllText(FilePath, JsonSerializer.Serialize(record, Json));
        }
        catch
        {
            /* best effort */
        }
    }

    public static Record? TryLoad()
    {
        try
        {
            if (!File.Exists(FilePath)) return null;
            return JsonSerializer.Deserialize<Record>(File.ReadAllText(FilePath), Json);
        }
        catch
        {
            return null;
        }
    }
}
