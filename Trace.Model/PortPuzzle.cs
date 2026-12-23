namespace Trace.Model;

/// <summary>
/// Мини-игра «порты»: нужно закрыть все порты за ограниченное число ходов.
/// Нажатие на порт переключает его и двух соседей. Чистая логика, без отрисовки.
/// </summary>
public sealed class PortPuzzle : IPuzzle
{
    private readonly bool[] open;

    public PortPuzzle(IReadOnlyList<bool> initialOpen, int moves)
    {
        ArgumentNullException.ThrowIfNull(initialOpen);
        if (initialOpen.Count < 3 || initialOpen.Count > 10)
            throw new ArgumentException("Портов должно быть от 3 до 10.", nameof(initialOpen));
        if (moves < 1)
            throw new ArgumentOutOfRangeException(nameof(moves));

        open = initialOpen.ToArray();
        MovesLeft = moves;

        var solution = FindSolution(open);
        if (solution == null)
            throw new ArgumentException("Из этого состояния порты закрыть нельзя.", nameof(initialOpen));
        Solution = solution;

        if (open.All(p => !p))
            throw new ArgumentException("Все порты уже закрыты.", nameof(initialOpen));
    }

    public int PortCount => open.Length;
    public int MovesLeft { get; private set; }
    public PuzzleState State { get; private set; } = PuzzleState.InProgress;

    /// <summary>Кратчайший набор нажатий из начального состояния. Нужен тестам; интерфейс его использовать не должен.</summary>
    public IReadOnlyList<int> Solution { get; }

    public bool IsOpen(int index) => open[index];

    public GuessResult Press(int index)
    {
        if (State != PuzzleState.InProgress || index < 0 || index >= open.Length)
            return GuessResult.NotAllowed;

        Toggle(open, index);
        MovesLeft--;

        if (open.All(p => !p))
        {
            State = PuzzleState.Solved;
            return GuessResult.Solved;
        }

        if (MovesLeft == 0)
        {
            State = PuzzleState.Failed;
            return GuessResult.OutOfAttempts;
        }

        return GuessResult.Wrong;
    }

    internal static void Toggle(bool[] ports, int index)
    {
        for (var i = Math.Max(0, index - 1); i <= Math.Min(ports.Length - 1, index + 1); i++)
            ports[i] = !ports[i];
    }

    private static IReadOnlyList<int>? FindSolution(bool[] start)
    {
        List<int>? best = null;
        for (var mask = 0; mask < 1 << start.Length; mask++)
        {
            var state = (bool[])start.Clone();
            var presses = new List<int>();
            for (var i = 0; i < start.Length; i++)
            {
                if ((mask & (1 << i)) == 0)
                    continue;
                Toggle(state, i);
                presses.Add(i);
            }

            if (state.All(p => !p) && (best == null || presses.Count < best.Count))
                best = presses;
        }

        return best;
    }
}
