public class Game
{
    public void StartGame()
    {
        // Title screen
        Console.WriteLine("=====================================");
        Console.WriteLine("Welcome to Choose Your Adventure Game");
        Console.WriteLine("=====================================\n");

        // Instantiate Die first (per sequence diagram)
        Die die = new Die();

        Dragon dragon = new Dragon(die);

        // Language selection shown before Messages dictionary is loaded
        Console.WriteLine("Select language / Selecciona idioma / Choisissez la langue / Seleziona la lingua:");
        Console.WriteLine("1. English  2. Espanol  3. Francais  4. Italiano");
        Console.Write("Enter choice: ");
        string? langInput = Console.ReadLine()?.Trim();
        string selectedLanguage = langInput switch
        {
            "2" => "Spanish",
            "3" => "French",
            "4" => "Italian",
            _ => "English"
        };

        // Initialize Messages with selected language (per sequence diagram)
        Messages messages = new Messages(selectedLanguage);

        // Display welcome message
        Console.WriteLine();
        Console.WriteLine(messages.GetMessage("welcome"));
        Console.WriteLine();

        // Main menu loop
        bool running = true;
        while (running)
        {
            Console.WriteLine(messages.GetMessage("menu"));
            Console.Write(messages.GetMessage("enter_choice"));
            string? choice = Console.ReadLine()?.Trim();

            if (choice == "1")
            {
                Player player = new Player();
                player.CreateCharacter(messages);

                bool inAdventureMenu = true;
                while (inAdventureMenu)
                {
                    string selectedPath = PromptForPath(messages);

                    if (selectedPath == "exit")
                    {
                        Console.WriteLine(messages.GetMessage("adventure_ends"));
                        running = false;
                        inAdventureMenu = false;
                    }
                    else if (selectedPath == "south")
                    {
                        Console.WriteLine(messages.GetMessage("south_path_narrative"));

                        // A fresh Merchant each visit, but sold/unsold state
                        // lives on the player, so revisits re-offer only what
                        // is still unsold.
                        Merchant merchant = new Merchant(player, messages);
                        merchant.RunShop();
                    }
                    else if (selectedPath == "north")
                    {
                        HandleDragonEncounter(player, dragon, messages);

                        running = false;
                        inAdventureMenu = false;
                    }
                }
            }
            else if (choice == "2")
            {
                Console.WriteLine(messages.GetMessage("goodbye"));
                running = false;
            }
            else
            {
                Console.WriteLine(messages.GetMessage("invalid"));
            }
        }
    }

    public void EndGame(bool playerWon, bool playerRetreated, Messages messages)
    {
        if (playerRetreated)
            Console.WriteLine(messages.GetMessage("retreat"));
        else if (playerWon)
            Console.WriteLine(messages.GetMessage("victory"));
        else
            Console.WriteLine(messages.GetMessage("defeat"));
    }

    public bool IsValidMenuChoice(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return false;
        string trimmed = input.Trim();
        return trimmed == "1" || trimmed == "2";
    }

    public bool IsValidPathChoice(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return false;
        string trimmed = input.Trim().ToLower();
        return trimmed == "n" || trimmed == "north" ||
               trimmed == "s" || trimmed == "south" ||
               trimmed == "e" || trimmed == "exit";
    }

    public bool IsValidCombatChoice(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return false;
        string trimmed = input.Trim().ToLower();
        return trimmed == "a" || trimmed == "attack" ||
               trimmed == "p" || trimmed == "potion" ||
               trimmed == "r" || trimmed == "retreat";
    }

    // Validates the answer to the post-defeat retry prompt (see ADR-0004),
    // mirroring the other IsValid* predicates: accepts the yes/no forms
    // (case- and whitespace-insensitive), rejects empty / whitespace / unrelated.
    public bool IsValidRetryChoice(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return false;
        string trimmed = input.Trim().ToLower();
        return trimmed == "y" || trimmed == "yes" ||
               trimmed == "n" || trimmed == "no";
    }

    private string PromptForPath(Messages messages)
    {
        while (true)
        {
            Console.WriteLine(messages.GetMessage("path_prompt_full"));
            Console.Write(messages.GetMessage("enter_choice"));
            string? input = Console.ReadLine()?.Trim().ToLower();

            if (input == "north" || input == "n")
                return "north";

            if (input == "south" || input == "s")
                return "south";

            if (input == "exit" || input == "e")
                return "exit";

            Console.WriteLine(messages.GetMessage("path_invalid"));
        }
    }

    private void HandleDragonEncounter(Player player, Dragon dragon, Messages messages)
    {
        Console.WriteLine(messages.GetMessage("north_path_narrative"));

        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine(string.Format(messages.GetMessage("dragon_intro"), dragon.Name));
        Console.ResetColor();

        Console.WriteLine(messages.GetMessage("dragon_stats_intro"));
        dragon.DisplayStats(messages);
        while (true)
        {
            Console.WriteLine(messages.GetMessage("dragon_encounter_prompt"));
            Console.Write(messages.GetMessage("enter_choice"));
            string? input = Console.ReadLine()?.Trim().ToLower();

            if (input == "a" || input == "attack")
            {
                RunDragonFightWithRetry(player, dragon, messages);
                return;
            }

        if (input == "r" || input == "retreat")
        {
            Console.WriteLine(messages.GetMessage("retreat"));
            return;
        }

        Console.WriteLine(messages.GetMessage("invalid"));
    }
}

    // Runs the dragon fight with the Checkpoint retry loop (ADR-0004). The
    // Checkpoint — the fully-shopped player deep-cloned, plus the dragon's full
    // rolled HP as a plain int — is captured once, here, before the loop, and
    // never re-captured, so every retry restores the same pristine starting
    // state. Retreat (pre-combat or mid-fight) is not defeat and never reaches
    // the retry prompt; only a zero-HealthPoints loss does.
    private void RunDragonFightWithRetry(Player player, Dragon dragon, Messages messages)
    {
        // Capture the Checkpoint once, at combat entry: the fully-shopped player
        // deep-cloned and the dragon's full rolled HP. It owns restoring both, so
        // every retry starts from the same pristine state (ADR-0004).
        Checkpoint checkpoint = new Checkpoint(player, dragon);

        Player currentPlayer = player;

        while (true)
        {
            Combat combat = new Combat(currentPlayer, dragon, messages);
            bool playerWon = combat.StartCombat();

            if (combat.PlayerRetreated)
                return; // combat already printed the retreat message; never a retry

            if (playerWon)
            {
                EndGame(true, false, messages);
                return;
            }

            // Defeat: print the "defeat" message once, then ask about a retry.
            EndGame(false, false, messages);

            if (!PromptForRetry(messages))
                return; // "no" ends the game; the defeat message is not re-printed

            // "Yes": restore a fresh, pristine player and heal the same Smolderfang
            // back to full, then loop straight back into the fight.
            currentPlayer = checkpoint.Restore(dragon);
        }
    }

    // Re-prompts on invalid input until the player answers yes or no, mirroring
    // PromptForPath. IsValidRetryChoice is the parallel tested seam.
    private bool PromptForRetry(Messages messages)
    {
        while (true)
        {
            Console.WriteLine(messages.GetMessage("retry_prompt"));
            Console.Write(messages.GetMessage("enter_choice"));
            string? input = Console.ReadLine()?.Trim().ToLower();

            if (input == "y" || input == "yes")
                return true;

            if (input == "n" || input == "no")
                return false;

            Console.WriteLine(messages.GetMessage("retry_invalid"));
        }
    }
}
