using UnityEngine;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// Cosmetic life for NPC figures (Petra, guards): the head turns toward a target within limits and
    /// the body breathes. Visual only; no game state.
    /// </summary>
    public sealed class CharacterIdle : MonoBehaviour
    {
        public Transform Head;
        public Transform Body;
        [Tooltip("Usually the player camera; found as Camera.main when empty.")]
        public Transform LookTarget;
        public float MaxYaw = 70f;
        public float MaxPitch = 25f;
        public float TurnSpeed = 4f;
        public float LookRange = 30f;
        public float BreathAmount = 0.02f;
        public float BreathRate = 1.4f;

        private Quaternion _headRest;
        private Vector3 _bodyRest;
        private float _phase;

        private void Awake()
        {
            if (Head != null) _headRest = Head.localRotation;
            if (Body != null) _bodyRest = Body.localScale;
            _phase = Random.value * 10f;
        }

        private void LateUpdate()
        {
            if (Body != null)
            {
                float b = 1f + Mathf.Sin((Time.time + _phase) * BreathRate * Mathf.PI * 2f) * BreathAmount;
                Body.localScale = new Vector3(_bodyRest.x * b, _bodyRest.y * (2f - b), _bodyRest.z * b);
            }
            if (Head == null) return;

            if (LookTarget == null && Camera.main != null) LookTarget = Camera.main.transform;
            Quaternion goal = _headRest;
            if (LookTarget != null && Head.parent != null)
            {
                Vector3 to = LookTarget.position - Head.position;
                if (to.sqrMagnitude < LookRange * LookRange)
                {
                    Vector3 local = Head.parent.InverseTransformDirection(to.normalized);
                    float yaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -MaxYaw, MaxYaw);
                    float pitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(local.y, -1f, 1f)) * Mathf.Rad2Deg, -MaxPitch, MaxPitch);
                    goal = Quaternion.Euler(pitch, yaw, 0f) * _headRest;
                }
            }
            Head.localRotation = Quaternion.Slerp(Head.localRotation, goal, 1f - Mathf.Exp(-TurnSpeed * Time.deltaTime));
        }
    }
}
