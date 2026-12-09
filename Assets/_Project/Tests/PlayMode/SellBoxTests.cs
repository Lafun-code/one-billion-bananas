using System.Collections;
using BillionBananas.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BillionBananas.Tests
{
    public class SellBoxTests
    {
        private TestRig _rig;
        private SellBox _box;

        [SetUp]
        public void SetUp()
        {
            _rig = TestRig.Create(10);
            var go = _rig.Own(new GameObject("TestSellBox"));
            go.transform.position = new Vector3(100f, 0f, 0f);
            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(2f, 1f, 2f);
            _box = go.AddComponent<SellBox>();
            _box.Session = _rig.Session;
            _box.Pool = _rig.Pool;
        }

        [TearDown]
        public void TearDown() => _rig.Destroy();

        private IEnumerator WaitUntilSold(long count, float timeout)
        {
            float end = Time.time + timeout;
            while (_rig.Session.Economy.BananasSold < count && Time.time < end)
                yield return new WaitForFixedUpdate();
        }

        [UnityTest]
        public IEnumerator SellBox_SellsThrownBanana()
        {
            _rig.Session.RequestTake(1);
            _rig.Pool.Spawn(new Vector3(100f, 2f, 0f), Quaternion.identity);
            yield return WaitUntilSold(1, 2f);
            Assert.AreEqual(1L, _rig.Session.Economy.BananasSold);
            Assert.AreEqual(1.0, _rig.Session.Economy.Money, 1e-9);
            Assert.AreEqual(0, _rig.Pool.ActiveCount);
        }

        [UnityTest]
        public IEnumerator SellBox_SellsBananaOnlyOnce()
        {
            var second = _box.gameObject.AddComponent<BoxCollider>();
            second.isTrigger = true;
            second.size = new Vector3(2f, 1f, 2f);
            second.center = new Vector3(0f, 0.2f, 0f);
            long sales = 0;
            _box.Sold += (count, pos) => sales += count;
            _rig.Session.RequestTake(1);
            _rig.Pool.Spawn(new Vector3(100f, 2f, 0f), Quaternion.identity);
            yield return WaitUntilSold(1, 2f);
            for (int i = 0; i < 10; i++) yield return new WaitForFixedUpdate();
            Assert.AreEqual(1L, _rig.Session.Economy.BananasSold);
            Assert.AreEqual(1L, sales);
        }

        [UnityTest]
        public IEnumerator SellBox_IgnoresHeldBanana()
        {
            _rig.Session.RequestTake(1);
            var b = _rig.Pool.Spawn(new Vector3(104f, 0f, 0f), Quaternion.identity);
            b.SetHeld(true);
            for (int i = 0; i <= 20; i++)
            {
                b.Body.MovePosition(new Vector3(104f - i * 0.2f, 0f, 0f));
                yield return new WaitForFixedUpdate();
            }
            for (int i = 0; i < 10; i++) yield return new WaitForFixedUpdate();
            Assert.AreEqual(0L, _rig.Session.Economy.BananasSold);
            Assert.AreEqual(1, _rig.Pool.ActiveCount);
        }

        [Test]
        public void SellBulk_SellsCount()
        {
            _rig.Session.RequestTake(50);
            _box.SellBulk(50);
            Assert.AreEqual(50L, _rig.Session.Economy.BananasSold);
            Assert.AreEqual(50.0, _rig.Session.Economy.Money, 1e-9);
        }
    }
}
