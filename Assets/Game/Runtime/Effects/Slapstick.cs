using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace MonkeyHammer
{
    /// <summary>Flying tower parts, and the workers who tumble out and run for it. Only for show: nothing here changes the game.</summary>
    public sealed class Slapstick : MonoBehaviour
    {
        const float PartLife = 5f, ShrinkTime = 0.5f;
        const int MaxParts = 48;

        [SerializeField] Material paint;
        [SerializeField] PhysicsMaterial bouncy;
        [SerializeField] Worker workerPrefab;
        [Tooltip("Up and outward speed of the pieces, meters per second.")]
        [SerializeField] float partsUp = 7f, partsOut = 4f;

        sealed class Part { public Rigidbody Body; public MeshFilter Shape; public BoxCollider Box; public float Time; }

        readonly List<Part> parts = new List<Part>();
        readonly List<Worker> workers = new List<Worker>();
        ObjectPool<Part> partPool;
        ObjectPool<Worker> workerPool;

        void Awake()
        {
            for (int layer = 0; layer < 32; layer++)
                Physics.IgnoreLayerCollision(Layers.Debris, layer, layer != 0 && layer != Layers.Tower && layer != Layers.Debris);
            partPool = new ObjectPool<Part>(NewPart, p => p.Body.gameObject.SetActive(true), p => p.Body.gameObject.SetActive(false));
            workerPool = new ObjectPool<Worker>(() => Instantiate(workerPrefab, transform), w => w.gameObject.SetActive(true), w => w.gameObject.SetActive(false));
        }

        Part NewPart()
        {
            var g = new GameObject("Part") { layer = Layers.Debris };
            g.transform.SetParent(transform, false);
            g.AddComponent<MeshRenderer>().sharedMaterial = paint;
            var part = new Part { Shape = g.AddComponent<MeshFilter>(), Box = g.AddComponent<BoxCollider>(), Body = g.AddComponent<Rigidbody>() };
            part.Box.sharedMaterial = bouncy;
            return part;
        }

        void OnEnable() { GameEvents.Broke += OnBroke; GameEvents.LevelStarted += OnStarted; }
        void OnDisable() { GameEvents.Broke -= OnBroke; GameEvents.LevelStarted -= OnStarted; }

        void OnStarted(Level level)
        {
            foreach (var p in parts) partPool.Release(p);
            foreach (var w in workers) workerPool.Release(w);
            parts.Clear();
            workers.Clear();
        }

        void OnBroke(Vector3 position, Mesh[] shapes, int workerCount)
        {
            float turn = Random.Range(0f, 360f);
            for (int i = 0; i < shapes.Length && parts.Count < MaxParts; i++)
            {
                var out_ = Quaternion.Euler(0, turn + 360f * i / shapes.Length, 0) * Vector3.forward;
                var part = partPool.Get();
                part.Time = 0f;
                part.Shape.sharedMesh = shapes[i];
                part.Box.center = shapes[i].bounds.center;
                part.Box.size = shapes[i].bounds.size;
                var t = part.Body.transform;
                t.localScale = Vector3.one;
                t.SetPositionAndRotation(position + Vector3.up * 1.1f + out_ * 0.4f, Random.rotation);
                part.Body.position = t.position;
                part.Body.rotation = t.rotation;
                part.Body.linearVelocity = out_ * (partsOut * Random.Range(0.7f, 1.3f)) + Vector3.up * (partsUp * Random.Range(0.7f, 1.2f));
                part.Body.angularVelocity = Random.insideUnitSphere * 14f;
                parts.Add(part);
            }
            for (int i = 0; i < workerCount; i++)
            {
                var w = workerPool.Get();
                w.Pop(position, Quaternion.Euler(0, turn + 40f + 150f * i, 0) * Vector3.forward);
                workers.Add(w);
                GameEvents.Raise(Cue.WorkerPopped, position);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = parts.Count - 1; i >= 0; i--)
            {
                var p = parts[i];
                p.Time += dt;
                float left = PartLife - p.Time;
                if (left < ShrinkTime) p.Body.transform.localScale = Vector3.one * Mathf.Max(0.01f, left / ShrinkTime);
                if (left > 0f) continue;
                partPool.Release(p);
                parts.RemoveAt(i);
            }
            for (int i = workers.Count - 1; i >= 0; i--)
            {
                if (workers[i].Tick(dt)) continue;
                workerPool.Release(workers[i]);
                workers.RemoveAt(i);
            }
        }
    }
}
