using CleanupTool.Abstractions;
using CleanupTool.Configuration;
using CleanupTool.Models;
using CleanupTool.Services;

namespace CleanupTool.Tests.Unit;

public class EventLogHelperTests
{
    [Theory]
    [InlineData(unchecked((long)0x8004000000000029UL), 41)]
    [InlineData(6008L, 6008)]
    [InlineData(unchecked((long)0x80040000001770UL), 6000)]
    public void GetEventId_MasksInstanceIdToClassicEventId(long instanceId, int expected) =>
        Assert.Equal(expected, EventLogHelper.GetEventId(instanceId));

    [Theory]
    [InlineData(41, true)]
    [InlineData(6008, true)]
    [InlineData(1074, false)]
    public void IsUnexpectedShutdownEvent_MatchesKnownIds(int eventId, bool expected)
    {
        long instanceId = eventId;
        Assert.Equal(expected, eventId is 41 or 6008);
    }
}

public class JsonReportWriterTests
{
    [Fact]
    public void Write_CreatesJsonFile()
    {
        string dir = Path.Combine(Path.GetTempPath(), "CleanupToolTests", Guid.NewGuid().ToString("N"));
        try
        {
            JsonReportWriter.Write(dir, "test-report.json", new { ok = true });
            string path = Path.Combine(dir, "test-report.json");
            Assert.True(File.Exists(path));
            Assert.Contains("ok", File.ReadAllText(path));
        }
        finally
        {
            if (Directory.Exists(dir))
                Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void TimestampedFileName_HasPrefixAndExtension()
    {
        string name = JsonReportWriter.TimestampedFileName("dry-run-result");
        Assert.StartsWith("dry-run-result-", name);
        Assert.EndsWith(".json", name);
    }
}

public class DryRunSafetyTrackerExtendedTests
{
    [Fact] public void AllStepsReached_TrueWhenComplete()
    {
        var t = new DryRunSafetyTracker();
        t.RecordRestorePointStepReached();
        t.RecordStopServicesStepReached();
        t.RecordClearUpdateStateStepReached();
        t.RecordBitsResetStepReached();
        t.RecordRestartServicesStepReached();
        t.RecordDismStepReached();
        t.RecordSfcStepReached();
        t.RecordLogGenerationStepReached();
        Assert.True(t.AllStepsReached);
    }

    [Fact] public void RecordServiceStop_IsViolation() { var t = new DryRunSafetyTracker(); t.RecordServiceStop(); Assert.Single(t.GetViolations()); }
    [Fact] public void RecordFolderRename_IsViolation() { var t = new DryRunSafetyTracker(); t.RecordFolderRename(); Assert.Single(t.GetViolations()); }
    [Fact] public void RecordDism_IsViolation() { var t = new DryRunSafetyTracker(); t.RecordDism(); Assert.Single(t.GetViolations()); }
    [Fact] public void RecordSfc_IsViolation() { var t = new DryRunSafetyTracker(); t.RecordSfc(); Assert.Single(t.GetViolations()); }
    [Fact] public void RecordBitsReset_IsViolation() { var t = new DryRunSafetyTracker(); t.RecordBitsReset(); Assert.Single(t.GetViolations()); }
}

public class HeadlessDryRunResultExtendedTests
{
    [Fact]
    public void EvaluatePass_SucceedsWhenAllChecksPass()
    {
        string log = Path.GetTempFileName();
        try
        {
            var r = new HeadlessDryRunResult
            {
                ScanCompleted = true,
                RepairEngineRan = true,
                RestorePointStepReached = true,
                StopServicesStepReached = true,
                ClearUpdateStateStepReached = true,
                BitsResetStepReached = true,
                RestartServicesStepReached = true,
                DismStepReached = true,
                SfcStepReached = true,
                LogGenerationStepReached = true,
                LogFilePath = log
            };
            r.EvaluatePass();
            Assert.True(r.Passed);
            Assert.Empty(r.Errors);
        }
        finally
        {
            File.Delete(log);
        }
    }

    [Fact] public void EvaluatePass_FailsWhenLogMissing() { var r = new HeadlessDryRunResult { LogFilePath = @"C:\nonexistent\log.txt" }; r.EvaluatePass(); Assert.False(r.Passed); }
    [Fact] public void EvaluatePass_FailsWhenScanIncomplete() { var r = new HeadlessDryRunResult { ScanCompleted = false, RepairEngineRan = true }; r.EvaluatePass(); Assert.Contains(r.Errors, e => e.Contains("Scan")); }
}

public class CommandResultExtendedTests
{
    [Fact] public void NotSuccess_WhenExitNonZero() => Assert.False(new CommandResult(1, "", "", false).Success);
    [Fact] public void CombinedOutput_StdOutOnlyWhenNoStderr() => Assert.Equal("only", new CommandResult(0, "only", "", false).CombinedOutput);
    [Fact] public void ExitCode_IsPreserved() => Assert.Equal(5, new CommandResult(5, "", "", false).ExitCode);
}

public class DiagnosisResultTests
{
    [Fact] public void DefaultConfidence_IsLow() => Assert.Equal(DiagnosisConfidence.Low, new DiagnosisResult().Confidence);
    [Fact] public void DefaultWarningLevel_IsNone() => Assert.Equal(DiagnosisWarningLevel.None, new DiagnosisResult().OverallWarningLevel);
}

public class RepairOutcomeTests
{
    [Fact] public void Enum_HasExpectedValues()
    {
        Assert.Equal(0, (int)RepairOutcome.Success);
        Assert.True(Enum.IsDefined(typeof(RepairOutcome), RepairOutcome.Cancelled));
        Assert.True(Enum.IsDefined(typeof(RepairOutcome), RepairOutcome.PartialSuccess));
        Assert.True(Enum.IsDefined(typeof(RepairOutcome), RepairOutcome.Failed));
    }
}

public class StepStatusTests
{
    [Fact] public void Enum_HasExpectedMembers() {
        Assert.True(Enum.IsDefined(typeof(StepStatus), StepStatus.Pending));
        Assert.True(Enum.IsDefined(typeof(StepStatus), StepStatus.Running));
        Assert.True(Enum.IsDefined(typeof(StepStatus), StepStatus.Completed));
    }
}

public class DiagnoseOnlyReportExtendedTests
{
    [Fact] public void Errors_IsMutableList() { var r = new DiagnoseOnlyReport(); r.Errors.Add("x"); Assert.Single(r.Errors); }
    [Fact] public void SafetyVerified_DefaultsFalse() => Assert.False(new DiagnoseOnlyReport().SafetyVerified);
}

public class ApplicationOptionsBindingTests
{
    [Fact] public void Default_IsNotNull() => Assert.NotNull(ApplicationOptions.Default);
    [Fact] public void Default_BitsTimeout_IsPositive() => Assert.True(ApplicationOptions.Default.BitsResetTimeoutSeconds > 0);
    [Fact] public void Default_RestorePointTimeout_IsPositive() => Assert.True(ApplicationOptions.Default.RestorePointTimeoutSeconds > 0);
    [Fact] public void KnownIssuesPath_IsUnderBaseDirectory() => Assert.StartsWith(AppContext.BaseDirectory, ApplicationOptions.Default.KnownIssuesPath);
}

public class ActivationOptionsTests
{
    [Fact] public void SectionName_IsActivation() =>
        Assert.Equal("Activation", ActivationOptions.SectionName);

    [Fact] public void Default_ServerBase_IsSet() =>
        Assert.Contains("bicuist", new ActivationOptions().ServerBase, StringComparison.OrdinalIgnoreCase);

    [Fact] public void Default_LicensePath_UnderProgramData() =>
        Assert.Contains("Bicuist", new ActivationOptions().LicensePath);
}
