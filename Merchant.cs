// The merchant met on the South path. Sells a Magical Armor or a Magical
// Weapon, each buy-once, paid for in the player's Gold. RunShop drives the
// console loop; the purchase logic (CanAfford / TryPurchase / UnsoldItems)
// is pure and unit-tested, mirroring how Combat separates StartCombat from
// its testable pieces.
public class Merchant
{
    public const int ArmorPrice = 60;
    public const int WeaponPrice = 40;
    public const int PotionPrice = 15;
    public const int ArmorProtection = 3;
    public const int WeaponDamageBonus = 5;

    // Item now holds two kinds of thing: buy-once upgrades (Armor, Weapon) and a
    // buy-many consumable (Potion). The Potion special-cases in IsSold and
    // TryPurchase are the one place that distinction lives. See ADR-0003.
    public enum Item { Armor, Weapon, Potion }

    public enum PurchaseResult { Success, CannotAfford, AlreadyOwned, NoWeapon }

    public Player player { get; set; }
    public Messages messages { get; set; }

    public Merchant(Player player, Messages messages)
    {
        this.player = player;
        this.messages = messages;
    }

    public int PriceOf(Item item) => item switch
    {
        Item.Armor => ArmorPrice,
        Item.Weapon => WeaponPrice,
        Item.Potion => PotionPrice,
        _ => 0
    };

    // An item is "sold" when its effect is already on the player. Armor is a
    // flat value that starts at 0; the weapon needs an explicit flag because
    // "already enchanted" can't be inferred from MaxDamage alone.
    public bool IsSold(Item item)
    {
        // Consumable, not buy-once: a Potion is never "sold", so it is always
        // listed and UnsoldItems always includes it, no matter how many are held.
        if (item == Item.Potion)
            return false;

        return item == Item.Armor ? player.Armor > 0 : player.WeaponUpgraded;
    }

    public bool CanAfford(Item item) => player.Gold >= PriceOf(item);

    public List<Item> UnsoldItems()
    {
        var items = new List<Item>();
        if (!IsSold(Item.Armor)) items.Add(Item.Armor);
        if (!IsSold(Item.Weapon)) items.Add(Item.Weapon);
        if (!IsSold(Item.Potion)) items.Add(Item.Potion);
        return items;
    }

    public PurchaseResult TryPurchase(Item item)
    {
        if (IsSold(item))
            return PurchaseResult.AlreadyOwned;

        if (!CanAfford(item))
            return PurchaseResult.CannotAfford;

        if (item == Item.Armor)
        {
            player.Gold -= ArmorPrice;
            player.Armor = ArmorProtection;
            return PurchaseResult.Success;
        }

        // Consumable, not buy-once: spend Gold and add one to the player's
        // supply. No ownership flag flips, so IsSold(Potion) stays false and the
        // Potion can be bought again — this is the buy-many special case.
        if (item == Item.Potion)
        {
            player.Gold -= PotionPrice;
            player.PotionCount++;
            return PurchaseResult.Success;
        }

        // Weapon: enchant the existing occupation weapon in place.
        if (player.Weapon == null)
            return PurchaseResult.NoWeapon;

        player.Gold -= WeaponPrice;
        player.Weapon.MaxDamage += WeaponDamageBonus;
        player.WeaponUpgraded = true;
        return PurchaseResult.Success;
    }

    public void RunShop()
    {
        Console.WriteLine(messages.GetMessage("merchant_greeting"));

        while (true)
        {
            List<Item> unsold = UnsoldItems();

            // Only the truly-empty shelf ends the visit outright. A player who
            // simply can't afford anything still sees the wares and prices and
            // chooses Leave for themselves — the shop stays transparent.
            if (unsold.Count == 0)
            {
                Console.WriteLine(messages.GetMessage("merchant_sold_out"));
                return;
            }

            Console.WriteLine(string.Format(messages.GetMessage("merchant_gold_balance"), player.Gold));
            Console.WriteLine(messages.GetMessage("merchant_menu_header"));

            if (unsold.Contains(Item.Armor))
                Console.WriteLine(string.Format(messages.GetMessage("merchant_item_armor"), ArmorPrice));
            if (unsold.Contains(Item.Weapon))
                Console.WriteLine(string.Format(messages.GetMessage("merchant_item_weapon"), WeaponPrice));
            if (unsold.Contains(Item.Potion))
                Console.WriteLine(string.Format(messages.GetMessage("merchant_item_potion"), PotionPrice));

            Console.WriteLine(messages.GetMessage("merchant_leave_option"));
            Console.Write(messages.GetMessage("enter_choice"));

            string? input = Console.ReadLine()?.Trim().ToLower();

            if (input == "l" || input == "leave")
            {
                Console.WriteLine(messages.GetMessage("merchant_farewell"));
                return;
            }

            Item? chosen = input switch
            {
                "a" or "armor" => Item.Armor,
                "w" or "weapon" => Item.Weapon,
                "p" or "potion" => Item.Potion,
                _ => (Item?)null
            };

            if (chosen == null)
            {
                Console.WriteLine(messages.GetMessage("invalid"));
                continue;
            }

            switch (TryPurchase(chosen.Value))
            {
                case PurchaseResult.Success:
                    // The Potion confirmation also reports the running supply,
                    // since it is the one item the player can hold several of.
                    if (chosen.Value == Item.Potion)
                        Console.WriteLine(string.Format(
                            messages.GetMessage("merchant_potion_purchased"),
                            player.Gold, player.PotionCount));
                    else
                        Console.WriteLine(string.Format(
                            messages.GetMessage("merchant_purchase_success"), player.Gold));
                    break;
                case PurchaseResult.CannotAfford:
                    Console.WriteLine(messages.GetMessage("merchant_cannot_afford"));
                    break;
                case PurchaseResult.AlreadyOwned:
                    Console.WriteLine(messages.GetMessage("merchant_already_owned"));
                    break;
                case PurchaseResult.NoWeapon:
                    Console.WriteLine(messages.GetMessage("merchant_no_weapon"));
                    break;
            }
        }
    }
}
