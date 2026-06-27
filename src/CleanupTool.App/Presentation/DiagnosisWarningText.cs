using CleanupTool.Models;

namespace CleanupTool.Presentation;

internal static class DiagnosisWarningText
{
    internal static string ForFinding(DiagnosisFinding? primary, DiagnosisWarningLevel level)
    {
        bool stop = level == DiagnosisWarningLevel.StopAndReview;
        if (primary == null)
            return stop
                ? "Stop and review: Back up important files and seek additional guidance before repairing."
                : "Caution: Review the recommended steps before starting repair.";

        return primary.Category switch
        {
            DiagnosisCategory.BitLockerTpmSecureBootIssue =>
                "BitLocker, TPM, or Secure Boot evidence detected. " +
                $"Save your BitLocker recovery key before repair. {AppInfo.AppName} cannot fix TPM, firmware, Secure Boot, or encryption problems.",
            DiagnosisCategory.DiskOrFilesystemIssue =>
                $"Disk or filesystem warning detected. {AppInfo.AppName} may clear update cache, but disk errors can require separate repair or backup first. " +
                $"{AppInfo.AppName} does not fix disk hardware failure.",
            DiagnosisCategory.DriverBiosFirmwareIssue =>
                $"Driver, BIOS, or firmware update problem detected. {AppInfo.AppName} can clear Windows Update state, but cannot fix incompatible drivers, BIOS, or firmware. " +
                "Check your PC manufacturer's support page.",
            DiagnosisCategory.SystemFileCorruption when stop =>
                "Stop and review: SFC found corrupted system files it could not repair. Run DISM RestoreHealth first, then SFC again.",
            DiagnosisCategory.SystemFileCorruption =>
                $"Caution: System file corruption evidence found. {AppInfo.AppName} will run SFC, which can repair many corrupted files, but not all.",
            DiagnosisCategory.ComponentStoreCorruption =>
                "Caution: Possible Windows component store issue. DISM RestoreHealth requires internet access to download repair files.",
            _ => stop
                ? "Stop and review: Back up important files and seek OEM or Microsoft guidance before repairing."
                : "Caution: Review the evidence and recommended steps before starting repair."
        };
    }
}
