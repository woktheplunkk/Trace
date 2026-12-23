using Trace.Model;
using Trace.Model.Missions;

namespace Trace.App.Views;

/// <summary>Где на карте стоит каждый узел (доли от 0 до 1). Это знание о внешнем виде, поэтому оно не в модели.</summary>
public static class MapLayout
{
    private static readonly Dictionary<string, PointF> Tutorial = new()
    {
        ["you"] = new PointF(0.07f, 0.50f),
        ["proxy-cafe"] = new PointF(0.27f, 0.22f),
        ["proxy-uni"] = new PointF(0.27f, 0.78f),
        ["firewall"] = new PointF(0.50f, 0.22f),
        ["monitor"] = new PointF(0.50f, 0.78f),
        ["backup"] = new PointF(0.70f, 0.50f),
        ["archive"] = new PointF(0.92f, 0.50f)
    };

    private static readonly Dictionary<string, Dictionary<string, PointF>> Cache = new();

    public static PointF Position(Mission mission, Node node)
    {
        if (!Cache.TryGetValue(mission.Id, out var map))
        {
            map = Build(mission);
            Cache[mission.Id] = map;
        }

        return map[node.Id];
    }

    private static Dictionary<string, PointF> Build(Mission mission)
    {
        if (mission.Id == TutorialMission.Id)
            return new Dictionary<string, PointF>(Tutorial);

        // Остальные миссии раскладываются по слоям: чем дальше узел от входа, тем правее.
        var network = mission.Network;
        var depth = new Dictionary<string, int>();
        var queue = new Queue<Node>();
        var entry = network.Nodes.First(n => n.Type == NodeType.Entry);
        depth[entry.Id] = 0;
        queue.Enqueue(entry);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var next in network.GetNeighbors(current.Id))
            {
                if (depth.ContainsKey(next.Id))
                    continue;
                depth[next.Id] = depth[current.Id] + 1;
                queue.Enqueue(next);
            }
        }

        var maxDepth = Math.Max(1, depth.Values.Max());
        var result = new Dictionary<string, PointF>();
        foreach (var layer in network.Nodes.GroupBy(n => depth.TryGetValue(n.Id, out var d) ? d : 0))
        {
            var nodes = layer.ToList();
            for (var k = 0; k < nodes.Count; k++)
            {
                var x = 0.06f + 0.88f * layer.Key / maxDepth;
                var y = nodes.Count == 1 ? 0.5f : 0.12f + 0.76f * k / (nodes.Count - 1);
                result[nodes[k].Id] = new PointF(x, y);
            }
        }

        return result;
    }
}
