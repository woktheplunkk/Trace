namespace Trace.App.Views;

public enum JournalKind
{
    Info,
    Good,
    Warn,
    Bad
}

/// <summary>Журнал событий на экране. Хранит только строки для показа.</summary>
public sealed class JournalLog
{
    private const int MaxLines = 40;
    private readonly List<(string Text, JournalKind Kind)> lines = new();

    public IReadOnlyList<(string Text, JournalKind Kind)> Lines => lines;

    public void Add(string text, JournalKind kind)
    {
        lines.Add((text, kind));
        if (lines.Count > MaxLines)
            lines.RemoveAt(0);
    }

    public void Clear() => lines.Clear();
}
