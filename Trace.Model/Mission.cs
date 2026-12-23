namespace Trace.Model;

/// <summary>Миссия: сеть, сложность и тексты истории.</summary>
public sealed class Mission
{
    public Mission(
        string id,
        string title,
        IReadOnlyList<string> briefing,
        string victoryText,
        string defeatText,
        Network network,
        SessionSettings? settings = null)
    {
        Id = id;
        Title = title;
        Briefing = briefing;
        VictoryText = victoryText;
        DefeatText = defeatText;
        Network = network ?? throw new ArgumentNullException(nameof(network));
        Settings = settings ?? SessionSettings.Default;
    }

    public string Id { get; }
    public string Title { get; }
    public IReadOnlyList<string> Briefing { get; }
    public string VictoryText { get; }
    public string DefeatText { get; }
    public Network Network { get; }
    public SessionSettings Settings { get; }
}
