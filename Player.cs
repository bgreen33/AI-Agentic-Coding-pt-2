public class Player
{
    private readonly Die _die = new Die();

    public string Name { get; set; } = "";
    public string Race { get; set; } = "";
    public string Occupation { get; set; } = "";

    public int Strength { get; set; }
    public int Agility { get; set; }
    public int HealthPoints { get; set; }

    // The ceiling healing counts back toward: locked to the HealthPoints rolled
    // at creation, so "full health" has a fixed meaning distinct from the
    // current HealthPoints value. See CONTEXT.md / ADR-0003.
    public int MaxHealth { get; set; }

    public int Gold { get; set; }
    public int Armor { get; set; }
    public bool WeaponUpgraded { get; set; }

    // Consumable Potions carried into the dragon fight (default 0). Unlike Armor
    // and WeaponUpgraded, this is a spent quantity, not a buy-once ownership flag.
    public int PotionCount { get; set; }

    // A Potion restores a fixed, dependable amount, mirroring the named combat
    // constants (ArmorProtection / WeaponDamageBonus) rather than a rolled heal.
    public const int PotionHealAmount = 10;

    public Weapon? Weapon { get; set; }

    public void CreateCharacter(Messages messages)
    {
        Race = PromptForRace(messages);
        Name = PromptForName(messages);
        Occupation = PromptForOccupation(messages);

        AssignWeaponByOccupation();

        int strengthModifier = RollStrength(messages);
        RollAgility(messages);
        RollHealthPointsInteractive(messages, strengthModifier);
        RollGoldInteractive(messages);

        PromptForNextAction(messages);
    }

    private string PromptForRace(Messages messages)
    {
        while (true)
        {
            Console.WriteLine(messages.GetMessage("race_prompt"));
            string? input = Console.ReadLine()?.Trim();

            if (messages.IsValidRace(input))
                return messages.NormalizeRace(input!);

            Console.WriteLine(messages.GetMessage("race_invalid"));
        }
    }

    private string PromptForName(Messages messages)
    {
        while (true)
        {
            Console.WriteLine(messages.GetMessage("name_prompt"));
            string? input = Console.ReadLine()?.Trim();

            if (!string.IsNullOrWhiteSpace(input))
                return input;

            Console.WriteLine(messages.GetMessage("name_invalid"));
        }
    }

    private string PromptForOccupation(Messages messages)
    {
        while (true)
        {
            Console.WriteLine(messages.GetMessage("occupation_prompt"));
            string? input = Console.ReadLine()?.Trim();

            if (messages.IsValidOccupation(input))
                return messages.NormalizeOccupation(input!);

            Console.WriteLine(messages.GetMessage("occupation_invalid"));
        }
    }

    private void AssignWeaponByOccupation()
    {
        switch (Occupation.ToLower())
        {
            case "fighter":
                Weapon = new Weapon("long sword", 12, "-)=====>");
                break;
            case "magician":
                Weapon = new Weapon("lightning bolt spell", 12, "zap~~~~~~");
                break;
            case "thief":
                Weapon = new Weapon("dagger", 6, "-)==>");
                break;
            case "archer":
                Weapon = new Weapon("long bow", 8, "}    -->");
                break;
        }
    }

    private int RollStrength(Messages messages)
    {
        PromptRoll(messages.GetMessage("roll_strength"), messages);
        Strength = _die.Roll(20);

        int modifier = _die.Roll(4);

        if (Race == "Halfling")
        {
            Strength -= modifier;
            return -modifier;
        }

        Strength += modifier;
        return modifier;
    }

    private void RollAgility(Messages messages)
    {
        PromptRoll(messages.GetMessage("roll_agility"), messages);
        Agility = _die.Roll(20);

        if (Race == "Halfling" || Race == "Elf")
            Agility += _die.Roll(4);
    }

    private void RollHealthPointsInteractive(Messages messages, int strengthModifier)
    {
        PromptRoll(messages.GetMessage("roll_health"), messages);
        RollHealthPoints(strengthModifier);
    }

    // Rolls starting health and locks MaxHealth to it, so MaxHealth always
    // equals the HealthPoints rolled at creation. Public and side-effect-only
    // (like RollGold) so tests can assert the cap without the console prompt.
    public int RollHealthPoints(int strengthModifier)
    {
        HealthPoints = _die.Roll(20) + strengthModifier;
        MaxHealth = HealthPoints;
        return HealthPoints;
    }

    private void RollGoldInteractive(Messages messages)
    {
        PromptRoll(messages.GetMessage("roll_gold"), messages);
        RollGold();
    }

    // Starting gold: d20 x 5, so 5-100. Public and side-effect-only on Gold
    // so tests can assert the range without driving the console prompt.
    public int RollGold()
    {
        Gold = _die.Roll(20) * 5;
        return Gold;
    }

    // The player's weapon name for display, prefixed with a localized
    // "magical" adjective once the merchant has enchanted it. The canonical
    // Weapon.Type is left untouched so its translation lookup still resolves.
    public string GetWeaponDisplayName(Messages messages)
    {
        if (Weapon == null)
            return "";

        string name = messages.TranslateWeaponForDisplay(Weapon.Type);
        return WeaponUpgraded ? messages.GetMessage("weapon_magical_prefix") + name : name;
    }

    private void PromptForNextAction(Messages messages)
    {
        while (true)
        {
            Console.WriteLine(messages.GetMessage("next_action"));
            string? input = Console.ReadLine()?.Trim();

            if (input == "1")
                DisplayStats(messages);
            else if (input == "2")
                return;
            else
                Console.WriteLine(messages.GetMessage("invalid"));
        }
    }

    public void DisplayStats(Messages messages)
    {
        Console.WriteLine(messages.GetMessage("stats_header"));
        Console.WriteLine(messages.GetMessage("stats_name") + Name);
        Console.WriteLine(messages.GetMessage("stats_race") + messages.TranslateRaceForDisplay(Race));
        Console.WriteLine(messages.GetMessage("stats_occupation") + messages.TranslateOccupationForDisplay(Occupation));
        Console.WriteLine(messages.GetMessage("stats_strength") + Strength);
        Console.WriteLine(messages.GetMessage("stats_agility") + Agility);
        Console.WriteLine(messages.GetMessage("stats_health") + $"{HealthPoints} / {MaxHealth}");
        Console.WriteLine(messages.GetMessage("stats_gold") + Gold);
        Console.WriteLine(messages.GetMessage("stats_armor") + Armor);
        Console.WriteLine(messages.GetMessage("stats_potions") + PotionCount);

        if (Weapon != null)
        {
            Console.WriteLine(messages.GetMessage("stats_weapon") + GetWeaponDisplayName(messages));
            Console.WriteLine(messages.GetMessage("stats_damage") + Weapon.MaxDamage);
        }
    }

    public int RollAttack()
    {
        return _die.Roll(20);
    }

    public bool AttackHits(int attackRoll)
    {
        return attackRoll <= Strength;
    }

    public int RollDamage()
    {
        if (Weapon == null)
            return 0;

        return _die.Roll(Weapon.MaxDamage);
    }

    public string Attack(Dragon dragon, Messages messages)
    {
        if (Weapon == null)
            return "You have no weapon to attack with.";

        var output = new List<string>();

        output.Add(string.Format(
            messages.GetMessage("player_attack_intro"),
            messages.TranslateOccupationForDisplay(Occupation),
            GetWeaponDisplayName(messages)
        ));

        // If this fails to compile, change AsciiArt to whatever exists in Weapon.cs
        output.Add(Weapon.AsciiArt);

        int attackRoll = RollAttack();

        // MISS
        if (!AttackHits(attackRoll))
        {
            output.Add(string.Format(messages.GetMessage("player_missed_dragon"), dragon.Name));
            return string.Join(Environment.NewLine, output);
        }

        output.Add(string.Format(messages.GetMessage("player_hit_dragon"), dragon.Name));

        int defenseRoll = _die.Roll(20);

        // DEFENSE
        if (defenseRoll <= dragon.Agility)
        {
            output.Add(string.Format(messages.GetMessage("dragon_defended_player_attack"), dragon.Name));
            output.Add(string.Format(
                dragon.GetRandomDefenseTaunt(messages),
                messages.TranslateRaceForDisplay(Race)
            ));
            return string.Join(Environment.NewLine, output);
        }

        // DAMAGE
        int damage = RollDamage();
        dragon.HealthPoints -= damage;

        output.Add(string.Format(messages.GetMessage("player_damage_dealt"), damage));
        output.Add(string.Format(messages.GetMessage("dragon_health_now"), dragon.Name, dragon.HealthPoints));

        // END
        if (dragon.HealthPoints <= 0)
            output.Add(messages.GetMessage("dragon_defeated_narrative"));
        else
            output.Add(dragon.GetRandomDamageReply(messages));

        return string.Join(Environment.NewLine, output);
    }

    // Drinks a Potion: restores PotionHealAmount clamped to MaxHealth and spends
    // one Potion, returning the narration (mirroring Attack). Pure and string-
    // returning so its clamping and count decrement are unit-tested without the
    // combat console loop. A Potion is only spent when it actually heals: with
    // none left or already at full health this is a no-op that returns a guard
    // message and leaves HealthPoints and PotionCount untouched.
    public string UsePotion(Messages messages)
    {
        if (PotionCount <= 0)
            return messages.GetMessage("potion_none_left");

        if (HealthPoints >= MaxHealth)
            return messages.GetMessage("potion_already_full");

        PotionCount--;

        int before = HealthPoints;
        HealthPoints = Math.Min(MaxHealth, HealthPoints + PotionHealAmount);
        int restored = HealthPoints - before;

        return string.Format(
            messages.GetMessage("potion_heal_narrative"),
            restored, HealthPoints, MaxHealth, PotionCount);
    }

    // A by-value snapshot of the fully-shopped player, used by the dragon-fight
    // Checkpoint so a defeated player can retry from exactly how they entered the
    // fight (see ADR-0004). Pure and console-free, like RollGold / UsePotion, so
    // it is unit-tested without the console. The Weapon is deep-copied on purpose:
    // the Merchant enchant mutates Weapon.MaxDamage in place on the shared
    // instance (Merchant.cs), so a shared reference would let a later enchant
    // retroactively alter the snapshot. A null Weapon clones to null.
    public Player Clone()
    {
        return new Player
        {
            Name = Name,
            Race = Race,
            Occupation = Occupation,
            Strength = Strength,
            Agility = Agility,
            HealthPoints = HealthPoints,
            MaxHealth = MaxHealth,
            Gold = Gold,
            Armor = Armor,
            WeaponUpgraded = WeaponUpgraded,
            PotionCount = PotionCount,
            Weapon = Weapon == null
                ? null
                : new Weapon(Weapon.Type, Weapon.MaxDamage, Weapon.AsciiArt)
        };
    }

    private void PromptRoll(string prompt, Messages messages)
    {
        while (true)
        {
            Console.WriteLine(prompt);
            string? input = Console.ReadLine()?.Trim().ToLower();

            if (input == "roll")
                return;

            Console.WriteLine(messages.GetMessage("roll_invalid"));
        }
    }
}