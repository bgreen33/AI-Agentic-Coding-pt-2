public class Combat
{
    public Player player { get; set; }
    public Dragon dragon { get; set; }
    public Messages messages { get; set; }

    public bool PlayerRetreated { get; private set; }

    public Combat(Player player, Dragon dragon, Messages messages)
    {
        this.player = player;
        this.dragon = dragon;
        this.messages = messages;
        PlayerRetreated = false;
    }

    public bool StartCombat()
    {
        Console.WriteLine(GetCombatStatsDisplay());

        while (true)
        {
            // The player chooses an action each round: attack, drink a Potion,
            // or retreat. Drinking replaces the attack but the dragon still
            // swings, so healing is a real trade-off; the Potion guards below
            // re-prompt without ever advancing the dragon's turn.
            Console.WriteLine(messages.GetMessage("attack_prompt"));
            string? input = Console.ReadLine()?.Trim().ToLower();

            if (input == "r" || input == "retreat")
            {
                PlayerRetreated = true;
                Console.WriteLine(messages.GetMessage("retreat_combat"));
                return false;
            }

            if (input == "p" || input == "potion")
            {
                // These two guards mirror the no-op cases inside Player.UsePotion
                // (kept there so the heal is testable in isolation). Combat needs
                // them here to re-prompt without ever advancing the dragon's turn
                // — a wasted keypress must never cost a swing. Keep the two in
                // sync: a Potion is only spent when it actually heals.
                if (player.PotionCount <= 0)
                {
                    Console.WriteLine(messages.GetMessage("potion_none_left"));
                    continue;
                }

                if (player.HealthPoints >= player.MaxHealth)
                {
                    Console.WriteLine(messages.GetMessage("potion_already_full"));
                    continue;
                }

                // A real heal: consume the Potion, then the dragon still swings.
                Console.WriteLine(player.UsePotion(messages));

                if (DragonSwingFellsPlayer())
                    return false;

                continue;
            }

            if (input == "a" || input == "attack")
            {
                PlayerAttacksDragonSequence();

                if (dragon.HealthPoints <= 0)
                    return true;

                if (DragonSwingFellsPlayer())
                    return false;

                continue;
            }

            Console.WriteLine(messages.GetMessage("invalid"));
        }
    }

    // The dragon's swing that closes a player action (an attack or a real heal).
    // Returns true when it drops the player, ending the fight.
    private bool DragonSwingFellsPlayer()
    {
        DragonAttacksPlayerSequence();
        return player.HealthPoints <= 0;
    }

    public string GetCombatStatsDisplay()
    {
        var output = new List<string>();

        output.Add(messages.GetMessage("combat_stats_header"));
        output.Add(messages.GetMessage("combat_player_header"));
        output.Add(messages.GetMessage("stats_name") + player.Name);
        output.Add(messages.GetMessage("stats_strength") + player.Strength);
        output.Add(messages.GetMessage("stats_agility") + player.Agility);
        output.Add(messages.GetMessage("stats_health") + $"{player.HealthPoints} / {player.MaxHealth}");
        output.Add(messages.GetMessage("stats_gold") + player.Gold);
        output.Add(messages.GetMessage("stats_armor") + player.Armor);
        output.Add(messages.GetMessage("stats_potions") + player.PotionCount);

        if (player.Weapon != null)
        {
            output.Add(messages.GetMessage("stats_weapon") + player.GetWeaponDisplayName(messages));
            output.Add(messages.GetMessage("stats_damage") + player.Weapon.MaxDamage);
        }

        output.Add("");
        output.Add(messages.GetMessage("combat_dragon_header"));
        output.Add(messages.GetMessage("stats_name") + dragon.Name);
        output.Add(messages.GetMessage("stats_strength") + dragon.Strength);
        output.Add(messages.GetMessage("stats_agility") + dragon.Agility);
        output.Add(messages.GetMessage("stats_health") + dragon.HealthPoints);
        output.Add(messages.GetMessage("stats_weapon") + messages.TranslateWeaponForDisplay(dragon.Weapon.Type));
        output.Add(messages.GetMessage("stats_damage") + dragon.Weapon.MaxDamage);

        return string.Join(Environment.NewLine, output);
    }

    public void PlayerAttacksDragonSequence()
    {
        Console.WriteLine(player.Attack(dragon, messages));
    }

    public void DragonAttacksPlayerSequence()
    {
        Console.WriteLine(dragon.Attack(player, messages));
    }
}