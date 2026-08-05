[TestClass]
public class MerchantTests
{
    private Messages CreateEnglishMessages()
    {
        Messages messages = new Messages();
        messages.SetCurrentLanguage("English");
        messages.ReadDictionary();
        return messages;
    }

    private Player CreatePlayer(int gold) => new Player
    {
        Name = "TestHero",
        Race = "Human",
        Occupation = "Fighter",
        Strength = 15,
        Agility = 12,
        HealthPoints = 25,
        Gold = gold,
        Weapon = new Weapon("long sword", 12, "-)=====>")
    };

    private Merchant CreateMerchant(int gold) =>
        new Merchant(CreatePlayer(gold), CreateEnglishMessages());

    // --- CanAfford boundaries ---

    [TestMethod]
    public void CanAfford_Weapon_FalseJustBelowPrice()
    {
        Assert.IsFalse(CreateMerchant(39).CanAfford(Merchant.Item.Weapon));
    }

    [TestMethod]
    public void CanAfford_Weapon_TrueAtExactPrice()
    {
        Assert.IsTrue(CreateMerchant(40).CanAfford(Merchant.Item.Weapon));
    }

    [TestMethod]
    public void CanAfford_Armor_FalseJustBelowPrice()
    {
        Assert.IsFalse(CreateMerchant(59).CanAfford(Merchant.Item.Armor));
    }

    [TestMethod]
    public void CanAfford_Armor_TrueAtExactPrice()
    {
        Assert.IsTrue(CreateMerchant(60).CanAfford(Merchant.Item.Armor));
    }

    // --- Successful purchases mutate the player ---

    [TestMethod]
    public void TryPurchase_Weapon_DeductsGoldAndUpgradesWeapon()
    {
        Merchant merchant = CreateMerchant(100);
        int originalDamage = merchant.player.Weapon!.MaxDamage;

        Merchant.PurchaseResult result = merchant.TryPurchase(Merchant.Item.Weapon);

        Assert.AreEqual(Merchant.PurchaseResult.Success, result);
        Assert.AreEqual(60, merchant.player.Gold);
        Assert.AreEqual(originalDamage + Merchant.WeaponDamageBonus, merchant.player.Weapon.MaxDamage);
        Assert.IsTrue(merchant.player.WeaponUpgraded);
    }

    [TestMethod]
    public void TryPurchase_Armor_DeductsGoldAndSetsArmor()
    {
        Merchant merchant = CreateMerchant(100);

        Merchant.PurchaseResult result = merchant.TryPurchase(Merchant.Item.Armor);

        Assert.AreEqual(Merchant.PurchaseResult.Success, result);
        Assert.AreEqual(40, merchant.player.Gold);
        Assert.AreEqual(Merchant.ArmorProtection, merchant.player.Armor);
    }

    // --- Buy-once ---

    [TestMethod]
    public void TryPurchase_Armor_SecondTimeIsNoOp()
    {
        Merchant merchant = CreateMerchant(100);
        merchant.TryPurchase(Merchant.Item.Armor);
        int goldAfterFirst = merchant.player.Gold;

        Merchant.PurchaseResult result = merchant.TryPurchase(Merchant.Item.Armor);

        Assert.AreEqual(Merchant.PurchaseResult.AlreadyOwned, result);
        Assert.AreEqual(goldAfterFirst, merchant.player.Gold);
        Assert.AreEqual(Merchant.ArmorProtection, merchant.player.Armor);
    }

    [TestMethod]
    public void TryPurchase_Weapon_SecondTimeDoesNotStackDamage()
    {
        Merchant merchant = CreateMerchant(100);
        merchant.TryPurchase(Merchant.Item.Weapon);
        int goldAfterFirst = merchant.player.Gold;
        int damageAfterFirst = merchant.player.Weapon!.MaxDamage;

        Merchant.PurchaseResult result = merchant.TryPurchase(Merchant.Item.Weapon);

        Assert.AreEqual(Merchant.PurchaseResult.AlreadyOwned, result);
        Assert.AreEqual(goldAfterFirst, merchant.player.Gold);
        Assert.AreEqual(damageAfterFirst, merchant.player.Weapon.MaxDamage);
    }

    // --- Can't afford ---

    [TestMethod]
    public void TryPurchase_Armor_WhenBroke_IsNoOp()
    {
        Merchant merchant = CreateMerchant(50);

        Merchant.PurchaseResult result = merchant.TryPurchase(Merchant.Item.Armor);

        Assert.AreEqual(Merchant.PurchaseResult.CannotAfford, result);
        Assert.AreEqual(50, merchant.player.Gold);
        Assert.AreEqual(0, merchant.player.Armor);
    }

    [TestMethod]
    public void TryPurchase_Weapon_WithNoWeapon_ReturnsNoWeaponAndKeepsGold()
    {
        Player player = CreatePlayer(100);
        player.Weapon = null;
        Merchant merchant = new Merchant(player, CreateEnglishMessages());

        Merchant.PurchaseResult result = merchant.TryPurchase(Merchant.Item.Weapon);

        Assert.AreEqual(Merchant.PurchaseResult.NoWeapon, result);
        Assert.AreEqual(100, player.Gold);
        Assert.IsFalse(player.WeaponUpgraded);
    }

    // --- Re-offer of unsold items ---

    [TestMethod]
    public void UnsoldItems_ListsAllThreeInitially()
    {
        Merchant merchant = CreateMerchant(100);

        List<Merchant.Item> unsold = merchant.UnsoldItems();

        CollectionAssert.AreEquivalent(
            new[] { Merchant.Item.Armor, Merchant.Item.Weapon, Merchant.Item.Potion }, unsold);
    }

    [TestMethod]
    public void UnsoldItems_ExcludesPurchasedItem_ButKeepsDeclinedAffordableOne()
    {
        Merchant merchant = CreateMerchant(100);
        merchant.TryPurchase(Merchant.Item.Armor);

        List<Merchant.Item> unsold = merchant.UnsoldItems();

        // Armor is sold; the weapon was never bought and is still offered, and
        // the buy-many Potion is always offered.
        CollectionAssert.AreEquivalent(
            new[] { Merchant.Item.Weapon, Merchant.Item.Potion }, unsold);
    }

    // --- Potion: buy-many consumable ---

    [TestMethod]
    public void CanAfford_Potion_FalseJustBelowPrice()
    {
        Assert.IsFalse(CreateMerchant(14).CanAfford(Merchant.Item.Potion));
    }

    [TestMethod]
    public void CanAfford_Potion_TrueAtExactPrice()
    {
        Assert.IsTrue(CreateMerchant(15).CanAfford(Merchant.Item.Potion));
    }

    [TestMethod]
    public void CanAfford_Potion_TrueJustAbovePrice()
    {
        Assert.IsTrue(CreateMerchant(16).CanAfford(Merchant.Item.Potion));
    }

    [TestMethod]
    public void TryPurchase_Potion_DeductsGoldAndIncrementsCount()
    {
        Merchant merchant = CreateMerchant(100);

        Merchant.PurchaseResult result = merchant.TryPurchase(Merchant.Item.Potion);

        Assert.AreEqual(Merchant.PurchaseResult.Success, result);
        Assert.AreEqual(85, merchant.player.Gold);
        Assert.AreEqual(1, merchant.player.PotionCount);
    }

    [TestMethod]
    public void TryPurchase_Potion_SecondTimeSucceedsAgain_BuyMany()
    {
        Merchant merchant = CreateMerchant(100);
        merchant.TryPurchase(Merchant.Item.Potion);

        Merchant.PurchaseResult result = merchant.TryPurchase(Merchant.Item.Potion);

        // Never AlreadyOwned: the count climbs and Gold is deducted again.
        Assert.AreEqual(Merchant.PurchaseResult.Success, result);
        Assert.AreEqual(70, merchant.player.Gold);
        Assert.AreEqual(2, merchant.player.PotionCount);
    }

    [TestMethod]
    public void IsSold_Potion_AlwaysFalse_EvenAfterPurchases()
    {
        Merchant merchant = CreateMerchant(100);

        Assert.IsFalse(merchant.IsSold(Merchant.Item.Potion));

        merchant.TryPurchase(Merchant.Item.Potion);
        merchant.TryPurchase(Merchant.Item.Potion);

        Assert.IsFalse(merchant.IsSold(Merchant.Item.Potion));
        CollectionAssert.Contains(merchant.UnsoldItems(), Merchant.Item.Potion);
    }

    [TestMethod]
    public void TryPurchase_Potion_WhenBroke_IsNoOp()
    {
        Merchant merchant = CreateMerchant(14);

        Merchant.PurchaseResult result = merchant.TryPurchase(Merchant.Item.Potion);

        Assert.AreEqual(Merchant.PurchaseResult.CannotAfford, result);
        Assert.AreEqual(14, merchant.player.Gold);
        Assert.AreEqual(0, merchant.player.PotionCount);
    }
}
