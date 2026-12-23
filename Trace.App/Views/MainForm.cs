using System.Diagnostics;
using Trace.Controllers;
using Trace.Model;

namespace Trace.App.Views;

/// <summary>
/// Окно игры. Здесь только таймер, перевод клавиш и мыши в вызовы контроллера
/// и реакция на его сигналы (звук, эффекты, журнал). Правил игры в форме нет.
/// </summary>
public sealed class MainForm : Form
{
    private const int FrameMs = 33;

    private readonly GameController controller;
    private readonly Effects effects = new();
    private readonly JournalLog journal = new();
    private readonly SoundEffects sounds = new();
    private readonly GameRenderer renderer;
    private readonly System.Windows.Forms.Timer timer = new() { Interval = FrameMs };
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private double lastFrame;
    private readonly string settingsPath;
    private readonly AudioSettings audioSettings;

    public MainForm(GameController controller, string settingsPath)
    {
        this.controller = controller;
        this.settingsPath = settingsPath;
        audioSettings = AudioSettings.Load(settingsPath);
        sounds.SetVolume(audioSettings.Volume);
        renderer = new GameRenderer(controller, effects, journal);

        Text = $"{Texts.GameTitle}  |  F2 — настройки";
        ClientSize = new Size(1000, 620);
        MinimumSize = new Size(900, 560);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(8, 11, 18);
        DoubleBuffered = true;
        SetStyle(
            ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw,
            true);

        controller.CueRaised += OnCue;
        controller.ExitRequested += Close;
        timer.Tick += (_, _) => OnFrame();
        MouseClick += (_, e) => OnMouseClicked(e.Location);
        Shown += (_, _) => timer.Start();
        FormClosed += (_, _) =>
        {
            timer.Stop();
            sounds.Dispose();
        };
    }

    protected override void OnPaint(PaintEventArgs e) => renderer.Draw(e.Graphics, ClientSize);

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if ((keyData & (Keys.Control | Keys.Alt)) != 0)
            return base.ProcessCmdKey(ref msg, keyData);

        if (keyData == (Keys.Shift | Keys.Tab))
        {
            controller.HandleKey(GameKey.Left);
            return true;
        }

        var code = keyData & Keys.KeyCode;
        if (code == Keys.F2)
        {
            OpenSettings();
            return true;
        }

        if (code == Keys.M)
        {
            sounds.ToggleMute();
            return true;
        }

        var key = MapKey(code);
        if (key == null)
            return base.ProcessCmdKey(ref msg, keyData);

        controller.HandleKey(key.Value);
        return true;
    }

    private static GameKey? MapKey(Keys code) => code switch
    {
        Keys.Up => GameKey.Up,
        Keys.Down => GameKey.Down,
        Keys.Left => GameKey.Left,
        Keys.Right => GameKey.Right,
        Keys.Tab => GameKey.Tab,
        Keys.Enter or Keys.Space => GameKey.Enter,
        Keys.Escape => GameKey.Escape,
        Keys.Back => GameKey.Back,
        Keys.R => GameKey.Restart,
        Keys.H or Keys.F1 => GameKey.Help,
        Keys.D1 or Keys.NumPad1 => GameKey.Tool1,
        Keys.D2 or Keys.NumPad2 => GameKey.Tool2,
        _ => null
    };

    private void OpenSettings()
    {
        using var dialog = new SettingsForm(sounds.Volume);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        sounds.SetVolume(dialog.Volume);
        audioSettings.Volume = dialog.Volume;
        audioSettings.Save(settingsPath);
    }

    private void OnFrame()
    {
        var now = clock.Elapsed.TotalSeconds;
        var seconds = Math.Min(0.1, now - lastFrame);
        lastFrame = now;

        controller.Update(seconds);
        effects.Update(seconds);
        Invalidate();
    }

    private void OnMouseClicked(Point location)
    {
        if (controller.Screen != GameScreen.Playing)
            return;

        if (controller.Session.ActiveHack != null)
        {
            var row = renderer.PuzzleRowAt(location);
            if (row >= 0)
                controller.ClickPuzzleItem(row);
        }
        else
        {
            controller.ClickNode(renderer.NodeAt(location));
        }
    }

    private void OnCue(Cue cue)
    {
        sounds.Play(cue.Kind);

        switch (cue.Kind)
        {
            case CueKind.SessionStarted:
                journal.Clear();
                foreach (var line in Texts.StartLines(controller.Mission))
                    journal.Add(line, JournalKind.Info);
                return;
            case CueKind.TraceJump:
                effects.Shake(Math.Min(10, 2 + cue.Amount / 3));
                effects.Pulse(cue.Amount / 25);
                break;
            case CueKind.NodeCaptured when cue.Node != null:
                effects.Ring(cue.Node.Id);
                break;
            case CueKind.TrapTriggered:
                effects.Shake(14);
                effects.Pulse(1);
                break;
            case CueKind.GuessWrong:
                effects.Shake(5);
                break;
            case CueKind.Lost:
                effects.Pulse(1);
                break;
        }

        var entry = Texts.Journal(cue);
        if (entry is { } line2)
            journal.Add(line2.Text, line2.Kind);
    }
}
