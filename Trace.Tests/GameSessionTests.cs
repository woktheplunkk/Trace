using Trace.Model.Missions;

namespace Trace.Tests;

public class GameSessionTests
{
    private const double Epsilon = 1e-9;

    // you -- a (прокси, защита 1, шум 8, награда 10) -- db (цель, защита 2, шум 11, награда 100)
    private static Network Line()
    {
        var network = new Network();
        network.AddNode(new Node("you", NodeType.Entry));
        network.AddNode(new Node("a", NodeType.Proxy, securityLevel: 1, reward: 10));
        network.AddNode(new Node("db", NodeType.Target, securityLevel: 2, reward: 100));
        network.Connect("you", "a");
        network.Connect("a", "db");
        return network;
    }

    private static GameSession NewSession(Network? network = null, SessionSettings? settings = null) =>
        new(network ?? Line(), settings, new SystemRandom(42));

    private static PasswordPuzzle PuzzleOf(GameSession session) => session.ActiveHack!.PasswordPuzzle!;

    private static void Solve(GameSession session)
    {
        var attempt = session.ActiveHack!;
        if (attempt.PasswordPuzzle is { } passwords)
        {
            Assert.That(session.SubmitGuess(passwords.Password), Is.EqualTo(PuzzleResult.Solved));
            return;
        }

        var last = PuzzleResult.Wrong;
        foreach (var port in attempt.PortPuzzle!.Solution.ToList())
            last = session.PressPort(port);
        Assert.That(last, Is.EqualTo(PuzzleResult.Solved));
    }

    private static string WrongWord(GameSession session)
    {
        var puzzle = PuzzleOf(session);
        return puzzle.Words.First(w => w != puzzle.Password && puzzle.Guesses.All(g => g.Word != w));
    }

    private static void Capture(GameSession session, string nodeId)
    {
        Assert.That(session.StartHack(nodeId), Is.EqualTo(HackResult.Started));
        Solve(session);
    }

    [Test]
    public void NewSession_StartsPlayingWithOnlyEntryCaptured()
    {
        var session = NewSession();

        Assert.That(session.Status, Is.EqualTo(SessionStatus.Playing));
        Assert.That(session.IsCaptured("you"), Is.True);
        Assert.That(session.IsCaptured("a"), Is.False);
        Assert.That(session.TraceValue, Is.EqualTo(0));
        Assert.That(session.Credits, Is.EqualTo(0));
        Assert.That(session.Stars, Is.EqualTo(0));
    }

    [Test]
    public void Constructor_WithoutEntryOrTarget_Throws()
    {
        var noEntry = new Network();
        noEntry.AddNode(new Node("db", NodeType.Target));

        var noTarget = new Network();
        noTarget.AddNode(new Node("you", NodeType.Entry));

        Assert.Throws<ArgumentException>(() => new GameSession(noEntry));
        Assert.Throws<ArgumentException>(() => new GameSession(noTarget));
    }

    [Test]
    public void Constructor_WithNonPositiveTraceSpeed_Throws()
    {
        Assert.Throws<ArgumentException>(() => NewSession(settings: new SessionSettings(TraceSpeed: 0)));
    }

    [Test]
    public void StartHack_Reachable_ChargesNoiseAndOpensPuzzleWithoutCapturing()
    {
        var session = NewSession();

        var result = session.StartHack("a");

        Assert.That(result, Is.EqualTo(HackResult.Started));
        Assert.That(session.TraceValue, Is.EqualTo(8).Within(Epsilon));
        Assert.That(session.ActiveHack!.Node.Id, Is.EqualTo("a"));
        Assert.That(session.IsCaptured("a"), Is.False);
        Assert.That(session.Credits, Is.EqualTo(0));
    }

    [Test]
    public void StartHack_NotNeighbourOfCapturedNode_IsRejectedAndChangesNothing()
    {
        var session = NewSession();

        Assert.That(session.StartHack("db"), Is.EqualTo(HackResult.NotReachable));
        Assert.That(session.TraceValue, Is.EqualTo(0));
        Assert.That(session.ActiveHack, Is.Null);
    }

    [Test]
    public void StartHack_CapturedOrUnknownNode_IsRejected()
    {
        var session = NewSession();
        Capture(session, "a");

        Assert.That(session.StartHack("a"), Is.EqualTo(HackResult.AlreadyCaptured));
        Assert.That(session.StartHack("you"), Is.EqualTo(HackResult.AlreadyCaptured));
        Assert.That(session.StartHack("zzz"), Is.EqualTo(HackResult.UnknownNode));
    }

    [Test]
    public void StartHack_WhileAnotherHackIsActive_IsRejected()
    {
        var session = NewSession();
        session.StartHack("a");

        Assert.That(session.StartHack("a"), Is.EqualTo(HackResult.HackInProgress));
        Assert.That(session.TraceValue, Is.EqualTo(8).Within(Epsilon));
    }

    [Test]
    public void SubmitGuess_Correct_CapturesNodeAndGivesReward()
    {
        var session = NewSession();
        session.StartHack("a");

        Solve(session);

        Assert.That(session.IsCaptured("a"), Is.True);
        Assert.That(session.Credits, Is.EqualTo(10));
        Assert.That(session.ActiveHack, Is.Null);
    }

    [Test]
    public void SubmitGuess_Correct_OpensNeighboursOfCapturedNode()
    {
        var session = NewSession();
        Assert.That(session.CanHack("db"), Is.False);

        Capture(session, "a");

        Assert.That(session.CanHack("db"), Is.True);
        Assert.That(session.ReachableNodes.Select(n => n.Id), Is.EqualTo(new[] { "db" }));
    }

    [Test]
    public void SubmitGuess_Wrong_AddsNoiseAndKeepsPuzzleOpen()
    {
        var session = NewSession();
        session.StartHack("a");

        var result = session.SubmitGuess(WrongWord(session));

        Assert.That(result, Is.EqualTo(PuzzleResult.Wrong));
        Assert.That(session.TraceValue, Is.EqualTo(8 + GameRules.WrongGuessNoise).Within(Epsilon));
        Assert.That(PuzzleOf(session).AttemptsLeft, Is.EqualTo(GameRules.PuzzleAttempts - 1));
    }

    [Test]
    public void SubmitGuess_WordNotInListOrRepeated_IsRejectedWithoutPenalty()
    {
        var session = NewSession();
        session.StartHack("a");
        var wrong = WrongWord(session);
        session.SubmitGuess(wrong);
        var before = session.TraceValue;

        Assert.That(session.SubmitGuess("ЗАМОК"), Is.EqualTo(PuzzleResult.NotAllowed));
        Assert.That(session.SubmitGuess(wrong), Is.EqualTo(PuzzleResult.NotAllowed));
        Assert.That(session.TraceValue, Is.EqualTo(before));
    }

    [Test]
    public void SubmitGuess_WithoutActiveHack_DoesNothing()
    {
        var session = NewSession();

        Assert.That(session.SubmitGuess("СЕРВЕР"), Is.EqualTo(PuzzleResult.NoActiveHack));
    }

    [Test]
    public void SubmitGuess_WhenAttemptsRunOut_FailsHackAndLeavesNodeUncaptured()
    {
        var session = NewSession();
        session.StartHack("a");

        for (var i = 0; i < GameRules.PuzzleAttempts - 1; i++)
            Assert.That(session.SubmitGuess(WrongWord(session)), Is.EqualTo(PuzzleResult.Wrong));
        var last = session.SubmitGuess(WrongWord(session));

        Assert.That(last, Is.EqualTo(PuzzleResult.Failed));
        Assert.That(session.ActiveHack, Is.Null);
        Assert.That(session.IsCaptured("a"), Is.False);
        Assert.That(session.TraceValue, Is.EqualTo(8 + 4 * GameRules.WrongGuessNoise).Within(Epsilon));
        Assert.That(session.StartHack("a"), Is.EqualTo(HackResult.Started));
    }

    [Test]
    public void FirstMistakeIsFree_WhenForgivenessIsEnabled()
    {
        var session = NewSession(settings: new SessionSettings(ForgiveFirstMistake: true));
        session.StartHack("a");

        session.SubmitGuess(WrongWord(session));
        Assert.That(session.TraceValue, Is.EqualTo(8).Within(Epsilon));

        session.SubmitGuess(WrongWord(session));
        Assert.That(session.TraceValue, Is.EqualTo(8 + GameRules.WrongGuessNoise).Within(Epsilon));
    }

    [Test]
    public void CancelHack_ClosesPuzzleButNoiseStaysPaid()
    {
        var session = NewSession();
        session.StartHack("a");

        session.CancelHack();

        Assert.That(session.ActiveHack, Is.Null);
        Assert.That(session.TraceValue, Is.EqualTo(8).Within(Epsilon));
        Assert.That(session.IsCaptured("a"), Is.False);
    }

    [Test]
    public void SolvingTarget_WinsTheSession_WithStarsByTrace()
    {
        var session = NewSession();

        Capture(session, "a");
        Capture(session, "db");

        Assert.That(session.Status, Is.EqualTo(SessionStatus.Won));
        Assert.That(session.Credits, Is.EqualTo(110));
        Assert.That(session.TraceValue, Is.EqualTo(19).Within(Epsilon));
        Assert.That(session.Stars, Is.EqualTo(3));
    }

    [Test]
    public void StartHack_Honeypot_TriggersTrapWithBigNoise()
    {
        var network = Line();
        network.AddNode(new Node("trap", NodeType.Honeypot, disguise: NodeType.Proxy));
        network.Connect("you", "trap");
        var session = NewSession(network);

        var result = session.StartHack("trap");

        Assert.That(result, Is.EqualTo(HackResult.TrapTriggered));
        Assert.That(session.TraceValue, Is.EqualTo(GameRules.HoneypotNoise).Within(Epsilon));
        Assert.That(session.ActiveHack, Is.Null);
        Assert.That(session.IsCaptured("trap"), Is.True);
        Assert.That(session.IsRevealed("trap"), Is.True);
    }

    [Test]
    public void StartHack_WhenNoiseFillsTrace_PlayerIsCaught()
    {
        var session = NewSession();
        session.Tick(380); // 0.25 * 380 = 95%

        var result = session.StartHack("a"); // +8%

        Assert.That(result, Is.EqualTo(HackResult.Caught));
        Assert.That(session.Status, Is.EqualTo(SessionStatus.Lost));
        Assert.That(session.ActiveHack, Is.Null);
        Assert.That(session.Credits, Is.EqualTo(0));
    }

    [Test]
    public void WrongGuess_FillingTrace_CatchesPlayerAndClosesPuzzle()
    {
        var session = NewSession();
        session.Tick(340); // 85%
        session.StartHack("a"); // 93%

        Assert.That(session.SubmitGuess(WrongWord(session)), Is.EqualTo(PuzzleResult.Wrong)); // 99%
        Assert.That(session.SubmitGuess(WrongWord(session)), Is.EqualTo(PuzzleResult.Caught));

        Assert.That(session.Status, Is.EqualTo(SessionStatus.Lost));
        Assert.That(session.ActiveHack, Is.Null);
    }

    [Test]
    public void Tick_AddsPassiveTrace_ScaledByTraceSpeed()
    {
        var normal = NewSession();
        var slow = NewSession(settings: new SessionSettings(TraceSpeed: 0.5));

        normal.Tick(10);
        slow.Tick(10);

        Assert.That(normal.TraceValue, Is.EqualTo(2.5).Within(Epsilon));
        Assert.That(slow.TraceValue, Is.EqualTo(1.25).Within(Epsilon));
    }

    [Test]
    public void Tick_WithNegativeSeconds_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NewSession().Tick(-1));
    }

    [Test]
    public void Tick_WhenTraceReachesMaximum_LosesTheSession()
    {
        var session = NewSession();

        session.Tick(400);

        Assert.That(session.Status, Is.EqualTo(SessionStatus.Lost));
    }

    [Test]
    public void CapturedProxy_SlowsDownPassiveTrace()
    {
        var session = NewSession();
        Capture(session, "a");
        var before = session.TraceValue;

        session.Tick(10); // 0.25 * (1 - 0.2) * 10 = 2.0

        Assert.That(session.TraceValue - before, Is.EqualTo(2.0).Within(Epsilon));
    }

    [Test]
    public void Pause_FreezesTimeAndBlocksActions_ResumeRestoresThem()
    {
        var session = NewSession();

        session.Pause();
        session.Tick(100);

        Assert.That(session.IsPaused, Is.True);
        Assert.That(session.TraceValue, Is.EqualTo(0));
        Assert.That(session.StartHack("a"), Is.EqualTo(HackResult.Paused));
        Assert.That(session.UseTool(ToolKind.SpoofIp), Is.EqualTo(ToolResult.Unavailable));

        session.Resume();
        session.Tick(10);

        Assert.That(session.TraceValue, Is.EqualTo(2.5).Within(Epsilon));
        Assert.That(session.StartHack("a"), Is.EqualTo(HackResult.Started));
    }

    [Test]
    public void Pause_AfterDefeat_HasNoEffect()
    {
        var session = NewSession();
        session.Tick(400);

        session.Pause();

        Assert.That(session.IsPaused, Is.False);
    }

    [Test]
    public void SpoofIp_ReducesTraceNotBelowZero_AndHasCooldown()
    {
        var session = NewSession();
        session.Tick(100); // 25%

        Assert.That(session.UseTool(ToolKind.SpoofIp), Is.EqualTo(ToolResult.Used));
        Assert.That(session.TraceValue, Is.EqualTo(10).Within(Epsilon));
        Assert.That(session.UseTool(ToolKind.SpoofIp), Is.EqualTo(ToolResult.OnCooldown));
        Assert.That(session.ToolCooldown(ToolKind.SpoofIp), Is.EqualTo(GameRules.SpoofCooldown).Within(Epsilon));

        session.Tick(GameRules.SpoofCooldown); // +5% -> 15%, перезарядка закончилась
        Assert.That(session.ToolCooldown(ToolKind.SpoofIp), Is.EqualTo(0));
        Assert.That(session.UseTool(ToolKind.SpoofIp), Is.EqualTo(ToolResult.Used));
        Assert.That(session.TraceValue, Is.EqualTo(0).Within(Epsilon));
    }

    [Test]
    public void Sniffer_RevealsReachableTrapsOnly_AndCostsNoise()
    {
        var network = Line();
        network.AddNode(new Node("near", NodeType.Honeypot, disguise: NodeType.Proxy));
        network.AddNode(new Node("far", NodeType.Honeypot, disguise: NodeType.Proxy));
        network.Connect("you", "near");
        network.Connect("db", "far");
        var session = NewSession(network);
        var near = network.GetNode("near");
        Assert.That(session.AppearanceOf(near), Is.EqualTo(NodeType.Proxy));
        Assert.That(session.DisplayedNoise(near), Is.EqualTo(8).Within(Epsilon));

        var result = session.UseTool(ToolKind.Sniffer);

        Assert.That(result, Is.EqualTo(ToolResult.Used));
        Assert.That(session.AppearanceOf(near), Is.EqualTo(NodeType.Honeypot));
        Assert.That(session.DisplayedNoise(near), Is.EqualTo(GameRules.HoneypotNoise).Within(Epsilon));
        Assert.That(session.IsRevealed("far"), Is.False);
        Assert.That(session.TraceValue, Is.EqualTo(GameRules.SnifferNoise).Within(Epsilon));
    }

    [Test]
    public void AfterDefeat_FurtherActionsDoNothing()
    {
        var session = NewSession();
        session.Tick(400);

        Assert.That(session.StartHack("a"), Is.EqualTo(HackResult.SessionOver));
        Assert.That(session.UseTool(ToolKind.Sniffer), Is.EqualTo(ToolResult.Unavailable));
        session.Tick(10);

        Assert.That(session.TraceValue, Is.EqualTo(GameRules.MaxTrace));
        Assert.That(session.ReachableNodes, Is.Empty);
    }

    [Test]
    public void StatusChanged_IsRaisedOnceWithNewStatus()
    {
        var session = NewSession();
        var raised = new List<SessionStatus>();
        session.StatusChanged += raised.Add;

        Capture(session, "a");
        Capture(session, "db");

        Assert.That(raised, Is.EqualTo(new[] { SessionStatus.Won }));
    }

    [Test]
    public void NodeCaptured_IsRaisedForEachCapturedNode()
    {
        var session = NewSession();
        var captured = new List<string>();
        session.NodeCaptured += node => captured.Add(node.Id);

        Capture(session, "a");
        Capture(session, "db");

        Assert.That(captured, Is.EqualTo(new[] { "a", "db" }));
    }

    [Test]
    public void TutorialMission_CanBeWonThroughTheFirewall()
    {
        var mission = TutorialMission.Create();
        var session = new GameSession(mission.Network, mission.Settings, new SystemRandom(3));

        Capture(session, "proxy-cafe");
        Capture(session, "firewall");
        Capture(session, "archive");

        Assert.That(session.Status, Is.EqualTo(SessionStatus.Won));
        Assert.That(session.Stars, Is.EqualTo(3));
    }

    [Test]
    public void TutorialMission_BackupServerLooksLikeProxyUntilSniffed()
    {
        var mission = TutorialMission.Create();
        var session = new GameSession(mission.Network, mission.Settings, new SystemRandom(3));
        Capture(session, "proxy-cafe");
        Capture(session, "firewall");
        var backup = mission.Network.GetNode("backup");

        Assert.That(session.AppearanceOf(backup), Is.EqualTo(NodeType.Proxy));
        session.UseTool(ToolKind.Sniffer);

        Assert.That(session.AppearanceOf(backup), Is.EqualTo(NodeType.Honeypot));
    }

    // you -- fw (брандмауэр, защита 2, шум 11, награда 50) -- db (цель)
    private static Network WithFirewall()
    {
        var network = new Network();
        network.AddNode(new Node("you", NodeType.Entry));
        network.AddNode(new Node("fw", NodeType.Firewall, securityLevel: 2, reward: 50));
        network.AddNode(new Node("db", NodeType.Target, securityLevel: 2, reward: 100));
        network.Connect("you", "fw");
        network.Connect("fw", "db");
        return network;
    }

    [Test]
    public void Firewall_OpensPortPuzzleInsteadOfPassword()
    {
        var session = NewSession(WithFirewall());

        var result = session.StartHack("fw");

        Assert.That(result, Is.EqualTo(HackResult.Started));
        Assert.That(session.TraceValue, Is.EqualTo(11).Within(Epsilon));
        Assert.That(session.ActiveHack!.PortPuzzle, Is.Not.Null);
        Assert.That(session.ActiveHack.PasswordPuzzle, Is.Null);
    }

    [Test]
    public void PortPuzzle_Solved_CapturesFirewall()
    {
        var session = NewSession(WithFirewall());

        Capture(session, "fw");

        Assert.That(session.IsCaptured("fw"), Is.True);
        Assert.That(session.Credits, Is.EqualTo(50));
        Assert.That(session.ActiveHack, Is.Null);
    }

    [Test]
    public void GuessAndPortMoves_AreIgnoredForTheOtherKindOfPuzzle()
    {
        var withPorts = NewSession(WithFirewall());
        withPorts.StartHack("fw");
        Assert.That(withPorts.SubmitGuess("СЕРВЕР"), Is.EqualTo(PuzzleResult.NoActiveHack));

        var withPassword = NewSession();
        withPassword.StartHack("a");
        Assert.That(withPassword.PressPort(0), Is.EqualTo(PuzzleResult.NoActiveHack));
    }

    [Test]
    public void PortPuzzle_WhenMovesRunOut_FailsHackWithoutExtraNoise()
    {
        // Сценарий случайных чисел даёт порты [открыт, открыт, закрыт, закрыт, закрыт].
        var session = new GameSession(WithFirewall(), null, new ScriptedRandom(0, 0, 0));
        session.StartHack("fw");
        var presses = new List<int>();
        session.PortPressed += presses.Add;

        for (var i = 0; i < 6; i++)
            Assert.That(session.PressPort(4), Is.EqualTo(PuzzleResult.Wrong));
        var last = session.PressPort(4);

        Assert.That(last, Is.EqualTo(PuzzleResult.Failed));
        Assert.That(session.ActiveHack, Is.Null);
        Assert.That(session.IsCaptured("fw"), Is.False);
        Assert.That(session.TraceValue, Is.EqualTo(11).Within(Epsilon));
        Assert.That(presses, Has.Count.EqualTo(7));
    }

    [Test]
    public void QuietHands_ReducesHackNoise_ButNotTrapNoise()
    {
        var network = Line();
        network.AddNode(new Node("trap", NodeType.Honeypot, disguise: NodeType.Proxy));
        network.Connect("you", "trap");
        var settings = new SessionSettings { Upgrades = new[] { Upgrade.QuietHands } };

        var plain = NewSession(network);
        var quiet = NewSession(network, settings);
        plain.StartHack("a");
        quiet.StartHack("a");

        Assert.That(plain.TraceValue, Is.EqualTo(8).Within(Epsilon));
        Assert.That(quiet.TraceValue, Is.EqualTo(6).Within(Epsilon));

        var trapped = NewSession(network, settings);
        trapped.StartHack("trap");
        Assert.That(trapped.TraceValue, Is.EqualTo(GameRules.HoneypotNoise).Within(Epsilon));
    }

    [Test]
    public void DeepSpoof_ReducesTraceMore()
    {
        var session = NewSession(settings: new SessionSettings { Upgrades = new[] { Upgrade.DeepSpoof } });
        session.Tick(160); // 40%

        session.UseTool(ToolKind.SpoofIp);

        Assert.That(session.TraceValue, Is.EqualTo(15).Within(Epsilon));
    }

    [Test]
    public void FastSniffer_IsQuieterAndRechargesFaster()
    {
        var session = NewSession(settings: new SessionSettings { Upgrades = new[] { Upgrade.FastSniffer } });

        session.UseTool(ToolKind.Sniffer);

        Assert.That(session.TraceValue, Is.EqualTo(GameRules.FastSnifferNoise).Within(Epsilon));
        Assert.That(session.ToolCooldown(ToolKind.Sniffer), Is.EqualTo(GameRules.FastSnifferCooldown).Within(Epsilon));
    }

    [Test]
    public void ExtraChannel_GivesMoreAttemptsAndMoves()
    {
        var settings = new SessionSettings { Upgrades = new[] { Upgrade.ExtraChannel } };

        var password = NewSession(settings: settings);
        password.StartHack("a");
        Assert.That(PuzzleOf(password).AttemptsLeft, Is.EqualTo(GameRules.PuzzleAttempts + GameRules.ExtraPuzzleAttempts));

        var ports = NewSession(WithFirewall(), settings);
        ports.StartHack("fw");
        Assert.That(ports.ActiveHack!.PortPuzzle!.MovesLeft,
            Is.EqualTo(GameRules.PortMoves(2) + GameRules.ExtraPortMoves));
    }
}
