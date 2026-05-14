namespace SlotMachine.Host.Web.VmRest;

public sealed class VmRestOptions
{
    public string ExecutablePath { get; init; } = "";
    public string Arguments { get; init; } = "";
    public string ProbeUrl { get; init; } = "http://localhost:8697/api";
    public int RestartDelaySeconds { get; init; } = 5;
}