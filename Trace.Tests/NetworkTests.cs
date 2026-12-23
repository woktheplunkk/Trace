namespace Trace.Tests;

public class NetworkTests
{
    private static Network TwoNodes()
    {
        var network = new Network();
        network.AddNode(new Node("a", NodeType.Entry));
        network.AddNode(new Node("b", NodeType.Proxy));
        return network;
    }

    [Test]
    public void AddNode_WithDuplicateId_Throws()
    {
        var network = TwoNodes();

        Assert.Throws<ArgumentException>(() => network.AddNode(new Node("a", NodeType.Proxy)));
    }

    [Test]
    public void Connect_CreatesUndirectedLink()
    {
        var network = TwoNodes();

        network.Connect("a", "b");

        Assert.That(network.AreLinked("a", "b"), Is.True);
        Assert.That(network.AreLinked("b", "a"), Is.True);
        Assert.That(network.GetNeighbors("a").Select(n => n.Id), Is.EqualTo(new[] { "b" }));
    }

    [Test]
    public void Connect_Twice_DoesNotDuplicateLink()
    {
        var network = TwoNodes();

        network.Connect("a", "b");
        network.Connect("b", "a");

        Assert.That(network.GetNeighbors("a"), Has.Count.EqualTo(1));
    }

    [Test]
    public void Connect_WithUnknownNodeOrItself_Throws()
    {
        var network = TwoNodes();

        Assert.Throws<ArgumentException>(() => network.Connect("a", "zzz"));
        Assert.Throws<ArgumentException>(() => network.Connect("a", "a"));
    }

    [Test]
    public void GetNeighbors_OfUnknownNode_Throws()
    {
        Assert.Throws<ArgumentException>(() => TwoNodes().GetNeighbors("zzz"));
    }

    [Test]
    public void Node_WithInvalidData_Throws()
    {
        Assert.Throws<ArgumentException>(() => new Node(" ", NodeType.Proxy));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Node("x", NodeType.Proxy, securityLevel: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Node("x", NodeType.Proxy, securityLevel: 6));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Node("x", NodeType.Proxy, reward: -1));
    }

    [Test]
    public void Links_ListsEveryConnectionOnce()
    {
        var network = TwoNodes();

        network.Connect("a", "b");
        network.Connect("b", "a");

        Assert.That(network.Links, Has.Count.EqualTo(1));
    }

    [Test]
    public void Node_TitleDefaultsToId_AndAppearanceToType()
    {
        var plain = new Node("x", NodeType.Firewall);
        var trap = new Node("t", NodeType.Honeypot, title: "Резервный сервер", disguise: NodeType.Proxy);

        Assert.That(plain.Title, Is.EqualTo("x"));
        Assert.That(plain.Appearance, Is.EqualTo(NodeType.Firewall));
        Assert.That(trap.Title, Is.EqualTo("Резервный сервер"));
        Assert.That(trap.Appearance, Is.EqualTo(NodeType.Proxy));
        Assert.That(trap.Type, Is.EqualTo(NodeType.Honeypot));
    }
}
