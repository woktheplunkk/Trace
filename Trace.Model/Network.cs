namespace Trace.Model;

/// <summary>Граф сети: узлы и неориентированные связи между ними. Не знает ничего об отрисовке.</summary>
public sealed class Network
{
    private readonly List<Node> nodes = new();
    private readonly Dictionary<string, Node> byId = new();
    private readonly Dictionary<string, List<Node>> links = new();
    private readonly List<(Node First, Node Second)> linkPairs = new();

    public IReadOnlyList<Node> Nodes => nodes;

    /// <summary>Каждая связь ровно один раз.</summary>
    public IReadOnlyList<(Node First, Node Second)> Links => linkPairs;

    public void AddNode(Node node)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (byId.ContainsKey(node.Id))
            throw new ArgumentException($"Узел «{node.Id}» уже есть в сети.", nameof(node));

        byId[node.Id] = node;
        nodes.Add(node);
        links[node.Id] = new List<Node>();
    }

    public void Connect(string firstId, string secondId)
    {
        if (firstId == secondId)
            throw new ArgumentException("Узел нельзя соединить с самим собой.", nameof(secondId));

        var first = GetNode(firstId);
        var second = GetNode(secondId);
        if (links[firstId].Contains(second))
            return;

        links[firstId].Add(second);
        links[secondId].Add(first);
        linkPairs.Add((first, second));
    }

    public bool Contains(string nodeId) => byId.ContainsKey(nodeId);

    public Node GetNode(string nodeId)
    {
        if (!byId.TryGetValue(nodeId, out var node))
            throw new ArgumentException($"Неизвестный узел «{nodeId}».", nameof(nodeId));
        return node;
    }

    public IReadOnlyList<Node> GetNeighbors(string nodeId)
    {
        GetNode(nodeId);
        return links[nodeId];
    }

    public bool AreLinked(string firstId, string secondId) =>
        GetNeighbors(firstId).Any(n => n.Id == secondId);
}
