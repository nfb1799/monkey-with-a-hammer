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
        [SerializeField] Collider body;
        [SerializeField] Material healthy, hurt, regrown, faded;

        ForestSystem forest;
        int index;
        Material current;
        bool isFaded;

        public void Bind(ForestSystem owner, int i)
        {
            forest = owner;
            index = i;
            Show(TreeState.Healthy, false);
        }

        public void TakeHit(in Hit hit) => forest.Damage(index, hit);

        public void Show(TreeState state, bool damaged)
        {
            bool standing = state != TreeState.Stump;
            body.enabled = standing;
            stump.SetActive(!standing);
            if (!standing) return;
            top.gameObject.SetActive(true);
            top.localRotation = Quaternion.identity;
            current = damaged ? hurt : state == TreeState.Regrown ? regrown : healthy;
            canopy.sharedMaterial = isFaded ? faded : current;
        }

        /// <summary>Tips the tree over. At 1 it is gone and only the stump is left.</summary>
        public void Fall(Vector3 direction, float t)
        {
            if (t >= 1f) { top.gameObject.SetActive(false); return; }
            var axis = Vector3.Cross(Vector3.up, direction);
            top.rotation = Quaternion.AngleAxis(90f * t * t, axis) * transform.rotation;
        }

        /// <summary>Scale punch: 0 is the normal size.</summary>
        public void Punch(float amount) => top.localScale = Vector3.one * (1f + amount);

        public void Fade(bool on)
        {
            if (on == isFaded) return;
            isFaded = on;
            canopy.sharedMaterial = on ? faded : current;
        }
    }
}
