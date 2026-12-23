using Trace.Model.Missions;

namespace Trace.Tests;

public class CampaignTests
{
    private static List<string> SafestRoute(Network network)
    {
        // Кратчайший по шуму путь от входа до цели в обход приманок (алгоритм Дейкстры).
        var start = network.Nodes.First(n => n.Type == NodeType.Entry);
        var cost = network.Nodes.ToDictionary(n => n.Id, _ => double.MaxValue);
        var previous = new Dictionary<string, string>();
        var done = new HashSet<string>();
        cost[start.Id] = 0;

        while (true)
        {
            var current = network.Nodes
                .Where(n => !done.Contains(n.Id) && cost[n.Id] < double.MaxValue)
                .OrderBy(n => cost[n.Id])
                .FirstOrDefault();
            if (current == null)
                break;

            done.Add(current.Id);
            foreach (var next in network.GetNeighbors(current.Id).Where(n => n.Type != NodeType.Honeypot))
            {
                var total = cost[current.Id] + GameRules.HackNoise(next);
                if (total < cost[next.Id])
                {
                    cost[next.Id] = total;
                    previous[next.Id] = current.Id;
                }
            }
        }

        var target = network.Nodes.First(n => n.Type == NodeType.Target);
        var route = new List<string>();
        for (var id = target.Id; id != start.Id; id = previous[id])
            route.Insert(0, id);
        return route;
    }

    private static void Solve(GameSession session)
    {
        var attempt = session.ActiveHack!;
        if (attempt.PasswordPuzzle is { } passwords)
        {
            session.SubmitGuess(passwords.Password);
            return;
        }

        foreach (var port in attempt.PortPuzzle!.Solution.ToList())
            session.PressPort(port);
    }

    [Test]
    public void Default_HasThreeUniqueMissionsWithStory()
    {
        var campaign = Campaign.Default();

        Assert.That(campaign.Missions, Has.Count.EqualTo(3));
        Assert.That(campaign.Missions.Select(m => m.Id).Distinct().Count(), Is.EqualTo(3));
        foreach (var mission in campaign.Missions)
        {
            Assert.That(mission.Title.Length, Is.GreaterThan(0));
            Assert.That(mission.Briefing, Has.Count.EqualTo(4));
            Assert.That(mission.VictoryText.Length, Is.GreaterThan(0));
            Assert.That(mission.DefeatText.Length, Is.GreaterThan(0));
        }
    }

    [Test]
    public void Constructor_WithEmptyOrDuplicateMissions_Throws()
    {
        Assert.Throws<ArgumentException>(() => new Campaign(new List<Mission>()));
        Assert.Throws<ArgumentException>(() =>
            new Campaign(new[] { TutorialMission.Create(), TutorialMission.Create() }));
    }

    [Test]
    public void Missions_AreUnlockedOneByOne()
    {
        var campaign = Campaign.Default();
        var profile = new Profile();

        Assert.That(campaign.IsUnlocked(profile, 0), Is.True);
        Assert.That(campaign.IsUnlocked(profile, 1), Is.False);
        Assert.That(campaign.NextIndex(profile), Is.EqualTo(0));

        profile.CompleteMission(campaign.Missions[0].Id, 2, 10);
        Assert.That(campaign.IsUnlocked(profile, 1), Is.True);
        Assert.That(campaign.IsUnlocked(profile, 2), Is.False);
        Assert.That(campaign.NextIndex(profile), Is.EqualTo(1));

        profile.CompleteMission(campaign.Missions[1].Id, 1, 10);
        profile.CompleteMission(campaign.Missions[2].Id, 1, 10);
        Assert.That(campaign.NextIndex(profile), Is.EqualTo(0));
    }

    [Test]
    public void Difficulty_GrowsFromMissionToMission()
    {
        var speeds = Campaign.Default().Missions.Select(m => m.Settings.TraceSpeed).ToList();

        Assert.That(speeds[0], Is.LessThan(speeds[1]));
        Assert.That(speeds[1], Is.LessThan(speeds[2]));
    }

    [Test]
    public void EveryMission_HasDisguisedTrapsAndAReasonableQuietRoute()
    {
        foreach (var mission in Campaign.Default().Missions)
        {
            var traps = mission.Network.Nodes.Where(n => n.Type == NodeType.Honeypot).ToList();
            var route = SafestRoute(mission.Network);
            var noise = route.Sum(id => GameRules.HackNoise(mission.Network.GetNode(id)));

            Assert.That(traps.Count, Is.GreaterThan(0));
            Assert.That(traps.All(t => t.Appearance != NodeType.Honeypot), Is.True);
            Assert.That(route.Count, Is.GreaterThan(2));
            Assert.That(noise, Is.LessThan(61));
        }
    }

    [Test]
    public void EveryMission_CanBeWonAlongTheQuietRoute()
    {
        foreach (var mission in Campaign.Default().Missions)
        {
            var session = new GameSession(mission.Network, mission.Settings, new SystemRandom(9));

            foreach (var id in SafestRoute(mission.Network))
            {
                Assert.That(session.StartHack(id), Is.EqualTo(HackResult.Started));
                Solve(session);
            }

            Assert.That(session.Status, Is.EqualTo(SessionStatus.Won));
            Assert.That(session.Stars, Is.GreaterThan(0));
        }
    }

    [Test]
    public void Missions_UseBothKindsOfPuzzles()
    {
        var types = Campaign.Default().Missions
            .SelectMany(m => m.Network.Nodes)
            .Select(n => n.Type)
            .Distinct()
            .ToList();

        Assert.That(types, Does.Contain(NodeType.Firewall));
        Assert.That(types, Does.Contain(NodeType.Ids));
        Assert.That(types, Does.Contain(NodeType.Proxy));
    }
}
