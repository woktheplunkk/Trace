using Trace.Model;
using Trace.Model.Persistence;

namespace Trace.Controllers;

/// <summary>
/// Связывает ввод игрока и время с моделью и переключает экраны.
/// Правил игры здесь нет: каждое действие превращается в вызов метода модели.
/// О том, как всё выглядит, контроллер ничего не знает.
/// </summary>
public sealed class GameController
{
    private static readonly MenuAction[] TitleMenu =
    {
        MenuAction.Play, MenuAction.SelectMission, MenuAction.OpenShop, MenuAction.ShowHelp, MenuAction.Exit
    };

    private static readonly MenuAction[] PauseMenu =
    {
        MenuAction.Resume, MenuAction.Restart, MenuAction.ShowHelp, MenuAction.ToTitle, MenuAction.Exit
    };

    private static readonly MenuAction[] WonMenu =
    {
        MenuAction.NextMission, MenuAction.OpenShop, MenuAction.Restart, MenuAction.ToTitle
    };

    private static readonly MenuAction[] WonLastMenu =
    {
        MenuAction.OpenShop, MenuAction.Restart, MenuAction.ToTitle
    };

    private static readonly MenuAction[] LostMenu = { MenuAction.Restart, MenuAction.ToTitle };
    private static readonly MenuAction[] NoMenu = Array.Empty<MenuAction>();

    private readonly IRandom random;
    private readonly IProfileStorage storage;
    private GameScreen helpReturn = GameScreen.Title;
    private GameScreen shopReturn = GameScreen.Title;

    public GameController(Campaign campaign, IProfileStorage storage, IRandom? random = null)
    {
        Campaign = campaign ?? throw new ArgumentNullException(nameof(campaign));
        this.storage = storage ?? throw new ArgumentNullException(nameof(storage));
        this.random = random ?? new SystemRandom();
        Profile = storage.Load();
        Session = CreateSession();
        EnsureSelection();
    }

    public event Action<Cue>? CueRaised;
    public event Action? ExitRequested;

    public Campaign Campaign { get; }
    public Profile Profile { get; }
    public int MissionIndex { get; private set; }
    public Mission Mission => Campaign.Missions[MissionIndex];
    public GameSession Session { get; private set; }
    public GameScreen Screen { get; private set; } = GameScreen.Title;
    public int MenuIndex { get; private set; }
    public string? SelectedNodeId { get; private set; }
    public int PuzzleCursor { get; private set; }
    public double ScreenSeconds { get; private set; }
    public double TotalSeconds { get; private set; }

    /// <summary>Сколько кредитов выдано за последнюю победу (за повторное прохождение 0).</summary>
    public int LastReward { get; private set; }

    /// <summary>Результат последней покупки, чтобы магазин мог сообщить игроку.</summary>
    public PurchaseResult? LastPurchase { get; private set; }

    public bool HasNextMission => MissionIndex + 1 < Campaign.Missions.Count;

    public IReadOnlyList<MenuAction> Menu => Screen switch
    {
        GameScreen.Title => TitleMenu,
        GameScreen.Paused => PauseMenu,
        GameScreen.Won => HasNextMission ? WonMenu : WonLastMenu,
        GameScreen.Lost => LostMenu,
        _ => NoMenu
    };

    /// <summary>Вызывается формой по таймеру. Модель идёт вперёд только на игровом экране.</summary>
    public void Update(double seconds)
    {
        TotalSeconds += seconds;
        ScreenSeconds += seconds;
        if (Screen != GameScreen.Playing)
            return;

        Session.Tick(seconds);
        EnsureSelection();
    }

    public void HandleKey(GameKey key)
    {
        switch (Screen)
        {
            case GameScreen.Title:
            case GameScreen.Paused:
            case GameScreen.Won:
            case GameScreen.Lost:
                HandleMenuKey(key);
                break;
            case GameScreen.MissionSelect:
                HandleMissionSelectKey(key);
                break;
            case GameScreen.Shop:
                HandleShopKey(key);
                break;
            case GameScreen.Intro:
                HandleIntroKey(key);
                break;
            case GameScreen.Help:
                if (key is GameKey.Enter or GameKey.Escape or GameKey.Help)
                    CloseHelp();
                break;
            case GameScreen.Playing:
                HandlePlayingKey(key);
                break;
        }
    }

    /// <summary>Клик мышью по узлу: первый клик выбирает, второй по тому же узлу начинает взлом.</summary>
    public void ClickNode(string? nodeId)
    {
        if (Screen != GameScreen.Playing || Session.ActiveHack != null || nodeId == null)
            return;

        if (!Session.ReachableNodes.Any(n => n.Id == nodeId))
        {
            Raise(CueKind.Denied);
            return;
        }

        if (SelectedNodeId == nodeId)
        {
            StartHackSelected();
            return;
        }

        SelectedNodeId = nodeId;
        Raise(CueKind.Selected);
    }

    /// <summary>Клик по слову или порту мини-игры: первый клик выбирает, второй подтверждает.</summary>
    public void ClickPuzzleItem(int index)
    {
        var attempt = Session.ActiveHack;
        if (Screen != GameScreen.Playing || attempt == null || index < 0 || index >= PuzzleSize(attempt))
            return;

        if (PuzzleCursor == index)
        {
            Confirm();
            return;
        }

        PuzzleCursor = index;
        Raise(CueKind.MenuMove);
    }

    private GameSession CreateSession()
    {
        var settings = Mission.Settings with { Upgrades = Profile.Upgrades.ToArray() };
        var session = new GameSession(Mission.Network, settings, random);
        session.TraceRaised += amount => Raise(CueKind.TraceJump, null, amount);
        session.HackStarted += node => Raise(CueKind.HackStarted, node, session.NoiseOf(node));
        session.TrapTriggered += node => Raise(CueKind.TrapTriggered, node, GameRules.HoneypotNoise);
        session.NodeCaptured += node => Raise(CueKind.NodeCaptured, node);
        session.WrongGuess += forgiven => Raise(
            forgiven ? CueKind.GuessForgiven : CueKind.GuessWrong, null, forgiven ? 0 : GameRules.WrongGuessNoise);
        session.PortPressed += _ => Raise(CueKind.PortPressed);
        session.PuzzleFailed += node => Raise(CueKind.PuzzleFailed, node);
        session.HackCancelled += node => Raise(CueKind.PuzzleCancelled, node);
        session.ToolUsed += (tool, effect) => Raise(
            tool == ToolKind.SpoofIp ? CueKind.ToolSpoof : CueKind.ToolSniffer, null, effect);
        session.StatusChanged += OnStatusChanged;
        return session;
    }

    private void OnStatusChanged(SessionStatus status)
    {
        if (status == SessionStatus.Won)
        {
            LastReward = Profile.CompleteMission(Mission.Id, Session.Stars, Session.Credits);
            storage.Save(Profile);
            SetScreen(GameScreen.Won);
            Raise(CueKind.Won, null, LastReward);
        }
        else if (status == SessionStatus.Lost)
        {
            SetScreen(GameScreen.Lost);
            Raise(CueKind.Lost);
        }
    }

    private void StartMission(int index, bool showIntro)
    {
        MissionIndex = index;
        BeginMission(showIntro);
    }

    private void BeginMission(bool showIntro)
    {
        Session = CreateSession();
        SelectedNodeId = null;
        PuzzleCursor = 0;
        LastReward = 0;
        Raise(CueKind.SessionStarted);

        if (showIntro)
        {
            Session.Pause();
            SetScreen(GameScreen.Intro);
        }
        else
        {
            SetScreen(GameScreen.Playing);
        }

        EnsureSelection();
    }

    private void SetScreen(GameScreen screen)
    {
        Screen = screen;
        ScreenSeconds = 0;
        MenuIndex = 0;
    }

    private void HandleMenuKey(GameKey key)
    {
        var menu = Menu;
        switch (key)
        {
            case GameKey.Up:
            case GameKey.Left:
                MenuIndex = (MenuIndex - 1 + menu.Count) % menu.Count;
                Raise(CueKind.MenuMove);
                break;
            case GameKey.Down:
            case GameKey.Right:
            case GameKey.Tab:
                MenuIndex = (MenuIndex + 1) % menu.Count;
                Raise(CueKind.MenuMove);
                break;
            case GameKey.Enter:
                Raise(CueKind.MenuSelect);
                Activate(menu[MenuIndex]);
                break;
            case GameKey.Escape when Screen == GameScreen.Paused:
                ResumeFromPause();
                break;
            case GameKey.Restart when Screen is GameScreen.Paused or GameScreen.Won or GameScreen.Lost:
                BeginMission(showIntro: false);
                break;
            case GameKey.Help when Screen is GameScreen.Title or GameScreen.Paused:
                OpenHelp();
                break;
        }
    }

    private void Activate(MenuAction action)
    {
        switch (action)
        {
            case MenuAction.Play:
                StartMission(Campaign.NextIndex(Profile), showIntro: true);
                break;
            case MenuAction.SelectMission:
                SetScreen(GameScreen.MissionSelect);
                break;
            case MenuAction.OpenShop:
                shopReturn = Screen;
                LastPurchase = null;
                SetScreen(GameScreen.Shop);
                break;
            case MenuAction.Resume:
                ResumeFromPause();
                break;
            case MenuAction.Restart:
                BeginMission(showIntro: false);
                break;
            case MenuAction.NextMission:
                StartMission(MissionIndex + 1, showIntro: true);
                break;
            case MenuAction.ShowHelp:
                OpenHelp();
                break;
            case MenuAction.ToTitle:
                SetScreen(GameScreen.Title);
                break;
            case MenuAction.Exit:
                ExitRequested?.Invoke();
                break;
        }
    }

    private void HandleMissionSelectKey(GameKey key)
    {
        var count = Campaign.Missions.Count;
        switch (key)
        {
            case GameKey.Up:
            case GameKey.Left:
                MenuIndex = (MenuIndex - 1 + count) % count;
                Raise(CueKind.MenuMove);
                break;
            case GameKey.Down:
            case GameKey.Right:
            case GameKey.Tab:
                MenuIndex = (MenuIndex + 1) % count;
                Raise(CueKind.MenuMove);
                break;
            case GameKey.Enter:
                if (Campaign.IsUnlocked(Profile, MenuIndex))
                {
                    Raise(CueKind.MenuSelect);
                    StartMission(MenuIndex, showIntro: true);
                }
                else
                {
                    Raise(CueKind.Denied);
                }

                break;
            case GameKey.Escape:
            case GameKey.Back:
                SetScreen(GameScreen.Title);
                break;
        }
    }

    private void HandleShopKey(GameKey key)
    {
        var items = UpgradeCatalog.All;
        switch (key)
        {
            case GameKey.Up:
            case GameKey.Left:
                MenuIndex = (MenuIndex - 1 + items.Count) % items.Count;
                LastPurchase = null;
                Raise(CueKind.MenuMove);
                break;
            case GameKey.Down:
            case GameKey.Right:
            case GameKey.Tab:
                MenuIndex = (MenuIndex + 1) % items.Count;
                LastPurchase = null;
                Raise(CueKind.MenuMove);
                break;
            case GameKey.Enter:
                LastPurchase = Profile.Buy(items[MenuIndex].Upgrade);
                if (LastPurchase == PurchaseResult.Bought)
                {
                    storage.Save(Profile);
                    Raise(CueKind.Purchased);
                }
                else
                {
                    Raise(CueKind.Denied);
                }

                break;
            case GameKey.Escape:
            case GameKey.Back:
                SetScreen(shopReturn);
                break;
        }
    }

    private void HandleIntroKey(GameKey key)
    {
        if (key == GameKey.Escape)
        {
            Session.Resume();
            SetScreen(GameScreen.Playing);
        }
        else if (key is GameKey.Enter or GameKey.Right or GameKey.Down or GameKey.Tab)
        {
            helpReturn = GameScreen.Playing;
            SetScreen(GameScreen.Help);
        }
    }

    private void OpenHelp()
    {
        helpReturn = Screen;
        if (Screen == GameScreen.Playing)
            Session.Pause();
        SetScreen(GameScreen.Help);
    }

    private void CloseHelp()
    {
        var back = helpReturn;
        if (back == GameScreen.Playing)
            Session.Resume();
        SetScreen(back);
    }

    private void PauseGame()
    {
        Session.Pause();
        SetScreen(GameScreen.Paused);
        Raise(CueKind.Paused);
    }

    private void ResumeFromPause()
    {
        Session.Resume();
        SetScreen(GameScreen.Playing);
        Raise(CueKind.Resumed);
    }

    private void HandlePlayingKey(GameKey key)
    {
        switch (key)
        {
            case GameKey.Escape:
                PauseGame();
                return;
            case GameKey.Help:
                OpenHelp();
                return;
            case GameKey.Tool1:
                UseTool(ToolKind.SpoofIp);
                return;
            case GameKey.Tool2:
                UseTool(ToolKind.Sniffer);
                return;
        }

        var attempt = Session.ActiveHack;
        if (attempt != null)
            HandlePuzzleKey(key, attempt);
        else
            HandleMapKey(key);
    }

    private void HandleMapKey(GameKey key)
    {
        switch (key)
        {
            case GameKey.Up:
            case GameKey.Left:
                MoveSelection(-1);
                break;
            case GameKey.Down:
            case GameKey.Right:
            case GameKey.Tab:
                MoveSelection(1);
                break;
            case GameKey.Enter:
                StartHackSelected();
                break;
        }
    }

    private void HandlePuzzleKey(GameKey key, HackAttempt attempt)
    {
        var count = PuzzleSize(attempt);
        switch (key)
        {
            case GameKey.Up:
            case GameKey.Left:
                PuzzleCursor = (PuzzleCursor - 1 + count) % count;
                Raise(CueKind.MenuMove);
                break;
            case GameKey.Down:
            case GameKey.Right:
            case GameKey.Tab:
                PuzzleCursor = (PuzzleCursor + 1) % count;
                Raise(CueKind.MenuMove);
                break;
            case GameKey.Enter:
                Confirm();
                break;
            case GameKey.Back:
                Session.CancelHack();
                EnsureSelection();
                break;
        }
    }

    private static int PuzzleSize(HackAttempt attempt) =>
        attempt.PasswordPuzzle?.Words.Count ?? attempt.PortPuzzle?.PortCount ?? 0;

    private void UseTool(ToolKind tool)
    {
        if (Session.UseTool(tool) == ToolResult.OnCooldown)
            Raise(CueKind.ToolCooldown);
    }

    private void StartHackSelected()
    {
        if (SelectedNodeId is null)
        {
            Raise(CueKind.Denied);
            return;
        }

        var result = Session.StartHack(SelectedNodeId);
        if (result == HackResult.Started)
            PuzzleCursor = 0;
        else if (result != HackResult.TrapTriggered && result != HackResult.Caught)
            Raise(CueKind.Denied);

        EnsureSelection();
    }

    private void Confirm()
    {
        var attempt = Session.ActiveHack;
        if (attempt == null)
            return;

        var result = attempt.PasswordPuzzle is { } passwords
            ? Session.SubmitGuess(passwords.Words[PuzzleCursor])
            : Session.PressPort(PuzzleCursor);

        if (result == PuzzleResult.NotAllowed)
            Raise(CueKind.GuessRejected);

        EnsureSelection();
    }

    private void MoveSelection(int delta)
    {
        var reachable = Session.ReachableNodes.ToList();
        if (reachable.Count == 0)
        {
            SelectedNodeId = null;
            return;
        }

        var index = reachable.FindIndex(n => n.Id == SelectedNodeId);
        index = index < 0 ? 0 : (index + delta + reachable.Count) % reachable.Count;
        SelectedNodeId = reachable[index].Id;
        Raise(CueKind.Selected);
    }

    private void EnsureSelection()
    {
        var reachable = Session.ReachableNodes.ToList();
        if (reachable.Any(n => n.Id == SelectedNodeId))
            return;

        SelectedNodeId = reachable.Count > 0 ? reachable[0].Id : null;
    }

    private void Raise(CueKind kind, Node? node = null, double amount = 0) =>
        CueRaised?.Invoke(new Cue(kind, node, amount));
}
