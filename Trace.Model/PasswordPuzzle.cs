namespace Trace.Model;

public enum PuzzleState
{
    InProgress,
    Solved,
    Failed
}

public enum GuessResult
{
    NotAllowed,
    Wrong,
    Solved,
    OutOfAttempts
}

/// <summary>Одна попытка и её «близость»: сколько букв стоит на своём месте в пароле.</summary>
public sealed record PuzzleGuess(string Word, int Likeness);

/// <summary>Мини-игра «подбор пароля». Чистая логика, без отрисовки.</summary>
public sealed class PasswordPuzzle : IPuzzle
{
    private readonly List<PuzzleGuess> guesses = new();

    public PasswordPuzzle(IReadOnlyList<string> words, int passwordIndex, int attempts)
    {
        ArgumentNullException.ThrowIfNull(words);
        if (words.Count < 2)
            throw new ArgumentException("Нужно хотя бы два слова.", nameof(words));

        var upper = words.Select(w => w.ToUpperInvariant()).ToList();
        if (upper.Distinct().Count() != upper.Count)
            throw new ArgumentException("Слова не должны повторяться.", nameof(words));
        if (upper.Any(w => w.Length == 0 || w.Length != upper[0].Length))
            throw new ArgumentException("Все слова должны быть одной длины.", nameof(words));
        if (passwordIndex < 0 || passwordIndex >= upper.Count)
            throw new ArgumentOutOfRangeException(nameof(passwordIndex));
        if (attempts < 1)
            throw new ArgumentOutOfRangeException(nameof(attempts));

        Words = upper;
        Password = upper[passwordIndex];
        AttemptsLeft = attempts;
    }

    public IReadOnlyList<string> Words { get; }

    /// <summary>Правильный ответ. Нужен тестам; интерфейс его использовать не должен.</summary>
    public string Password { get; }

    public int AttemptsLeft { get; private set; }
    public PuzzleState State { get; private set; } = PuzzleState.InProgress;
    public IReadOnlyList<PuzzleGuess> Guesses => guesses;

    public GuessResult Submit(string word)
    {
        if (State != PuzzleState.InProgress)
            return GuessResult.NotAllowed;

        var normalized = (word ?? string.Empty).Trim().ToUpperInvariant();
        if (!Words.Contains(normalized) || guesses.Any(g => g.Word == normalized))
            return GuessResult.NotAllowed;

        if (normalized == Password)
        {
            guesses.Add(new PuzzleGuess(normalized, Password.Length));
            State = PuzzleState.Solved;
            return GuessResult.Solved;
        }

        guesses.Add(new PuzzleGuess(normalized, Likeness(normalized, Password)));
        AttemptsLeft--;
        if (AttemptsLeft == 0)
        {
            State = PuzzleState.Failed;
            return GuessResult.OutOfAttempts;
        }

        return GuessResult.Wrong;
    }

    public static int Likeness(string first, string second)
    {
        var length = Math.Min(first.Length, second.Length);
        var same = 0;
        for (var i = 0; i < length; i++)
            if (first[i] == second[i])
                same++;
        return same;
    }
}
