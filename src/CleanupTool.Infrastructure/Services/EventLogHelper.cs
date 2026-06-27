using System.Diagnostics;

namespace CleanupTool.Services;

/// <summary>
/// Read-only helpers for querying the Windows System event log.
/// </summary>
internal static class EventLogHelper
{
    /// <summary>
    /// Returns the classic Windows event ID from an <see cref="EventLogEntry"/>.
    /// Uses <see cref="EventLogEntry.InstanceId"/> (EventID is obsolete).
    /// </summary>
    internal static int GetEventId(EventLogEntry entry) =>
        GetEventId(entry.InstanceId);

    internal static int GetEventId(long instanceId) =>
        (int)((ulong)instanceId & 0xFFFF);

    internal static bool IsUnexpectedShutdownEvent(EventLogEntry entry)
    {
        int id = GetEventId(entry);
        return id is 41 or 6008;
    }

    internal static List<EventLogEntry> ReadSystemEntriesSince(DateTime startTime)
    {
        using var sysLog = new EventLog("System");
        return sysLog.Entries
            .Cast<EventLogEntry>()
            .Where(e => e.TimeGenerated >= startTime)
            .ToList();
    }
}
