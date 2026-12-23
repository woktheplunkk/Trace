namespace Trace.Model;

public enum ToolKind
{
    SpoofIp,
    Sniffer
}

public enum ToolResult
{
    Used,
    OnCooldown,
    Unavailable
}
