namespace SlotMachine.Host.Web.VmRest;

public sealed class VmRestStatus
{
    public bool IsRunning { get; set; }
    public int? ProcessId { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? LastRestartAt { get; set; }
    public string? LastError { get; set; }
}