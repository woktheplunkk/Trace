namespace Trace.Model;

/// <summary>Узел сети. Неизменяемый: состояние «взломан» хранится в сессии, а не здесь.</summary>
public sealed class Node
{
    public Node(
        string id,
        NodeType type,
        int securityLevel = 1,
        int reward = 0,
        string? title = null,
        NodeType? disguise = null)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("Идентификатор узла не может быть пустым.", nameof(id));
        if (securityLevel < 1 || securityLevel > GameRules.MaxSecurityLevel)
            throw new ArgumentOutOfRangeException(nameof(securityLevel));
        if (reward < 0)
            throw new ArgumentOutOfRangeException(nameof(reward));

        Id = id;
        Type = type;
        SecurityLevel = securityLevel;
        Reward = reward;
        Title = string.IsNullOrWhiteSpace(title) ? id : title;
        Appearance = disguise ?? type;
    }

    public string Id { get; }

    /// <summary>Настоящий тип узла.</summary>
    public NodeType Type { get; }

    public int SecurityLevel { get; }
    public int Reward { get; }

    /// <summary>Название, которое видит игрок.</summary>
    public string Title { get; }

    /// <summary>Как узел выглядит, пока не раскрыт. Отличается от Type только у приманки.</summary>
    public NodeType Appearance { get; }

    public override string ToString() => $"{Id} ({Type})";
}
