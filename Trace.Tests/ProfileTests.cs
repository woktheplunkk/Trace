namespace Trace.Tests;

public class ProfileTests
{
    [Test]
    public void CompleteMission_PaysOnlyForTheFirstCompletion_AndKeepsBestStars()
    {
        var profile = new Profile();

        var first = profile.CompleteMission("m1", 2, 500);
        var again = profile.CompleteMission("m1", 3, 500);
        var worse = profile.CompleteMission("m1", 1, 500);

        Assert.That(first, Is.EqualTo(500));
        Assert.That(again, Is.EqualTo(0));
        Assert.That(worse, Is.EqualTo(0));
        Assert.That(profile.Credits, Is.EqualTo(500));
        Assert.That(profile.StarsFor("m1"), Is.EqualTo(3));
        Assert.That(profile.IsCompleted("m1"), Is.True);
        Assert.That(profile.IsCompleted("m2"), Is.False);
    }

    [Test]
    public void CompleteMission_WithInvalidStars_Throws()
    {
        var profile = new Profile();

        Assert.Throws<ArgumentOutOfRangeException>(() => profile.CompleteMission("m1", 0, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => profile.CompleteMission("m1", 4, 10));
    }

    [Test]
    public void Buy_ChecksCreditsAndOwnership()
    {
        var profile = new Profile();
        Assert.That(profile.Buy(Upgrade.QuietHands), Is.EqualTo(PurchaseResult.NotEnoughCredits));

        profile.CompleteMission("m1", 3, 500);
        var cost = UpgradeCatalog.Get(Upgrade.QuietHands).Cost;

        Assert.That(profile.Buy(Upgrade.QuietHands), Is.EqualTo(PurchaseResult.Bought));
        Assert.That(profile.Credits, Is.EqualTo(500 - cost));
        Assert.That(profile.Owns(Upgrade.QuietHands), Is.True);
        Assert.That(profile.Buy(Upgrade.QuietHands), Is.EqualTo(PurchaseResult.AlreadyOwned));
        Assert.That(profile.Credits, Is.EqualTo(500 - cost));
    }

    [Test]
    public void Catalog_HasEveryUpgradeOnceWithPositiveCost()
    {
        var all = UpgradeCatalog.All;

        Assert.That(all.Select(u => u.Upgrade).Distinct().Count(), Is.EqualTo(Enum.GetValues<Upgrade>().Length));
        Assert.That(all.All(u => u.Cost > 0 && u.Title.Length > 0 && u.Description.Length > 0), Is.True);
    }

    [Test]
    public void MemoryStorage_ReturnsSavedProfileAndCountsSaves()
    {
        var storage = new MemoryProfileStorage();
        Assert.That(storage.Load().Credits, Is.EqualTo(0));

        var profile = new Profile();
        profile.CompleteMission("m1", 2, 120);
        storage.Save(profile);

        Assert.That(storage.Load().Credits, Is.EqualTo(120));
        Assert.That(storage.SaveCount, Is.EqualTo(1));
    }

    private static string TempPath() =>
        Path.Combine(Path.GetTempPath(), "trace-tests-" + Guid.NewGuid().ToString("N"), "profile.json");

    private static void Cleanup(string path)
    {
        var directory = Path.GetDirectoryName(path)!;
        if (Directory.Exists(directory))
            Directory.Delete(directory, recursive: true);
    }

    [Test]
    public void JsonStorage_SavedProfileIsLoadedBackUnchanged()
    {
        var path = TempPath();
        try
        {
            var profile = new Profile();
            profile.CompleteMission("m1", 2, 500);
            profile.CompleteMission("m2", 3, 100);
            profile.Buy(Upgrade.QuietHands);
            new JsonProfileStorage(path).Save(profile);

            var loaded = new JsonProfileStorage(path).Load();

            Assert.That(loaded.Credits, Is.EqualTo(profile.Credits));
            Assert.That(loaded.Owns(Upgrade.QuietHands), Is.True);
            Assert.That(loaded.Owns(Upgrade.DeepSpoof), Is.False);
            Assert.That(loaded.StarsFor("m1"), Is.EqualTo(2));
            Assert.That(loaded.StarsFor("m2"), Is.EqualTo(3));
        }
        finally
        {
            Cleanup(path);
        }
    }

    [Test]
    public void JsonStorage_MissingOrBrokenFile_GivesEmptyProfile()
    {
        var path = TempPath();
        try
        {
            Assert.That(new JsonProfileStorage(path).Load().Credits, Is.EqualTo(0));

            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, "{ это не json");

            var loaded = new JsonProfileStorage(path).Load();
            Assert.That(loaded.Credits, Is.EqualTo(0));
            Assert.That(loaded.Upgrades, Is.Empty);
        }
        finally
        {
            Cleanup(path);
        }
    }

    [Test]
    public void JsonStorage_IgnoresUnknownUpgradesAndInvalidStars()
    {
        var path = TempPath();
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path,
                "{\"Credits\":50,\"Upgrades\":[\"Nope\",\"DeepSpoof\"],\"BestStars\":{\"a\":5,\"b\":2}}");

            var loaded = new JsonProfileStorage(path).Load();

            Assert.That(loaded.Credits, Is.EqualTo(50));
            Assert.That(loaded.Owns(Upgrade.DeepSpoof), Is.True);
            Assert.That(loaded.Upgrades.Count, Is.EqualTo(1));
            Assert.That(loaded.IsCompleted("a"), Is.False);
            Assert.That(loaded.StarsFor("b"), Is.EqualTo(2));
        }
        finally
        {
            Cleanup(path);
        }
    }
}
