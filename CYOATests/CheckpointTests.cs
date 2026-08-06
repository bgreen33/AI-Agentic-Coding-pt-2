[TestClass]
public class CheckpointTests
{
    private static Player FullyShoppedPlayer()
    {
        return new Player
        {
            Name = "Aria",
            Race = "Elf",
            Occupation = "Fighter",
            Strength = 14,
            Agility = 11,
            HealthPoints = 18,
            MaxHealth = 22,
            Gold = 25,
            Armor = 3,
            WeaponUpgraded = true,
            PotionCount = 2,
            Weapon = new Weapon("long sword", 17, "-)=====>")
        };
    }

    [TestMethod]
    public void Restore_ResetsDragonHealthToTheCapturedValue()
    {
        Dragon dragon = new Dragon(new Die());
        int fullHealth = dragon.HealthPoints;

        Checkpoint checkpoint = new Checkpoint(FullyShoppedPlayer(), dragon);

        // The fight damages the shared dragon.
        dragon.HealthPoints = 3;

        checkpoint.Restore(dragon);

        Assert.AreEqual(fullHealth, dragon.HealthPoints);
    }

    [TestMethod]
    public void Restore_ReturnsPlayerCarryingTheCapturedFields()
    {
        Player original = FullyShoppedPlayer();
        Dragon dragon = new Dragon(new Die());

        Checkpoint checkpoint = new Checkpoint(original, dragon);

        Player restored = checkpoint.Restore(dragon);

        Assert.AreNotSame(original, restored);
        Assert.AreEqual(original.Name, restored.Name);
        Assert.AreEqual(original.HealthPoints, restored.HealthPoints);
        Assert.AreEqual(original.PotionCount, restored.PotionCount);
        Assert.AreEqual(original.Gold, restored.Gold);
        Assert.AreEqual(original.Armor, restored.Armor);
        Assert.AreEqual(original.WeaponUpgraded, restored.WeaponUpgraded);
        Assert.IsNotNull(restored.Weapon);
        Assert.AreEqual(original.Weapon!.MaxDamage, restored.Weapon!.MaxDamage);
    }

    [TestMethod]
    public void Restore_ReturnsAPristinePlayerOnEveryCall()
    {
        Dragon dragon = new Dragon(new Die());
        Checkpoint checkpoint = new Checkpoint(FullyShoppedPlayer(), dragon);

        // Simulate a failed retry attempt mutating its restored player.
        Player firstAttempt = checkpoint.Restore(dragon);
        firstAttempt.HealthPoints = 0;
        firstAttempt.PotionCount = 0;
        firstAttempt.Weapon!.MaxDamage = 99;

        Player secondAttempt = checkpoint.Restore(dragon);

        Assert.AreNotSame(firstAttempt, secondAttempt);
        Assert.AreEqual(18, secondAttempt.HealthPoints);
        Assert.AreEqual(2, secondAttempt.PotionCount);
        Assert.AreEqual(17, secondAttempt.Weapon!.MaxDamage);
    }

    [TestMethod]
    public void Capture_IsIsolatedFromLaterMutationOfTheOriginalPlayer()
    {
        Player original = FullyShoppedPlayer();
        Dragon dragon = new Dragon(new Die());

        Checkpoint checkpoint = new Checkpoint(original, dragon);

        // After capture, the player fights on: takes damage, drinks a Potion, and
        // (hypothetically) the Merchant enchant raises the shared Weapon in place.
        original.HealthPoints = 1;
        original.PotionCount = 0;
        original.Weapon!.MaxDamage += 5;

        Player restored = checkpoint.Restore(dragon);

        Assert.AreEqual(18, restored.HealthPoints);
        Assert.AreEqual(2, restored.PotionCount);
        Assert.AreEqual(17, restored.Weapon!.MaxDamage);
    }
}
