using CleanupTool.Models;

namespace CleanupTool.Abstractions;

/// <summary>Evidence-based, read-only root-cause analysis.</summary>
public interface IDiagnosticAnalyzer
{
    DiagnosisResult Analyze(
        SystemSnapshot snapshot,
        RepairResult? repairResult = null,
        string? dismOutput = null,
        string? sfcOutput = null);
}
