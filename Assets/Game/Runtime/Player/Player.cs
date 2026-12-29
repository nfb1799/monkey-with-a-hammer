using System.Collections.Generic;
using UnityEngine;

namespace MonkeyHammer
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class Player : MonoBehaviour, IDamageable
    {
        enum Action { None, Roll, Swing, SlamDrop, SlamRecover }

        const float BodyRadius = 0.45f;

        [SerializeField] PlayerDef def;
        [SerializeField] Transform facing, body, hammer;
        [SerializeField] Transform leftLeg, rightLeg;
        [SerializeField] GameObject slamRing, coverRing;

        readonly HashSet<Collider> struck = new HashSet<Collider>();
        readonly Collider[] found = new Collider[64];
        CharacterController controller;
        DeviceControls devices;
        Level level;
        Action action;
        Vector3 rollDirection;
        float actionTime, rollReadyIn, rollBuffer, swingBuffer, charge, invulnerable, walked, stride, endTime;
        Vector3 bodyHome;

        /// <summary>Where the inputs come from. Tests put a bot here.</summary>
        public IPlayerControls Controls { get; set; }
        public PlayerDef Def => def;
        public int Health { get; private set; }
        public Vector3 Aim { get; private set; } = Vector3.forward;
        public bool IsRolling => action == Action.Roll;
        bool Charged => charge >= def.slamCharge;

        public void Begin(Level owner)
        {
            level = owner;
            Health = def.health;
            bodyHome = body.localPosition;
            controller = GetComponent<CharacterController>();
            Controls ??= devices = new DeviceControls();
            slamRing.transform.localScale = new Vector3(def.slamRadius * 2f, 1f, def.slamRadius * 2f);
            slamRing.SetActive(false);
            coverRing.SetActive(false);
        }

        void OnDestroy() => devices?.Dispose();

        public void TakeHit(in Hit hit)
        {
            if (!level.Running || IsRolling || invulnerable > 0f || hit.Amount <= 0) return;
            Health = Mathf.Max(0, Health - hit.Amount);
            invulnerable = def.invulnerableAfterHit;
            GameEvents.RaisePlayerHit(Health);
            GameEvents.Raise(Cue.PlayerHurt, transform.position);
            if (Health == 0) level.End(false, hit.Cause, (hit.Source as Structure)?.Def.attack.tip);
        }

        /// <summary>Does something of this size touch the monkey while it moves this far?</summary>
        public bool IsTouchedBy(Vector3 from, Vector3 direction, float distance, float radius)
        {
            var toMe = Flat.Of(transform.position - from);
            float along = Mathf.Clamp(Vector3.Dot(toMe, direction), 0f, distance);
            float reach = BodyRadius + radius;
            return (toMe - direction * along).sqrMagnitude <= reach * reach;
        }

        void Update()
        {
            coverRing.SetActive(level.PlayerHidden);
            if (!level.Running) { slamRing.SetActive(false); if (level.Ended) EndPose(Time.deltaTime); else facing.rotation = Quaternion.Euler(0, 205f, 0); return; }
            float dt = Time.deltaTime;
            var inputs = Controls.Read(transform.position);
            rollReadyIn -= dt;
            invulnerable -= dt;
            rollBuffer = inputs.RollPressed ? def.inputBuffer : rollBuffer - dt;
            swingBuffer = inputs.SwingPressed ? def.inputBuffer : swingBuffer - dt;

            // The direction of a swing or slam is fixed once it starts.
            if (inputs.Aim != Vector3.zero && action == Action.None) Aim = inputs.Aim;

            AdvanceAction(dt);
            StartActions(inputs);

            bool slamming = action == Action.SlamDrop || action == Action.SlamRecover;
            if (inputs.SwingHeld && !IsRolling && !slamming) charge += dt;
            else if (!slamming)
            {
                if (Charged && !IsRolling) Begin(Action.SlamDrop);
                charge = 0f;
            }

            Move(inputs.Move, dt);
            Pose();
        }

        void Begin(Action next)
        {
            action = next;
            actionTime = 0f;
            struck.Clear();
        }

        void StartActions(in PlayerInputs inputs)
        {
            // Rolling cancels a swing, but not a slam.
            if (rollBuffer > 0f && rollReadyIn <= 0f && (action == Action.None || action == Action.Swing))
            {
                rollDirection = inputs.Move.sqrMagnitude > 0.01f ? inputs.Move.normalized : Aim;
                rollReadyIn = def.rollCooldown;
                rollBuffer = charge = 0f;
                Begin(Action.Roll);
                GameEvents.Raise(Cue.Roll, transform.position);
            }
            else if (swingBuffer > 0f && action == Action.None)
            {
                swingBuffer = 0f;
                if (inputs.Aim != Vector3.zero) Aim = inputs.Aim;
                Begin(Action.Swing);
                GameEvents.Raise(Cue.Swing, transform.position);
            }
        }

        void AdvanceAction(float dt)
        {
            if (action == Action.None) return;
            float before = actionTime;
            actionTime += dt;
            switch (action)
            {
                case Action.Roll:
                    if (actionTime >= def.rollTime) Begin(Action.None);
                    break;
                case Action.Swing:
                    if (actionTime >= def.swingHits.x && before <= def.swingHits.y) SwingHits();
                    if (actionTime >= def.swingTime) Begin(Action.None);
                    break;
                case Action.SlamDrop:
                    if (actionTime < def.slamDrop) break;
                    SlamHits();
                    Begin(Action.SlamRecover);
                    break;
                case Action.SlamRecover:
                    if (actionTime >= def.slamRecovery) { charge = 0f; Begin(Action.None); }
                    break;
            }
        }

        void SwingHits()
        {
            var me = transform.position;
            if (level.Projectiles.Bat(me, Aim, def.batRadius, def.swingArc * 0.5f) > 0) GameEvents.Raise(Cue.Bat, me + Aim);
            level.Forest.Extinguish(me, Aim, def.swingRadius, def.swingArc * 0.5f);
            int n = Physics.OverlapSphereNonAlloc(me + Vector3.up, def.swingRadius, found, Layers.TowerMask);
            for (int i = 0; i < n; i++)
            {
                var direction = Flat.Direction(me, found[i].transform.position, Aim);
                if (Vector3.Angle(Aim, direction) > def.swingArc * 0.5f || !struck.Add(found[i])) continue;
                found[i].GetComponentInParent<IDamageable>()?.TakeHit(new Hit(this, def.swingDamage, HitType.Swing, direction));
            }
        }

        void SlamHits()
        {
            var me = transform.position;
            GameEvents.Raise(Cue.Slam, me + Aim * 1.8f);
            int n = Physics.OverlapSphereNonAlloc(me, def.slamRadius, found, Layers.TowerMask | Layers.TreeMask);
            for (int i = 0; i < n; i++)
            {
                bool tree = found[i].gameObject.layer == Layers.Tree;
                found[i].GetComponentInParent<IDamageable>()?.TakeHit(new Hit(this, tree ? int.MaxValue : def.slamDamage,
                    HitType.Slam, Flat.Direction(me, found[i].transform.position, Aim)));
            }
        }

        void Move(Vector3 input, float dt)
        {
            Vector3 velocity;
            if (action == Action.Roll) velocity = rollDirection * (def.rollDistance / def.rollTime);
            else if (action == Action.SlamDrop || action == Action.SlamRecover) velocity = Vector3.zero;
            else
            {
                float scale = action == Action.Swing ? def.swingMoveScale : charge > def.swingTime ? def.chargeMoveScale : 1f;
                velocity = input * (def.moveSpeed * scale);
            }
            controller.Move(velocity * dt);
            walked += velocity.magnitude * dt;
            stride = Mathf.MoveTowards(stride, action == Action.Roll ? 0f : Mathf.Clamp01(velocity.magnitude / def.moveSpeed), dt * 8f);
            var p = level.ClampToBounds(transform.position);
            p.y = 0f;
            if (p == transform.position) return;
            transform.position = p;
            Physics.SyncTransforms();
        }

        // A hop for a win, flat on his back for a loss.
        void EndPose(float dt)
        {
            endTime += dt;
            body.gameObject.SetActive(true);
            if (level.Won)
            {
                float hop = Mathf.Abs(Mathf.Sin(endTime * 7f));
                body.localPosition = bodyHome + Vector3.up * (0.7f * hop);
                body.localRotation = Quaternion.Euler(0, 0, 10f * Mathf.Sin(endTime * 7f));
                facing.Rotate(0, 200f * dt, 0);
                hammer.localRotation = Quaternion.Euler(-100f + 20f * hop, 0, 0);
                return;
            }
            float t = Mathf.Clamp01(endTime / 0.45f), fall = t * t;
            float bounce = endTime > 0.45f ? Mathf.Abs(Mathf.Sin((endTime - 0.45f) * 11f)) * Mathf.Exp(-(endTime - 0.45f) * 7f) * 14f : 0f;
            body.localRotation = Quaternion.Euler(-88f * fall + bounce, 0, 0);
            body.localPosition = bodyHome + Vector3.down * (0.45f * fall);
            leftLeg.localRotation = Quaternion.Euler(-30f * fall, 0, 0);
            rightLeg.localRotation = Quaternion.Euler(-10f * fall, 0, 0);
        }

        void Pose()
        {
            facing.rotation = Quaternion.LookRotation(Aim);
            body.gameObject.SetActive(invulnerable <= 0f || Mathf.Repeat(invulnerable, 0.16f) > 0.06f);
            // A stiff wooden waddle.
            float step = Mathf.Sin(walked * 3.2f) * stride;
            leftLeg.localRotation = Quaternion.Euler(step * 40f, 0, 0);
            rightLeg.localRotation = Quaternion.Euler(-step * 40f, 0, 0);
            body.localRotation = Quaternion.Euler(0, 0, step * 7f);
            // The hammer is too big for him: it drags him round, and after a slam it lifts him off his feet.
            if (action == Action.Swing)
            {
                float t = Mathf.Clamp01(actionTime / def.swingTime);
                body.localRotation = Quaternion.Euler(8f * Mathf.Sin(t * Mathf.PI), Mathf.Sin(t * Mathf.PI * 2f) * 38f, -16f * Mathf.Sin(t * Mathf.PI));
            }
            else if (action == Action.SlamRecover)
            {
                float t = Mathf.Clamp01(actionTime / def.slamRecovery), kick = Mathf.Sin(t * Mathf.PI);
                body.localRotation = Quaternion.Euler(48f * kick, 0, 14f * Mathf.Sin(t * 14f) * (1f - t));
                leftLeg.localRotation = Quaternion.Euler(70f * kick, 0, 0);
                rightLeg.localRotation = Quaternion.Euler(45f * kick, 0, 0);
            }
            if (IsRolling)
            {
                var axis = facing.InverseTransformDirection(Vector3.Cross(Vector3.up, rollDirection));
                body.localRotation = Quaternion.AngleAxis(360f * actionTime / def.rollTime, axis);
            }

            // Yaw swings the hammer round the monkey; pitch lifts it overhead (negative) or drops it to the ground.
            float yaw = 75f, pitch = -28f;
            float lift = Mathf.Clamp01((charge - def.swingTime) / Mathf.Max(0.01f, def.slamCharge - def.swingTime));
            if (action == Action.Swing)
                { yaw = Mathf.Lerp(def.swingArc * 0.5f, -def.swingArc * 0.5f, Mathf.Clamp01(actionTime / def.swingHits.y)); pitch = 0f; }
            else if (action == Action.SlamDrop) { yaw = 0f; pitch = Mathf.Lerp(-110f, 20f, actionTime / def.slamDrop); }
            else if (action == Action.SlamRecover) { yaw = 0f; pitch = 20f; }
            else if (lift > 0f) { yaw = Mathf.Lerp(75f, 0f, lift); pitch = Mathf.Lerp(-28f, -110f, lift); }
            hammer.localRotation = Quaternion.Euler(pitch, yaw, 0f);
            slamRing.SetActive(Charged && action != Action.SlamRecover);
        }
    }
}
