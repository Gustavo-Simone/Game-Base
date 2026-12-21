using GameBase;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Interactive sandbox controller showcasing live 3D motion affected by TimeManager
/// (Normal, Bullet-Time, Hit-Stop, 2x Speed), GameTimeTracker, PauseSystem (manual + modal lock),
/// and SettingsMenuUI navigation.
/// </summary>
public class GameBaseDemoSceneController : MonoBehaviour
{
    [Header("3D Kinetic Rig (Scaled by Time.deltaTime)")]
    [SerializeField] private Transform orbitRing;
    [SerializeField] private Transform centerCore;
    [SerializeField] private Transform[] orbitingCubes;

    [Header("HUD Telemetry")]
    [SerializeField] private Text clockText;
    [SerializeField] private Text timeScaleText;
    [SerializeField] private Image timeScaleBarFill;
    [SerializeField] private Text pauseStateText;
    [SerializeField] private Text statusBannerText;

    [Header("HUD Action Buttons")]
    [SerializeField] private Button pauseButton;
    [SerializeField] private Button bulletTimeButton;
    [SerializeField] private Button hitStopButton;
    [SerializeField] private Button speed2xButton;
    [SerializeField] private Button normalSpeedButton;
    [SerializeField] private Button modalLockButton;
    [SerializeField] private Button openSettingsButton;

    private readonly object demoModalSource = new object();
    private bool modalLockActive;

    public void WireReferences(
        Transform ring, Transform core, Transform[] cubes,
        Text clock, Text scaleTxt, Image scaleFill, Text pauseTxt, Text statusTxt,
        Button pauseBtn, Button bulletBtn, Button hitBtn, Button fastBtn, Button normBtn, Button lockBtn, Button settingsBtn)
    {
        orbitRing = ring;
        centerCore = core;
        orbitingCubes = cubes;
        clockText = clock;
        timeScaleText = scaleTxt;
        timeScaleBarFill = scaleFill;
        pauseStateText = pauseTxt;
        statusBannerText = statusTxt;
        pauseButton = pauseBtn;
        bulletTimeButton = bulletBtn;
        hitStopButton = hitBtn;
        speed2xButton = fastBtn;
        normalSpeedButton = normBtn;
        modalLockButton = lockBtn;
        openSettingsButton = settingsBtn;
    }

    private void Start()
    {
        if (pauseButton != null) pauseButton.onClick.AddListener(OnPauseClicked);
        if (bulletTimeButton != null) bulletTimeButton.onClick.AddListener(OnBulletTimeClicked);
        if (hitStopButton != null) hitStopButton.onClick.AddListener(OnHitStopClicked);
        if (speed2xButton != null) speed2xButton.onClick.AddListener(OnSpeed2xClicked);
        if (normalSpeedButton != null) normalSpeedButton.onClick.AddListener(OnNormalSpeedClicked);
        if (modalLockButton != null) modalLockButton.onClick.AddListener(OnModalLockClicked);
        if (openSettingsButton != null) openSettingsButton.onClick.AddListener(OnOpenSettingsClicked);

        SetStatus("Live 3D motion synced to TimeManager. Test Bullet-Time, Hit-Stop, 2x Speed, Pause (Esc), or Settings.");
    }

    private void Update()
    {
        // Scaled 3D motion visually reflects Time.timeScale (0.0x freeze, 0.25x slow-mo, 2.0x fast-forward)
        float dt = Time.deltaTime;
        if (orbitRing != null) orbitRing.Rotate(Vector3.up, 72f * dt, Space.World);
        if (centerCore != null) centerCore.Rotate(new Vector3(35f, 55f, 20f) * dt, Space.Self);

        if (orbitingCubes != null)
        {
            for (int i = 0; i < orbitingCubes.Length; i++)
            {
                if (orbitingCubes[i] == null) continue;
                orbitingCubes[i].Rotate(new Vector3(50f + i * 12f, 80f, 30f) * dt, Space.Self);
            }
        }

        UpdateHud();
    }

    public void OnPauseClicked()
    {
        PauseSystem.Instance?.TogglePause();
        SetStatus(PauseSystem.Instance != null && PauseSystem.Instance.IsPaused
            ? "Paused via PauseSystem (Time.timeScale = 0.00x). Press Esc or Resume."
            : "Resumed! Pre-pause TimeScale restored automatically.");
    }

    public void OnBulletTimeClicked()
    {
        if (PauseSystem.Instance != null && PauseSystem.Instance.IsPaused) return;
        TimeManager.Instance?.TriggerBulletTime(1.8f, 0.25f);
        SetStatus("Bullet-Time Curve active (0.25x slow-mo with fixedDeltaTime physics sync)!");
    }

    public void OnHitStopClicked()
    {
        if (PauseSystem.Instance != null && PauseSystem.Instance.IsPaused) return;
        TimeManager.Instance?.TriggerHitStop(0.22f, 0.05f);
        SetStatus("Impact Hit-Stop triggered (0.05x brief freeze easing back to 1.00x)!");
    }

    public void OnSpeed2xClicked()
    {
        if (PauseSystem.Instance != null && PauseSystem.Instance.IsPaused) return;
        TimeManager.Instance?.EndTimeEvent(resetScale: false);
        TimeManager.Instance?.SetTimeScale(2.0f);
        SetStatus("Fast-Forward active (Time.timeScale = 2.00x).");
    }

    public void OnNormalSpeedClicked()
    {
        if (PauseSystem.Instance != null && PauseSystem.Instance.IsPaused) return;
        TimeManager.Instance?.EndTimeEvent(resetScale: true);
        SetStatus("Normal speed restored (Time.timeScale = 1.00x).");
    }

    public void OnModalLockClicked()
    {
        modalLockActive = !modalLockActive;
        PauseSystem.Instance?.RequestPause(demoModalSource, modalLockActive);
        SetStatus(modalLockActive
            ? "Modal Pause Lock added via RequestPause(source, true) — independent of Pause Menu!"
            : "Modal Pause Lock released.");
    }

    public void OnOpenSettingsClicked()
    {
        if (PauseSystem.Instance != null)
        {
            if (!PauseSystem.Instance.IsManuallyPaused) PauseSystem.Instance.SetPaused(true);
            PauseSystem.Instance.OpenSettings();
        }
        SetStatus("Settings Menu opened inside PauseSystem.");
    }

    public void SetStatus(string msg)
    {
        if (statusBannerText != null) statusBannerText.text = msg;
    }

    private void UpdateHud()
    {
        if (clockText != null && GameTimeTracker.Instance != null)
            clockText.text = $"Game Clock: {GameTimeTracker.Instance.GetFormattedTime(true)}";

        float scale = Time.timeScale;
        if (timeScaleText != null)
        {
            string mode = scale <= 0.001f ? "PAUSED"
                : (scale < 0.8f ? "SLOW-MO" : (scale > 1.2f ? "FAST-FWD" : "NORMAL"));
            timeScaleText.text = $"TimeScale: {scale:0.00}x  [{mode}]";
        }

        if (timeScaleBarFill != null)
        {
            float norm = Mathf.Clamp01(scale / 2.0f);
            timeScaleBarFill.rectTransform.anchorMax = new Vector2(norm, 1f);
            timeScaleBarFill.color = scale <= 0.001f
                ? new Color(0.85f, 0.28f, 0.26f)
                : (scale < 0.8f ? new Color(0.32f, 0.72f, 0.98f) : (scale > 1.2f ? new Color(0.96f, 0.64f, 0.20f) : new Color(0.28f, 0.80f, 0.52f)));
        }

        if (pauseStateText != null && PauseSystem.Instance != null)
        {
            var p = PauseSystem.Instance;
            pauseStateText.text = p.IsPaused
                ? $"PAUSED  (Locks: {p.ActivePauseLockCount})"
                : $"RUNNING  (Locks: {p.ActivePauseLockCount})";
        }
    }
}
