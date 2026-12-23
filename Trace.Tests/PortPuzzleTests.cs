namespace Trace.Tests;

public class PortPuzzleTests
{
    private static bool[] Ports(params int[] openIndexes)
    {
        var ports = new bool[5];
        foreach (var i in openIndexes)
            ports[i] = true;
        return ports;
    }

    [Test]
    public void Press_TogglesPortAndItsNeighbours()
    {
        var puzzle = new PortPuzzle(Ports(0, 2, 3), moves: 5);

        puzzle.Press(2); // переключает порты 1, 2 и 3

        Assert.That(puzzle.IsOpen(0), Is.True);
        Assert.That(puzzle.IsOpen(1), Is.True);
        Assert.That(puzzle.IsOpen(2), Is.False);
        Assert.That(puzzle.IsOpen(3), Is.False);
        Assert.That(puzzle.IsOpen(4), Is.False);
    }

    [Test]
    public void Press_AtTheEdge_TogglesOnlyExistingNeighbours()
    {
        var puzzle = new PortPuzzle(Ports(0, 1), moves: 3);

        var result = puzzle.Press(0);

        Assert.That(result, Is.EqualTo(GuessResult.Solved));
        Assert.That(puzzle.State, Is.EqualTo(PuzzleState.Solved));
    }

    [Test]
    public void Press_CostsMove_AndFailsWhenMovesRunOut()
    {
        var puzzle = new PortPuzzle(Ports(0, 1), moves: 2);

        Assert.That(puzzle.Press(4), Is.EqualTo(GuessResult.Wrong));
        Assert.That(puzzle.MovesLeft, Is.EqualTo(1));
        Assert.That(puzzle.Press(4), Is.EqualTo(GuessResult.OutOfAttempts));
        Assert.That(puzzle.State, Is.EqualTo(PuzzleState.Failed));
        Assert.That(puzzle.Press(0), Is.EqualTo(GuessResult.NotAllowed));
    }

    [Test]
    public void Press_WithInvalidIndex_IsNotAllowedAndFree()
    {
        var puzzle = new PortPuzzle(Ports(0, 1), moves: 3);

        Assert.That(puzzle.Press(-1), Is.EqualTo(GuessResult.NotAllowed));
        Assert.That(puzzle.Press(5), Is.EqualTo(GuessResult.NotAllowed));
        Assert.That(puzzle.MovesLeft, Is.EqualTo(3));
    }

    [Test]
    public void Solution_ClosesAllPorts()
    {
        var puzzle = new PortPuzzle(Ports(0, 2, 3), moves: 6);

        GuessResult last = GuessResult.Wrong;
        foreach (var index in puzzle.Solution.ToList())
            last = puzzle.Press(index);

        Assert.That(last, Is.EqualTo(GuessResult.Solved));
    }

    [Test]
    public void Constructor_WithInvalidArguments_Throws()
    {
        Assert.Throws<ArgumentException>(() => new PortPuzzle(new[] { true, false }, 3));
        Assert.Throws<ArgumentException>(() => new PortPuzzle(new bool[5], 3));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PortPuzzle(Ports(0, 1), 0));
    }

    [Test]
    public void Constructor_WithUnsolvableState_Throws()
    {
        var unsolvable = 0;
        for (var mask = 1; mask < 32; mask++)
        {
            var ports = new bool[5];
            for (var i = 0; i < 5; i++)
                ports[i] = (mask & (1 << i)) != 0;

            try
            {
                new PortPuzzle(ports, 5);
            }
            catch (ArgumentException)
            {
                unsolvable++;
            }
        }

        Assert.That(unsolvable, Is.GreaterThan(0));
    }

    [Test]
    public void Factory_AlwaysMakesSolvableUnsolvedPuzzleWithEnoughMoves()
    {
        for (var seed = 0; seed < 60; seed++)
        {
            for (var level = 1; level <= GameRules.MaxSecurityLevel; level++)
            {
                var puzzle = PuzzleFactory.CreatePorts(new SystemRandom(seed), level);

                Assert.That(puzzle.PortCount, Is.EqualTo(GameRules.PortCount(level)));
                Assert.That(puzzle.Solution.Count, Is.GreaterThan(0));
                Assert.That(puzzle.Solution.Count, Is.LessThan(puzzle.MovesLeft + 1));
                foreach (var index in puzzle.Solution.ToList())
                    puzzle.Press(index);
                Assert.That(puzzle.State, Is.EqualTo(PuzzleState.Solved));
            }
        }
    }

    [Test]
    public void Factory_ExtraMoves_AddsMoves()
    {
        var plain = PuzzleFactory.CreatePorts(new SystemRandom(4), 3);
        var bonus = PuzzleFactory.CreatePorts(new SystemRandom(4), 3, extraMoves: 3);

        Assert.That(bonus.MovesLeft, Is.EqualTo(plain.MovesLeft + 3));
    }

    [Test]
    public void Factory_FirewallGetsPorts_OtherNodesGetPasswords()
    {
        var random = new SystemRandom(1);

        Assert.That(PuzzleFactory.Create(random, new Node("f", NodeType.Firewall, 2)), Is.InstanceOf<PortPuzzle>());
        Assert.That(PuzzleFactory.Create(random, new Node("p", NodeType.Proxy, 2)), Is.InstanceOf<PasswordPuzzle>());
        Assert.That(PuzzleFactory.Create(random, new Node("t", NodeType.Target, 2)), Is.InstanceOf<PasswordPuzzle>());
    }
}
