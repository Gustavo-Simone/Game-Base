using System.Collections;
using System.IO;
using GameBase;
using GameBase.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[InitializeOnLoad]
public static class GameBaseDemoBuilder
{
    private const string SettingsPrefabPath = "Assets/Prefabs/UI/SettingsMenu.prefab";
    private const string PausePrefabPath = "Assets/Prefabs/UI/PauseOverlay.prefab";
    private const string ScenePath = "Assets/Scenes/GameBaseDemo.unity";
    private const string CaptureKey = "GameBaseDemoBuilder.CaptureActive";
    private const string FramesDir = "TempMediaFrames";
    private const string DocsImgDir = "Docs/Images";
    private static bool runnerSpawned;

    static GameBaseDemoBuilder()
    {
        if (SessionState.GetBool(CaptureKey, false))
        {
            EditorApplication.update -= WaitForPlayMode;
            EditorApplication.update += WaitForPlayMode;
        }
    }

    [MenuItem("Tools/Game Base/Build Playable Demo Scene")]
    public static void BuildDemoScene()
    {
        string checkResult = GameBaseSelfChecks.Run();
        Debug.Log($"[GameBaseDemoBuilder] {checkResult}");

        EnsureFolders();
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Camera & Lighting
        GameObject camObj = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        camObj.tag = "MainCamera";
        camObj.transform.position = new Vector3(0f, 3.6f, -9.2f);
        camObj.transform.rotation = Quaternion.Euler(19f, 0f, 0f);
        Camera cam = camObj.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.05f, 0.08f, 0.13f, 1f);

        GameObject lightObj = new GameObject("Directional Light", typeof(Light));
        Light light = lightObj.GetComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.25f;
        lightObj.transform.rotation = Quaternion.Euler(45f, -35f, 0f);

        // EventSystem
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        // Core Game-Base Managers
        GameObject mgrObj = new GameObject("GameBaseSystems");
        mgrObj.AddComponent<TimeManager>();
        mgrObj.AddComponent<GameTimeTracker>();
        PauseSystem pauseSys = mgrObj.AddComponent<PauseSystem>();
        GameBaseDemoSceneController demoCtrl = mgrObj.AddComponent<GameBaseDemoSceneController>();

        // 3D Orbiting Kinetic Rig (visually demonstrates TimeScale & Pause!)
        Build3DKineticRig(out Transform orbitRing, out Transform centerCore, out Transform[] cubes);

        // Canvas
        GameObject canvasObj = new GameObject("GameBaseCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;

        // Top HUD Bar
        GameObject topBar = MakeUI("TopHudBar", canvasObj.transform, out RectTransform topRt);
        topRt.anchorMin = new Vector2(0f, 1f); topRt.anchorMax = new Vector2(1f, 1f);
        topRt.pivot = new Vector2(0.5f, 1f); topRt.sizeDelta = new Vector2(0f, 68f);
        topBar.AddComponent<Image>().color = new Color(0.06f, 0.09f, 0.14f, 0.90f);

        Text clockTxt = MakePill("ClockPill", topBar.transform, font, "Game Clock: 00:00.0", new Vector2(20f, 0f), 205f, new Color(0.13f, 0.22f, 0.34f));
        Text scaleTxt = MakePill("TimeScalePill", topBar.transform, font, "TimeScale: 1.00x [NORMAL]", new Vector2(240f, 0f), 260f, new Color(0.14f, 0.28f, 0.24f));

        // TimeScale visual gauge bar
        GameObject gaugeBg = MakeUI("TimeScaleGaugeBg", topBar.transform, out RectTransform gbRt);
        gbRt.anchorMin = new Vector2(0f, 0.5f); gbRt.anchorMax = new Vector2(0f, 0.5f);
        gbRt.pivot = new Vector2(0f, 0.5f); gbRt.sizeDelta = new Vector2(240f, 18f); gbRt.anchoredPosition = new Vector2(518f, 0f);
        gaugeBg.AddComponent<Image>().color = new Color(0.03f, 0.05f, 0.08f, 1f);
        GameObject gaugeFill = MakeUI("Fill", gaugeBg.transform, out RectTransform gfRt);
        gfRt.anchorMin = Vector2.zero; gfRt.anchorMax = new Vector2(0.5f, 1f); gfRt.offsetMin = Vector2.zero; gfRt.offsetMax = Vector2.zero;
        Image scaleFillImg = gaugeFill.AddComponent<Image>();
        scaleFillImg.color = new Color(0.28f, 0.80f, 0.52f, 1f);

        Text pauseTxt = MakePill("PauseStatePill", topBar.transform, font, "RUNNING (Locks: 0)", new Vector2(780f, 0f), 220f, new Color(0.24f, 0.18f, 0.32f));

        // Status strip
        GameObject statusBar = MakeUI("StatusBar", canvasObj.transform, out RectTransform stRt);
        stRt.anchorMin = new Vector2(0f, 1f); stRt.anchorMax = new Vector2(1f, 1f);
        stRt.pivot = new Vector2(0.5f, 1f); stRt.sizeDelta = new Vector2(0f, 30f); stRt.anchoredPosition = new Vector2(0f, -68f);
        statusBar.AddComponent<Image>().color = new Color(0.04f, 0.06f, 0.10f, 0.78f);
        Text statusTxt = MakeText("StatusText", statusBar.transform, font, "Ready.", 13, FontStyle.Normal, new Color(0.95f, 0.90f, 0.65f), TextAnchor.MiddleCenter);
        Stretch(statusTxt.rectTransform, 14, 14, 0, 0);

        // Bottom Controls Bar
        GameObject botBar = MakeUI("BottomControlsBar", canvasObj.transform, out RectTransform botRt);
        botRt.anchorMin = new Vector2(0f, 0f); botRt.anchorMax = new Vector2(1f, 0f);
        botRt.pivot = new Vector2(0.5f, 0f); botRt.sizeDelta = new Vector2(0f, 72f);
        botBar.AddComponent<Image>().color = new Color(0.06f, 0.09f, 0.14f, 0.90f);
        HorizontalLayoutGroup hlg = botBar.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(24, 24, 14, 14);
        hlg.spacing = 12f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = false; hlg.childControlHeight = false;

        Button pauseBtn = MakeButton("PauseBtn", botBar.transform, font, "Pause (Esc)", 138f, 42f, new Color(0.76f, 0.26f, 0.24f));
        Button bulletBtn = MakeButton("BulletTimeBtn", botBar.transform, font, "Bullet-Time (0.25x)", 168f, 42f, new Color(0.20f, 0.56f, 0.88f));
        Button hitBtn = MakeButton("HitStopBtn", botBar.transform, font, "Hit-Stop", 118f, 42f, new Color(0.58f, 0.34f, 0.82f));
        Button fastBtn = MakeButton("Speed2xBtn", botBar.transform, font, "2x Speed", 118f, 42f, new Color(0.84f, 0.52f, 0.16f));
        Button normBtn = MakeButton("Normal1xBtn", botBar.transform, font, "1x Normal", 118f, 42f, new Color(0.22f, 0.60f, 0.40f));
        Button lockBtn = MakeButton("ModalLockBtn", botBar.transform, font, "Toggle Modal Lock", 168f, 42f, new Color(0.36f, 0.38f, 0.48f));
        Button settingsBtn = MakeButton("SettingsBtn", botBar.transform, font, "Settings", 122f, 42f, new Color(0.24f, 0.44f, 0.72f));

        // Pause Overlay + Pause Buttons + SettingsMenu Panel
        GameObject pauseOverlay = MakeUI("PauseOverlay", canvasObj.transform, out RectTransform poRt);
        Stretch(poRt, 0, 0, 0, 0);
        pauseOverlay.AddComponent<Image>().color = new Color(0.02f, 0.04f, 0.07f, 0.78f);

        GameObject pauseCard = MakeUI("PauseMenuCard", pauseOverlay.transform, out RectTransform pcRt);
        pcRt.anchorMin = new Vector2(0.5f, 0.5f); pcRt.anchorMax = new Vector2(0.5f, 0.5f);
        pcRt.sizeDelta = new Vector2(360f, 340f);
        pauseCard.AddComponent<Image>().color = new Color(0.09f, 0.12f, 0.18f, 0.98f);

        Text pTitle = MakeText("PauseTitle", pauseCard.transform, font, "GAME PAUSED", 24, FontStyle.Bold, Color.white, TextAnchor.UpperCenter);
        Stretch(pTitle.rectTransform, 16, 16, 26, 26);
        Text pSub = MakeText("PauseSub", pauseCard.transform, font, "TimeScale frozen at 0.00x  •  Pre-pause scale cached", 12, FontStyle.Normal, new Color(0.65f, 0.80f, 0.96f), TextAnchor.UpperCenter);
        Stretch(pSub.rectTransform, 16, 16, 62, 16);

        Button resumeBtn = MakeButton("ResumeButton", pauseCard.transform, font, "Resume Game", 260f, 46f, new Color(0.18f, 0.58f, 0.38f));
        resumeBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 18f);
        Button openSetBtn = MakeButton("OpenSettingsButton", pauseCard.transform, font, "Settings", 260f, 46f, new Color(0.22f, 0.46f, 0.78f));
        openSetBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -42f);
        Button resetClockBtn = MakeButton("ResetClockButton", pauseCard.transform, font, "Reset Run Timer", 260f, 46f, new Color(0.38f, 0.36f, 0.48f));
        resetClockBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -102f);

        UnityEditor.Events.UnityEventTools.AddPersistentListener(resumeBtn.onClick, pauseSys.ResumeGame);
        UnityEditor.Events.UnityEventTools.AddPersistentListener(openSetBtn.onClick, pauseSys.OpenSettings);
        UnityEditor.Events.UnityEventTools.AddPersistentListener(resetClockBtn.onClick, mgrObj.GetComponent<GameTimeTracker>().ResetTimer);

        // Settings Menu Panel (child of PauseOverlay, saved as standalone prefab too!)
        GameObject settingsPanel = BuildSettingsMenuPanel(pauseOverlay.transform, font, out SettingsMenuUI settingsUI);
        PrefabUtility.SaveAsPrefabAssetAndConnect(settingsPanel, SettingsPrefabPath, InteractionMode.AutomatedAction);
        PrefabUtility.SaveAsPrefabAssetAndConnect(pauseOverlay, PausePrefabPath, InteractionMode.AutomatedAction);

        pauseSys.WireReferences(pauseOverlay, pauseCard, settingsUI, resumeBtn.gameObject);
        demoCtrl.WireReferences(orbitRing, centerCore, cubes, clockTxt, scaleTxt, scaleFillImg, pauseTxt, statusTxt, pauseBtn, bulletBtn, hitBtn, fastBtn, normBtn, lockBtn, settingsBtn);

        pauseOverlay.SetActive(false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[GameBaseDemoBuilder] Built and validated GameBaseDemo.unity cleanly.");
    }

    public static void BuildValidateAndCapture()
    {
        BuildDemoScene();
        Directory.CreateDirectory(FramesDir);
        Directory.CreateDirectory(DocsImgDir);
        foreach (string f in Directory.GetFiles(FramesDir, "*.png")) File.Delete(f);

        SessionState.SetBool(CaptureKey, true);
        runnerSpawned = false;
        EditorApplication.update -= StartPlayWhenReady;
        EditorApplication.update += StartPlayWhenReady;
    }

    private static void StartPlayWhenReady()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        EditorApplication.update -= StartPlayWhenReady;
        EditorApplication.EnterPlaymode();
    }

    private static void WaitForPlayMode()
    {
        if (!EditorApplication.isPlaying || runnerSpawned) return;
        runnerSpawned = true;
        EditorApplication.update -= WaitForPlayMode;
        var host = new GameObject("__GameBaseCaptureRunner");
        host.AddComponent<GameBaseCaptureRunner>();
    }

    private class GameBaseCaptureRunner : MonoBehaviour
    {
        private int frameIdx;

        private IEnumerator Start()
        {
            yield return null;
            yield return null;

            Camera cam = Camera.main;
            Canvas canvas = FindAnyObjectByType<Canvas>();
            GameBaseDemoSceneController demo = FindAnyObjectByType<GameBaseDemoSceneController>();
            SettingsMenuUI settings = FindAnyObjectByType<SettingsMenuUI>(FindObjectsInactive.Include);

            if (cam == null || canvas == null || demo == null)
            {
                Debug.LogError("[GameBaseDemoBuilder] Missing Camera, Canvas, or DemoController!");
                Finish(1);
                yield break;
            }

            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            SettingsManager.ResetToDefaults();

            // 1. Live 1.00x 3D motion (12 frames)
            yield return CaptureTimeSequence(cam, 12, 0.08f, null);

            // 2. Trigger Bullet-Time 0.25x slow-mo (12 frames, save hero screenshot)
            demo.OnBulletTimeClicked();
            yield return CaptureTimeSequence(cam, 12, 0.08f, Path.Combine(DocsImgDir, "gameplay-timescale.png"));

            // 3. Fast-Forward 2.00x (8 frames)
            demo.OnSpeed2xClicked();
            yield return CaptureTimeSequence(cam, 8, 0.08f, null);

            // 4. Pause Game -> freezes 3D scene at 0.00x and opens Pause Menu (8 frames)
            demo.OnPauseClicked();
            yield return CaptureStaticBeats(cam, 8, Path.Combine(DocsImgDir, "pause-menu.png"));

            // 5. Open Settings Menu from Pause Menu (6 frames)
            PauseSystem.Instance.OpenSettings();
            yield return CaptureStaticBeats(cam, 6, Path.Combine(DocsImgDir, "settings-menu.png"));

            // 6. Adjust audio/quality inside Settings (6 frames)
            SettingsManager.SetMusicVolume(0.55f);
            SettingsManager.SetGraphicQuality(2);
            SettingsManager.SetTargetFrameRate(120);
            if (settings != null) settings.RefreshUI();
            yield return CaptureStaticBeats(cam, 6, null);

            // 7. Close Settings -> back to Pause -> Resume live motion!
            PauseSystem.Instance.CloseSettings();
            yield return CaptureStaticBeats(cam, 4, null);
            PauseSystem.Instance.ResumeGame();
            yield return CaptureTimeSequence(cam, 8, 0.08f, null);

            Debug.Log($"[GameBaseDemoBuilder] Captured {frameIdx} frames successfully.");
            Finish(0);
        }

        private void Finish(int code)
        {
            SessionState.SetBool(CaptureKey, false);
            EditorApplication.isPlaying = false;
            EditorApplication.Exit(code);
        }

        private IEnumerator CaptureTimeSequence(Camera cam, int count, float unscaledStep, string heroPath)
        {
            for (int i = 0; i < count; i++)
            {
                float target = Time.unscaledTime + unscaledStep;
                while (Time.unscaledTime < target) yield return null;

                Canvas.ForceUpdateCanvases();
                string p = Path.Combine(FramesDir, $"frame_{frameIdx:000}.png");
                RenderCameraToPng(cam, 1280, 720, p);
                if (i == count / 2 && !string.IsNullOrEmpty(heroPath)) File.Copy(p, heroPath, overwrite: true);
                frameIdx++;
            }
        }

        private IEnumerator CaptureStaticBeats(Camera cam, int count, string heroPath)
        {
            for (int i = 0; i < count; i++)
            {
                yield return null;
                yield return null;
                Canvas.ForceUpdateCanvases();
                string p = Path.Combine(FramesDir, $"frame_{frameIdx:000}.png");
                RenderCameraToPng(cam, 1280, 720, p);
                if (i == count - 1 && !string.IsNullOrEmpty(heroPath)) File.Copy(p, heroPath, overwrite: true);
                frameIdx++;
            }
        }

        private static void RenderCameraToPng(Camera cam, int width, int height, string path)
        {
            RenderTexture rt = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            RenderTexture prevActive = RenderTexture.active;
            RenderTexture prevTarget = cam.targetTexture;

            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();

            File.WriteAllBytes(path, tex.EncodeToPNG());

            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            RenderTexture.ReleaseTemporary(rt);
            Destroy(tex);
        }
    }

    private static void Build3DKineticRig(out Transform orbitRing, out Transform centerCore, out Transform[] cubes)
    {
        GameObject rig = new GameObject("KineticTimeRig");

        // Floor grid plane
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        floor.name = "ArenaDisc";
        floor.transform.SetParent(rig.transform, false);
        floor.transform.position = new Vector3(0f, -1.6f, 0f);
        floor.transform.localScale = new Vector3(11f, 0.12f, 11f);
        floor.GetComponent<Renderer>().sharedMaterial = MakeColorMat("ArenaMat", new Color(0.10f, 0.14f, 0.21f));

        // Central rotating core
        GameObject core = GameObject.CreatePrimitive(PrimitiveType.Cube);
        core.name = "CenterCore";
        core.transform.SetParent(rig.transform, false);
        core.transform.position = new Vector3(0f, 0.4f, 0f);
        core.transform.localScale = new Vector3(1.5f, 1.5f, 1.5f);
        core.GetComponent<Renderer>().sharedMaterial = MakeColorMat("CoreMat", new Color(0.24f, 0.72f, 0.96f));
        centerCore = core.transform;

        // Orbiting ring of 6 colorful cubes
        GameObject ring = new GameObject("OrbitRing");
        ring.transform.SetParent(rig.transform, false);
        ring.transform.position = new Vector3(0f, 0.4f, 0f);
        orbitRing = ring.transform;

        Color[] palette =
        {
            new Color(0.95f, 0.34f, 0.28f),
            new Color(0.96f, 0.68f, 0.20f),
            new Color(0.28f, 0.82f, 0.52f),
            new Color(0.24f, 0.66f, 0.96f),
            new Color(0.68f, 0.36f, 0.92f),
            new Color(0.94f, 0.32f, 0.64f)
        };

        cubes = new Transform[palette.Length];
        for (int i = 0; i < palette.Length; i++)
        {
            float angle = (i / (float)palette.Length) * Mathf.PI * 2f;
            GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            c.name = $"OrbitCube_{i}";
            c.transform.SetParent(orbitRing, false);
            c.transform.localPosition = new Vector3(Mathf.Cos(angle) * 3.4f, Mathf.Sin(angle * 2f) * 0.4f, Mathf.Sin(angle) * 3.4f);
            c.transform.localScale = new Vector3(0.85f, 0.85f, 0.85f);
            c.GetComponent<Renderer>().sharedMaterial = MakeColorMat($"CubeMat_{i}", palette[i]);
            cubes[i] = c.transform;
        }
    }

    private static Material MakeColorMat(string name, Color color)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        string path = $"Assets/Materials/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader s = Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Unlit/Color");
            mat = new Material(s) { name = name, color = color };
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.color = color;
            EditorUtility.SetDirty(mat);
        }
        return mat;
    }

    private static GameObject BuildSettingsMenuPanel(Transform parent, Font font, out SettingsMenuUI menuUI)
    {
        GameObject panel = MakeUI("SettingsMenu", parent, out RectTransform pRt);
        pRt.anchorMin = new Vector2(0.08f, 0.08f); pRt.anchorMax = new Vector2(0.92f, 0.92f);
        pRt.offsetMin = Vector2.zero; pRt.offsetMax = Vector2.zero;
        panel.AddComponent<Image>().color = new Color(0.09f, 0.12f, 0.18f, 0.98f);
        menuUI = panel.AddComponent<SettingsMenuUI>();

        GameObject hdr = MakeUI("Header", panel.transform, out RectTransform hRt);
        hRt.anchorMin = new Vector2(0f, 1f); hRt.anchorMax = new Vector2(1f, 1f);
        hRt.pivot = new Vector2(0.5f, 1f); hRt.sizeDelta = new Vector2(0f, 64f);
        hdr.AddComponent<Image>().color = new Color(0.12f, 0.17f, 0.26f, 1f);
        Text title = MakeText("Title", hdr.transform, font, "GAME SETTINGS", 22, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
        Stretch(title.rectTransform, 24, 24, 4, 22);
        Text subtitle = MakeText("Subtitle", hdr.transform, font, "GameBase.SettingsManager  •  Auto-Applied Before Scene Load", 12, FontStyle.Normal, new Color(0.62f, 0.78f, 0.96f), TextAnchor.LowerLeft);
        Stretch(subtitle.rectTransform, 24, 24, 32, 8);

        GameObject leftCol = MakeUI("AudioColumn", panel.transform, out RectTransform lcRt);
        lcRt.anchorMin = new Vector2(0.03f, 0.22f); lcRt.anchorMax = new Vector2(0.48f, 0.85f);
        lcRt.offsetMin = Vector2.zero; lcRt.offsetMax = Vector2.zero;
        leftCol.AddComponent<Image>().color = new Color(0.07f, 0.09f, 0.14f, 1f);
        Text audioHdr = MakeText("AudioHeader", leftCol.transform, font, "AUDIO", 15, FontStyle.Bold, new Color(0.40f, 0.82f, 1f), TextAnchor.UpperLeft);
        Stretch(audioHdr.rectTransform, 20, 20, 14, 14);

        Slider masterSl = MakeSliderRow(leftCol.transform, font, "Master Volume", -54f, new Color(0.32f, 0.76f, 0.56f), out Text masterTxt);
        Slider musicSl = MakeSliderRow(leftCol.transform, font, "Music Volume", -136f, new Color(0.24f, 0.62f, 0.96f), out Text musicTxt);
        Slider sfxSl = MakeSliderRow(leftCol.transform, font, "SFX Volume", -218f, new Color(0.95f, 0.54f, 0.22f), out Text sfxTxt);

        GameObject rightCol = MakeUI("VideoColumn", panel.transform, out RectTransform rcRt);
        rcRt.anchorMin = new Vector2(0.52f, 0.22f); rcRt.anchorMax = new Vector2(0.97f, 0.85f);
        rcRt.offsetMin = Vector2.zero; rcRt.offsetMax = Vector2.zero;
        rightCol.AddComponent<Image>().color = new Color(0.07f, 0.09f, 0.14f, 1f);
        Text videoHdr = MakeText("VideoHeader", rightCol.transform, font, "GRAPHICS & DISPLAY", 15, FontStyle.Bold, new Color(1f, 0.78f, 0.34f), TextAnchor.UpperLeft);
        Stretch(videoHdr.rectTransform, 20, 20, 14, 14);

        Dropdown gfxDrop = MakeDropdownRow(rightCol.transform, font, "Quality Preset", -52f);
        Dropdown fpsDrop = MakeDropdownRow(rightCol.transform, font, "Target Frame Rate", -118f);
        Dropdown resDrop = MakeDropdownRow(rightCol.transform, font, "Resolution", -184f);
        Toggle vsyncTog = MakeToggleRow(rightCol.transform, font, "Vertical Sync (VSync)", -256f);
        Toggle fullTog = MakeToggleRow(rightCol.transform, font, "Fullscreen Mode", -300f);

        GameObject telBar = MakeUI("TelemetryBar", panel.transform, out RectTransform tRt);
        tRt.anchorMin = new Vector2(0.03f, 0.12f); tRt.anchorMax = new Vector2(0.97f, 0.19f);
        tRt.offsetMin = Vector2.zero; tRt.offsetMax = Vector2.zero;
        telBar.AddComponent<Image>().color = new Color(0.05f, 0.07f, 0.11f, 1f);
        Text telTxt = MakeText("TelemetryText", telBar.transform, font, "Saved State", 13, FontStyle.Bold, new Color(0.75f, 0.92f, 0.80f), TextAnchor.MiddleCenter);
        Stretch(telTxt.rectTransform, 14, 14, 4, 4);

        Button resetBtn = MakeButton("ResetButton", panel.transform, font, "Reset to Defaults", 185f, 40f, new Color(0.64f, 0.26f, 0.24f));
        RectTransform rBtnRt = resetBtn.GetComponent<RectTransform>();
        rBtnRt.anchorMin = new Vector2(0.03f, 0.03f); rBtnRt.anchorMax = new Vector2(0.03f, 0.03f);
        rBtnRt.pivot = new Vector2(0f, 0f); rBtnRt.anchoredPosition = Vector2.zero;

        Button closeBtn = MakeButton("CloseButton", panel.transform, font, "Back to Pause", 170f, 40f, new Color(0.18f, 0.56f, 0.38f));
        RectTransform cBtnRt = closeBtn.GetComponent<RectTransform>();
        cBtnRt.anchorMin = new Vector2(0.97f, 0.03f); cBtnRt.anchorMax = new Vector2(0.97f, 0.03f);
        cBtnRt.pivot = new Vector2(1f, 0f); cBtnRt.anchoredPosition = Vector2.zero;

        menuUI.WireReferences(masterSl, masterTxt, musicSl, musicTxt, sfxSl, sfxTxt, gfxDrop, fpsDrop, vsyncTog, fullTog, resDrop, resetBtn, closeBtn, telTxt);
        return panel;
    }

    private static Text MakePill(string name, Transform parent, Font font, string text, Vector2 pos, float w, Color col)
    {
        GameObject pill = MakeUI(name, parent, out RectTransform rt);
        rt.anchorMin = new Vector2(0f, 0.5f); rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f); rt.sizeDelta = new Vector2(w, 40f); rt.anchoredPosition = pos;
        pill.AddComponent<Image>().color = col;
        Text t = MakeText("Label", pill.transform, font, text, 14, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
        Stretch(t.rectTransform, 6, 6, 2, 2);
        return t;
    }

    private static Slider MakeSliderRow(Transform parent, Font font, string label, float yOffset, Color fillCol, out Text valueTxt)
    {
        GameObject row = MakeUI(label, parent, out RectTransform rt);
        rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f); rt.sizeDelta = new Vector2(-40f, 62f); rt.anchoredPosition = new Vector2(0f, yOffset);

        Text lbl = MakeText("Label", row.transform, font, label, 14, FontStyle.Bold, Color.white, TextAnchor.UpperLeft);
        Stretch(lbl.rectTransform, 0, 0, 0, 30);
        valueTxt = MakeText("Value", row.transform, font, "100% (0.0 dB)", 13, FontStyle.Bold, fillCol, TextAnchor.UpperRight);
        Stretch(valueTxt.rectTransform, 0, 0, 0, 30);

        GameObject slObj = MakeUI("Slider", row.transform, out RectTransform sRt);
        sRt.anchorMin = new Vector2(0f, 0f); sRt.anchorMax = new Vector2(1f, 0f);
        sRt.pivot = new Vector2(0.5f, 0f); sRt.sizeDelta = new Vector2(0f, 22f); sRt.anchoredPosition = new Vector2(0f, 6f);
        slObj.AddComponent<Image>().color = new Color(0.14f, 0.18f, 0.26f, 1f);

        GameObject fillArea = MakeUI("FillArea", slObj.transform, out RectTransform faRt); Stretch(faRt, 0, 0, 0, 0);
        GameObject fill = MakeUI("Fill", fillArea.transform, out RectTransform fRt); Stretch(fRt, 0, 0, 0, 0);
        fill.AddComponent<Image>().color = fillCol;

        GameObject handleArea = MakeUI("HandleArea", slObj.transform, out RectTransform haRt); Stretch(haRt, 8, 8, 0, 0);
        GameObject handle = MakeUI("Handle", handleArea.transform, out RectTransform hRt); hRt.sizeDelta = new Vector2(14f, 26f);
        Image hImg = handle.AddComponent<Image>(); hImg.color = Color.white;

        Slider sl = slObj.AddComponent<Slider>();
        sl.fillRect = fRt; sl.handleRect = hRt; sl.targetGraphic = hImg; sl.minValue = 0f; sl.maxValue = 1f; sl.value = 1f;
        return sl;
    }

    private static Dropdown MakeDropdownRow(Transform parent, Font font, string label, float yOffset)
    {
        GameObject row = MakeUI(label + "Row", parent, out RectTransform rt);
        rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f); rt.sizeDelta = new Vector2(-40f, 54f); rt.anchoredPosition = new Vector2(0f, yOffset);

        Text lbl = MakeText("Label", row.transform, font, label, 13, FontStyle.Bold, new Color(0.84f, 0.88f, 0.95f), TextAnchor.UpperLeft);
        Stretch(lbl.rectTransform, 0, 0, 0, 32);

        GameObject ddObj = MakeUI(label + "Dropdown", row.transform, out RectTransform dRt);
        dRt.anchorMin = new Vector2(0f, 0f); dRt.anchorMax = new Vector2(1f, 0f);
        dRt.pivot = new Vector2(0.5f, 0f); dRt.sizeDelta = new Vector2(0f, 30f);
        Image ddBg = ddObj.AddComponent<Image>(); ddBg.color = new Color(0.14f, 0.19f, 0.28f, 1f);

        Text capTxt = MakeText("Label", ddObj.transform, font, "Option", 13, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
        Stretch(capTxt.rectTransform, 12, 30, 2, 2);
        Text arrow = MakeText("Arrow", ddObj.transform, font, "v", 12, FontStyle.Bold, new Color(0.75f, 0.85f, 1f), TextAnchor.MiddleRight);
        Stretch(arrow.rectTransform, 12, 12, 2, 2);

        GameObject tmpl = MakeUI("Template", ddObj.transform, out RectTransform tRt);
        tRt.anchorMin = new Vector2(0f, 0f); tRt.anchorMax = new Vector2(1f, 0f);
        tRt.pivot = new Vector2(0.5f, 1f); tRt.sizeDelta = new Vector2(0f, 124f); tRt.anchoredPosition = new Vector2(0f, -2f);
        tmpl.AddComponent<Image>().color = new Color(0.11f, 0.15f, 0.23f, 1f);
        ScrollRect sr = tmpl.AddComponent<ScrollRect>(); sr.horizontal = false;

        GameObject vp = MakeUI("Viewport", tmpl.transform, out RectTransform vpRt); Stretch(vpRt, 0, 0, 0, 0);
        vp.AddComponent<Image>().color = Color.white; vp.AddComponent<Mask>().showMaskGraphic = false;

        GameObject content = MakeUI("Content", vp.transform, out RectTransform cRt);
        cRt.anchorMin = new Vector2(0f, 1f); cRt.anchorMax = new Vector2(1f, 1f);
        cRt.pivot = new Vector2(0.5f, 1f); cRt.sizeDelta = new Vector2(0f, 30f);

        GameObject item = MakeUI("Item", content.transform, out RectTransform iRt);
        iRt.anchorMin = new Vector2(0f, 0.5f); iRt.anchorMax = new Vector2(1f, 0.5f); iRt.sizeDelta = new Vector2(0f, 28f);
        Toggle itemTog = item.AddComponent<Toggle>();
        GameObject itemBg = MakeUI("Item Background", item.transform, out RectTransform ibRt); Stretch(ibRt, 0, 0, 0, 0);
        Image ibImg = itemBg.AddComponent<Image>(); ibImg.color = new Color(0.15f, 0.21f, 0.31f, 1f);
        GameObject itemCheck = MakeUI("Item Checkmark", item.transform, out RectTransform icRt);
        icRt.anchorMin = new Vector2(0f, 0.5f); icRt.anchorMax = new Vector2(0f, 0.5f); icRt.sizeDelta = new Vector2(12f, 12f); icRt.anchoredPosition = new Vector2(14f, 0f);
        Image icImg = itemCheck.AddComponent<Image>(); icImg.color = new Color(0.35f, 0.85f, 0.55f, 1f);
        Text itemLbl = MakeText("Item Label", item.transform, font, "Item", 13, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft);
        Stretch(itemLbl.rectTransform, 28, 10, 2, 2);

        itemTog.targetGraphic = ibImg; itemTog.graphic = icImg; sr.viewport = vpRt; sr.content = cRt;
        tmpl.SetActive(false);

        Dropdown dd = ddObj.AddComponent<Dropdown>();
        dd.targetGraphic = ddBg; dd.template = tRt; dd.captionText = capTxt; dd.itemText = itemLbl;
        return dd;
    }

    private static Toggle MakeToggleRow(Transform parent, Font font, string label, float yOffset)
    {
        GameObject row = MakeUI(label + "Toggle", parent, out RectTransform rt);
        rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f); rt.sizeDelta = new Vector2(-40f, 32f); rt.anchoredPosition = new Vector2(0f, yOffset);

        GameObject box = MakeUI("Background", row.transform, out RectTransform bRt);
        bRt.anchorMin = new Vector2(0f, 0.5f); bRt.anchorMax = new Vector2(0f, 0.5f);
        bRt.pivot = new Vector2(0f, 0.5f); bRt.sizeDelta = new Vector2(24f, 24f);
        Image bgImg = box.AddComponent<Image>(); bgImg.color = new Color(0.16f, 0.21f, 0.30f, 1f);

        GameObject check = MakeUI("Checkmark", box.transform, out RectTransform cRt); Stretch(cRt, 5, 5, 5, 5);
        Image cImg = check.AddComponent<Image>(); cImg.color = new Color(0.28f, 0.82f, 0.52f, 1f);

        Text lbl = MakeText("Label", row.transform, font, label, 14, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
        Stretch(lbl.rectTransform, 34, 0, 0, 0);

        Toggle tog = row.AddComponent<Toggle>();
        tog.targetGraphic = bgImg; tog.graphic = cImg; tog.isOn = true;
        return tog;
    }

    private static Button MakeButton(string name, Transform parent, Font font, string text, float w, float h, Color col)
    {
        GameObject obj = MakeUI(name, parent, out RectTransform rt);
        rt.sizeDelta = new Vector2(w, h);
        LayoutElement le = obj.AddComponent<LayoutElement>();
        le.preferredWidth = w; le.preferredHeight = h;
        Image img = obj.AddComponent<Image>(); img.color = col;
        Button btn = obj.AddComponent<Button>(); btn.targetGraphic = img;
        Text t = MakeText("Label", obj.transform, font, text, 13, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
        Stretch(t.rectTransform, 6, 6, 2, 2);
        return btn;
    }

    private static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs/UI")) AssetDatabase.CreateFolder("Assets/Prefabs", "UI");
        if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
    }

    private static GameObject MakeUI(string name, Transform parent, out RectTransform rt)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        rt = go.GetComponent<RectTransform>();
        return go;
    }

    private static void Stretch(RectTransform rt, float l, float r, float t, float b)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
    }

    private static Text MakeText(string name, Transform parent, Font font, string content, int size, FontStyle style, Color col, TextAnchor align)
    {
        var go = MakeUI(name, parent, out _);
        var txt = go.AddComponent<Text>();
        txt.font = font; txt.text = content; txt.fontSize = size; txt.fontStyle = style; txt.color = col; txt.alignment = align;
        return txt;
    }
}
