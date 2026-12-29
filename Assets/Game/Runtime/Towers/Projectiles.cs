using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace MonkeyHammer
{
    /// <summary>Owns, pools and moves every projectile in the level.</summary>
    public sealed class Projectiles : MonoBehaviour
    {
        const float BlastShowTime = 0.25f;

        [SerializeField] Nail nailPrefab;
        [SerializeField] Shell shellPrefab;
        [SerializeField] Transform blastPrefab;

        readonly List<Projectile> live = new List<Projectile>();
        readonly List<(Transform ball, float time, float size)> blasts = new List<(Transform, float, float)>();
        readonly Collider[] found = new Collider[64];
        ObjectPool<Nail> nails;
        ObjectPool<Shell> shells;
        ObjectPool<Transform> balls;

        public Level Level { get; private set; }

        public void Begin(Level level)
        {
            Level = level;
            nails = PoolOf(nailPrefab);
            shells = PoolOf(shellPrefab);
            balls = PoolOf(blastPrefab);
        }

        ObjectPool<T> PoolOf<T>(T prefab) where T : Component => new ObjectPool<T>(
            () => Instantiate(prefab, transform), o => o.gameObject.SetActive(true), o => o.gameObject.SetActive(false));

        public void FireNail(Structure shooter, AttackDef attack, Vector3 from, Vector3 direction)
        {
            var nail = nails.Get();
            nail.Launch(this, shooter, attack, from, direction);
            live.Add(nail);
        }

        public void FireShell(Structure shooter, AttackDef attack, Vector3 from, Vector3 target)
        {
            var shell = shells.Get();
            shell.Launch(this, shooter, attack, from, target);
            live.Add(shell);
        }

        public void Release(Projectile p)
        {
            if (!live.Remove(p)) return;
            if (p is Nail nail) nails.Release(nail);
            else if (p is Shell shell) shells.Release(shell);
        }

        void Update()
        {
            if (Level.Running)
                for (int i = live.Count - 1; i >= 0; i--)
                    if (i < live.Count) live[i].Tick(Time.deltaTime);
            if (Level.Ended) while (live.Count > 0) Release(live[live.Count - 1]);

            for (int i = blasts.Count - 1; i >= 0; i--)
            {
                var (ball, time, size) = blasts[i];
                time += Time.deltaTime;
                if (time >= BlastShowTime) { balls.Release(ball); blasts.RemoveAt(i); continue; }
                float t = time / BlastShowTime;
                ball.localScale = Vector3.one * (size * Mathf.Sqrt(t));
                blasts[i] = (ball, time, size);
            }
        }

        /// <summary>Marks the trees a blast here would bring down.</summary>
        public void ThreatenBlast(Vector3 center, float radius)
        {
            int n = Physics.OverlapSphereNonAlloc(center, radius, found, Layers.TreeMask);
            for (int i = 0; i < n; i++) found[i].GetComponent<TreeView>().Threaten(found[i].transform.position - center);
        }

        /// <summary>Hurts trees always, the monkey unless he batted it, and towers only if he did.</summary>
        public void Blast(Structure shooter, AttackDef attack, Vector3 center, bool batted)
        {
            int n = Physics.OverlapSphereNonAlloc(center, attack.blastRadius, found, Layers.TreeMask | (batted ? Layers.TowerMask : 0));
            for (int i = 0; i < n; i++)
            {
                bool tree = found[i].gameObject.layer == Layers.Tree;
                found[i].GetComponentInParent<IDamageable>()?.TakeHit(new Hit(shooter, tree ? attack.treeDamage : attack.battedTowerDamage,
                    HitType.Blast, found[i].transform.position - center, attack.causeText));
            }
            var player = Level.Player;
            if (!batted && Flat.Distance(player.transform.position, center) <= attack.blastRadius)
                player.TakeHit(new Hit(shooter, attack.playerDamage, HitType.Blast, player.transform.position - center, attack.causeText));

            GameEvents.Raise(Cue.Blast, center);
            var ball = balls.Get();
            ball.position = center;
            ball.localScale = Vector3.zero;
            blasts.Add((ball, 0f, attack.blastRadius * 2f));
        }

        /// <summary>Sends back every projectile the hammer reaches.</summary>
        public int Bat(Vector3 center, Vector3 aim, float radius, float halfArc)
        {
            int count = 0;
            foreach (var p in live)
            {
                if (!p.CanBat) continue;
                var offset = Flat.Of(p.transform.position - center);
                if (offset.magnitude > radius) continue;
                // Anything right on top of the monkey counts, whatever its angle.
                if (offset.magnitude > 0.7f && Vector3.Angle(aim, offset) > halfArc) continue;
                p.Bat(aim);
                count++;
            }
            return count;
        }
    }
}
