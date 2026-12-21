using UnityEngine;

namespace GameBase
{
    /// <summary>
    /// Designer-friendly component for triggering AnimationCurve time-scale events
    /// (slow-motion, hit-stop, speed ramps) directly from UnityEvents or gameplay scripts.
    /// </summary>
    public class TimeEventTrigger : MonoBehaviour
    {
        public AnimationCurve timeCurve = new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(0.2f, 0.25f),
            new Keyframe(0.8f, 0.25f),
            new Keyframe(1f, 1f)
        );

        [Min(0.05f)]
        public float eventDuration = 1.5f;

        public void RunEvent()
        {
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.RunTimeEvent(eventDuration, timeCurve);
            }
        }
    }
}
