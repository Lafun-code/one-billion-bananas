using BillionBananas.Core;
using BillionBananas.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace BillionBananas.Tests
{
    public class PrestigeTests
    {
        [Test]
        public void LastBanana_Completes_ThenPrestigeStartsANewRun()
        {
            var go = new GameObject("Session");
            var carry = ScriptableObject.CreateInstance<UpgradeDefinition>();
            try
            {
                carry.Id = "carry";
                carry.MaxLevel = 3;
                carry.BaseCost = 1;
                var session = go.AddComponent<GameSession>();
                session.Catalog = new[] { carry };
                int completed = 0, prestiged = 0;
                session.Completed += () => completed++;
                session.Prestiged += () => prestiged++;

                Assert.IsFalse(session.RequestPrestige(), "no prestige before the finale");
                session.Economy.AddMoney(10);
                Assert.IsTrue(session.RequestBuyUpgrade(carry));

                session.RequestDebugAlmostFinish();
                Assert.AreEqual(1L, session.Economy.PileRemaining);
                Assert.AreEqual(0, completed);
                long taken = session.RequestTake(1);
                session.RequestSell(taken);
                Assert.AreEqual(1, completed);
                Assert.AreEqual(1L, session.Stats.ByHand);
                Assert.AreEqual(PileStages.Empty, session.PileStage);

                Assert.IsTrue(session.RequestPrestige());
                Assert.AreEqual(1, prestiged);
                Assert.AreEqual(1, session.Legends);
                Assert.AreEqual(EconomyState.TotalBananas, session.Economy.PileRemaining);
                Assert.AreEqual(0.0, session.Economy.Money);
                Assert.AreEqual(0, session.Upgrades.GetLevel(carry));
                Assert.AreEqual(0, session.PileStage);
                Assert.AreEqual(1.25, session.CurrentBananaValue, 1e-9, "Efsane +25%");
                Assert.AreEqual(0L, session.Stats.ByHand);
                Assert.IsFalse(session.RequestPrestige(), "only once per finished run");
            }
            finally
            {
                Object.Destroy(go);
                Object.Destroy(carry);
            }
        }
    }
}
