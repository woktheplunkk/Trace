namespace Trace.Model;

/// <summary>
/// Одна попытка прохождения миссии. Хранит всё изменяемое состояние:
/// взломанные узлы, трассировку, головоломку, инструменты и статус.
/// Время идёт только через Tick().
/// </summary>
public sealed class GameSession
{
    private readonly HashSet<string> captured = new();
    private readonly HashSet<string> revealed = new();
    private readonly Dictionary<ToolKind, double> cooldowns = new();
    private readonly TraceMeter trace = new();
    private readonly SessionSettings settings;
    private readonly IRandom random;
    private bool forgivenessUsed;

    public GameSession(Network network, SessionSettings? settings = null, IRandom? random = null)
    {
        ArgumentNullException.ThrowIfNull(network);
        this.settings = settings ?? SessionSettings.Default;
        if (this.settings.TraceSpeed <= 0)
            throw new ArgumentException("Скорость трассировки должна быть положительной.", nameof(settings));

        var entries = network.Nodes.Where(n => n.Type == NodeType.Entry).ToList();
        if (entries.Count != 1)
            throw new ArgumentException("Сеть должна содержать ровно один входной узел.", nameof(network));
        if (!network.Nodes.Any(n => n.Type == NodeType.Target))
            throw new ArgumentException("В сети нет целевого узла.", nameof(network));

        Network = network;
        this.random = random ?? new SystemRandom();
        captured.Add(entries[0].Id);
    }

    public event Action? TraceChanged;
    public event Action<double>? TraceRaised;
    public event Action<Node>? HackStarted;
    public event Action<Node>? HackCancelled;
    public event Action<Node>? TrapTriggered;
    public event Action<Node>? NodeCaptured;
    public event Action<bool>? WrongGuess;
    public event Action<int>? PortPressed;
    public event Action<Node>? PuzzleFailed;
    public event Action<ToolKind, int>? ToolUsed;
    public event Action<SessionStatus>? StatusChanged;

    public Network Network { get; }
    public SessionStatus Status { get; private set; } = SessionStatus.Playing;
    public bool IsPaused { get; private set; }
    public int Credits { get; private set; }
    public double TraceValue => trace.Value;
    public HackAttempt? ActiveHack { get; private set; }

    /// <summary>Оценка 1-3 за выигранную миссию, 0 пока миссия не выиграна.</summary>
    public int Stars => Status == SessionStatus.Won ? GameRules.StarsFor(TraceValue) : 0;

    public bool Has(Upgrade upgrade) => settings.Upgrades.Contains(upgrade);

    public double SpoofReduction => GameRules.SpoofReduction + (Has(Upgrade.DeepSpoof) ? GameRules.DeepSpoofBonus : 0);
    public double SnifferNoise => Has(Upgrade.FastSniffer) ? GameRules.FastSnifferNoise : GameRules.SnifferNoise;
    public double SnifferCooldown => Has(Upgrade.FastSniffer) ? GameRules.FastSnifferCooldown : GameRules.SnifferCooldown;

    /// <summary>Шум взлома узла с учётом улучшений. Приманка шумит всегда одинаково.</summary>
    public double NoiseOf(Node node)
    {
        var noise = GameRules.HackNoise(node);
        return node.Type != NodeType.Honeypot && Has(Upgrade.QuietHands)
            ? Math.Max(1, noise - GameRules.QuietHandsBonus)
            : noise;
    }

    /// <summary>Скорость роста трассировки в секунду. Каждый взломанный прокси замедляет её.</summary>
    public double PassiveTraceRate
    {
        get
        {
            var proxies = captured.Count(id => Network.GetNode(id).Type == NodeType.Proxy);
            var multiplier = Math.Max(
                GameRules.MinPassiveMultiplier,
                1 - GameRules.ProxySlowdownStep * proxies);
            return GameRules.BasePassiveTracePerSecond * settings.TraceSpeed * multiplier;
        }
    }

    public IEnumerable<Node> CapturedNodes => Network.Nodes.Where(n => captured.Contains(n.Id));

    /// <summary>Узлы, которые можно взломать следующими (соседи взломанных).</summary>
    public IEnumerable<Node> ReachableNodes =>
        Status == SessionStatus.Playing
            ? Network.Nodes.Where(n => IsReachable(n.Id))
            : Enumerable.Empty<Node>();

    public bool IsCaptured(string nodeId) => captured.Contains(nodeId);

    public bool IsRevealed(string nodeId) => revealed.Contains(nodeId);

    /// <summary>Каким узел выглядит для игрока: приманка маскируется, пока её не раскрыли.</summary>
    public NodeType AppearanceOf(Node node) => revealed.Contains(node.Id) ? node.Type : node.Appearance;

    /// <summary>Шум, который игрок ожидает от взлома. У нераскрытой приманки он выглядит обычным.</summary>
    public double DisplayedNoise(Node node)
    {
        if (node.Type != NodeType.Honeypot || revealed.Contains(node.Id))
            return NoiseOf(node);

        var looksLike = GameRules.BaseHackNoise + GameRules.NoisePerSecurityLevel * node.SecurityLevel;
        return Has(Upgrade.QuietHands) ? Math.Max(1, looksLike - GameRules.QuietHandsBonus) : looksLike;
    }

    public bool CanHack(string nodeId) => Evaluate(nodeId) == HackResult.Started;

    public double ToolCooldown(ToolKind tool) => cooldowns.TryGetValue(tool, out var left) ? left : 0;

    public void Pause()
    {
        if (Status == SessionStatus.Playing)
            IsPaused = true;
    }

    public void Resume() => IsPaused = false;

    /// <summary>Подключение к узлу: шумит сразу, затем нужно решить головоломку.</summary>
    public HackResult StartHack(string nodeId)
    {
        var check = Evaluate(nodeId);
        if (check != HackResult.Started)
            return check;

        var node = Network.GetNode(nodeId);
        AddTrace(NoiseOf(node));
        if (Status == SessionStatus.Lost)
            return HackResult.Caught;

        if (node.Type == NodeType.Honeypot)
        {
            captured.Add(node.Id);
            revealed.Add(node.Id);
            Credits += node.Reward;
            TrapTriggered?.Invoke(node);
            return HackResult.TrapTriggered;
        }

        ActiveHack = new HackAttempt(node, PuzzleFactory.Create(random, node, Has(Upgrade.ExtraChannel)));
        HackStarted?.Invoke(node);
        return HackResult.Started;
    }

    public PuzzleResult SubmitGuess(string word)
    {
        var attempt = ActiveHack;
        if (attempt?.PasswordPuzzle is not { } puzzle || Status != SessionStatus.Playing || IsPaused)
            return PuzzleResult.NoActiveHack;

        var result = puzzle.Submit(word);
        if (result == GuessResult.NotAllowed)
            return PuzzleResult.NotAllowed;

        if (result == GuessResult.Solved)
        {
            ActiveHack = null;
            Capture(attempt.Node);
            return PuzzleResult.Solved;
        }

        var forgiven = settings.ForgiveFirstMistake && !forgivenessUsed;
        if (forgiven)
            forgivenessUsed = true;
        else
            AddTrace(GameRules.WrongGuessNoise);
        WrongGuess?.Invoke(forgiven);

        if (Status == SessionStatus.Lost)
            return PuzzleResult.Caught;

        if (result == GuessResult.OutOfAttempts)
        {
            ActiveHack = null;
            PuzzleFailed?.Invoke(attempt.Node);
            return PuzzleResult.Failed;
        }

        return PuzzleResult.Wrong;
    }

    /// <summary>Ход в мини-игре «порты»: переключает порт и двух соседей.</summary>
    public PuzzleResult PressPort(int index)
    {
        var attempt = ActiveHack;
        if (attempt?.PortPuzzle is not { } puzzle || Status != SessionStatus.Playing || IsPaused)
            return PuzzleResult.NoActiveHack;

        var result = puzzle.Press(index);
        if (result == GuessResult.NotAllowed)
            return PuzzleResult.NotAllowed;

        PortPressed?.Invoke(index);

        if (result == GuessResult.Solved)
        {
            ActiveHack = null;
            Capture(attempt.Node);
            return PuzzleResult.Solved;
        }

        if (result == GuessResult.OutOfAttempts)
        {
            ActiveHack = null;
            PuzzleFailed?.Invoke(attempt.Node);
            return PuzzleResult.Failed;
        }

        return PuzzleResult.Wrong;
    }

    /// <summary>Игрок отступил от взлома. Шум подключения уже заплачен и не возвращается.</summary>
    public void CancelHack()
    {
        var attempt = ActiveHack;
        if (attempt is null)
            return;

        ActiveHack = null;
        HackCancelled?.Invoke(attempt.Node);
    }

    public ToolResult UseTool(ToolKind tool)
    {
        if (Status != SessionStatus.Playing || IsPaused)
            return ToolResult.Unavailable;
        if (ToolCooldown(tool) > 0)
            return ToolResult.OnCooldown;

        switch (tool)
        {
            case ToolKind.SpoofIp:
                var before = trace.Value;
                trace.Reduce(SpoofReduction);
                cooldowns[tool] = GameRules.SpoofCooldown;
                TraceChanged?.Invoke();
                ToolUsed?.Invoke(tool, (int)Math.Round(before - trace.Value));
                break;

            case ToolKind.Sniffer:
                var traps = ReachableNodes.Where(n => n.Type == NodeType.Honeypot).ToList();
                var found = traps.Count(n => revealed.Add(n.Id));
                cooldowns[tool] = SnifferCooldown;
                AddTrace(SnifferNoise);
                ToolUsed?.Invoke(tool, found);
                break;
        }

        return ToolResult.Used;
    }

    public void Tick(double seconds)
    {
        if (seconds < 0)
            throw new ArgumentOutOfRangeException(nameof(seconds));
        if (Status != SessionStatus.Playing || IsPaused || seconds == 0)
            return;

        foreach (var tool in cooldowns.Keys.ToList())
            cooldowns[tool] = Math.Max(0, cooldowns[tool] - seconds);

        trace.Add(PassiveTraceRate * seconds);
        TraceChanged?.Invoke();

        if (trace.IsCaught)
            SetStatus(SessionStatus.Lost);
    }

    private bool IsReachable(string nodeId) =>
        Network.Contains(nodeId)
        && !captured.Contains(nodeId)
        && Network.GetNeighbors(nodeId).Any(n => captured.Contains(n.Id));

    private HackResult Evaluate(string nodeId)
    {
        if (Status != SessionStatus.Playing)
            return HackResult.SessionOver;
        if (IsPaused)
            return HackResult.Paused;
        if (ActiveHack != null)
            return HackResult.HackInProgress;
        if (!Network.Contains(nodeId))
            return HackResult.UnknownNode;
        if (captured.Contains(nodeId))
            return HackResult.AlreadyCaptured;

        return IsReachable(nodeId) ? HackResult.Started : HackResult.NotReachable;
    }

    private void Capture(Node node)
    {
        captured.Add(node.Id);
        Credits += node.Reward;
        NodeCaptured?.Invoke(node);

        if (node.Type == NodeType.Target && Status == SessionStatus.Playing)
            SetStatus(SessionStatus.Won);
    }

    private void AddTrace(double amount)
    {
        trace.Add(amount);
        TraceRaised?.Invoke(amount);
        TraceChanged?.Invoke();

        if (trace.IsCaught)
            SetStatus(SessionStatus.Lost);
    }

    private void SetStatus(SessionStatus status)
    {
        if (Status == status)
            return;

        Status = status;
        if (status != SessionStatus.Playing)
        {
            ActiveHack = null;
            IsPaused = false;
        }

        StatusChanged?.Invoke(status);
    }
}
