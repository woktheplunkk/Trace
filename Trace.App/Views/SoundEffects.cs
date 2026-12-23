using System.Media;
using Trace.Controllers;

namespace Trace.App.Views;

/// <summary>Короткие звуки. Генерируются в памяти, отдельных файлов не нужно.</summary>
public sealed class SoundEffects : IDisposable
{
    private const int SampleRate = 22050;

    private static readonly (int Hz, int Ms)[] Select = { (900, 30) };
    private static readonly (int Hz, int Ms)[] Confirm = { (500, 50), (750, 60) };
    private static readonly (int Hz, int Ms)[] Denied = { (200, 90) };
    private static readonly (int Hz, int Ms)[] Capture = { (600, 70), (800, 70), (1000, 120) };
    private static readonly (int Hz, int Ms)[] Wrong = { (180, 160), (140, 200) };
    private static readonly (int Hz, int Ms)[] Tool = { (700, 60), (500, 90) };
    private static readonly (int Hz, int Ms)[] Trap = { (150, 120), (1200, 90), (150, 120), (1200, 90) };
    private static readonly (int Hz, int Ms)[] Win = { (523, 100), (659, 100), (784, 100), (1046, 260) };
    private static readonly (int Hz, int Ms)[] Lose = { (400, 150), (300, 150), (200, 350) };

    private readonly Dictionary<CueKind, SoundPlayer> players = new();

    public bool Muted { get; private set; }
    public int Volume { get; private set; } = 70;

    public void SetVolume(int value)
    {
        var normalized = Math.Clamp(value, 0, 100);
        if (Volume == normalized) return;
        Volume = normalized;
        foreach (var player in players.Values) player.Dispose();
        players.Clear();
    }

    public void ToggleMute() => Muted = !Muted;

    public void Play(CueKind kind)
    {
        if (Muted)
            return;

        var tones = TonesFor(kind);
        if (tones == null)
            return;

        try
        {
            if (!players.TryGetValue(kind, out var player))
            {
                player = new SoundPlayer(new MemoryStream(BuildWave(tones, Volume / 100.0)));
                players[kind] = player;
            }

            player.Play();
        }
        catch (Exception)
        {
            // Нет звуковой карты или драйвера: игра должна работать и без звука.
        }
    }

    public void Dispose()
    {
        foreach (var player in players.Values)
            player.Dispose();
        players.Clear();
    }

    private static (int Hz, int Ms)[]? TonesFor(CueKind kind) => kind switch
    {
        CueKind.Selected or CueKind.MenuMove or CueKind.Paused or CueKind.Resumed or CueKind.PortPressed => Select,
        CueKind.MenuSelect or CueKind.HackStarted or CueKind.GuessForgiven => Confirm,
        CueKind.Denied or CueKind.GuessRejected or CueKind.ToolCooldown => Denied,
        CueKind.NodeCaptured or CueKind.Purchased => Capture,
        CueKind.GuessWrong or CueKind.PuzzleFailed => Wrong,
        CueKind.ToolSpoof or CueKind.ToolSniffer or CueKind.PuzzleCancelled => Tool,
        CueKind.TrapTriggered => Trap,
        CueKind.Won => Win,
        CueKind.Lost => Lose,
        _ => null
    };

    private static byte[] BuildWave((int Hz, int Ms)[] tones, double volume)
    {
        var samples = new List<short>();
        foreach (var (hz, ms) in tones)
        {
            var count = SampleRate * ms / 1000;
            for (var i = 0; i < count; i++)
            {
                var envelope = Math.Min(1.0, Math.Min(i, count - i) / 150.0);
                var value = hz == 0 ? 0 : Math.Sin(2 * Math.PI * hz * i / SampleRate) * 0.25 * envelope * volume;
                samples.Add((short)(value * short.MaxValue));
            }
        }

        var dataLength = samples.Count * 2;
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, System.Text.Encoding.ASCII, leaveOpen: true))
        {
            writer.Write("RIFF".ToCharArray());
            writer.Write(36 + dataLength);
            writer.Write("WAVE".ToCharArray());
            writer.Write("fmt ".ToCharArray());
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(SampleRate);
            writer.Write(SampleRate * 2);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write("data".ToCharArray());
            writer.Write(dataLength);
            foreach (var sample in samples)
                writer.Write(sample);
        }

        return stream.ToArray();
    }
}
