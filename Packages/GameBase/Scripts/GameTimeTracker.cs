using UnityEngine;

namespace GameBase
{
    /// <summary>
    /// Tracks elapsed scaled gameplay time (automatically slows during bullet-time
    /// and freezes during pause) with formatted display helpers.
    /// </summary>
    public class GameTimeTracker : MonoBehaviour
    {
        public static GameTimeTracker Instance { get; private set; }

        public float CurrentTime { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            CurrentTime += Time.deltaTime;
        }

        public string GetFormattedTime(bool includeTenths = true)
        {
            int minutes = Mathf.FloorToInt(CurrentTime / 60f);
            int seconds = Mathf.FloorToInt(CurrentTime % 60f);
            if (!includeTenths)
            {
                return $"{minutes:00}:{seconds:00}";
            }

            int tenths = Mathf.FloorToInt((CurrentTime - Mathf.Floor(CurrentTime)) * 10f);
            return $"{minutes:00}:{seconds:00}.{tenths}";
        }

        public void ResetTimer()
        {
            CurrentTime = 0f;
        }
    }
}
