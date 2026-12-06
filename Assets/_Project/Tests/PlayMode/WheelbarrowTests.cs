using System.Collections;
using BillionBananas.Core;
using BillionBananas.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BillionBananas.Tests
{
    public class WheelbarrowTests
    {
        private static readonly Vector3 Far = new Vector3(300f, 0f, 0f);
        private TestRig _rig;
        private SellBox _box;

        [SetUp]
        public void SetUp()
        {
            _rig = TestRig.Create(10);
            _box = _rig.Own(new GameObject("TestSellBox")).AddComponent<SellBox>();
            _box.Session = _rig.Session;
            _box.Pool = _rig.Pool;
        }

        [TearDown]
        public void TearDown() => _rig.Destroy();

        private void AssertConserved()
        {
            var eco = _rig.Session.Economy;
            Assert.AreEqual(EconomyState.TotalBananas, eco.PileRemaining + eco.BananasSold + eco.InFlight);
        }

        /// <summary>Wheelbarrow with a solid box collider and a trigger sensor child, like the prefab.</summary>
        private Wheelbarrow MakeWheelbarrow(Vector3 position, long capacity = 500)
        {
            var go = _rig.Own(new GameObject("TestWheelbarrow"));
            go.SetActive(false);
            go.transform.position = position;
            go.AddComponent<Rigidbody>();
            var solid = go.AddComponent<BoxCollider>();
            solid.size = new Vector3(0.8f, 0.5f, 1.2f);
            var sensor = new GameObject("Sensor");
            sensor.transform.SetParent(go.transform, false);
            var trigger = sensor.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(0.8f, 0.6f, 1.2f);
            var wb = go.AddComponent<Wheelbarrow>();
            wb.Session = _rig.Session;
            wb.Capacity = capacity;
            go.SetActive(true);
            return wb;
        }

        [Test]
        public void Fill_ClampsToCapacity_AndConserves()
        {
            var wb = MakeWheelbarrow(Far);
            Assert.AreEqual(500L, wb.Fill(_rig.Session, 800));
            Assert.AreEqual(500L, wb.Count);
            Assert.AreEqual(500L, _rig.Session.Economy.InFlight);
            Assert.AreEqual(0L, wb.Fill(_rig.Session, 10), "full wheelbarrow takes nothing");
            AssertConserved();
        }

        [Test]
        public void Fill_WhenPileShort_TakesRemaining()
        {
            var wb = MakeWheelbarrow(Far);
            _rig.Session.RequestTake(EconomyState.TotalBananas - 3);
            Assert.AreEqual(3L, wb.Fill(_rig.Session, 250));
            Assert.AreEqual(0L, _rig.Session.Economy.PileRemaining);
            AssertConserved();
        }

        [Test]
        public void FillFor_UsesRate()
        {
            var wb = MakeWheelbarrow(Far);
            wb.FillRate = 250f;
            long total = 0;
            for (int i = 0; i < 50; i++) total += wb.FillFor(_rig.Session, 0.02f);
            Assert.AreEqual(250L, total, 1L);
            Assert.AreEqual(total, wb.Count);
            AssertConserved();
        }

        [Test]
        public void EmptyInto_SellsAll_AndRaisesSold()
        {
            var wb = MakeWheelbarrow(Far);
            wb.Fill(_rig.Session, 400);
            long soldEvent = 0;
            _box.Sold += (n, _) => soldEvent += n;
            Assert.AreEqual(400L, wb.EmptyInto(_box));
            Assert.AreEqual(0L, wb.Count);
            Assert.AreEqual(400L, _rig.Session.Economy.BananasSold);
            Assert.AreEqual(400L, soldEvent);
            Assert.AreEqual(0L, wb.EmptyInto(_box), "empty wheelbarrow sells nothing");
            AssertConserved();
        }

        [UnityTest]
        public IEnumerator FallenWheelbarrow_ReturnsHome_KeepsCount()
        {
            var wb = MakeWheelbarrow(Far);
            wb.Fill(_rig.Session, 300);
            var body = wb.GetComponent<Rigidbody>();
            wb.transform.position = Far + Vector3.down * 30f;
            body.position = wb.transform.position;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.Greater(wb.transform.position.y, -1f, "returned to its spawn point");
            Assert.AreEqual(300L, wb.Count, "contents kept");
            AssertConserved();
        }

        [UnityTest]
        public IEnumerator SellRamp_SellsPushedWheelbarrowOnce()
        {
            var rampGo = _rig.Own(new GameObject("TestRamp"));
            rampGo.transform.position = Far + new Vector3(0f, 0f, 20f);
            var trigger = rampGo.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(3f, 2f, 3f);
            var ramp = rampGo.AddComponent<SellRamp>();
            ramp.Box = _box;

            var wb = MakeWheelbarrow(Far);
            wb.Fill(_rig.Session, 500);
            // Pushed = kinematic with solid colliders off; only the sensor trigger is live.
            wb.SetHeld(true, null);
            int soldEvents = 0;
            _box.Sold += (n, _) => soldEvents++;

            wb.GetComponent<Rigidbody>().MovePosition(rampGo.transform.position);
            for (int i = 0; i < 6; i++) yield return new WaitForFixedUpdate();

            Assert.AreEqual(0L, wb.Count);
            Assert.AreEqual(500L, _rig.Session.Economy.BananasSold);
            Assert.AreEqual(1, soldEvents, "staying in the ramp must not sell again");
            AssertConserved();
        }

        [Test]
        public void SetHeld_DisablesSolidColliders_KeepsSensor()
        {
            var wb = MakeWheelbarrow(Far);
            wb.SetHeld(true, null);
            var body = wb.GetComponent<Rigidbody>();
            Assert.IsTrue(body.isKinematic);
            foreach (var c in wb.GetComponentsInChildren<Collider>(true))
                Assert.AreEqual(c.isTrigger, c.enabled, c.name + ": only triggers stay enabled while held");
            wb.SetHeld(false, null);
            Assert.IsFalse(body.isKinematic);
            foreach (var c in wb.GetComponentsInChildren<Collider>(true)) Assert.IsTrue(c.enabled);
        }

        [Test]
        public void CapacityUpgrade_RaisesCapacity()
        {
            var def = ScriptableObject.CreateInstance<UpgradeDefinition>();
            def.Id = "test_wb_cap";
            def.MaxLevel = 3;
            def.BaseCost = 10;
            def.CostMultiplier = 1;
            def.Mode = ValueMode.Add;
            def.BaseValue = 500;
            def.PerLevel = 250;
            try
            {
                var wb = MakeWheelbarrow(Far, 500);
                wb.CapacityUpgrade = def;
                wb.enabled = false;
                wb.enabled = true; // re-subscribe with the upgrade assigned
                _rig.Session.Debug_AddMoney1000();
                Assert.IsTrue(_rig.Session.RequestBuyUpgrade(def));
                Assert.AreEqual(750L, wb.Capacity);
            }
            finally { Object.DestroyImmediate(def); }
        }
        [Test]
        public void Hands_PushAndRelease()
        {
            var wb = MakeWheelbarrow(Far);
            var playerGo = _rig.Own(new GameObject("TestPlayer"));
            playerGo.transform.position = Far + new Vector3(0f, 0f, -10f);
            var mover = playerGo.AddComponent<FirstPersonController>(); // no Actions: Update is inert
            var hands = playerGo.AddComponent<PlayerHands>();
            hands.Session = _rig.Session;
            hands.HoldAnchor = playerGo.transform;

            wb.Interact(hands);
            Assert.AreSame(wb, hands.HeldWheelbarrow);
            Assert.AreSame(wb, hands.HeldCarrier);
            Assert.IsTrue(wb.IsHeld);
            Assert.AreSame(playerGo.transform, wb.transform.parent);
            Assert.AreEqual(hands.WheelbarrowSpeedMultiplier, mover.SpeedMultiplier, 1e-5f);

            var bucket = _rig.Own(new GameObject("TestBucket")).AddComponent<Bucket>();
            hands.PickUpBucket(bucket);
            Assert.IsNull(hands.HeldBucket, "no bucket while pushing");

            hands.ReleaseWheelbarrow();
            Assert.IsNull(hands.HeldWheelbarrow);
            Assert.IsNull(hands.HeldCarrier);
            Assert.IsFalse(wb.IsHeld);
            Assert.IsNull(wb.transform.parent);
            Assert.IsFalse(wb.GetComponent<Rigidbody>().isKinematic);
            Assert.AreEqual(1f, mover.SpeedMultiplier, 1e-5f);
            Vector3 toWb = wb.transform.position - playerGo.transform.position;
            Assert.Greater(Vector3.Dot(toWb, playerGo.transform.forward), 0.5f, "released in front of the player");
        }
        [UnityTest]
        public IEnumerator BeachScene_UnlockFillAndSellAtRamp()
        {
            _rig.Destroy();
            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Beach_Prototype");
            yield return null;
            var session = Object.FindAnyObjectByType<GameSession>();
            var wb = Object.FindAnyObjectByType<Wheelbarrow>(FindObjectsInactive.Include);
            Assert.IsNotNull(wb, "scene has a wheelbarrow");
            Assert.IsFalse(wb.gameObject.activeSelf, "hidden until bought");

            for (int i = 0; i < 10; i++) session.Debug_AddMoney1000();
            foreach (var id in new[] { "carry", "carry", "bucket", "bucket_capacity", "wheelbarrow" })
                Assert.IsTrue(session.RequestBuyUpgrade(session.FindUpgrade(id)), id);
            Assert.IsTrue(wb.gameObject.activeSelf, "unlocked by the wheelbarrow upgrade");
            Assert.AreEqual(500L, wb.Capacity);

            var hands = Object.FindAnyObjectByType<PlayerHands>();
            wb.Interact(hands);
            Assert.AreSame(wb, hands.HeldWheelbarrow);
            Assert.AreEqual(500L, wb.Fill(session, 500));

            // Walk onto the ramp platform: the pushed wheelbarrow (1.35 m ahead) ends up in the ramp trigger.
            var ramp = Object.FindAnyObjectByType<SellRamp>();
            var cc = hands.GetComponent<CharacterController>();
            cc.enabled = false;
            Vector3 target = ramp.transform.position - Vector3.forward * hands.WheelbarrowHoldOffset.z;
            target.y = 0.55f;
            hands.transform.SetPositionAndRotation(target, Quaternion.identity);
            cc.enabled = true;
            for (int i = 0; i < 6; i++) yield return new WaitForFixedUpdate();

            var eco = session.Economy;
            Assert.AreEqual(0L, wb.Count, "emptied at the ramp");
            Assert.AreEqual(500L, eco.BananasSold);
            Assert.AreEqual(EconomyState.TotalBananas, eco.PileRemaining + eco.BananasSold + eco.InFlight);
        }
    }
}
