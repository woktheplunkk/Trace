namespace Trace.Model;

public static class PuzzleFactory
{
    /// <summary>Брандмауэры закрываются через порты, остальные узлы вскрываются подбором пароля.</summary>
    public static IPuzzle Create(IRandom random, Node node, bool extraChannel = false)
    {
        ArgumentNullException.ThrowIfNull(node);
        return node.Type == NodeType.Firewall
            ? CreatePorts(random, node.SecurityLevel, extraChannel ? GameRules.ExtraPortMoves : 0)
            : CreatePassword(random, node.SecurityLevel, extraChannel ? GameRules.ExtraPuzzleAttempts : 0);
    }

    /// <summary>Чем выше защита узла, тем больше слов-кандидатов.</summary>
    public static PasswordPuzzle CreatePassword(IRandom random, int securityLevel, int extraAttempts = 0)
    {
        ArgumentNullException.ThrowIfNull(random);

        var count = Math.Min(GameRules.PuzzleWordCount(securityLevel), WordPool.Words.Count);
        var pool = WordPool.Words.ToList();
        for (var i = pool.Count - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (pool[i], pool[j]) = (pool[j], pool[i]);
        }

        var chosen = pool.Take(count).ToList();
        return new PasswordPuzzle(chosen, random.Next(count), GameRules.PuzzleAttempts + extraAttempts);
    }

    /// <summary>Портовая головоломка всегда решаема: её получают «запутыванием» закрытого состояния.</summary>
    public static PortPuzzle CreatePorts(IRandom random, int securityLevel, int extraMoves = 0)
    {
        ArgumentNullException.ThrowIfNull(random);

        var count = GameRules.PortCount(securityLevel);
        bool[] ports;
        do
        {
            ports = new bool[count];
            for (var i = 0; i < GameRules.PortScramble(securityLevel); i++)
                PortPuzzle.Toggle(ports, random.Next(count));
        }
        while (ports.All(p => !p));

        return new PortPuzzle(ports, GameRules.PortMoves(securityLevel) + extraMoves);
    }
}
