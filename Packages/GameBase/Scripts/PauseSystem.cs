using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace GameBase
{
    /// <summary>
    /// Reference-counted multi-source Pause System integrated with TimeManager and SettingsMenuUI.
    /// Supports both player-initiated pauses (Esc/Pause menu) and stacked modal pause locks
    /// (cutscenes, upgrade drafts, dialogues) so closing one never prematurely unpauses another.
    /// </summary>
    public class PauseSystem : MonoBehaviour
    {
        public static PauseSystem Instance { get; private set; }

        [Header("Pause Settings")]
        [SerializeField] private bool canPause = true;
        [SerializeField] private bool pauseOnAwake = false;
        [SerializeField] private KeyCode pauseToggleKey = KeyCode.Escape;
        [SerializeField] private bool manageCursor = false;

        [Header("UI References")]
        [SerializeField] private GameObject pauseOverlay;
        [SerializeField] private GameObject pauseButtonsRoot;
        [SerializeField] private SettingsMenuUI settingsMenu;
        [SerializeField] private GameObject firstSelectedButton;

        [Header("Events")]
        public UnityEvent OnGamePaused;
        public UnityEvent OnGameResumed;

        public event Action<bool> OnPauseStateChanged;

        private readonly HashSet<object> pauseRequests = new HashSet<object>();
        private bool manualPauseRequested;
        private float cachedTimeScale = 1f;

        public bool IsPaused { get; private set; }
        public bool IsManuallyPaused => manualPauseRequested;
        public int ActivePauseLockCount => pauseRequests.Count;
        public bool IsSettingsOpen => settingsMenu != null && settingsMenu.gameObject.activeSelf;

        public void WireReferences(GameObject overlay, GameObject buttonsRoot, SettingsMenuUI settings, GameObject firstSelected = null)
        {
            pauseOverlay = overlay;
            pauseButtonsRoot = buttonsRoot;
            settingsMenu = settings;
            firstSelectedButton = firstSelected;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (pauseOverlay != null) pauseOverlay.SetActive(false);
            if (settingsMenu != null)
            {
                settingsMenu.gameObject.SetActive(false);
                settingsMenu.OnClosed.AddListener(HandleSettingsClosed);
            }

            if (pauseOnAwake)
            {
                SetPaused(true);
            }
        }

        private void OnDestroy()
        {
            if (settingsMenu != null)
            {
                settingsMenu.OnClosed.RemoveListener(HandleSettingsClosed);
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (!canPause || pauseToggleKey == KeyCode.None) return;

            if (Input.GetKeyDown(pauseToggleKey))
            {
                if (IsSettingsOpen)
                {
                    CloseSettings();
                }
                else
                {
                    TogglePause();
                }
            }
        }

        public void TogglePause() => SetPaused(!manualPauseRequested);

        public void PauseGame() => SetPaused(true);

        public void ResumeGame() => SetPaused(false);

        public void SetPaused(bool paused)
        {
            if (!canPause && paused) return;
            manualPauseRequested = paused;
            RefreshPauseState();
        }

        /// <summary>
        /// Adds or removes an independent pause lock (e.g., upgrade screen, dialogue, cutscene).
        /// Game remains paused until all pause locks and manual pause are released.
        /// </summary>
        public void RequestPause(object source, bool paused)
        {
            if (source == null) return;

            if (paused) pauseRequests.Add(source);
            else pauseRequests.Remove(source);

            RefreshPauseState();
        }

        public void ClearAllPauseLocks()
        {
            pauseRequests.Clear();
            manualPauseRequested = false;
            RefreshPauseState();
        }

        public void OpenSettings()
        {
            if (pauseOverlay != null) pauseOverlay.SetActive(true);
            if (pauseButtonsRoot != null) pauseButtonsRoot.SetActive(false);
            if (settingsMenu != null) settingsMenu.Open();
        }

        public void CloseSettings()
        {
            if (settingsMenu != null && settingsMenu.gameObject.activeSelf)
            {
                settingsMenu.gameObject.SetActive(false);
            }
            HandleSettingsClosed();
        }

        private void HandleSettingsClosed()
        {
            if (manualPauseRequested)
            {
                if (pauseOverlay != null) pauseOverlay.SetActive(true);
                if (pauseButtonsRoot != null) pauseButtonsRoot.SetActive(true);
                if (firstSelectedButton != null && EventSystem.current != null)
                {
                    EventSystem.current.SetSelectedGameObject(firstSelectedButton);
                }
            }
            else if (pauseOverlay != null)
            {
                pauseOverlay.SetActive(false);
            }
        }

        public void SetCanPause(bool value) => canPause = value;

        private void RefreshPauseState()
        {
            bool shouldPause = manualPauseRequested || pauseRequests.Count > 0;

            if (pauseOverlay != null)
            {
                pauseOverlay.SetActive(manualPauseRequested);
                if (manualPauseRequested)
                {
                    if (settingsMenu != null) settingsMenu.gameObject.SetActive(false);
                    if (pauseButtonsRoot != null) pauseButtonsRoot.SetActive(true);
                }
            }

            if (IsPaused == shouldPause) return;

            IsPaused = shouldPause;

            if (IsPaused)
            {
                cachedTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
                ApplyScale(0f);
                if (manageCursor)
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
                OnGamePaused?.Invoke();
            }
            else
            {
                ApplyScale(cachedTimeScale);
                if (manageCursor)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
                OnGameResumed?.Invoke();
            }

            OnPauseStateChanged?.Invoke(IsPaused);
        }

        private static void ApplyScale(float scale)
        {
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.SetTimeScale(scale);
            }
            else
            {
                Time.timeScale = scale;
            }
        }
    }
}
