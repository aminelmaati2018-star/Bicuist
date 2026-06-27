using System.Diagnostics;
using System.Text.Json;
using Microsoft.Win32;
using CleanupTool.Abstractions;
using CleanupTool.Configuration;
using CleanupTool.Models;
using Microsoft.Extensions.Options;

namespace CleanupTool.Services;

/// <summary>
/// Analyzes system state and repair results to produce a root-cause diagnosis.
/// All checks are safe and read-only.
/// </summary>
public sealed class DiagnosticAnalyzer : IDiagnosticAnalyzer
{
    private readonly ILogService _log;
    private readonly ApplicationOptions _options;

    public DiagnosticAnalyzer(ILogService log, IOptions<ApplicationOptions> options)
    {
        _log = log;
        _options = options.Value;
    }

    /// <summary>
    /// Run the full diagnosis based on a system snapshot and optional repair result.
    /// Returns a DiagnosisResult with findings ordered by confidence descending.
    /// Never throws — all errors are caught and recorded as analyzer notes.
    /// </summary>
    public DiagnosisResult Analyze(
        SystemSnapshot snapshot,
        RepairResult? repairResult = null,
        string? dismOutput = null,
        string? sfcOutput = null)
    {
        var result = new DiagnosisResult { AnalyzedAt = DateTime.Now };
        var findings = new List<DiagnosisFinding>();

        _log.Section("Diagnostic analysis started");
        _log.Info("Mode: read-only — no system changes during diagnosis");

        // Derive disk GB from bytes for use across analyzers
        double freeDiskGb = snapshot.FreeDiskSpaceBytes / (1024.0 * 1024 * 1024);

        // ── Category 1: Update cache/state corruption ─────────────────────────
        try { findings.Add(AnalyzeUpdateCacheState(snapshot, repairResult)); }
        catch (Exception ex) { result.AnalyzerNotes.Add($"UpdateCache check error: {ex.Message}"); }

        // ── Category 2: Component store corruption (DISM) ─────────────────────
        try { findings.Add(AnalyzeComponentStore(snapshot, repairResult, dismOutput)); }
        catch (Exception ex) { result.AnalyzerNotes.Add($"ComponentStore check error: {ex.Message}"); }

        // ── Category 3: System file corruption (SFC) ─────────────────────────
        try { findings.Add(AnalyzeSystemFiles(repairResult, sfcOutput)); }
        catch (Exception ex) { result.AnalyzerNotes.Add($"SystemFile check error: {ex.Message}"); }

        // ── Category 4: Disk / filesystem issue ───────────────────────────────
        try { findings.Add(AnalyzeDisk(freeDiskGb)); }
        catch (Exception ex) { result.AnalyzerNotes.Add($"Disk check error: {ex.Message}"); }

        // ── Category 5: Driver / BIOS / firmware / OEM ───────────────────────
        try { findings.Add(AnalyzeDriverFirmware(snapshot)); }
        catch (Exception ex) { result.AnalyzerNotes.Add($"Driver/firmware check error: {ex.Message}"); }

        // ── Category 6: BitLocker / TPM / Secure Boot ────────────────────────
        try { findings.Add(AnalyzeBitLockerTpm(snapshot)); }
        catch (Exception ex) { result.AnalyzerNotes.Add($"BitLocker/TPM check error: {ex.Message}"); }

        // ── Category 7: Known KB issue ────────────────────────────────────────
        try
        {
            var kbFinding = AnalyzeKnownIssue(snapshot);
            findings.Add(kbFinding);
            if (kbFinding.Confidence >= DiagnosisConfidence.Medium && kbFinding.Evidence.Count > 0)
            {
                result.KnownIssueDetected = true;
                result.DetectedKnownIssueKb = kbFinding.Evidence.FirstOrDefault()?.ObservedValue;
            }
        }
        catch (Exception ex) { result.AnalyzerNotes.Add($"KnownIssue check error: {ex.Message}"); }

        // ── Filter and rank ───────────────────────────────────────────────────

        // Only include findings that have evidence
        var activeFindings = findings
            .Where(f => f.Evidence.Count > 0)
            .OrderByDescending(f => (int)f.Confidence)
            .ThenByDescending(f => f.Evidence.Count)
            .ToList();

        // Category 8: Unknown / mixed cause — add if no medium/high findings
        bool hasStrongSignal = activeFindings.Any(f =>
            f.Confidence >= DiagnosisConfidence.Medium);

        if (!hasStrongSignal)
        {
            activeFindings.Add(BuildUnknownFinding(activeFindings));
        }

        result.Findings = activeFindings;

        // ── Set primary cause ─────────────────────────────────────────────────

        var primary = result.Findings.FirstOrDefault(f =>
            f.Category != DiagnosisCategory.UnknownOrMixedCause &&
            f.Confidence >= DiagnosisConfidence.Medium)
            ?? result.Findings.First();

        result.LikelyCause = primary.CategoryLabel;
        result.Confidence = primary.Confidence;

        // ── Overall warning level ─────────────────────────────────────────────

        result.OverallWarningLevel = result.Findings
            .Select(f => f.WarningLevel)
            .DefaultIfEmpty(DiagnosisWarningLevel.None)
            .Max();

        result.ShouldContinueRepair = result.OverallWarningLevel < DiagnosisWarningLevel.StopAndReview;

        // ── Top recommendations (deduplicated) ────────────────────────────────

        result.TopRecommendations = result.Findings
            .SelectMany(f => f.RecommendedNextSteps)
            .DistinctBy(r => r.Action)
            .Take(6)
            .ToList();

        _log.Info($"Primary finding: {result.LikelyCause} (confidence: {result.Confidence})");
        _log.Info($"Total findings with evidence: {activeFindings.Count}");
        _log.Info($"Warning level: {result.OverallWarningLevel}");
        _log.Section("Diagnostic analysis complete");

        return result;
    }

    // ── Category analyzers ────────────────────────────────────────────────────

    private DiagnosisFinding AnalyzeUpdateCacheState(SystemSnapshot snapshot, RepairResult? repair)
    {
        var finding = new DiagnosisFinding
        {
            Category = DiagnosisCategory.UpdateCacheStateCorruption,
            CategoryLabel = "Windows Update cache or pending-state corruption",
            WhatTheToolCanFix = "Cleanup Tool can clear the broken cache (rename SoftwareDistribution and catroot2), reset BITS jobs, and restart Windows Update services.",
            WhatNeedsManualOrOemFix = "If Windows Update continues to fail after repair, the update itself may have a known issue requiring a Microsoft patch.",
            ShouldContinueRepair = true
        };

        int signals = 0;

        // Pending reboot/update registry indicators
        if (snapshot.RebootRequiredKeyExists)
        {
            finding.Evidence.Add(new DiagnosisEvidence
            {
                Description = "Pending Windows Update reboot flag is set",
                Source = @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired",
                ObservedValue = "key exists"
            });
            signals += 2;
        }

        if (snapshot.RebootPendingKeyExists)
        {
            finding.Evidence.Add(new DiagnosisEvidence
            {
                Description = "Component-based servicing reboot pending",
                Source = @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending",
                ObservedValue = "key exists"
            });
            signals += 2;
        }

        // SoftwareDistribution download folder has content
        if (snapshot.SoftwareDistributionDownloadBytes > 0 ||
            Directory.Exists(@"C:\Windows\SoftwareDistribution"))
        {
            finding.Evidence.Add(new DiagnosisEvidence
            {
                Description = "SoftwareDistribution folder exists and may hold an incomplete update download",
                Source = @"C:\Windows\SoftwareDistribution",
                ObservedValue = snapshot.SoftwareDistributionDownloadDisplay
            });
            signals += 1;
        }

        // Windows Update service is stopped
        if (!string.IsNullOrEmpty(snapshot.WuauservStatus) &&
            snapshot.WuauservStatus != "Running")
        {
            finding.Evidence.Add(new DiagnosisEvidence
            {
                Description = "Windows Update service is not running",
                Source = "Windows Services (wuauserv)",
                ObservedValue = snapshot.WuauservStatus
            });
            signals += 1;
        }

        // Recent failed updates in history
        var failedUpdate = snapshot.RecentUpdateHistory
            .FirstOrDefault(h => h.ResultCode == UpdateResultCode.Failed ||
                                  h.ResultCode == UpdateResultCode.Aborted);
        if (failedUpdate != null)
        {
            finding.Evidence.Add(new DiagnosisEvidence
            {
                Description = "Recent Windows Update failed",
                Source = "Windows Update history",
                ObservedValue = $"{(string.IsNullOrEmpty(failedUpdate.KbArticleId) ? "" : "KB" + failedUpdate.KbArticleId + " — ")}{failedUpdate.ResultDisplay}"
            });
            signals += 2;
        }

        // After repair: successful rename = strong evidence this was the cause
        if (repair != null)
        {
            var clearStep = repair.Steps.FirstOrDefault(s =>
                s.Name.Contains("Clear", StringComparison.OrdinalIgnoreCase));
            if (clearStep?.Status == StepStatus.Completed)
            {
                finding.Evidence.Add(new DiagnosisEvidence
                {
                    Description = "SoftwareDistribution and catroot2 folders were successfully renamed (broken cache cleared)",
                    Source = "Repair engine",
                    ObservedValue = "Completed"
                });
                signals += 3;
            }
        }

        finding.Confidence = signals switch
        {
            >= 5 => DiagnosisConfidence.High,
            >= 2 => DiagnosisConfidence.Medium,
            >= 1 => DiagnosisConfidence.Low,
            _    => DiagnosisConfidence.Low
        };

        finding.WarningLevel = DiagnosisWarningLevel.None;

        finding.RecommendedNextSteps = new List<DiagnosisRecommendation>
        {
            new() { Action = "Restart your PC after the repair completes", ToolCanHelp = false },
            new() { Action = "Open Windows Update and click Check for updates", ToolCanHelp = false },
            new() { Action = "If updates download and install normally, the broken cache/state was the cause", ToolCanHelp = false }
        };

        return finding;
    }

    private DiagnosisFinding AnalyzeComponentStore(SystemSnapshot snapshot, RepairResult? repair, string? dismOutput)
    {
        var finding = new DiagnosisFinding
        {
            Category = DiagnosisCategory.ComponentStoreCorruption,
            CategoryLabel = "Possible Windows component store corruption",
            WhatTheToolCanFix = "Cleanup Tool runs DISM /Online /Cleanup-Image /RestoreHealth which attempts to repair the component store.",
            WhatNeedsManualOrOemFix = "If DISM fails (no internet, source unreachable), you may need to run DISM with a specific Windows image or contact Microsoft support.",
            ShouldContinueRepair = true
        };

        int signals = 0;

        if (!string.IsNullOrEmpty(dismOutput))
        {
            if (dismOutput.Contains("corruption", StringComparison.OrdinalIgnoreCase) ||
                dismOutput.Contains("component store corruption detected", StringComparison.OrdinalIgnoreCase))
            {
                finding.Evidence.Add(new DiagnosisEvidence
                {
                    Description = "DISM detected component store corruption",
                    Source = "DISM /ScanHealth output",
                    ObservedValue = "Corruption detected"
                });
                signals += 4;
            }
            else if (dismOutput.Contains("RestoreHealth", StringComparison.OrdinalIgnoreCase) &&
                     dismOutput.Contains("completed", StringComparison.OrdinalIgnoreCase))
            {
                finding.Evidence.Add(new DiagnosisEvidence
                {
                    Description = "DISM RestoreHealth operation completed",
                    Source = "DISM output",
                    ObservedValue = "Completed"
                });
                signals += 1;
            }

            if (dismOutput.Contains("0x800f", StringComparison.OrdinalIgnoreCase))
            {
                var line = dismOutput.Split('\n')
                    .FirstOrDefault(l => l.Contains("0x800f", StringComparison.OrdinalIgnoreCase))
                    ?.Trim();
                finding.Evidence.Add(new DiagnosisEvidence
                {
                    Description = "DISM reported a component store error code",
                    Source = "DISM output",
                    ObservedValue = line ?? "0x800f error"
                });
                signals += 3;
            }
        }

        if (repair != null)
        {
            var dismStep = repair.Steps.FirstOrDefault(s =>
                s.Name.Contains("DISM", StringComparison.OrdinalIgnoreCase));
            if (dismStep?.Status == StepStatus.Failed)
            {
                finding.Evidence.Add(new DiagnosisEvidence
                {
                    Description = "DISM repair step did not complete successfully",
                    Source = "Repair engine — DISM step",
                    ObservedValue = dismStep.ErrorDetail ?? "Failed"
                });
                signals += 2;
            }
        }

        if (File.Exists(@"C:\Windows\Logs\CBS\CBS.log"))
        {
            finding.Evidence.Add(new DiagnosisEvidence
            {
                Description = "CBS.log exists — may contain component store error history",
                Source = @"C:\Windows\Logs\CBS\CBS.log",
                ObservedValue = "exists (review manually for ERRORS)"
            });
            signals += 1;
        }

        finding.Confidence = signals switch
        {
            >= 4 => DiagnosisConfidence.High,
            >= 2 => DiagnosisConfidence.Medium,
            >= 1 => DiagnosisConfidence.Low,
            _    => DiagnosisConfidence.Low
        };

        if (signals == 0) return finding;

        finding.WarningLevel = DiagnosisWarningLevel.Advisory;
        finding.RecommendedNextSteps = new List<DiagnosisRecommendation>
        {
            new() { Action = "Restart your PC after repair", ToolCanHelp = false },
            new() { Action = "Check Windows Update after restart", ToolCanHelp = false },
            new() { Action = "If DISM failed: check your internet connection and try again", ToolCanHelp = false },
            new() { Action = @"Review C:\Windows\Logs\CBS\CBS.log for ERRORS if issues persist", ToolCanHelp = false }
        };

        return finding;
    }

    private DiagnosisFinding AnalyzeSystemFiles(RepairResult? repair, string? sfcOutput)
    {
        var finding = new DiagnosisFinding
        {
            Category = DiagnosisCategory.SystemFileCorruption,
            CategoryLabel = "Possible Windows system file corruption",
            WhatTheToolCanFix = "Cleanup Tool runs SFC /scannow which can detect and repair many corrupted system files.",
            WhatNeedsManualOrOemFix = "If SFC cannot repair some files, review CBS.log and consider running DISM RestoreHealth first, then SFC again.",
            ShouldContinueRepair = true
        };

        int signals = 0;

        if (!string.IsNullOrEmpty(sfcOutput))
        {
            if (sfcOutput.Contains("found corrupt files and successfully repaired", StringComparison.OrdinalIgnoreCase))
            {
                finding.Evidence.Add(new DiagnosisEvidence
                {
                    Description = "SFC found and repaired corrupted system files",
                    Source = "SFC /scannow output",
                    ObservedValue = "Repaired"
                });
                signals += 4;
            }
            else if (sfcOutput.Contains("found corrupt files but was unable to fix", StringComparison.OrdinalIgnoreCase))
            {
                finding.Evidence.Add(new DiagnosisEvidence
                {
                    Description = "SFC found corrupted system files but could not repair them",
                    Source = "SFC /scannow output",
                    ObservedValue = "Could not repair"
                });
                signals += 5;
                finding.WarningLevel = DiagnosisWarningLevel.Caution;
            }
        }

        finding.Confidence = signals switch
        {
            >= 4 => DiagnosisConfidence.High,
            >= 2 => DiagnosisConfidence.Medium,
            >= 1 => DiagnosisConfidence.Low,
            _    => DiagnosisConfidence.Low
        };

        if (signals == 0) return finding;

        finding.RecommendedNextSteps = finding.WarningLevel == DiagnosisWarningLevel.Caution
            ? new List<DiagnosisRecommendation>
            {
                new() { Action = "Run DISM /Online /Cleanup-Image /RestoreHealth first, then run SFC /scannow again", ToolCanHelp = true },
                new() { Action = @"Review C:\Windows\Logs\CBS\CBS.log for the specific files that could not be repaired", ToolCanHelp = false },
                new() { Action = "Back up important files before any further repair attempts", ToolCanHelp = false }
            }
            : new List<DiagnosisRecommendation>
            {
                new() { Action = "Restart your PC — SFC repaired the corrupted files", ToolCanHelp = false },
                new() { Action = "Check Windows Update after restart", ToolCanHelp = false }
            };

        return finding;
    }

    private DiagnosisFinding AnalyzeDisk(double freeDiskGb)
    {
        var finding = new DiagnosisFinding
        {
            Category = DiagnosisCategory.DiskOrFilesystemIssue,
            CategoryLabel = "Possible disk space or filesystem issue",
            WhatTheToolCanFix = "Cleanup Tool does not repair disk hardware. It can clear Windows Update cache to free space.",
            WhatNeedsManualOrOemFix = "If disk health is degraded, back up files immediately and consult disk health tools or a technician.",
            ShouldContinueRepair = true
        };

        int signals = 0;

        if (freeDiskGb < 5.0)
        {
            finding.Evidence.Add(new DiagnosisEvidence
            {
                Description = "Very low free disk space on C: — Windows Update requires space to download and apply updates",
                Source = "DriveInfo (C:)",
                ObservedValue = $"{freeDiskGb:0.1} GB free"
            });
            signals += 4;
            finding.WarningLevel = DiagnosisWarningLevel.Caution;
        }
        else if (freeDiskGb < 15.0)
        {
            finding.Evidence.Add(new DiagnosisEvidence
            {
                Description = "Limited free disk space on C: — DISM and updates may need more space",
                Source = "DriveInfo (C:)",
                ObservedValue = $"{freeDiskGb:0.1} GB free"
            });
            signals += 2;
        }

        // Check for disk-related event log entries + unexpected shutdowns
        try
        {
            var allEntries = EventLogHelper.ReadSystemEntriesSince(DateTime.Now.AddDays(-7));

            // Disk/filesystem errors
            var diskErrors = allEntries
                .Where(e => e.EntryType == EventLogEntryType.Error &&
                            (e.Source.Contains("disk", StringComparison.OrdinalIgnoreCase) ||
                             e.Source.Contains("Ntfs", StringComparison.OrdinalIgnoreCase) ||
                             e.Source.Contains("volmgr", StringComparison.OrdinalIgnoreCase)))
                .Take(3)
                .ToList();

            if (diskErrors.Count > 0)
            {
                finding.Evidence.Add(new DiagnosisEvidence
                {
                    Description = $"Disk or filesystem errors in System event log (last 7 days): {diskErrors.Count} event(s)",
                    Source = "Windows System Event Log",
                    ObservedValue = diskErrors[0].Source
                });
                signals += 3;
                if (finding.WarningLevel < DiagnosisWarningLevel.Caution)
                    finding.WarningLevel = DiagnosisWarningLevel.Caution;
            }

            // Unexpected shutdowns — Event ID 41 (Kernel-Power) or 6008 (EventLog, dirty shutdown)
            // These indicate the system crashed or was power-cut during update install.
            // Honest note: the tool cannot fix this — it can only detect and warn.
            var unexpectedShutdowns = allEntries
                .Where(e => EventLogHelper.IsUnexpectedShutdownEvent(e) &&
                            e.EntryType != EventLogEntryType.Information)
                .Take(3)
                .ToList();

            if (unexpectedShutdowns.Count > 0)
            {
                int sampleId = EventLogHelper.GetEventId(unexpectedShutdowns[0]);
                finding.Evidence.Add(new DiagnosisEvidence
                {
                    Description = $"Unexpected system shutdowns detected in last 7 days ({unexpectedShutdowns.Count} event(s), Event ID 41/6008). " +
                                  "This may indicate crashes during Windows Update. " +
                                  "Cleanup Tool can clear the update state, but crashes may require additional troubleshooting (disk, driver, hardware).",
                    Source = "Windows System Event Log (Kernel-Power / EventLog)",
                    ObservedValue = $"EventID={sampleId}"
                });
                signals += 2;
                if (finding.WarningLevel < DiagnosisWarningLevel.Caution)
                    finding.WarningLevel = DiagnosisWarningLevel.Caution;
            }
        }
        catch
        {
            // Event log may not be accessible without admin — not an error
        }

        finding.Confidence = signals switch
        {
            >= 4 => DiagnosisConfidence.High,
            >= 2 => DiagnosisConfidence.Medium,
            >= 1 => DiagnosisConfidence.Low,
            _    => DiagnosisConfidence.Low
        };

        if (signals == 0) return finding;

        if (finding.WarningLevel >= DiagnosisWarningLevel.Caution)
        {
            finding.ShouldContinueRepair = false;
            finding.RecommendedNextSteps = new List<DiagnosisRecommendation>
            {
                new() { Action = "Back up important personal files before continuing any repairs", ToolCanHelp = false },
                new() { Action = "Run chkdsk /r C: (requires a restart) to check disk health", ToolCanHelp = false },
                new() { Action = "Check disk health using your PC manufacturer's diagnostics tool", ToolCanHelp = false },
                new() { Action = "Do not force updates if disk errors are present — address disk health first", ToolCanHelp = false }
            };
        }
        else
        {
            finding.RecommendedNextSteps = new List<DiagnosisRecommendation>
            {
                new() { Action = "Free up disk space before running large Windows updates (minimum 20 GB recommended)", ToolCanHelp = false },
                new() { Action = "Use Settings → Storage → Temporary files to free space safely", ToolCanHelp = false }
            };
        }

        return finding;
    }

    private DiagnosisFinding AnalyzeDriverFirmware(SystemSnapshot snapshot)
    {
        var finding = new DiagnosisFinding
        {
            Category = DiagnosisCategory.DriverBiosFirmwareIssue,
            CategoryLabel = "Possible driver, BIOS, or firmware conflict",
            WhatTheToolCanFix = "Cleanup Tool does not update drivers or BIOS. It clears the update state which may unblock the failed update.",
            WhatNeedsManualOrOemFix = "Driver and BIOS updates should only come from the PC manufacturer's official website.",
            ShouldContinueRepair = true
        };

        int signals = 0;

        var driverFailures = snapshot.RecentUpdateHistory
            .Where(h => (h.ResultCode == UpdateResultCode.Failed || h.ResultCode == UpdateResultCode.Aborted) &&
                        (h.Title.Contains("driver", StringComparison.OrdinalIgnoreCase) ||
                         h.Title.Contains("firmware", StringComparison.OrdinalIgnoreCase) ||
                         h.Title.Contains("BIOS", StringComparison.OrdinalIgnoreCase)))
            .ToList();

        if (driverFailures.Count > 0)
        {
            finding.Evidence.Add(new DiagnosisEvidence
            {
                Description = "Driver or firmware update failure found in Windows Update history",
                Source = "Windows Update history",
                ObservedValue = driverFailures[0].Title
            });
            signals += 3;
        }

        try
        {
            var firmwareEvents = EventLogHelper.ReadSystemEntriesSince(DateTime.Now.AddDays(-14))
                .Where(e => e.EntryType == EventLogEntryType.Error &&
                            (e.Source.Contains("driver", StringComparison.OrdinalIgnoreCase) ||
                             e.Source.Contains("Firmware", StringComparison.OrdinalIgnoreCase)))
                .Take(2)
                .ToList();

            if (firmwareEvents.Count > 0)
            {
                finding.Evidence.Add(new DiagnosisEvidence
                {
                    Description = "Driver or firmware related errors in system event log",
                    Source = "Windows System Event Log",
                    ObservedValue = firmwareEvents[0].Source
                });
                signals += 2;
            }
        }
        catch { /* Event log may not be accessible without admin */ }

        finding.Confidence = signals switch
        {
            >= 4 => DiagnosisConfidence.High,
            >= 2 => DiagnosisConfidence.Medium,
            >= 1 => DiagnosisConfidence.Low,
            _    => DiagnosisConfidence.Low
        };

        if (signals == 0) return finding;

        finding.WarningLevel = DiagnosisWarningLevel.Advisory;
        finding.RecommendedNextSteps = new List<DiagnosisRecommendation>
        {
            new()
            {
                Action = "Check your PC manufacturer's support page for BIOS and driver updates",
                Detail = "Use only official OEM sources — not random driver updater tools",
                ToolCanHelp = false
            },
            new() { Action = "In Windows Update, check Optional updates → Driver updates for pending driver updates", ToolCanHelp = false },
            new() { Action = "After updating drivers/BIOS, run Windows Update again", ToolCanHelp = false }
        };

        return finding;
    }

    private DiagnosisFinding AnalyzeBitLockerTpm(SystemSnapshot snapshot)
    {
        var finding = new DiagnosisFinding
        {
            Category = DiagnosisCategory.BitLockerTpmSecureBootIssue,
            CategoryLabel = "Possible BitLocker, TPM, or Secure Boot conflict",
            WhatTheToolCanFix = "Cleanup Tool does not modify BitLocker, TPM, or Secure Boot settings.",
            WhatNeedsManualOrOemFix = "If BitLocker or Secure Boot is blocking the update, follow Microsoft or OEM guidance. Save your BitLocker recovery key before any repair.",
            ShouldContinueRepair = true
        };

        int signals = 0;

        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(
                @"SYSTEM\CurrentControlSet\Control\BitLockerStatus");
            if (key != null)
            {
                finding.Evidence.Add(new DiagnosisEvidence
                {
                    Description = "BitLocker appears to be configured on this system",
                    Source = @"HKLM\SYSTEM\CurrentControlSet\Control\BitLockerStatus",
                    ObservedValue = "registry key exists"
                });
                signals += 2;
            }
        }
        catch { /* Ignore */ }

        try
        {
            using var fveKey = Registry.LocalMachine.OpenSubKey(
                @"SYSTEM\CurrentControlSet\Services\fvevol");
            if (fveKey != null)
            {
                var start = fveKey.GetValue("Start");
                if (start is int startVal && startVal <= 2)
                {
                    finding.Evidence.Add(new DiagnosisEvidence
                    {
                        Description = "BitLocker Volume Encryption driver is loaded",
                        Source = @"HKLM\SYSTEM\CurrentControlSet\Services\fvevol",
                        ObservedValue = $"Start={startVal}"
                    });
                    signals += 1;
                }
            }
        }
        catch { /* Ignore */ }

        var tpmFailures = snapshot.RecentUpdateHistory
            .Where(h => (h.ResultCode == UpdateResultCode.Failed || h.ResultCode == UpdateResultCode.Aborted) &&
                        (h.Title.Contains("TPM", StringComparison.OrdinalIgnoreCase) ||
                         h.Title.Contains("Secure Boot", StringComparison.OrdinalIgnoreCase)))
            .ToList();

        if (tpmFailures.Count > 0)
        {
            finding.Evidence.Add(new DiagnosisEvidence
            {
                Description = "TPM or Secure Boot related update failure in history",
                Source = "Windows Update history",
                ObservedValue = tpmFailures[0].Title
            });
            signals += 3;
        }

        finding.Confidence = signals switch
        {
            >= 4 => DiagnosisConfidence.High,
            >= 2 => DiagnosisConfidence.Medium,
            >= 1 => DiagnosisConfidence.Low,
            _    => DiagnosisConfidence.Low
        };

        if (signals == 0) return finding;

        finding.WarningLevel = signals >= 3 ? DiagnosisWarningLevel.Caution : DiagnosisWarningLevel.Advisory;

        finding.RecommendedNextSteps = new List<DiagnosisRecommendation>
        {
            new()
            {
                Action = "Save your BitLocker recovery key before running any repair",
                Detail = "Settings → Privacy & security → BitLocker",
                ToolCanHelp = false
            },
            new() { Action = "Do not disable BitLocker or Secure Boot unless instructed by Microsoft or your OEM", ToolCanHelp = false },
            new()
            {
                Action = "Follow Microsoft support guidance for BitLocker and Windows Update",
                Detail = "See: support.microsoft.com",
                ToolCanHelp = false
            }
        };

        return finding;
    }

    private DiagnosisFinding AnalyzeKnownIssue(SystemSnapshot snapshot)
    {
        var finding = new DiagnosisFinding
        {
            Category = DiagnosisCategory.KnownKbIssue,
            CategoryLabel = "Known affected update detected",
            WhatTheToolCanFix = "Cleanup Tool can clear the broken update state. The specific workaround is described in the known issue entry.",
            WhatNeedsManualOrOemFix = "Known issues may require a specific Microsoft patch or workaround.",
            ShouldContinueRepair = true
        };

        // Do NOT invent known issues. Only read from the file.
        if (!File.Exists(_options.KnownIssuesPath))
            return finding; // No evidence — empty finding filtered out

        try
        {
            string json = File.ReadAllText(_options.KnownIssuesPath);
            using var doc = JsonDocument.Parse(json);

            if (!doc.RootElement.TryGetProperty("knownIssues", out var issues))
                return finding;

            if (!issues.EnumerateArray().Any())
                return finding; // Empty array — no known issues — no evidence to add

            foreach (var issue in issues.EnumerateArray())
            {
                string kb    = issue.TryGetProperty("kb",            out var kbProp)    ? kbProp.GetString()    ?? "" : "";
                string build = issue.TryGetProperty("windowsBuild",  out var buildProp) ? buildProp.GetString() ?? "" : "";
                string title = issue.TryGetProperty("title",         out var titleProp) ? titleProp.GetString() ?? "" : "";
                string safe  = issue.TryGetProperty("safeRepairPath", out var sp)       ? sp.GetString()        ?? "" : "";

                if (string.IsNullOrEmpty(kb)) continue;

                bool kbMatch = snapshot.RecentUpdateHistory.Any(h =>
                    h.KbArticleId == kb.Replace("KB", "").Replace("kb", ""));
                bool buildMatch = string.IsNullOrEmpty(build) ||
                    snapshot.OsBuild.StartsWith(build, StringComparison.OrdinalIgnoreCase);

                if (kbMatch && buildMatch)
                {
                    finding.Evidence.Add(new DiagnosisEvidence
                    {
                        Description = $"Known affected update detected: {kb}{(string.IsNullOrEmpty(title) ? "" : " — " + title)}",
                        Source = "known-issues.json",
                        ObservedValue = kb
                    });

                    if (!string.IsNullOrEmpty(safe))
                    {
                        finding.RecommendedNextSteps.Add(new DiagnosisRecommendation
                        {
                            Action = $"Safe repair path for {kb}: {safe}",
                            ToolCanHelp = safe.Contains("windows-update-state-reset", StringComparison.OrdinalIgnoreCase)
                        });
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _log.Warn($"Could not read known-issues.json: {ex.Message}");
            // Return empty finding — don't add noise about a parse error
        }

        finding.Confidence = finding.Evidence.Count > 0
            ? DiagnosisConfidence.High
            : DiagnosisConfidence.Low;

        finding.WarningLevel = DiagnosisWarningLevel.Advisory;

        return finding;
    }

    private static DiagnosisFinding BuildUnknownFinding(List<DiagnosisFinding> existing)
    {
        int weakSignals = existing.Count(f =>
            f.Evidence.Count > 0 && f.Confidence == DiagnosisConfidence.Low);

        return new DiagnosisFinding
        {
            Category = DiagnosisCategory.UnknownOrMixedCause,
            CategoryLabel = weakSignals > 1
                ? "Mixed signals — no single dominant cause found"
                : "Unknown cause — not enough evidence",
            Confidence   = DiagnosisConfidence.Low,
            WarningLevel = DiagnosisWarningLevel.None,
            WhatTheToolCanFix     = "Cleanup Tool can still run the standard Windows Update reset sequence, which resolves many common update loop causes.",
            WhatNeedsManualOrOemFix = "If the issue persists after repair, note the exact error code and consult Microsoft support or a technician.",
            ShouldContinueRepair  = true,
            Evidence = new List<DiagnosisEvidence>
            {
                new()
                {
                    Description = weakSignals > 1
                        ? $"Multiple weak signals detected ({weakSignals} categories have some evidence but none are conclusive)"
                        : "No strong evidence found for any specific cause",
                    Source = "Diagnostic analysis",
                    ObservedValue = weakSignals > 0 ? $"{weakSignals} weak signal(s)" : "none"
                }
            },
            RecommendedNextSteps = new List<DiagnosisRecommendation>
            {
                new() { Action = "Restart your PC and check Windows Update again", ToolCanHelp = false },
                new() { Action = "Save the Cleanup Tool log file for reference", ToolCanHelp = true },
                new() { Action = "Note any exact error codes shown by Windows Update", ToolCanHelp = false },
                new() { Action = "If repeated failures continue, consult Microsoft support or a professional", ToolCanHelp = false }
            }
        };
    }
}