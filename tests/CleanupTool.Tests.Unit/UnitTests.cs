using CleanupTool;
using CleanupTool.Abstractions;
using CleanupTool.Configuration;
using CleanupTool.Infrastructure.DependencyInjection;
using CleanupTool.Models;
using Microsoft.Extensions.DependencyInjection;

namespace CleanupTool.Tests.Unit;

public class ApplicationOptionsTests
{
    [Fact] public void Default_LogDirectory_IsSet() =>
        Assert.Contains("CleanupTool", ApplicationOptions.Default.LogDirectory);

    [Fact] public void Default_TestResultsDirectory_IsSet() =>
        Assert.Contains("TestResults", ApplicationOptions.Default.TestResultsDirectory);

    [Fact] public void Default_VmConfirmationFile_IsSet() =>
        Assert.Contains("VM_TEST_CONFIRMED", ApplicationOptions.Default.VmTestConfirmationFile);

    [Fact] public void Default_DismTimeout_Is30Min() =>
        Assert.Equal(1800, ApplicationOptions.Default.DismTimeoutSeconds);

    [Fact] public void Default_SfcTimeout_Is20Min() =>
        Assert.Equal(1200, ApplicationOptions.Default.SfcTimeoutSeconds);

    [Fact] public void Default_ServiceStopTimeout_Is30() =>
        Assert.Equal(30, ApplicationOptions.Default.ServiceStopTimeoutSeconds);

    [Fact] public void Default_SoftwareDistributionPath_IsWindowsPath() =>
        Assert.StartsWith(@"C:\Windows", ApplicationOptions.Default.SoftwareDistributionPath);

    [Fact] public void Default_Catroot2Path_IsSystem32() =>
        Assert.Contains("catroot2", ApplicationOptions.Default.Catroot2Path);

    [Fact] public void Default_FolderRenameSuffix_MatchesLegacy() =>
        Assert.Equal("old-cleanup-tool", ApplicationOptions.Default.FolderRenameSuffix);

    [Fact] public void SectionName_IsApplication() =>
        Assert.Equal("Application", ApplicationOptions.SectionName);
}

public class AppInfoTests
{
    [Fact] public void AppName_IsBicuist() => Assert.Equal("Bicuist", AppInfo.AppName);

    [Fact] public void BuildStamp_IsNonEmpty() => Assert.False(string.IsNullOrWhiteSpace(AppInfo.BuildStamp));

    [Fact] public void Subtitle_MentionsWindowsUpdate() =>
        Assert.Contains("Windows Update", AppInfo.AppSubtitle);
}

public class DryRunSafetyTrackerTests
{
    [Fact] public void NewTracker_HasNoViolations()
    {
        var t = new DryRunSafetyTracker();
        Assert.Empty(t.GetViolations());
    }

    [Fact] public void NewTracker_AllStepsMissing()
    {
        var t = new DryRunSafetyTracker();
        Assert.NotEmpty(t.GetMissingSteps());
    }

    [Fact] public void RecordRestorePointStep_SetsCoverageFlag()
    {
        var t = new DryRunSafetyTracker();
        t.RecordRestorePointStepReached();
        Assert.True(t.RestorePointStepReached);
    }

    [Fact] public void RecordRestorePoint_InDryRun_IsViolation()
    {
        var t = new DryRunSafetyTracker();
        t.RecordRestorePoint();
        Assert.Contains(t.GetViolations(), v => v.Contains("restore point", StringComparison.OrdinalIgnoreCase));
    }

    [Fact] public void AllCoverageFlags_CanBeSet()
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
        Assert.Empty(t.GetMissingSteps());
    }

    [Fact] public void AllSafetyFlags_InitiallyFalse()
    {
        var t = new DryRunSafetyTracker();
        Assert.False(t.AttemptedServiceStop);
        Assert.False(t.AttemptedFolderRename);
        Assert.False(t.AttemptedRestorePoint);
        Assert.False(t.AttemptedDism);
        Assert.False(t.AttemptedSfc);
        Assert.False(t.AttemptedBitsReset);
        Assert.False(t.AttemptedRealSystemChange);
    }
}

public class DiagnosisSummaryTests
{
    [Fact] public void FromResult_MapsLikelyCause()
    {
        var d = new DiagnosisResult { LikelyCause = "Test cause", Confidence = DiagnosisConfidence.Medium };
        var s = DiagnosisSummary.FromResult(d);
        Assert.Equal("Test cause", s.LikelyCause);
    }

    [Fact] public void FromResult_MapsConfidenceString()
    {
        var d = new DiagnosisResult { Confidence = DiagnosisConfidence.High };
        Assert.Equal("High", DiagnosisSummary.FromResult(d).Confidence);
    }

    [Fact] public void FromResult_MapsWarningLevel()
    {
        var d = new DiagnosisResult { OverallWarningLevel = DiagnosisWarningLevel.Caution };
        Assert.Equal("Caution", DiagnosisSummary.FromResult(d).WarningLevel);
    }
}

public class HeadlessDryRunResultTests
{
    [Fact] public void EvaluatePass_FailsWhenStepMissing()
    {
        var r = new HeadlessDryRunResult { ScanCompleted = true, RepairEngineRan = true };
        r.EvaluatePass();
        Assert.False(r.Passed);
    }

    [Fact] public void EvaluatePass_FailsWhenRealChangeAttempted()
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
            ServicesStopped = true
        };
        r.EvaluatePass();
        Assert.False(r.Passed);
    }
}

public class RepairResultTests
{
    [Fact] public void DefaultOutcome_IsCancelled() =>
        Assert.Equal(RepairOutcome.Cancelled, new RepairResult().Outcome);

    [Fact] public void SummaryMessage_IsNonEmpty() =>
        Assert.False(string.IsNullOrWhiteSpace(new RepairResult().SummaryMessage));
}

public class CommandResultTests
{
    [Fact] public void Success_WhenExitZeroAndNotTimedOut()
    {
        var r = new CommandResult(0, "ok", "", false);
        Assert.True(r.Success);
    }

    [Fact] public void NotSuccess_WhenTimedOut()
    {
        var r = new CommandResult(0, "", "", true);
        Assert.False(r.Success);
    }

    [Fact] public void CombinedOutput_IncludesStderrWhenPresent()
    {
        var r = new CommandResult(1, "out", "err", false);
        Assert.Contains("err", r.CombinedOutput);
    }
}

public class DiagnoseOnlyReportTests
{
    [Fact] public void NewReport_DefaultsPassedFalse() =>
        Assert.False(new DiagnoseOnlyReport().Passed);

    [Fact] public void NewReport_HasEmptyErrorsList() =>
        Assert.Empty(new DiagnoseOnlyReport().Errors);
}

public class RepairStepTests
{
    [Fact] public void DefaultStatus_IsPending() =>
        Assert.Equal(StepStatus.Pending, new RepairStep().Status);
}

public class InfrastructureRegistrationTests
{
    [Fact] public void DiagnoseScope_DoesNotResolveRepairEngine()
    {
        using var scope = InfrastructureServiceExtensions.CreateDiagnoseScope();
        Assert.Null(scope.ServiceProvider.GetService<IRepairEngine>());
    }

    [Fact] public void RepairScope_ResolvesRepairEngine()
    {
        using var scope = InfrastructureServiceExtensions.CreateRepairScope();
        Assert.NotNull(scope.ServiceProvider.GetService<IRepairEngine>());
    }

    [Fact] public void DiagnoseScope_ResolvesDiagnosticAnalyzer()
    {
        using var scope = InfrastructureServiceExtensions.CreateDiagnoseScope();
        Assert.NotNull(scope.ServiceProvider.GetService<IDiagnosticAnalyzer>());
    }
}
