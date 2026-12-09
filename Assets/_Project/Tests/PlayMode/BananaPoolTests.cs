using System.Collections;
using BillionBananas.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BillionBananas.Tests
{
    public class BananaPoolTests
    {
        private TestRig _rig;

        [SetUp]
        public void SetUp() => _rig = TestRig.Create(3);

        [TearDown]
        public void TearDown() => _rig.Destroy();

        private static Vector3 Far(int i) => new Vector3(i * 2f, 50f, 0f);

        [Test]
        public void Spawn_UpToCapacity_AllActive()
        {
            for (int i = 0; i < 3; i++) Assert.IsNotNull(_rig.Pool.Spawn(Far(i), Quaternion.identity));
            Assert.AreEqual(3, _rig.Pool.ActiveCount);
        }

        [Test]
        public void RecycledBanana_ReturnsToPile()
        {
            var eco = _rig.Session.Economy;
            Assert.AreEqual(4L, _rig.Session.RequestTake(4));
            for (int i = 0; i < 4; i++) _rig.Pool.Spawn(Far(i), Quaternion.identity);
            Assert.AreEqual(3, _rig.Pool.ActiveCount);
            Assert.AreEqual(3L, eco.InFlight);
            Assert.AreEqual(EconomyState.TotalBananas - 3, eco.PileRemaining);
        }

        [Test]
        public void HeldBanana_IsNotRecycled()
        {
            _rig.Session.RequestTake(4);
            var first = _rig.Pool.Spawn(Far(0), Quaternion.identity);
            _rig.Pool.Spawn(Far(1), Quaternion.identity);
            var third = _rig.Pool.Spawn(Far(2), Quaternion.identity);
            first.IsHeld = true;
            var fourth = _rig.Pool.Spawn(Far(3), Quaternion.identity);
            // The recycled (second) instance may be reused for the 4th spawn, so check who stayed put.
            Assert.IsTrue(first.gameObject.activeSelf, "held banana must stay active");
            Assert.AreEqual(Far(0), first.transform.position, "held banana must not be recycled");
            Assert.AreEqual(Far(2), third.transform.position, "newer banana must not be recycled");
            Assert.AreEqual(Far(3), fourth.transform.position);
            Assert.AreNotSame(first, fourth);
            Assert.AreNotSame(third, fourth);
            Assert.AreEqual(3, _rig.Pool.ActiveCount);
        }

        [UnityTest]
        public IEnumerator FallenBanana_ReturnsToPile()
        {
            var eco = _rig.Session.Economy;
            _rig.Session.RequestTake(2);
            var a = _rig.Pool.Spawn(Far(0), Quaternion.identity);
            _rig.Pool.Spawn(Far(1), Quaternion.identity);
            a.transform.position = new Vector3(0f, -20f, 0f);
            a.Body.position = a.transform.position;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(1L, eco.InFlight);
            Assert.AreEqual(1, _rig.Pool.ActiveCount);
            Assert.AreEqual(EconomyState.TotalBananas - 1, eco.PileRemaining);
        }
    }
}
