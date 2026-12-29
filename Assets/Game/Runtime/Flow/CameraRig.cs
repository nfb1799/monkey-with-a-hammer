using UnityEngine;

namespace MonkeyHammer
{
    /// <summary>Follows the monkey from a fixed angle, shows the level before the first run, and fades trees that hide him.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraRig : MonoBehaviour
    {
        [SerializeField] float distance = 40f;
        [SerializeField] float smoothTime = 0.12f;
        [Tooltip("How far the view shifts toward where the monkey aims.")]
        [SerializeField] float aimLead = 2f;

        [Header("View height, meters from the middle to the top")]
        [SerializeField] float playSize = 9f;
        [SerializeField] float titleSize = 4.5f, scoutSize = 12f, endSize = 6f;

        [Header("Scout")]
        [SerializeField] float scoutTime = 6f;

        [Header("Shake")]
        [SerializeField] float shakeDistance = 0.45f;
        [SerializeField] float shakeFade = 2.6f;

        Camera view;
        Vector3 focus, velocity;
        float zoomVelocity, scout = -1f, shake;
        Level followed;

        /// <summary>Close to the monkey, for the title screen.</summary>
        public bool Closeup { get; set; }
        public bool Scouting => scout >= 0f;

        void Awake() => view = GetComponent<Camera>();

        public void StartScout() => scout = 0f;
        public void EndScout() => scout = -1f;
        public void Shake(float amount) => shake = Mathf.Clamp01(Mathf.Max(shake, amount));

        void LateUpdate()
        {
            var level = Level.Current;
            if (!level) return;
            var player = level.Player.transform.position;
            var wanted = player + (level.Running ? level.Player.Aim * aimLead : Vector3.zero);
            float size = Closeup ? titleSize : level.Ended ? endSize : playSize;
            // The title sits above the monkey, so he has to be a little below the middle.
            if (Closeup) wanted += transform.up * 1.1f;
            if (Scouting)
            {
                scout += Time.deltaTime / scoutTime;
                wanted = Along(level.ScoutPath, Mathf.SmoothStep(0f, 1f, scout));
                size = Mathf.Lerp(scoutSize, playSize, Mathf.SmoothStep(0f, 1f, (scout - 0.75f) * 4f));
                if (scout >= 1f) EndScout();
                focus = wanted;
                velocity = Vector3.zero;
            }
            if (followed != level) { followed = level; focus = wanted; velocity = Vector3.zero; view.orthographicSize = size; }
            focus = Vector3.SmoothDamp(focus, wanted, ref velocity, smoothTime);
            view.orthographicSize = Mathf.SmoothDamp(view.orthographicSize, size, ref zoomVelocity, 0.25f);

            shake = Mathf.MoveTowards(shake, 0f, Time.unscaledDeltaTime * shakeFade);
            float strength = Time.timeScale > 0f ? shake * shake * shakeDistance : 0f, time = Time.unscaledTime * 28f;
            var offset = transform.right * (Mathf.PerlinNoise(time, 0f) - 0.5f) + transform.up * (Mathf.PerlinNoise(0f, time) - 0.5f);
            transform.position = focus - transform.forward * distance + offset * (2f * strength);
            level.Forest.FadeInFrontOf(player + Vector3.up, transform.forward);
        }

        static Vector3 Along(Vector3[] path, float t)
        {
            float total = 0f;
            for (int i = 1; i < path.Length; i++) total += Vector3.Distance(path[i - 1], path[i]);
            float left = total * t;
            for (int i = 1; i < path.Length; i++)
            {
                float step = Vector3.Distance(path[i - 1], path[i]);
                if (left <= step) return Vector3.Lerp(path[i - 1], path[i], left / step);
                left -= step;
            }
            return path[path.Length - 1];
        }
    }
}
