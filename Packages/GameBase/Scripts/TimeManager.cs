using System;
using System.Collections;
using UnityEngine;

namespace GameBase
{
    /// <summary>
    /// Centralized time-scale controller supporting pause/resume, fixedDeltaTime physics sync,
    /// and AnimationCurve-driven slow-motion / bullet-time / hit-stop events that automatically
    /// suspend and resume across game pauses.
    /// </summary>
    public class TimeManager : MonoBehaviour
    {
        public static TimeManager Instance { get; private set; }

        [Header("Physics Sync")]
        [SerializeField] private float baseFixedDeltaTime = 0.02f;

        public event Action<float> OnTimeScaleChanged;
        public event Action OnTimeStopped;
        public event Action OnTimeResumed;

        public bool IsTimeStopped { get; private set; }
        public bool HasActiveTimeEvent => activeTimeEvent != null;
        public float CurrentTimeScale => Time.timeScale;

        private Coroutine activeTimeEvent;

        private void Awake()
        {
            Initialize();
        }

        public void Initialize()
        {
            if (Instance != null && Instance != this)
            {
                if (Application.isPlaying) Destroy(gameObject);
                return;
            }

            Instance = this;
            if (baseFixedDeltaTime <= 0f) baseFixedDeltaTime = 0.02f;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            EndTimeEvent(resetScale: true);
        }

        /// <summary>
        /// Immediately sets Time.timeScale and synchronizes Time.fixedDeltaTime for smooth physics.
        /// </summary>
        public void SetTimeScale(float value)
        {
            value = Mathf.Max(0f, value);
            bool wasStopped = IsTimeStopped;
            bool stoppedNow = Mathf.Approximately(value, 0f);

            IsTimeStopped = stoppedNow;
            Time.timeScale = value;
            Time.fixedDeltaTime = stoppedNow ? baseFixedDeltaTime : baseFixedDeltaTime * value;

            OnTimeScaleChanged?.Invoke(value);

            if (wasStopped != stoppedNow)
            {
                if (stoppedNow) OnTimeStopped?.Invoke();
                else OnTimeResumed?.Invoke();
            }
        }

        /// <summary>
        /// Restores normal 1.0x time scale and physics step.
        /// </summary>
        public void ResetTimeScale()
        {
            SetTimeScale(1f);
        }

        /// <summary>
        /// Runs an AnimationCurve-driven time scale event (e.g., bullet-time dip or impact hit-stop)
        /// using unscaled time, automatically waiting if the game is paused mid-effect.
        /// </summary>
        public void RunTimeEvent(float duration, AnimationCurve curve)
        {
            if (duration <= 0f || curve == null) return;

            if (activeTimeEvent != null)
            {
                StopCoroutine(activeTimeEvent);
                activeTimeEvent = null;
            }

            activeTimeEvent = StartCoroutine(DoTimeEvent(duration, curve));
        }

        /// <summary>
        /// Convenience preset for a crisp impact hit-stop freeze that eases smoothly back to 1.0x.
        /// </summary>
        public void TriggerHitStop(float duration = 0.18f, float minScale = 0.05f)
        {
            var curve = new AnimationCurve(
                new Keyframe(0f, minScale),
                new Keyframe(0.65f, minScale),
                new Keyframe(1f, 1f)
            );
            RunTimeEvent(duration, curve);
        }

        /// <summary>
        /// Convenience preset for dramatic slow-motion / bullet-time.
        /// </summary>
        public void TriggerBulletTime(float duration = 1.6f, float slowScale = 0.25f)
        {
            var curve = new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(0.15f, slowScale),
                new Keyframe(0.75f, slowScale),
                new Keyframe(1f, 1f)
            );
            RunTimeEvent(duration, curve);
        }

        public void EndTimeEvent(bool resetScale = true)
        {
            if (activeTimeEvent != null)
            {
                StopCoroutine(activeTimeEvent);
                activeTimeEvent = null;
            }

            if (resetScale)
            {
                ResetTimeScale();
            }
        }

        private IEnumerator DoTimeEvent(float duration, AnimationCurve curve)
        {
            float timer = 0f;

            while (timer < duration)
            {
                if (IsTimeStopped)
                {
                    yield return null;
                    continue;
                }

                timer += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(timer / duration);
                float eval = Mathf.Max(0.01f, curve.Evaluate(progress));

                Time.timeScale = eval;
                Time.fixedDeltaTime = baseFixedDeltaTime * eval;
                OnTimeScaleChanged?.Invoke(eval);

                yield return null;
            }

            activeTimeEvent = null;
            if (!IsTimeStopped)
            {
                ResetTimeScale();
            }
        }
    }
}
