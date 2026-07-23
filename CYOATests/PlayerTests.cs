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
}
