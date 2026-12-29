using UnityEngine;

namespace MonkeyHammer
{
    /// <summary>A hard-hat worker: tumbles out of a wreck, picks himself up, and runs off the edge of the board. Unhurt, just annoyed.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class Worker : MonoBehaviour
    {
        const float TumbleTime = 1.5f, RiseTime = 0.35f, Life = 14f, RunSpeed = 5.5f, HalfHeight = 0.55f;

        [SerializeField] Transform leftArm, rightArm, leftLeg, rightLeg;

        Rigidbody body;
        Quaternion fallen;
        Vector3 run;
        float time, down;

        public void Pop(Vector3 from, Vector3 direction)
        {
            body = GetComponent<Rigidbody>();
            time = down = 0f;
            var start = from + Vector3.up * 1.6f;
            transform.SetPositionAndRotation(start, Quaternion.LookRotation(direction));
            body.isKinematic = false;
            body.position = start;
            body.linearVelocity = direction * 3f + Vector3.up * 8f;
            body.angularVelocity = Quaternion.Euler(0, 90, 0) * direction * 11f;
        }

        /// <summary>Returns false once he is gone.</summary>
        public bool Tick(float dt)
        {
            time += dt;
            if (time < TumbleTime)
            {
                // Loose limbs while he is in the air.
                Pose(120f * Mathf.Sin(time * 23f), 70f * Mathf.Sin(time * 19f));
                return true;
            }
            if (!body.isKinematic)
            {
                body.isKinematic = true;
                fallen = transform.rotation;
                var level = Level.Current;
                run = level ? Flat.Direction(level.Player.transform.position, transform.position, transform.forward) : transform.forward;
            }
            if (time < TumbleTime + RiseTime)
            {
                float t = (time - TumbleTime) / RiseTime;
                transform.rotation = Quaternion.Slerp(fallen, Quaternion.LookRotation(run), t);
                var p = transform.position;
                p.y = Mathf.Lerp(p.y, HalfHeight, t);
                transform.position = p;
                return true;
            }
            bool falling = down > 0f || Level.Current && !Level.Current.IsOnBoard(transform.position);
            if (falling) down += dt;
            float hop = Mathf.Abs(Mathf.Sin(time * 13f)) * 0.16f;
            var next = transform.position + run * (RunSpeed * dt * (falling ? 0.5f : 1f));
            // A moment in the air before he notices.
            next.y = HalfHeight + (falling ? -14f * Mathf.Max(0f, down - 0.35f) * Mathf.Max(0f, down - 0.35f) : hop);
            transform.SetPositionAndRotation(next, Quaternion.LookRotation(run) * Quaternion.Euler(falling ? 0f : 14f, 0, 0));
            float step = Mathf.Sin(time * 26f);
            leftArm.localRotation = Quaternion.Euler(-160f + 25f * step, 0, -14f);
            rightArm.localRotation = Quaternion.Euler(-160f - 25f * step, 0, 14f);
            leftLeg.localRotation = Quaternion.Euler(55f * step, 0, 0);
            rightLeg.localRotation = Quaternion.Euler(-55f * step, 0, 0);
            return time < Life && next.y > -14f;
        }

        void Pose(float arms, float legs)
        {
            leftArm.localRotation = Quaternion.Euler(arms, 0, -50f);
            rightArm.localRotation = Quaternion.Euler(-arms, 0, 50f);
            leftLeg.localRotation = Quaternion.Euler(legs, 0, 0);
            rightLeg.localRotation = Quaternion.Euler(-legs, 0, 0);
        }
    }
}
