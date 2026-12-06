using UnityEngine;

namespace BillionBananas.Gameplay
{
    /// <summary>Decor: keeps a <see cref="CarrierBananaVisual"/> full (cannon ammo crate).</summary>
    public sealed class CarrierAlwaysFull : MonoBehaviour
    {
        public CarrierBananaVisual Heap;

        private void Start()
        {
            if (Heap != null) Heap.SetFill(1, 1);
        }
    }
}
