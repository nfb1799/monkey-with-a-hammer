using MonkeyHammer.Core;
using UnityEngine;

namespace MonkeyHammer
{
    /// <summary>What one tree looks like. It has no Update; ForestSystem owns the state and drives the falling.</summary>
    public sealed class TreeView : MonoBehaviour, IDamageable
    {
        [SerializeField] Transform top;
        [SerializeField] Renderer canopy;
        [SerializeField] GameObject stump;
        [SerializeField] Transform fire;
        [SerializeField] Collider body;
        [SerializeField] Material healthy, hurt, regrown, faded, hurtFaded, burning;
        [Tooltip("Each tree takes one of these.")]
        [SerializeField] Mesh[] shapes;

        ForestSystem forest;
        int index;
        public int Index => index;
        Material current;
        bool isFaded, isThreatened;

        public void Bind(ForestSystem owner, int i)
        {
            forest = owner;
            index = i;
            canopy.GetComponent<MeshFilter>().sharedMesh = shapes[i % shapes.Length];
            Show(TreeState.Healthy, false);
        }

        /// <summary>Marks this tree, and all it would take down, as at stake for this frame.</summary>
        public void Threaten(Vector3 fallDirection) => forest.Threaten(index, fallDirection);

        public void TakeHit(in Hit hit) => forest.Damage(index, hit);

        public void Show(TreeState state, bool damaged)
        {
            bool standing = state != TreeState.Stump;
            body.enabled = standing;
            stump.SetActive(!standing);
            fire.gameObject.SetActive(state == TreeState.Burning);
            if (!standing) return;
            top.gameObject.SetActive(true);
            top.localRotation = Quaternion.identity;
            current = state == TreeState.Burning ? burning : damaged ? hurt : state == TreeState.Regrown ? regrown : healthy;
            Paint();
        }

        /// <summary>Tips the tree over. At 1 it is gone and only the stump is left.</summary>
        public void Fall(Vector3 direction, float t)
        {
            if (t >= 1f) { top.gameObject.SetActive(false); return; }
            var axis = Vector3.Cross(Vector3.up, direction);
            top.rotation = Quaternion.AngleAxis(90f * t * t, axis) * transform.rotation;
        }

        public void Flicker(float time) => fire.localScale = new Vector3(1f, 1f + 0.18f * Mathf.Sin(time * 17f), 1f + 0.08f * Mathf.Sin(time * 23f));

        /// <summary>Scale punch: 0 is the normal size.</summary>
        public void Punch(float amount) => top.localScale = Vector3.one * (1f + amount);

        public void Fade(bool on)
        {
            if (on == isFaded) return;
            isFaded = on;
            Paint();
        }

        public void ShowThreat(bool on)
        {
            if (on == isThreatened) return;
            isThreatened = on;
            Paint();
        }

        void Paint() => canopy.sharedMaterial = isThreatened ? (isFaded ? hurtFaded : hurt) : isFaded ? faded : current;
    }
}
