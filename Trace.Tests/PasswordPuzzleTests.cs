namespace Trace.Tests;

public class PasswordPuzzleTests
{
    private static PasswordPuzzle Puzzle(int attempts = 3) =>
        new(new[] { "СЕРВЕР", "СЕКРЕТ", "КРЕДИТ", "ПАРОЛЬ" }, passwordIndex: 1, attempts);

    [Test]
    public void Likeness_CountsLettersOnTheSamePositions()
    {
        Assert.That(PasswordPuzzle.Likeness("СЕРВЕР", "СЕКРЕТ"), Is.EqualTo(3));
        Assert.That(PasswordPuzzle.Likeness("КРЕДИТ", "ПАРОЛЬ"), Is.EqualTo(0));
    }

    [Test]
    public void Submit_CorrectWord_SolvesThePuzzle()
    {
        var puzzle = Puzzle();

        var result = puzzle.Submit("секрет");

        Assert.That(result, Is.EqualTo(GuessResult.Solved));
        Assert.That(puzzle.State, Is.EqualTo(PuzzleState.Solved));
    }

    [Test]
    public void Submit_WrongWord_CostsAttemptAndRecordsLikeness()
    {
        var puzzle = Puzzle();

        var result = puzzle.Submit("СЕРВЕР");

        Assert.That(result, Is.EqualTo(GuessResult.Wrong));
        Assert.That(puzzle.AttemptsLeft, Is.EqualTo(2));
        Assert.That(puzzle.Guesses, Has.Count.EqualTo(1));
        Assert.That(puzzle.Guesses[0].Likeness, Is.EqualTo(3));
    }

    [Test]
    public void Submit_UnknownOrRepeatedWord_IsNotAllowedAndFree()
    {
        var puzzle = Puzzle();
        puzzle.Submit("СЕРВЕР");

        Assert.That(puzzle.Submit("ЗАМОК"), Is.EqualTo(GuessResult.NotAllowed));
        Assert.That(puzzle.Submit("СЕРВЕР"), Is.EqualTo(GuessResult.NotAllowed));
        Assert.That(puzzle.AttemptsLeft, Is.EqualTo(2));
    }

    [Test]
    public void Submit_WhenAttemptsRunOut_FailsThePuzzle()
    {
        var puzzle = Puzzle(attempts: 2);

        Assert.That(puzzle.Submit("СЕРВЕР"), Is.EqualTo(GuessResult.Wrong));
        Assert.That(puzzle.Submit("КРЕДИТ"), Is.EqualTo(GuessResult.OutOfAttempts));
        Assert.That(puzzle.State, Is.EqualTo(PuzzleState.Failed));
        Assert.That(puzzle.Submit("СЕКРЕТ"), Is.EqualTo(GuessResult.NotAllowed));
    }

    [Test]
    public void Constructor_WithInvalidArguments_Throws()
    {
        Assert.Throws<ArgumentException>(() => new PasswordPuzzle(new[] { "ОДИН" }, 0, 3));
        Assert.Throws<ArgumentException>(() => new PasswordPuzzle(new[] { "СЕРВЕР", "сервер" }, 0, 3));
        Assert.Throws<ArgumentException>(() => new PasswordPuzzle(new[] { "СЕРВЕР", "КОД" }, 0, 3));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PasswordPuzzle(new[] { "СЕРВЕР", "СЕКРЕТ" }, 2, 3));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PasswordPuzzle(new[] { "СЕРВЕР", "СЕКРЕТ" }, 0, 0));
    }

    [Test]
    public void WordPool_HasDistinctWordsOfEqualLength()
    {
        var words = WordPool.Words;

        Assert.That(words.Distinct().Count(), Is.EqualTo(words.Count));
        Assert.That(words.Select(w => w.Length).Distinct().Count(), Is.EqualTo(1));
    }

    [Test]
    public void Factory_MoreWordsForHigherSecurityLevel()
    {
        var random = new SystemRandom(5);

        var easy = PuzzleFactory.CreatePassword(random, 1);
        var hard = PuzzleFactory.CreatePassword(random, 5);

        Assert.That(easy.Words, Has.Count.EqualTo(GameRules.PuzzleWordCount(1)));
        Assert.That(hard.Words, Has.Count.EqualTo(GameRules.PuzzleWordCount(5)));
        Assert.That(hard.Words.Distinct().Count(), Is.EqualTo(hard.Words.Count));
        Assert.That(hard.Words.Contains(hard.Password), Is.True);
        Assert.That(hard.AttemptsLeft, Is.EqualTo(GameRules.PuzzleAttempts));
    }

    [Test]
    public void Factory_SameSeedGivesSamePuzzle()
    {
        var first = PuzzleFactory.CreatePassword(new SystemRandom(11), 3);
        var second = PuzzleFactory.CreatePassword(new SystemRandom(11), 3);

        Assert.That(second.Words, Is.EqualTo(first.Words));
        Assert.That(second.Password, Is.EqualTo(first.Password));
    }

    [Test]
    public void Factory_ExtraAttempts_AddsAttempts()
    {
        var puzzle = PuzzleFactory.CreatePassword(new SystemRandom(2), 2, extraAttempts: 1);

        Assert.That(puzzle.AttemptsLeft, Is.EqualTo(GameRules.PuzzleAttempts + 1));
    }
}
