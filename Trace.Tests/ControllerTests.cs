using Trace.Model.Missions;

namespace Trace.Tests;

public class ControllerTests
{
    private static GameController Create(IProfileStorage? storage = null) =>
        new(Campaign.Default(), storage ?? new MemoryProfileStorage(), new SystemRandom(7));

    private static GameController Playing(IProfileStorage? storage = null)
    {
        var controller = Create(storage);
        controller.HandleKey(GameKey.Enter);  // «Играть»
        controller.HandleKey(GameKey.Escape); // пропустить вступление
        return controller;
    }

    private static void MoveCursorTo(GameController controller, int index)
    {
        while (controller.PuzzleCursor != index)
            controller.HandleKey(GameKey.Right);
    }

    private static void SolveActivePuzzle(GameController controller)
    {
        var attempt = controller.Session.ActiveHack!;
        if (attempt.PasswordPuzzle is { } passwords)
        {
            MoveCursorTo(controller, passwords.Words.ToList().IndexOf(passwords.Password));
            controller.HandleKey(GameKey.Enter);
            return;
        }

        foreach (var port in attempt.PortPuzzle!.Solution.ToList())
        {
            MoveCursorTo(controller, port);
            controller.HandleKey(GameKey.Enter);
        }
    }

    private static void Hack(GameController controller, string nodeId)
    {
        controller.ClickNode(nodeId);
        controller.ClickNode(nodeId);
        SolveActivePuzzle(controller);
    }

    private static void WinFirstMission(GameController controller)
    {
        Hack(controller, "proxy-cafe");
        Hack(controller, "firewall");
        Hack(controller, "archive");
    }

    [Test]
    public void NewController_ShowsTitleScreenWithMenu()
    {
        var controller = Create();

        Assert.That(controller.Screen, Is.EqualTo(GameScreen.Title));
        Assert.That(controller.Menu, Is.EqualTo(new[]
        {
            MenuAction.Play, MenuAction.SelectMission, MenuAction.OpenShop, MenuAction.ShowHelp, MenuAction.Exit
        }));
    }

    [Test]
    public void StartingGame_GoesThroughIntroAndHelpToPlaying()
    {
        var controller = Create();

        controller.HandleKey(GameKey.Enter);
        Assert.That(controller.Screen, Is.EqualTo(GameScreen.Intro));
        Assert.That(controller.Session.IsPaused, Is.True);

        controller.HandleKey(GameKey.Enter);
        Assert.That(controller.Screen, Is.EqualTo(GameScreen.Help));

        controller.HandleKey(GameKey.Enter);
        Assert.That(controller.Screen, Is.EqualTo(GameScreen.Playing));
        Assert.That(controller.Session.IsPaused, Is.False);
    }

    [Test]
    public void IntroCanBeSkippedWithEscape()
    {
        var controller = Playing();

        Assert.That(controller.Screen, Is.EqualTo(GameScreen.Playing));
        Assert.That(controller.Session.IsPaused, Is.False);
    }

    [Test]
    public void Update_TicksModelOnlyWhilePlaying()
    {
        var controller = Create();
        controller.Update(10);
        Assert.That(controller.Session.TraceValue, Is.EqualTo(0));

        controller = Playing();
        controller.Update(10);
        Assert.That(controller.Session.TraceValue, Is.GreaterThan(0));

        controller.HandleKey(GameKey.Escape);
        var frozen = controller.Session.TraceValue;
        controller.Update(10);
        Assert.That(controller.Session.TraceValue, Is.EqualTo(frozen));
    }

    [Test]
    public void Escape_PausesAndResumes()
    {
        var controller = Playing();

        controller.HandleKey(GameKey.Escape);
        Assert.That(controller.Screen, Is.EqualTo(GameScreen.Paused));
        Assert.That(controller.Session.IsPaused, Is.True);

        controller.HandleKey(GameKey.Escape);
        Assert.That(controller.Screen, Is.EqualTo(GameScreen.Playing));
        Assert.That(controller.Session.IsPaused, Is.False);
    }

    [Test]
    public void Help_FromPlaying_PausesAndReturnsToPlaying()
    {
        var controller = Playing();

        controller.HandleKey(GameKey.Help);
        controller.Update(10);
        Assert.That(controller.Screen, Is.EqualTo(GameScreen.Help));
        Assert.That(controller.Session.TraceValue, Is.EqualTo(0));

        controller.HandleKey(GameKey.Escape);
        Assert.That(controller.Screen, Is.EqualTo(GameScreen.Playing));
        Assert.That(controller.Session.IsPaused, Is.False);
    }

    [Test]
    public void PauseMenu_Restart_StartsFreshSessionWithoutIntro()
    {
        var controller = Playing();
        controller.Update(20);
        var oldSession = controller.Session;

        controller.HandleKey(GameKey.Escape);
        controller.HandleKey(GameKey.Restart);

        Assert.That(controller.Screen, Is.EqualTo(GameScreen.Playing));
        Assert.That(ReferenceEquals(controller.Session, oldSession), Is.False);
        Assert.That(controller.Session.TraceValue, Is.EqualTo(0));
    }

    [Test]
    public void PauseMenu_ToTitle_ReturnsToTitleScreen()
    {
        var controller = Playing();
        controller.HandleKey(GameKey.Escape);

        controller.HandleKey(GameKey.Down);
        controller.HandleKey(GameKey.Down);
        controller.HandleKey(GameKey.Down); // «Выйти в меню»
        controller.HandleKey(GameKey.Enter);

        Assert.That(controller.Screen, Is.EqualTo(GameScreen.Title));
    }

    [Test]
    public void ExitMenuItem_RaisesExitRequested()
    {
        var controller = Create();
        var exits = 0;
        controller.ExitRequested += () => exits++;

        controller.HandleKey(GameKey.Up); // с первого пункта к последнему: «Выход»
        controller.HandleKey(GameKey.Enter);

        Assert.That(exits, Is.EqualTo(1));
    }

    [Test]
    public void Selection_StartsOnFirstReachableNode_AndCyclesWithArrows()
    {
        var controller = Playing();
        Assert.That(controller.SelectedNodeId, Is.EqualTo("proxy-cafe"));

        controller.HandleKey(GameKey.Right);
        Assert.That(controller.SelectedNodeId, Is.EqualTo("proxy-uni"));

        controller.HandleKey(GameKey.Right);
        Assert.That(controller.SelectedNodeId, Is.EqualTo("proxy-cafe"));
    }

    [Test]
    public void Enter_StartsHackOfSelectedNode_AndEscapeInsidePuzzlePauses()
    {
        var controller = Playing();

        controller.HandleKey(GameKey.Enter);
        Assert.That(controller.Session.ActiveHack, Is.Not.Null);

        controller.HandleKey(GameKey.Escape);
        Assert.That(controller.Screen, Is.EqualTo(GameScreen.Paused));
    }

    [Test]
    public void Backspace_CancelsHack()
    {
        var controller = Playing();
        controller.HandleKey(GameKey.Enter);

        controller.HandleKey(GameKey.Back);

        Assert.That(controller.Session.ActiveHack, Is.Null);
    }

    [Test]
    public void Mouse_FirstClickSelects_SecondClickStartsHack()
    {
        var controller = Playing();

        controller.ClickNode("proxy-uni");
        Assert.That(controller.SelectedNodeId, Is.EqualTo("proxy-uni"));
        Assert.That(controller.Session.ActiveHack, Is.Null);

        controller.ClickNode("proxy-uni");
        Assert.That(controller.Session.ActiveHack!.Node.Id, Is.EqualTo("proxy-uni"));
    }

    [Test]
    public void Mouse_ClickOnPuzzleItem_SelectsThenConfirms()
    {
        var controller = Playing();
        controller.HandleKey(GameKey.Enter); // пароль на прокси: список слов
        var puzzle = controller.Session.ActiveHack!.PasswordPuzzle!;
        var wrong = puzzle.Words.ToList().FindIndex(1, w => w != puzzle.Password); // не там, где стоит курсор

        controller.ClickPuzzleItem(wrong);
        Assert.That(controller.PuzzleCursor, Is.EqualTo(wrong));
        Assert.That(puzzle.Guesses, Is.Empty);

        controller.ClickPuzzleItem(wrong);
        Assert.That(puzzle.Guesses, Has.Count.EqualTo(1));
    }

    [Test]
    public void ToolKeys_UseTools()
    {
        var controller = Playing();
        controller.Update(100);
        var before = controller.Session.TraceValue;

        controller.HandleKey(GameKey.Tool1);

        Assert.That(controller.Session.TraceValue, Is.LessThan(before));
    }

    [Test]
    public void PortPuzzle_CanBePlayedWithKeyboard()
    {
        var controller = Playing();
        Hack(controller, "proxy-cafe");
        controller.ClickNode("firewall");
        controller.ClickNode("firewall");
        Assert.That(controller.Session.ActiveHack!.PortPuzzle, Is.Not.Null);

        SolveActivePuzzle(controller);

        Assert.That(controller.Session.IsCaptured("firewall"), Is.True);
    }

    [Test]
    public void FullPlaythrough_WinsAndShowsWinScreen()
    {
        var controller = Playing();

        WinFirstMission(controller);

        Assert.That(controller.Screen, Is.EqualTo(GameScreen.Won));
        Assert.That(controller.Menu, Is.EqualTo(new[]
        {
            MenuAction.NextMission, MenuAction.OpenShop, MenuAction.Restart, MenuAction.ToTitle
        }));
    }

    [Test]
    public void Win_PaysRewardOnce_AndSavesProfile()
    {
        var storage = new MemoryProfileStorage();
        var controller = Playing(storage);

        WinFirstMission(controller);

        Assert.That(controller.LastReward, Is.EqualTo(700));
        Assert.That(controller.Profile.Credits, Is.EqualTo(700));
        Assert.That(controller.Profile.IsCompleted(TutorialMission.Id), Is.True);
        Assert.That(storage.SaveCount, Is.GreaterThan(0));

        controller.HandleKey(GameKey.Restart);
        WinFirstMission(controller);

        Assert.That(controller.LastReward, Is.EqualTo(0));
        Assert.That(controller.Profile.Credits, Is.EqualTo(700));
    }

    [Test]
    public void Progress_IsRestoredByNewController_AndPlayContinuesWithNextMission()
    {
        var storage = new MemoryProfileStorage();
        WinFirstMission(Playing(storage));

        var second = Create(storage);
        Assert.That(second.Profile.IsCompleted(TutorialMission.Id), Is.True);

        second.HandleKey(GameKey.Enter); // «Играть» запускает первую непройденную миссию
        Assert.That(second.MissionIndex, Is.EqualTo(1));
        Assert.That(second.Mission.Id, Is.EqualTo(ContractorMission.Id));
    }

    [Test]
    public void NextMission_StartsSecondMissionWithIntro()
    {
        var controller = Playing();
        WinFirstMission(controller);

        controller.HandleKey(GameKey.Enter); // «Дальше»

        Assert.That(controller.MissionIndex, Is.EqualTo(1));
        Assert.That(controller.Screen, Is.EqualTo(GameScreen.Intro));
    }

    [Test]
    public void MissionSelect_LockedMissionIsDenied_UnlockedStarts()
    {
        var controller = Create();
        controller.HandleKey(GameKey.Down); // «Выбор миссии»
        controller.HandleKey(GameKey.Enter);
        Assert.That(controller.Screen, Is.EqualTo(GameScreen.MissionSelect));

        controller.HandleKey(GameKey.Down);
        controller.HandleKey(GameKey.Enter);
        Assert.That(controller.Screen, Is.EqualTo(GameScreen.MissionSelect));

        controller.HandleKey(GameKey.Up);
        controller.HandleKey(GameKey.Enter);
        Assert.That(controller.Screen, Is.EqualTo(GameScreen.Intro));
        Assert.That(controller.MissionIndex, Is.EqualTo(0));
    }

    [Test]
    public void MissionSelect_EscapeGoesBackToTitle()
    {
        var controller = Create();
        controller.HandleKey(GameKey.Down);
        controller.HandleKey(GameKey.Enter);

        controller.HandleKey(GameKey.Escape);

        Assert.That(controller.Screen, Is.EqualTo(GameScreen.Title));
    }

    [Test]
    public void Shop_WithoutCredits_RefusesPurchase()
    {
        var controller = Create();
        controller.HandleKey(GameKey.Down);
        controller.HandleKey(GameKey.Down); // «Магазин»
        controller.HandleKey(GameKey.Enter);
        Assert.That(controller.Screen, Is.EqualTo(GameScreen.Shop));

        controller.HandleKey(GameKey.Enter);

        Assert.That(controller.LastPurchase, Is.EqualTo(PurchaseResult.NotEnoughCredits));
        Assert.That(controller.Profile.Upgrades, Is.Empty);
    }

    [Test]
    public void Shop_AfterWin_BuysUpgrade_SavesAndAppliesItToNextSession()
    {
        var storage = new MemoryProfileStorage();
        var controller = Playing(storage);
        WinFirstMission(controller);
        var savesBefore = storage.SaveCount;

        controller.HandleKey(GameKey.Down); // «Магазин»
        controller.HandleKey(GameKey.Enter);
        controller.HandleKey(GameKey.Enter); // «Тихие руки»
        Assert.That(controller.LastPurchase, Is.EqualTo(PurchaseResult.Bought));
        Assert.That(controller.Profile.Credits, Is.EqualTo(700 - UpgradeCatalog.Get(Upgrade.QuietHands).Cost));
        Assert.That(storage.SaveCount, Is.GreaterThan(savesBefore));

        controller.HandleKey(GameKey.Enter);
        Assert.That(controller.LastPurchase, Is.EqualTo(PurchaseResult.AlreadyOwned));

        controller.HandleKey(GameKey.Escape);
        Assert.That(controller.Screen, Is.EqualTo(GameScreen.Won));

        controller.HandleKey(GameKey.Restart);
        Assert.That(controller.Session.Has(Upgrade.QuietHands), Is.True);
    }

    [Test]
    public void Defeat_ShowsLoseScreen_AndRestartStartsNewAttempt()
    {
        var controller = Playing();

        controller.Update(1000);
        Assert.That(controller.Screen, Is.EqualTo(GameScreen.Lost));
        Assert.That(controller.Profile.Credits, Is.EqualTo(0));

        controller.HandleKey(GameKey.Restart);
        Assert.That(controller.Screen, Is.EqualTo(GameScreen.Playing));
        Assert.That(controller.Session.Status, Is.EqualTo(SessionStatus.Playing));
        Assert.That(controller.Session.TraceValue, Is.EqualTo(0));
    }

    [Test]
    public void Cues_AreRaisedForCapturesPortMovesAndWin()
    {
        var controller = Playing();
        var kinds = new List<CueKind>();
        controller.CueRaised += cue => kinds.Add(cue.Kind);

        WinFirstMission(controller);

        Assert.That(kinds.Count(k => k == CueKind.NodeCaptured), Is.EqualTo(3));
        Assert.That(kinds, Does.Contain(CueKind.HackStarted));
        Assert.That(kinds, Does.Contain(CueKind.PortPressed));
        Assert.That(kinds, Does.Contain(CueKind.Won));
    }
}
