using System.Drawing.Drawing2D;
using System.Drawing.Text;
using Trace.Controllers;
using Trace.Model;

namespace Trace.App.Views;

/// <summary>
/// Рисует игру по состоянию модели и контроллера. Ничего не решает и ничего не меняет:
/// только читает состояние и выводит его на экран.
/// </summary>
public sealed class GameRenderer
{
    private static readonly Color Bg = Color.FromArgb(8, 11, 18);
    private static readonly Color Panel = Color.FromArgb(13, 18, 28);
    private static readonly Color Line = Color.FromArgb(31, 38, 56);
    private static readonly Color Cyan = Color.FromArgb(0, 229, 255);
    private static readonly Color Pink = Color.FromArgb(255, 46, 136);
    private static readonly Color Lime = Color.FromArgb(182, 255, 59);
    private static readonly Color Amber = Color.FromArgb(255, 179, 71);
    private static readonly Color Red = Color.FromArgb(255, 77, 77);
    private static readonly Color Dim = Color.FromArgb(118, 128, 148);
    private static readonly Color Ink = Color.FromArgb(201, 209, 217);

    private const float Margin = 12f;
    private const float NodeRadius = 18f;
    private const float HitRadius = 30f;
    private const string JunkChars = "#%&$*@!?/\\|{}[]<>~^+=-:;";

    private static readonly StringFormat Centered = new()
    {
        Alignment = StringAlignment.Center,
        LineAlignment = StringAlignment.Center
    };

    private static readonly StringFormat CenteredTop = new() { Alignment = StringAlignment.Center };
    private static readonly StringFormat Far = new() { Alignment = StringAlignment.Far };

    private readonly GameController controller;
    private readonly Effects effects;
    private readonly JournalLog journal;
    private readonly Dictionary<int, SolidBrush> brushes = new();
    private readonly Dictionary<(int, int), Pen> pens = new();
    private readonly Dictionary<string, (string Prefix, string Suffix)> junk = new();
    private readonly List<(PointF Center, string Id)> nodeHits = new();
    private readonly List<(RectangleF Rect, int Index)> rowHits = new();

    private readonly Font small = new("Consolas", 10f);
    private readonly Font body = new("Consolas", 11f);
    private readonly Font normal = new("Consolas", 12f);
    private readonly Font bold = new("Consolas", 12f, FontStyle.Bold);
    private readonly Font large = new("Consolas", 22f, FontStyle.Bold);
    private readonly Font huge = new("Consolas", 54f, FontStyle.Bold);

    public GameRenderer(GameController controller, Effects effects, JournalLog journal)
    {
        this.controller = controller;
        this.effects = effects;
        this.journal = journal;
    }

    /// <summary>Узел под точкой экрана (для мыши) по данным последней отрисовки.</summary>
    public string? NodeAt(Point point)
    {
        foreach (var (center, id) in nodeHits)
        {
            var dx = point.X - center.X;
            var dy = point.Y - center.Y;
            if (dx * dx + dy * dy <= HitRadius * HitRadius)
                return id;
        }

        return null;
    }

    public int PuzzleRowAt(Point point)
    {
        foreach (var (rect, index) in rowHits)
            if (rect.Contains(point))
                return index;
        return -1;
    }

    public void Draw(Graphics g, Size size)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.Clear(Bg);
        nodeHits.Clear();
        rowHits.Clear();

        var w = size.Width;
        var h = size.Height;
        var screen = controller.Screen;
        var showGame = screen is GameScreen.Playing or GameScreen.Paused or GameScreen.Won or GameScreen.Lost;

        if (showGame)
        {
            var state = g.Save();
            var shake = effects.ShakeOffset();
            g.TranslateTransform(shake.X, shake.Y);
            DrawGame(g, w, h);
            g.Restore(state);
        }
        else
        {
            DrawRain(g, w, h);
        }

        switch (screen)
        {
            case GameScreen.Title:
                DrawTitle(g, w, h);
                break;
            case GameScreen.Intro:
                DrawIntro(g, w, h);
                break;
            case GameScreen.Help:
                DrawHelp(g, w, h);
                break;
            case GameScreen.Paused:
                Shade(g, w, h, 170);
                DrawMenuPanel(g, w, h, "ПАУЗА", Cyan, null, 330);
                break;
            case GameScreen.Won:
                Shade(g, w, h, 170);
                DrawEnd(g, w, h, true);
                break;
            case GameScreen.Lost:
                Shade(g, w, h, 170);
                DrawEnd(g, w, h, false);
                break;
            case GameScreen.MissionSelect:
                DrawMissionSelect(g, w, h);
                break;
            case GameScreen.Shop:
                DrawShop(g, w, h);
                break;
            case GameScreen.Playing when controller.Session.ActiveHack != null:
                Shade(g, w, h, 110);
                var attempt = controller.Session.ActiveHack!;
                if (attempt.PortPuzzle != null)
                    DrawPortPuzzle(g, w, h, attempt);
                else
                    DrawPuzzle(g, w, h, attempt);
                break;
        }

        DrawPostEffects(g, w, h, showGame);
    }

    // ---------- Игровой экран ----------

    private void DrawGame(Graphics g, int w, int h)
    {
        var mapWidth = (w - 3 * Margin) * 0.62f;
        var map = new RectangleF(Margin, 60, mapWidth, h - 60 - 40);
        var sideX = Margin + mapWidth + Margin;
        var sideWidth = w - sideX - Margin;

        DrawHud(g, new RectangleF(Margin, 8, w - 2 * Margin, 44));
        DrawMap(g, map);
        DrawNodeInfo(g, new RectangleF(sideX, 60, sideWidth, 150));
        DrawTools(g, new RectangleF(sideX, 218, sideWidth, 104));
        DrawJournal(g, new RectangleF(sideX, 330, sideWidth, h - 330 - 40));

        Text(g, Texts.Footer(controller), small, Dim, Margin, h - 28);
    }

    private void DrawHud(Graphics g, RectangleF r)
    {
        var session = controller.Session;
        Frame(g, r);
        Text(g, $"{Texts.GameTitle} :: миссия {controller.MissionIndex + 1}, {controller.Mission.Title}", bold, Cyan, r.X + 10, r.Y + 12);

        var right = r.Right - 10;
        var trace = session.TraceValue;
        Text(g, $"{trace:0}%", bold, trace >= 70 ? Red : Pink, right - 48, r.Y + 12);

        const float segmentWidth = 14f;
        const float gap = 3f;
        var barLeft = right - 48 - 8 - 10 * (segmentWidth + gap);
        var filled = (int)Math.Ceiling(trace / 10.0);
        var blink = trace >= 80 && (int)(effects.Time * 4) % 2 == 0;
        for (var i = 0; i < 10; i++)
        {
            var color = i < filled ? (trace >= 70 ? Red : Pink) : Line;
            if (blink && i < filled)
                color = Alpha(color, 120);
            g.FillRectangle(Fill(color), barLeft + i * (segmentWidth + gap), r.Y + 14, segmentWidth, 16);
        }

        Text(g, "Трассировка", normal, Dim, barLeft - 112, r.Y + 12);
        Text(g, $"{session.Credits} кр.", normal, Lime, barLeft - 112 - 100, r.Y + 12);
    }

    private void DrawMap(Graphics g, RectangleF map)
    {
        var session = controller.Session;
        var network = session.Network;
        Frame(g, map);

        var inner = RectangleF.Inflate(map, -52, -44);
        var positions = new Dictionary<string, PointF>();
        for (var i = 0; i < network.Nodes.Count; i++)
        {
            var node = network.Nodes[i];
            var p = MapLayout.Position(controller.Mission, node);
            positions[node.Id] = new PointF(inner.X + p.X * inner.Width, inner.Y + p.Y * inner.Height);
        }

        var reachable = session.ReachableNodes.Select(n => n.Id).ToHashSet();

        foreach (var (first, second) in network.Links)
        {
            var a = positions[first.Id];
            var b = positions[second.Id];
            var linked = session.IsCaptured(first.Id) && session.IsCaptured(second.Id);
            var open = (session.IsCaptured(first.Id) && reachable.Contains(second.Id))
                       || (session.IsCaptured(second.Id) && reachable.Contains(first.Id));
            g.DrawLine(linked ? Stroke(Cyan, 2.2f) : Stroke(open ? Dim : Line, 1.5f), a, b);

            if (linked)
                DrawPackets(g, a, b, session.TraceValue);
        }

        foreach (var (nodeId, age) in effects.Rings)
        {
            if (!positions.TryGetValue(nodeId, out var center))
                continue;
            var radius = NodeRadius + (float)(age * 70);
            var alpha = (int)(220 * (1 - age / 0.8));
            g.DrawEllipse(Stroke(Alpha(Lime, Math.Clamp(alpha, 0, 255)), 3f),
                center.X - radius, center.Y - radius, radius * 2, radius * 2);
        }

        foreach (var node in network.Nodes)
        {
            var position = positions[node.Id];
            nodeHits.Add((position, node.Id));
            DrawNode(g, node, position, reachable.Contains(node.Id));
        }
    }

    private void DrawPackets(Graphics g, PointF a, PointF b, double trace)
    {
        var phase = (a.X * 0.013 + a.Y * 0.007) % 1.0;
        var t = (effects.Time * 0.45 + phase) % 1.0;
        DrawDot(g, a, b, t, Cyan);

        if (trace > 8)
        {
            var speed = 0.25 + trace / 100.0 * 0.6;
            DrawDot(g, a, b, 1 - (effects.Time * speed + phase) % 1.0, Pink);
        }
    }

    private void DrawDot(Graphics g, PointF a, PointF b, double t, Color color)
    {
        var x = a.X + (b.X - a.X) * (float)t;
        var y = a.Y + (b.Y - a.Y) * (float)t;
        g.FillEllipse(Fill(color), x - 3.5f, y - 3.5f, 7, 7);
    }

    private void DrawNode(Graphics g, Node node, PointF p, bool reachable)
    {
        var session = controller.Session;
        var captured = session.IsCaptured(node.Id);
        var appearance = session.AppearanceOf(node);
        var selected = reachable && controller.SelectedNodeId == node.Id && controller.Session.ActiveHack == null;

        var baseColor = appearance switch
        {
            NodeType.Entry => Cyan,
            NodeType.Proxy => Lime,
            NodeType.Firewall => Amber,
            NodeType.Ids => Pink,
            NodeType.Honeypot => Red,
            NodeType.Target => Red,
            _ => Ink
        };
        var color = captured && appearance != NodeType.Entry ? Lime : reachable || appearance == NodeType.Entry ? baseColor : Dim;
        var outline = Stroke(color, reachable || captured ? 2.4f : 1.5f);
        var fill = Fill(Panel);
        var r = NodeRadius;

        switch (appearance)
        {
            case NodeType.Entry:
                var hex = new PointF[6];
                for (var i = 0; i < 6; i++)
                {
                    var angle = Math.PI / 3 * i + Math.PI / 6;
                    hex[i] = new PointF(p.X + (r + 2) * (float)Math.Cos(angle), p.Y + (r + 2) * (float)Math.Sin(angle));
                }

                g.FillPolygon(fill, hex);
                g.DrawPolygon(outline, hex);
                break;
            case NodeType.Firewall:
                g.FillRectangle(fill, p.X - r, p.Y - r, r * 2, r * 2);
                g.DrawRectangle(outline, p.X - r, p.Y - r, r * 2, r * 2);
                g.DrawLine(outline, p.X - 8, p.Y - 8, p.X + 8, p.Y + 8);
                g.DrawLine(outline, p.X + 8, p.Y - 8, p.X - 8, p.Y + 8);
                break;
            case NodeType.Ids:
                g.FillEllipse(fill, p.X - r, p.Y - r, r * 2, r * 2);
                g.DrawEllipse(outline, p.X - r, p.Y - r, r * 2, r * 2);
                g.DrawEllipse(outline, p.X - 10, p.Y - 5, 20, 10);
                g.FillEllipse(Fill(color), p.X - 3, p.Y - 3, 6, 6);
                break;
            case NodeType.Honeypot:
                g.FillRectangle(fill, p.X - r, p.Y - r, r * 2, r * 2);
                using (var dashed = new Pen(color, 2f) { DashStyle = DashStyle.Dash })
                    g.DrawRectangle(dashed, p.X - r, p.Y - r, r * 2, r * 2);
                g.DrawString("!", bold, Fill(color), new RectangleF(p.X - r, p.Y - r, r * 2, r * 2), Centered);
                break;
            case NodeType.Target:
                var diamond = new[]
                {
                    new PointF(p.X, p.Y - r - 6), new PointF(p.X + r + 6, p.Y),
                    new PointF(p.X, p.Y + r + 6), new PointF(p.X - r - 6, p.Y)
                };
                g.FillPolygon(fill, diamond);
                g.DrawPolygon(outline, diamond);
                break;
            default:
                g.FillEllipse(fill, p.X - r, p.Y - r, r * 2, r * 2);
                g.DrawEllipse(outline, p.X - r, p.Y - r, r * 2, r * 2);
                break;
        }

        if (captured && appearance != NodeType.Entry)
            g.FillEllipse(Fill(Lime), p.X - 4, p.Y - 4, 8, 8);
        if (!captured && !reachable && appearance != NodeType.Entry)
            g.DrawString("?", small, Fill(Dim), new RectangleF(p.X - 10, p.Y - 10, 20, 20), Centered);

        if (selected)
        {
            using var frame = new Pen(Cyan, 1.5f) { DashStyle = DashStyle.Dash };
            var half = r + 7 + (float)Math.Sin(effects.Time * 6) * 1.5f;
            g.DrawRectangle(frame, p.X - half, p.Y - half, half * 2, half * 2);
        }

        var labelColor = captured ? Lime : reachable ? Ink : Dim;
        g.DrawString(node.Title, small, Fill(labelColor), new RectangleF(p.X - 52, p.Y + r + 13, 104, 36), CenteredTop);
    }

    private void DrawNodeInfo(Graphics g, RectangleF r)
    {
        DrawPanel(g, r, "Выбранный узел");
        var session = controller.Session;
        var node = controller.SelectedNodeId != null && session.Network.Contains(controller.SelectedNodeId)
            ? session.Network.GetNode(controller.SelectedNodeId)
            : null;

        if (node == null || !session.ReachableNodes.Any(n => n.Id == node.Id))
        {
            Wrapped(g, "Нет доступных узлов.", small, Dim, new RectangleF(r.X + 10, r.Y + 34, r.Width - 20, 60));
            return;
        }

        var appearance = session.AppearanceOf(node);
        var noise = session.DisplayedNoise(node);
        var y = r.Y + 32;
        Text(g, node.Title, bold, Cyan, r.X + 10, y);
        Text(g, Texts.TypeName(appearance), small, Dim, r.X + 10, y + 22);
        Text(g, "Защита", small, Ink, r.X + 10, y + 44);
        for (var i = 0; i < GameRules.MaxSecurityLevel; i++)
            g.FillRectangle(Fill(i < node.SecurityLevel ? Amber : Line), r.X + 90 + i * 14, y + 46, 11, 11);

        var noiseColor = session.IsRevealed(node.Id) && node.Type == NodeType.Honeypot ? Red : Pink;
        Text(g, $"Шум взлома: +{noise:0}%", small, noiseColor, r.X + 10, y + 64);
        Text(g, $"Награда: {node.Reward} кр.", small, Lime, r.X + 10, y + 82);
    }

    private void DrawTools(Graphics g, RectangleF r)
    {
        DrawPanel(g, r, "Инструменты");
        var tools = new[] { ToolKind.SpoofIp, ToolKind.Sniffer };
        for (var i = 0; i < tools.Length; i++)
        {
            var tool = tools[i];
            var y = r.Y + 30 + i * 36;
            var cooldown = controller.Session.ToolCooldown(tool);
            var ready = cooldown <= 0;
            Text(g, $"[{i + 1}] {Texts.ToolName(tool)}", normal, ready ? Cyan : Dim, r.X + 10, y);
            var status = ready ? "готово" : $"{Math.Ceiling(cooldown):0} с";
            g.DrawString(status, small, Fill(ready ? Lime : Amber),
                new RectangleF(r.X + 10, y + 2, r.Width - 20, 18), Far);
            Text(g, Texts.ToolDescription(tool, controller.Session), small, Dim, r.X + 28, y + 18);
        }
    }

    private void DrawJournal(Graphics g, RectangleF r)
    {
        DrawPanel(g, r, "Журнал");
        var width = r.Width - 20;
        var y = r.Bottom - 8;
        for (var i = journal.Lines.Count - 1; i >= 0; i--)
        {
            var (text, kind) = journal.Lines[i];
            var height = g.MeasureString(text, small, (int)width).Height;
            y -= height + 2;
            if (y < r.Y + 28)
                break;

            var color = kind switch
            {
                JournalKind.Good => Lime,
                JournalKind.Warn => Amber,
                JournalKind.Bad => Red,
                _ => Ink
            };
            g.DrawString(text, small, Fill(color), new RectangleF(r.X + 10, y, width, height + 2));
        }
    }

    // ---------- Подбор пароля ----------

    private void DrawPuzzle(Graphics g, int w, int h, HackAttempt attempt)
    {
        var puzzle = attempt.PasswordPuzzle!;
        var panel = new RectangleF(w / 2f - 330, h / 2f - 215, 660, 430);
        PanelBox(g, panel, Cyan);

        Text(g, $"Подбор пароля: {attempt.Node.Title}", large, Cyan, panel.X + 24, panel.Y + 16);
        Wrapped(g, "Выбери слово. Число рядом с попыткой показывает, сколько букв стоит на своём месте в пароле.",
            small, Dim, new RectangleF(panel.X + 24, panel.Y + 56, panel.Width - 48, 36));

        var rowHeight = 32f;
        var listTop = panel.Y + 104;
        var listWidth = 400f;
        for (var i = 0; i < puzzle.Words.Count; i++)
        {
            var word = puzzle.Words[i];
            var rect = new RectangleF(panel.X + 20, listTop + i * rowHeight, listWidth, rowHeight - 4);
            rowHits.Add((rect, i));

            var guess = puzzle.Guesses.FirstOrDefault(x => x.Word == word);
            var used = guess != null;
            var isCursor = i == controller.PuzzleCursor;
            if (isCursor)
            {
                g.FillRectangle(Fill(Alpha(Cyan, 40)), rect);
                g.DrawRectangle(Stroke(Cyan, 1.5f), rect.X, rect.Y, rect.Width, rect.Height);
            }

            var (prefix, suffix) = JunkFor(word);
            var textY = rect.Y + 5;
            var x = rect.X + 8;
            Text(g, $"0x{0xF400 + i * 12:X4}", normal, Dim, x, textY);
            x += 80;
            Text(g, prefix, normal, Dim, x, textY);
            x += Measure(g, prefix, normal);
            Text(g, word, bold, used ? Dim : (isCursor ? Cyan : Ink), x, textY);
            x += Measure(g, word, bold);
            Text(g, suffix, normal, Dim, x, textY);
            if (used)
                g.DrawString($"{guess!.Likeness}/{word.Length}", bold, Fill(Amber),
                    new RectangleF(rect.Right - 60, textY, 56, 22), Far);
        }

        var sideX = panel.X + 450;
        Text(g, "Попытки", normal, Dim, sideX, listTop);
        var totalAttempts = GameRules.PuzzleAttempts + (controller.Session.Has(Upgrade.ExtraChannel) ? GameRules.ExtraPuzzleAttempts : 0);
        for (var i = 0; i < totalAttempts; i++)
            g.FillRectangle(Fill(i < puzzle.AttemptsLeft ? Pink : Line), sideX + i * 26, listTop + 26, 20, 20);

        Text(g, "Ошибка", normal, Dim, sideX, listTop + 70);
        Text(g, $"шум +{GameRules.WrongGuessNoise:0}%", normal, Pink, sideX, listTop + 94);

        Wrapped(g, "Ищи слово, чьи буквы совпадают с уже проверенными.", small, Dim,
            new RectangleF(sideX, listTop + 140, panel.Right - sideX - 20, 70));

        Text(g, "[Enter] ввести   [Backspace] отступить   [Esc] пауза", small, Dim, panel.X + 24, panel.Bottom - 30);
    }

    private (string Prefix, string Suffix) JunkFor(string word)
    {
        if (junk.TryGetValue(word, out var cached))
            return cached;

        var seed = 17;
        foreach (var c in word)
            seed = seed * 31 + c;
        var random = new Random(seed);
        string Make() => new(Enumerable.Range(0, 3).Select(_ => JunkChars[random.Next(JunkChars.Length)]).ToArray());

        var result = (Make(), Make());
        junk[word] = result;
        return result;
    }

    private void DrawPortPuzzle(Graphics g, int w, int h, HackAttempt attempt)
    {
        var puzzle = attempt.PortPuzzle!;
        var panel = new RectangleF(w / 2f - 330, h / 2f - 190, 660, 380);
        PanelBox(g, panel, Cyan);

        Text(g, $"Порты: {attempt.Node.Title}", large, Cyan, panel.X + 24, panel.Y + 16);
        Wrapped(g, "Нажатие переключает выбранный порт и двух его соседей. Закрой все порты, пока не кончились ходы.",
            small, Dim, new RectangleF(panel.X + 24, panel.Y + 56, panel.Width - 48, 36));

        const float boxWidth = 84f;
        const float gap = 14f;
        var count = puzzle.PortCount;
        var left = panel.X + (panel.Width - (count * boxWidth + (count - 1) * gap)) / 2;
        var top = panel.Y + 120;

        for (var i = 0; i < count; i++)
        {
            var rect = new RectangleF(left + i * (boxWidth + gap), top, boxWidth, 110);
            rowHits.Add((rect, i));

            var isOpen = puzzle.IsOpen(i);
            var color = isOpen ? Red : Lime;
            var affected = Math.Abs(i - controller.PuzzleCursor) <= 1;
            g.FillRectangle(Fill(affected ? Alpha(Cyan, 30) : Panel), rect);
            g.DrawRectangle(Stroke(i == controller.PuzzleCursor ? Cyan : color, i == controller.PuzzleCursor ? 2.6f : 1.5f),
                rect.X, rect.Y, rect.Width, rect.Height);

            g.DrawString($"порт {i + 1}", small, Fill(Dim), new RectangleF(rect.X, rect.Y + 8, rect.Width, 18), CenteredTop);
            g.FillEllipse(Fill(color), rect.X + rect.Width / 2 - 12, rect.Y + 36, 24, 24);
            g.DrawString(isOpen ? "ОТКРЫТ" : "ЗАКРЫТ", small, Fill(color),
                new RectangleF(rect.X, rect.Y + 72, rect.Width, 22), CenteredTop);
        }

        Text(g, $"Ходов осталось: {puzzle.MovesLeft}", bold, puzzle.MovesLeft <= 2 ? Red : Pink, panel.X + 24, top + 140);
        Wrapped(g, "Подсвечены порты, которые переключатся от нажатия.", small, Dim,
            new RectangleF(panel.X + 24, top + 168, panel.Width - 48, 24));
        Text(g, "[Стрелки] выбор порта   [Enter] нажать   [Backspace] отступить   [Esc] пауза", small, Dim,
            panel.X + 24, panel.Bottom - 30);
    }

    private void DrawMissionSelect(Graphics g, int w, int h)
    {
        var panel = new RectangleF(w / 2f - 340, h / 2f - 220, 680, 440);
        PanelBox(g, panel, Cyan);
        Text(g, "ВЫБОР МИССИИ", large, Cyan, panel.X + 28, panel.Y + 18);

        for (var i = 0; i < controller.Campaign.Missions.Count; i++)
        {
            var mission = controller.Campaign.Missions[i];
            var unlocked = controller.Campaign.IsUnlocked(controller.Profile, i);
            var selected = i == controller.MenuIndex;
            var rect = new RectangleF(panel.X + 28, panel.Y + 80 + i * 84, panel.Width - 56, 72);

            if (selected)
            {
                g.FillRectangle(Fill(Alpha(Cyan, 40)), rect);
                g.DrawRectangle(Stroke(Cyan, 1.5f), rect.X, rect.Y, rect.Width, rect.Height);
            }

            Text(g, $"{i + 1}. {mission.Title}", bold, unlocked ? (selected ? Cyan : Ink) : Dim, rect.X + 14, rect.Y + 10);
            var state = !unlocked ? "откроется после предыдущей миссии"
                : controller.Profile.IsCompleted(mission.Id) ? "пройдена" : "новая миссия";
            Text(g, state, small, Dim, rect.X + 14, rect.Y + 40);

            for (var star = 0; star < 3; star++)
            {
                var circle = new RectangleF(rect.Right - 110 + star * 32, rect.Y + 22, 22, 22);
                if (star < controller.Profile.StarsFor(mission.Id))
                    g.FillEllipse(Fill(Amber), circle);
                else
                    g.DrawEllipse(Stroke(Dim, 1.5f), circle);
            }
        }

        Text(g, "[Стрелки] выбор   [Enter] начать   [Esc] назад", small, Dim, panel.X + 28, panel.Bottom - 32);
    }

    private void DrawShop(Graphics g, int w, int h)
    {
        var panel = new RectangleF(w / 2f - 380, 40, 760, h - 80);
        PanelBox(g, panel, Amber);
        Text(g, "МАГАЗИН", large, Amber, panel.X + 28, panel.Y + 16);
        g.DrawString($"Кредиты: {controller.Profile.Credits} кр.", bold, Fill(Lime),
            new RectangleF(panel.X, panel.Y + 22, panel.Width - 28, 26), Far);

        var items = UpgradeCatalog.All;
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var owned = controller.Profile.Owns(item.Upgrade);
            var affordable = controller.Profile.Credits >= item.Cost;
            var selected = i == controller.MenuIndex;
            var rect = new RectangleF(panel.X + 24, panel.Y + 72 + i * 72, panel.Width - 48, 64);

            if (selected)
            {
                g.FillRectangle(Fill(Alpha(Amber, 35)), rect);
                g.DrawRectangle(Stroke(Amber, 1.5f), rect.X, rect.Y, rect.Width, rect.Height);
            }

            Text(g, item.Title, bold, selected ? Amber : Ink, rect.X + 14, rect.Y + 8);
            Wrapped(g, item.Description, small, Dim, new RectangleF(rect.X + 14, rect.Y + 34, rect.Width - 190, 26));
            g.DrawString(owned ? "куплено" : $"{item.Cost} кр.", bold,
                Fill(owned ? Lime : affordable ? Lime : Red),
                new RectangleF(rect.X, rect.Y + 8, rect.Width - 14, 24), Far);
        }

        var notice = controller.LastPurchase switch
        {
            PurchaseResult.Bought => ("Куплено.", Lime),
            PurchaseResult.NotEnoughCredits => ("Не хватает кредитов.", Red),
            PurchaseResult.AlreadyOwned => ("Уже куплено.", Dim),
            _ => ("Кредиты выдаются за первое прохождение миссии.", Dim)
        };
        Text(g, notice.Item1, normal, notice.Item2, panel.X + 28, panel.Y + 72 + items.Count * 72 + 6);
        Text(g, "[Стрелки] выбор   [Enter] купить   [Esc] назад", small, Dim, panel.X + 28, panel.Bottom - 32);
    }

    // ---------- Экраны ----------

    private void DrawTitle(Graphics g, int w, int h)
    {
        g.DrawString(Texts.GameTitle, huge, Fill(Cyan), new RectangleF(0, h * 0.12f, w, 100), CenteredTop);
        g.DrawString("симулятор взлома", normal, Fill(Dim), new RectangleF(0, h * 0.12f + 100, w, 26), CenteredTop);
        DrawMenuPanel(g, w, h, null, Cyan, null, 320, h * 0.40f);
        g.DrawString("Игра одиночная. Всё управляется с клавиатуры, мышь не нужна.", small, Fill(Dim),
            new RectangleF(0, h - 44, w, 20), CenteredTop);
    }

    private void DrawIntro(Graphics g, int w, int h)
    {
        var panel = new RectangleF(w / 2f - 380, h / 2f - 200, 760, 400);
        PanelBox(g, panel, Cyan);
        Text(g, $"МИССИЯ {controller.MissionIndex + 1} :: {controller.Mission.Title}", large, Cyan, panel.X + 28, panel.Y + 22);

        var shown = (int)(controller.ScreenSeconds * 45);
        var y = panel.Y + 88;
        foreach (var line in controller.Mission.Briefing)
        {
            if (shown <= 0)
                break;

            var text = line.Length <= shown ? line : line.Substring(0, shown);
            shown -= line.Length;
            var rect = new RectangleF(panel.X + 28, y, panel.Width - 56, 60);
            var height = g.MeasureString(line, normal, (int)rect.Width).Height;
            g.DrawString(text, normal, Fill(Ink), rect);
            y += height + 12;
        }

        var done = shown > 0;
        var blink = (int)(effects.Time * 2) % 2 == 0;
        var hint = done && blink ? "[Enter] дальше   [Esc] пропустить" : "[Esc] пропустить";
        Text(g, hint, small, Dim, panel.X + 28, panel.Bottom - 34);
    }

    private void DrawHelp(Graphics g, int w, int h)
    {
        var panel = new RectangleF(w / 2f - 400, 20, 800, h - 40);
        PanelBox(g, panel, Cyan);
        Text(g, "КАК ИГРАТЬ", large, Cyan, panel.X + 28, panel.Y + 16);

        var y = panel.Y + 64;
        foreach (var (text, header) in Texts.HelpLines)
        {
            if (header)
            {
                y += 4;
                Text(g, text, bold, Lime, panel.X + 28, y);
                y += 22;
            }
            else
            {
                var rect = new RectangleF(panel.X + 28, y, panel.Width - 56, 40);
                var height = g.MeasureString(text, body, (int)rect.Width).Height;
                g.DrawString(text, body, Fill(Ink), rect);
                y += height + 4;
            }
        }

        Text(g, "[Enter] или [Esc] закрыть", small, Dim, panel.X + 28, panel.Bottom - 32);
    }

    private void DrawEnd(Graphics g, int w, int h, bool won)
    {
        var session = controller.Session;
        var color = won ? Lime : Red;
        var panel = new RectangleF(w / 2f - 320, h / 2f - 250, 640, 500);
        PanelBox(g, panel, color);

        g.DrawString(won ? "МИССИЯ ВЫПОЛНЕНА" : "ТЕБЯ ВЫЧИСЛИЛИ", large, Fill(color),
            new RectangleF(panel.X, panel.Y + 24, panel.Width, 40), CenteredTop);
        Wrapped(g, won ? controller.Mission.VictoryText : controller.Mission.DefeatText, normal, Ink,
            new RectangleF(panel.X + 40, panel.Y + 80, panel.Width - 80, 60), centered: true);

        if (won)
        {
            g.DrawString($"Трассировка: {session.TraceValue:0}%     {(controller.LastReward > 0 ? $"Награда: {controller.LastReward} кр." : "Награда уже получена")}", normal, Fill(Ink),
                new RectangleF(panel.X, panel.Y + 150, panel.Width, 24), CenteredTop);
            for (var i = 0; i < 3; i++)
            {
                var cx = panel.X + panel.Width / 2 + (i - 1) * 44;
                var rect = new RectangleF(cx - 14, panel.Y + 186, 28, 28);
                if (i < session.Stars)
                    g.FillEllipse(Fill(Amber), rect);
                else
                    g.DrawEllipse(Stroke(Dim, 2f), rect);
            }

            g.DrawString("Чем тише взлом, тем выше оценка.", small, Fill(Dim),
                new RectangleF(panel.X, panel.Y + 222, panel.Width, 20), CenteredTop);
        }

        DrawMenuItems(g, panel.X + panel.Width / 2, panel.Y + (won ? 262 : 200));
    }

    private void DrawMenuPanel(Graphics g, int w, int h, string? title, Color color, string? subtitle, float width, float? top = null)
    {
        var items = controller.Menu.Count;
        var height = (title != null ? 90 : 30) + items * 44 + 30;
        var panel = new RectangleF(w / 2f - width / 2, top ?? h / 2f - height / 2, width, height);
        PanelBox(g, panel, color);
        if (title != null)
            g.DrawString(title, large, Fill(color), new RectangleF(panel.X, panel.Y + 20, panel.Width, 40), CenteredTop);

        DrawMenuItems(g, panel.X + panel.Width / 2, panel.Y + (title != null ? 80 : 26));
        if (subtitle != null)
            g.DrawString(subtitle, small, Fill(Dim), new RectangleF(panel.X, panel.Bottom - 26, panel.Width, 20), CenteredTop);
    }

    private void DrawMenuItems(Graphics g, float centerX, float top)
    {
        var menu = controller.Menu;
        for (var i = 0; i < menu.Count; i++)
        {
            var selected = i == controller.MenuIndex;
            var rect = new RectangleF(centerX - 140, top + i * 44, 280, 36);
            if (selected)
            {
                g.FillRectangle(Fill(Alpha(Cyan, 40)), rect);
                g.DrawRectangle(Stroke(Cyan, 1.5f), rect.X, rect.Y, rect.Width, rect.Height);
            }

            var label = Texts.MenuLabel(menu[i], controller.Screen);
            g.DrawString(selected ? $"> {label}" : label, selected ? bold : normal,
                Fill(selected ? Cyan : Ink), rect, Centered);
        }
    }

    // ---------- Фон и эффекты ----------

    private void DrawRain(Graphics g, int w, int h)
    {
        const int columns = 36;
        for (var c = 0; c < columns; c++)
        {
            var x = (c + 0.5f) * w / columns;
            var speed = 40 + c * 37 % 70;
            var head = (effects.Time * speed + c * 97) % (h + 200) - 100;
            for (var k = 0; k < 9; k++)
            {
                var alpha = Math.Max(0, 70 - k * 8);
                var glyph = ((c * 31 + k * 17 + (int)(effects.Time * 3 + k)) % 2 == 0) ? "0" : "1";
                g.DrawString(glyph, small, Fill(Alpha(Cyan, alpha)), x, (float)head - k * 16);
            }
        }
    }

    private void DrawPostEffects(Graphics g, int w, int h, bool showGame)
    {
        var trace = controller.Session.TraceValue;
        var danger = showGame && controller.Screen == GameScreen.Playing && trace > 70 ? (trace - 70) / 30 : 0;

        if (danger > 0)
        {
            var alpha = (int)(40 + 90 * danger);
            g.DrawRectangle(Stroke(Alpha(Red, alpha), 8f), 4, 4, w - 8, h - 8);

            if (effects.Random.NextDouble() < danger * 0.5)
            {
                for (var i = 0; i < 2; i++)
                {
                    var y = effects.Random.Next(h);
                    var x = effects.Random.Next(w / 2);
                    g.FillRectangle(Fill(Alpha(i == 0 ? Pink : Cyan, 80)), x, y, w / 2, effects.Random.Next(2, 7));
                }
            }
        }

        if (effects.Flash > 0.01)
        {
            g.FillRectangle(Fill(Alpha(Red, (int)(effects.Flash * 45))), 0, 0, w, h);
            g.DrawRectangle(Stroke(Alpha(Red, (int)(effects.Flash * 200)), 10f), 5, 5, w - 10, h - 10);
        }

        var scan = Stroke(Alpha(Color.Black, 38), 1f);
        for (var y = 0; y < h; y += 3)
            g.DrawLine(scan, 0, y, w, y);
    }

    private static void Shade(Graphics g, int w, int h, int alpha)
    {
        using var brush = new SolidBrush(Color.FromArgb(alpha, 4, 6, 10));
        g.FillRectangle(brush, 0, 0, w, h);
    }

    // ---------- Рисование-помощники ----------

    private void Frame(Graphics g, RectangleF r)
    {
        g.FillRectangle(Fill(Panel), r);
        g.DrawRectangle(Stroke(Line, 1f), r.X, r.Y, r.Width, r.Height);
    }

    private void DrawPanel(Graphics g, RectangleF r, string title)
    {
        Frame(g, r);
        Text(g, title, small, Dim, r.X + 10, r.Y + 8);
    }

    private void PanelBox(Graphics g, RectangleF r, Color border)
    {
        g.FillRectangle(Fill(Color.FromArgb(250, Panel)), r);
        g.DrawRectangle(Stroke(border, 2f), r.X, r.Y, r.Width, r.Height);
    }

    private void Text(Graphics g, string text, Font font, Color color, float x, float y) =>
        g.DrawString(text, font, Fill(color), x, y);

    private void Wrapped(Graphics g, string text, Font font, Color color, RectangleF rect, bool centered = false) =>
        g.DrawString(text, font, Fill(color), rect, centered ? CenteredTop : StringFormat.GenericDefault);

    private static float Measure(Graphics g, string text, Font font) =>
        g.MeasureString(text, font, PointF.Empty, StringFormat.GenericTypographic).Width;

    private static Color Alpha(Color color, int alpha) => Color.FromArgb(Math.Clamp(alpha, 0, 255), color);

    private Brush Fill(Color color)
    {
        var key = color.ToArgb();
        if (!brushes.TryGetValue(key, out var brush))
        {
            brush = new SolidBrush(color);
            brushes[key] = brush;
        }

        return brush;
    }

    private Pen Stroke(Color color, float width)
    {
        var key = (color.ToArgb(), (int)(width * 10));
        if (!pens.TryGetValue(key, out var pen))
        {
            pen = new Pen(color, width);
            pens[key] = pen;
        }

        return pen;
    }
}
