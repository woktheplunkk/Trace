namespace Trace.Model;

/// <summary>Идущий сейчас взлом узла: сам узел и его мини-игра.</summary>
public sealed class HackAttempt
{
    public HackAttempt(Node node, IPuzzle puzzle)
    {
        Node = node ?? throw new ArgumentNullException(nameof(node));
        Puzzle = puzzle ?? throw new ArgumentNullException(nameof(puzzle));
    }

    public Node Node { get; }
    public IPuzzle Puzzle { get; }

    public PasswordPuzzle? PasswordPuzzle => Puzzle as PasswordPuzzle;
    public PortPuzzle? PortPuzzle => Puzzle as PortPuzzle;
}
