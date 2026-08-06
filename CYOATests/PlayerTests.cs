[TestClass]
public class PlayerTests
{
    [TestMethod]
    public void NewPlayer_ShouldHaveDefaultValues()
    {
        Player player = new Player();

        Assert.AreEqual("", player.Name);
        Assert.AreEqual("", player.Race);
        Assert.AreEqual("", player.Occupation);

        Assert.AreEqual(0, player.Strength);
        Assert.AreEqual(0, player.Agility);
        Assert.AreEqual(0, player.HealthPoints);
        Assert.AreEqual(0, player.Gold);
        Assert.AreEqual(0, player.Armor);
        Assert.IsFalse(player.WeaponUpgraded);

        Assert.IsNull(player.Weapon);
    }

    [TestMethod]
    public void RollGold_AlwaysLandsBetween5And100InStepsOf5()
    {
        Player player = new Player();

        for (int i = 0; i < 500; i++)
        {
            int gold = player.RollGold();

            Assert.IsTrue(gold >= 5 && gold <= 100, $"Gold {gold} outside [5, 100].");
            Assert.AreEqual(0, gold % 5, $"Gold {gold} is not a multiple of 5.");
            Assert.AreEqual(gold, player.Gold);
        }
    }

    // --- MaxHealth cap + Potion heal ---

    private Messages CreateEnglishMessages()
    {
        Messages messages = new Messages();
        messages.SetCurrentLanguage("English");
        messages.ReadDictionary();
        return messages;
    }

    [TestMethod]
    public void NewPlayer_HasZeroPotionsAndMaxHealth()
    {
        Player player = new Player();

        Assert.AreEqual(0, player.PotionCount);
        Assert.AreEqual(0, player.MaxHealth);
    }

    [TestMethod]
    public void RollHealthPoints_LocksMaxHealthToStartingHealthPoints()
    {
        Player player = new Player();

        for (int i = 0; i < 500; i++)
        {
            player.RollHealthPoints(0);
            Assert.AreEqual(player.HealthPoints, player.MaxHealth,
                "MaxHealth must equal the HealthPoints rolled at creation.");
        }
    }

    [TestMethod]
    public void UsePotion_FromBelowMax_RestoresExactlyHealAmountAndDecrementsCount()
    {
        Player player = new Player { MaxHealth = 30, HealthPoints = 15, PotionCount = 2 };

        player.UsePotion(CreateEnglishMessages());

        Assert.AreEqual(15 + Player.PotionHealAmount, player.HealthPoints);
        Assert.AreEqual(1, player.PotionCount);
    }

    [TestMethod]
    public void UsePotion_ThatWouldExceedMax_ClampsToMaxHealth()
    {
        Player player = new Player { MaxHealth = 20, HealthPoints = 15, PotionCount = 1 };

        player.UsePotion(CreateEnglishMessages());

        Assert.AreEqual(20, player.HealthPoints);
        Assert.AreEqual(0, player.PotionCount);
    }

    [TestMethod]
    public void UsePotion_AtFullHealth_IsNoOp_KeepsHealthAndPotion()
    {
        Player player = new Player { MaxHealth = 30, HealthPoints = 30, PotionCount = 2 };

        player.UsePotion(CreateEnglishMessages());

        Assert.AreEqual(30, player.HealthPoints);
        Assert.AreEqual(2, player.PotionCount);
    }

    [TestMethod]
    public void UsePotion_WithZeroPotions_IsNoOp()
    {
        Player player = new Player { MaxHealth = 30, HealthPoints = 15, PotionCount = 0 };

        player.UsePotion(CreateEnglishMessages());

        Assert.AreEqual(15, player.HealthPoints);
        Assert.AreEqual(0, player.PotionCount);
    }

    // --- Clone() deep copy (Checkpoint) ---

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
    public void Clone_CopiesEveryFieldByValue()
    {
        Player original = FullyShoppedPlayer();

        Player clone = original.Clone();

        Assert.AreNotSame(original, clone);
        Assert.AreEqual(original.Name, clone.Name);
        Assert.AreEqual(original.Race, clone.Race);
        Assert.AreEqual(original.Occupation, clone.Occupation);
        Assert.AreEqual(original.Strength, clone.Strength);
        Assert.AreEqual(original.Agility, clone.Agility);
        Assert.AreEqual(original.HealthPoints, clone.HealthPoints);
        Assert.AreEqual(original.MaxHealth, clone.MaxHealth);
        Assert.AreEqual(original.Gold, clone.Gold);
        Assert.AreEqual(original.Armor, clone.Armor);
        Assert.AreEqual(original.WeaponUpgraded, clone.WeaponUpgraded);
        Assert.AreEqual(original.PotionCount, clone.PotionCount);
    }

    [TestMethod]
    public void Clone_WeaponIsDistinctInstanceWithEqualFields()
    {
        Player original = FullyShoppedPlayer();

        Player clone = original.Clone();

        Assert.IsNotNull(clone.Weapon);
        Assert.AreNotSame(original.Weapon, clone.Weapon);
        Assert.AreEqual(original.Weapon!.Type, clone.Weapon!.Type);
        Assert.AreEqual(original.Weapon.MaxDamage, clone.Weapon.MaxDamage);
        Assert.AreEqual(original.Weapon.AsciiArt, clone.Weapon.AsciiArt);
    }

    [TestMethod]
    public void Clone_WithNullWeapon_ClonesWithoutError()
    {
        Player original = new Player { Name = "Weaponless", Weapon = null };

        Player clone = original.Clone();

        Assert.IsNull(clone.Weapon);
        Assert.AreEqual("Weaponless", clone.Name);
    }

    [TestMethod]
    public void Clone_WeaponAliasingRegression_MutatingEitherWeaponDoesNotAffectTheOther()
    {
        Player original = FullyShoppedPlayer();

        Player clone = original.Clone();

        // The Merchant enchant raises Weapon.MaxDamage in place on the shared
        // instance; a shallow copy would alias the snapshot.
        original.Weapon!.MaxDamage += 5;
        Assert.AreEqual(22, original.Weapon.MaxDamage);
        Assert.AreEqual(17, clone.Weapon!.MaxDamage);

        clone.Weapon.MaxDamage = 99;
        Assert.AreEqual(22, original.Weapon.MaxDamage);
        Assert.AreEqual(99, clone.Weapon.MaxDamage);
    }
}
