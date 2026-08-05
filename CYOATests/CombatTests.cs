[TestClass]
public class CombatTests
{
    private Messages CreateEnglishMessages()
    {
        Messages messages = new Messages();
        messages.SetCurrentLanguage("English");
        messages.ReadDictionary();
        return messages;
    }

    private Player CreateTestPlayer()
    {
        return new Player
        {
            Name = "TestHero",
            Race = "Human",
            Occupation = "Fighter",
            Strength = 15,
            Agility = 12,
            HealthPoints = 25,
            Weapon = new Weapon("long sword", 12, "-)=====>")
        };
    }

    private Dragon CreateTestDragon()
    {
        Dragon dragon = new Dragon(new Die())
        {
            Name = "Smolderfang",
            Strength = 18,
            Agility = 10,
            HealthPoints = 30,
            Weapon = new Weapon("claws", 12, "<<< claws >>>")
        };

        return dragon;
    }

    [TestMethod]
    public void Combat_Constructor_InitializesPlayerAndDragon()
    {
        Player player = new Player();
        Dragon dragon = new Dragon(new Die());
        Messages messages = CreateEnglishMessages();

        Combat combat = new Combat(player, dragon, messages);

        Assert.AreSame(player, combat.player);
        Assert.AreSame(dragon, combat.dragon);
    }

    [TestMethod]
    public void Combat_PlayerRetreated_DefaultsToFalse()
    {
        Player player = new Player();
        Dragon dragon = new Dragon(new Die());
        Messages messages = CreateEnglishMessages();

        Combat combat = new Combat(player, dragon, messages);

        Assert.IsFalse(combat.PlayerRetreated);
    }

    [TestMethod]
    public void GetCombatStatsDisplay_ReturnsNonEmptyString()
    {
        Player player = CreateTestPlayer();
        Dragon dragon = CreateTestDragon();
        Messages messages = CreateEnglishMessages();

        Combat combat = new Combat(player, dragon, messages);

        string result = combat.GetCombatStatsDisplay();

        Assert.IsFalse(string.IsNullOrWhiteSpace(result));
    }

    [TestMethod]
    public void GetCombatStatsDisplay_IncludesCombatHeaders()
    {
        Player player = CreateTestPlayer();
        Dragon dragon = CreateTestDragon();
        Messages messages = CreateEnglishMessages();

        Combat combat = new Combat(player, dragon, messages);

        string result = combat.GetCombatStatsDisplay();

        StringAssert.Contains(result, messages.GetMessage("combat_stats_header"));
        StringAssert.Contains(result, messages.GetMessage("combat_player_header"));
        StringAssert.Contains(result, messages.GetMessage("combat_dragon_header"));
    }

    [TestMethod]
    public void GetCombatStatsDisplay_IncludesPlayerCombatStats()
    {
        Player player = CreateTestPlayer();
        Dragon dragon = CreateTestDragon();
        Messages messages = CreateEnglishMessages();

        Combat combat = new Combat(player, dragon, messages);

        string result = combat.GetCombatStatsDisplay();

        StringAssert.Contains(result, player.Name);
        StringAssert.Contains(result, player.Strength.ToString());
        StringAssert.Contains(result, player.Agility.ToString());
        StringAssert.Contains(result, player.HealthPoints.ToString());
        StringAssert.Contains(result, player.Weapon!.Type);
        StringAssert.Contains(result, player.Weapon.MaxDamage.ToString());
    }

    [TestMethod]
    public void GetCombatStatsDisplay_IncludesDragonCombatStats()
    {
        Player player = CreateTestPlayer();
        Dragon dragon = CreateTestDragon();
        Messages messages = CreateEnglishMessages();

        Combat combat = new Combat(player, dragon, messages);

        string result = combat.GetCombatStatsDisplay();

        StringAssert.Contains(result, dragon.Name);
        StringAssert.Contains(result, dragon.Strength.ToString());
        StringAssert.Contains(result, dragon.Agility.ToString());
        StringAssert.Contains(result, dragon.HealthPoints.ToString());
        StringAssert.Contains(result, dragon.Weapon.Type);
        StringAssert.Contains(result, dragon.Weapon.MaxDamage.ToString());
    }

    [TestMethod]
    public void GetCombatStatsDisplay_UsesLocalizedStatLabels()
    {
        Player player = CreateTestPlayer();
        Dragon dragon = CreateTestDragon();
        Messages messages = CreateEnglishMessages();

        Combat combat = new Combat(player, dragon, messages);

        string result = combat.GetCombatStatsDisplay();

        StringAssert.Contains(result, messages.GetMessage("stats_name"));
        StringAssert.Contains(result, messages.GetMessage("stats_strength"));
        StringAssert.Contains(result, messages.GetMessage("stats_agility"));
        StringAssert.Contains(result, messages.GetMessage("stats_health"));
        StringAssert.Contains(result, messages.GetMessage("stats_weapon"));
        StringAssert.Contains(result, messages.GetMessage("stats_damage"));
    }
}

// Combat drives Console I/O, so these run isolated with SetIn/SetOut. Combat is
// made deterministic the same way the armor tests are: a dragon with Strength 20
// always lands its attack roll, and a player with Agility 0 never dodges, so
// every dragon turn deals damage — letting us assert whether a turn happened.
[TestClass]
[DoNotParallelize]
public class CombatPotionTests
{
    private TextReader? _originalIn;
    private TextWriter? _originalOut;

    [TestInitialize]
    public void Setup()
    {
        _originalIn = Console.In;
        _originalOut = Console.Out;
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (_originalIn != null) Console.SetIn(_originalIn);
        if (_originalOut != null) Console.SetOut(_originalOut);
    }

    private Messages CreateEnglishMessages()
    {
        Messages messages = new Messages();
        messages.SetCurrentLanguage("English");
        messages.ReadDictionary();
        return messages;
    }

    private Dragon AlwaysHittingDragon() => new Dragon(new Die())
    {
        Name = "Smolderfang",
        Strength = 20,
        Agility = 10,
        HealthPoints = 30,
        Weapon = new Weapon("claws", 12, "<<< claws >>>")
    };

    private Player UndodgingPlayer(int health, int maxHealth, int potions) => new Player
    {
        Name = "TestHero",
        Race = "Human",
        Occupation = "Fighter",
        Agility = 0,
        HealthPoints = health,
        MaxHealth = maxHealth,
        PotionCount = potions,
        Weapon = new Weapon("long sword", 12, "-)=====>")
    };

    [TestMethod]
    public void DrinkingPotion_Heals_AndDragonStillTakesItsTurn()
    {
        Player player = UndodgingPlayer(health: 50, maxHealth: 100, potions: 1);
        Dragon dragon = AlwaysHittingDragon();
        Messages messages = CreateEnglishMessages();

        // "p" drinks; the dragon then swings; "r" retreats to end the loop.
        Console.SetIn(new StringReader("p\nr\n"));
        Console.SetOut(new StringWriter());

        new Combat(player, dragon, messages).StartCombat();

        // Potion consumed => the heal happened.
        Assert.AreEqual(0, player.PotionCount);
        // Healed to 60, then the dragon's guaranteed hit knocked it below 60.
        Assert.IsTrue(player.HealthPoints < 60,
            $"Dragon should have taken its turn; health was {player.HealthPoints}.");
        Assert.IsTrue(player.HealthPoints >= 60 - 12,
            $"Health {player.HealthPoints} is below the single-hit floor.");
    }

    [TestMethod]
    public void DrinkingPotion_WithNonePotions_DoesNotAdvanceDragonTurn()
    {
        Player player = UndodgingPlayer(health: 50, maxHealth: 100, potions: 0);
        Dragon dragon = AlwaysHittingDragon();
        Messages messages = CreateEnglishMessages();

        Console.SetIn(new StringReader("p\nr\n"));
        Console.SetOut(new StringWriter());

        new Combat(player, dragon, messages).StartCombat();

        // Guard re-prompted: no heal, and the dragon never swung.
        Assert.AreEqual(0, player.PotionCount);
        Assert.AreEqual(50, player.HealthPoints);
    }

    [TestMethod]
    public void DrinkingPotion_AtFullHealth_KeepsPotion_AndDoesNotAdvanceDragonTurn()
    {
        Player player = UndodgingPlayer(health: 100, maxHealth: 100, potions: 1);
        Dragon dragon = AlwaysHittingDragon();
        Messages messages = CreateEnglishMessages();

        Console.SetIn(new StringReader("p\nr\n"));
        Console.SetOut(new StringWriter());

        new Combat(player, dragon, messages).StartCombat();

        // Guard re-prompted: the Potion is not consumed and the dragon never swung.
        Assert.AreEqual(1, player.PotionCount);
        Assert.AreEqual(100, player.HealthPoints);
    }
}
