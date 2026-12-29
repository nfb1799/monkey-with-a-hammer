using UnityEngine;

namespace MonkeyHammer
{
    /// <summary>One of civilization's petty extras, like a parking meter. It does nothing except break.</summary>
    public sealed class Prop : MonoBehaviour, IDamageable
    {
        [SerializeField] Collider body;
        [SerializeField] GameObject intact;
        [SerializeField] Mesh[] parts;
        [SerializeField] int workers;

        public void TakeHit(in Hit hit)
        {
            if (!body.enabled || hit.Amount <= 0) return;
            body.enabled = false;
            intact.SetActive(false);
            GameEvents.Raise(Cue.PropSmashed, transform.position);
            GameEvents.RaiseBroke(transform.position, parts, workers);
        }
    }
}
