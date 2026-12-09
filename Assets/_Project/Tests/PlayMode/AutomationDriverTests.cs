using BillionBananas.Core;
using BillionBananas.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace BillionBananas.Tests
{
    public class AutomationDriverTests
    {
        [Test]
        public void Driver_MovesBananasFromPileToPit_AndPaysCoins()
        {
            var go = new GameObject("Session");
            var conveyor = ScriptableObject.CreateInstance<UpgradeDefinition>();
            try
            {
                conveyor.Id = "conveyor";
                conveyor.Branch = UpgradeBranch.Automation;
                conveyor.MaxLevel = 1;
                conveyor.BaseCost = 0;
                conveyor.Mode = ValueMode.Add;
                conveyor.PerLevel = 2000;
                var session = go.AddComponent<GameSession>();
                session.Catalog = new[] { conveyor };
                go.SetActive(false);
                var driver = go.AddComponent<AutomationDriver>();
                driver.Session = session;
                go.SetActive(true);

                long movedEvents = 0;
                driver.Moved += (f, n) => movedEvents += n;
                driver.Tick(1.0);
                Assert.AreEqual(0L, session.Economy.BananasSold, "nothing before the conveyor is bought");

                Assert.IsTrue(session.RequestBuyUpgrade(conveyor));
                Assert.AreEqual(2000, driver.Rate(Facility.Conveyor), 1e-6);
                driver.Tick(1.0);
                Assert.AreEqual(2000L, session.Economy.BananasSold);
                Assert.AreEqual(2000L, movedEvents);
                Assert.AreEqual(2000.0 * BananaKinds.ExpectedMultiplier, session.Economy.Money, 1e-6, "machines earn the mean kind value");
                Assert.AreEqual(EconomyState.TotalBananas - 2000, session.Economy.PileRemaining);
                Assert.AreEqual(0L, session.Economy.InFlight);
            }
            finally
            {
                Object.Destroy(go);
                Object.Destroy(conveyor);
            }
        }
    }
}
