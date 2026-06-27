namespace CleanupTool.Activation;

public interface IActivationService
{
    Task<SessionStartResponse?> StartSessionAsync(string pcId, CancellationToken cancellationToken = default);

    Task ListenForActivationAsync(
        string sessionId,
        Action<SessionStatusResponse> onStatus,
        CancellationToken cancellationToken);

    Task<SessionStatusResponse?> GetSessionStatusAsync(string sessionId, CancellationToken cancellationToken = default);

    Bitmap GenerateQrCode(string url, int pixelsPerModule = 6);
}

public interface ILicenseService
{
    string PcId { get; }

    bool IsActivated(string? licensePath = null);

    void SaveActivation(string licenseToken, string signature, string activatedAtIso, string? licensePath = null);
}
