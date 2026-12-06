using UnityEngine;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// Trigger at the top of the sell ramp: a wheelbarrow (pushed or rolling) inside it is emptied into Box.
    /// OnTriggerStay so a wheelbarrow that is still being filled elsewhere and then parked here sells too;
    /// an empty wheelbarrow sells nothing, so staying inside never sells twice.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class SellRamp : MonoBehaviour
    {
        public SellBox Box;

        private void OnTriggerEnter(Collider other) => TrySell(other);
        private void OnTriggerStay(Collider other) => TrySell(other);

        private void TrySell(Collider other)
        {
            if (Box == null) return;
            var body = other.attachedRigidbody;
            var wb = body != null ? body.GetComponent<Wheelbarrow>() : other.GetComponentInParent<Wheelbarrow>();
            if (wb != null && wb.Count > 0) wb.EmptyInto(Box);
        }
    }
}
