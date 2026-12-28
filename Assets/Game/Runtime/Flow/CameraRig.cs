using UnityEngine;

namespace MonkeyHammer
{
    /// <summary>Follows the monkey from a fixed angle, and fades trees that hide him.</summary>
    public sealed class CameraRig : MonoBehaviour
    {
        [SerializeField] float distance = 40f;
        [SerializeField] float smoothTime = 0.12f;
        [Tooltip("How far the view shifts toward where the monkey aims.")]
        [SerializeField] float aimLead = 2f;

        Vector3 focus, velocity;
        Level followed;

        void LateUpdate()
        {
            var level = Level.Current;
            if (!level) return;
            var player = level.Player.transform.position;
            var wanted = player + level.Player.Aim * aimLead;
            if (followed != level) { followed = level; focus = wanted; velocity = Vector3.zero; }
            focus = Vector3.SmoothDamp(focus, wanted, ref velocity, smoothTime);
            transform.position = focus - transform.forward * distance;
            level.Forest.FadeInFrontOf(player + Vector3.up, transform.forward);
        }
    }
}
