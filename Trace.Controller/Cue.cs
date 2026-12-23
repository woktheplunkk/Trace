using Trace.Model;

namespace Trace.Controllers;

/// <summary>Что произошло в игре. По этим сигналам интерфейс играет звук, анимацию и пишет в журнал.</summary>
public enum CueKind
{
    SessionStarted,
    Selected,
    Denied,
    HackStarted,
    TrapTriggered,
    NodeCaptured,
    GuessWrong,
    GuessForgiven,
    GuessRejected,
    PuzzleFailed,
    PuzzleCancelled,
    ToolSpoof,
    ToolSniffer,
    ToolCooldown,
    TraceJump,
    Won,
    Lost,
    MenuMove,
    MenuSelect,
    Paused,
    Resumed,
    PortPressed,
    Purchased
}

public readonly record struct Cue(CueKind Kind, Node? Node = null, double Amount = 0);
