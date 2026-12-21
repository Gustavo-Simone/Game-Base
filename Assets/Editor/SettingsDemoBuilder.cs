using System.Collections;
using System.IO;
using SettingsSystem;
using SettingsSystem.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[InitializeOnLoad]
public static class SettingsDemoBuilder
{
    private const string PrefabPath = "Assets/Prefabs/UI/SettingsMenu.prefab";
    private const string ScenePath = "Assets/Scenes/SettingsDemo.unity";
    private const string CaptureKey = "SettingsDemoBuilder.CaptureActive";
    private const string FramesDir = "TempMediaFrames";
    private const string DocsImgDir = "Docs/Images";
    private static bool runnerSpawned;

    static SettingsDemoBuilder()
    {
        if (SessionState.GetBool(CaptureKey, false))
        {
            EditorApplication.update -= WaitForPlayMode;
            EditorApplication.update += WaitForPlayMode;
        }
    }

    [MenuItem("Tools/Settings System/Build Playable Demo Scene")]
    public static void BuildDemoScene()
    {
        string checkResult = SettingsSelfChecks.Run();
        Debug.Log($"[SettingsDemoBuilder] {checkResult}");

        EnsureFolders();
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Camera
        GameObject camObj = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        camObj.tag = "MainCamera";
        Camera cam = camObj.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.05f, 0.07f, 0.11f, 1f);

        // EventSystem
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        // Canvas
        GameObject canvasObj = new GameObject("SettingsDemoCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;

        // Backdrop
        GameObject bg = MakeUI("Backdrop", canvasObj.transform, out RectTransform bgRt);
        Stretch(bgRt, 0, 0, 0, 0);
        bg.AddComponent<Image>().color = new Color(0.05f, 0.08f, 0.13f, 1f);

        // Reopen button (visible when settings panel is closed)
        Button reopenBtn = MakeButton("OpenSettingsButton", bg.transform, font, "Open Settings Menu", 240f, 48f, new Color(0.18f, 0.48f, 0.78f));
        RectTransform roRt = reopenBtn.GetComponent<RectTransform>();
        roRt.anchorMin = new Vector2(0.5f, 0.5f); roRt.anchorMax = new Vector2(0.5f, 0.5f);
        roRt.anchoredPosition = Vector2.zero;

        // Settings Menu Modal Panel
        GameObject panel = BuildSettingsMenuPanel(bg.transform, font, out SettingsMenuUI menuUI);
        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAssetAndConnect(panel, PrefabPath, InteractionMode.AutomatedAction);
        Debug.Log($"[SettingsDemoBuilder] Saved prefab: {savedPrefab.name}");

        // Wire Reopen button -> menuUI.Open() (persistent UnityEvent)
        UnityEditor.Events.UnityEventTools.AddPersistentListener(reopenBtn.onClick, menuUI.Open);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[SettingsDemoBuilder] Built and validated SettingsDemo.unity cleanly.");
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
        var host = new GameObject("__SettingsCaptureRunner");
        host.AddComponent<SettingsCaptureRunner>();
    }

    private class SettingsCaptureRunner : MonoBehaviour
    {
        private int frameIdx;

        private IEnumerator Start()
        {
            yield return null;
            yield return null;

            Camera cam = Camera.main;
            Canvas canvas = FindAnyObjectByType<Canvas>();
            SettingsMenuUI menu = FindAnyObjectByType<SettingsMenuUI>();
            if (cam == null || canvas == null || menu == null)
            {
                Debug.LogError("[SettingsDemoBuilder] Missing Camera, Canvas, or SettingsMenuUI!");
                Finish(1);
                yield break;
            }

            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;

            // Start from clean factory defaults
            SettingsManager.ResetToDefaults();
            menu.RefreshUI();
            yield return CaptureBeat(cam, 6, Path.Combine(DocsImgDir, "settings-menu.png"));

            // Animate audio sliders with live dB feedback
            float[] musicSteps = { 0.65f, 0.40f, 0.75f };
            foreach (float v in musicSteps)
            {
                SettingsManager.SetMusicVolume(v);
                menu.RefreshUI();
                yield return CaptureBeat(cam, 4, null);
            }

            SettingsManager.SetSFXVolume(0.55f);
            menu.RefreshUI();
            yield return CaptureBeat(cam, 4, null);

            // Switch Quality -> High & FPS -> 120 FPS & VSync Off
            SettingsManager.SetGraphicQuality(2);
            SettingsManager.SetTargetFrameRate(120);
            SettingsManager.SetVSync(false);
            menu.RefreshUI();
            yield return CaptureBeat(cam, 5, null);

            // Show Resolution dropdown open!
            if (menu.ResolutionDropdown != null)
            {
                menu.ResolutionDropdown.Show();
                yield return CaptureBeat(cam, 6, Path.Combine(DocsImgDir, "settings-dropdown.png"));
                menu.ResolutionDropdown.Hide();
            }

            // Switch to 2560x1440 Windowed
            SettingsManager.SetResolution(2560, 1440, 2);
            SettingsManager.SetFullscreen(false);
            menu.RefreshUI();
            yield return CaptureBeat(cam, 6, null);

            // Reset to defaults for a clean showcase loop
            SettingsManager.ResetToDefaults();
            menu.RefreshUI();
            yield return CaptureBeat(cam, 7, null);

            Debug.Log($"[SettingsDemoBuilder] Captured {frameIdx} frames successfully.");
            Finish(0);
        }

        private void Finish(int code)
        {
            SessionState.SetBool(CaptureKey, false);
            EditorApplication.isPlaying = false;
            EditorApplication.Exit(code);
        }

        private IEnumerator CaptureBeat(Camera cam, int repeatFrames, string saveHeroPngPath)
        {
            for (int i = 0; i < repeatFrames; i++)
            {
                yield return null;
                Canvas.ForceUpdateCanvases();
                string framePath = Path.Combine(FramesDir, $"frame_{frameIdx:000}.png");
                RenderCameraToPng(cam, 1280, 720, framePath);
                if (i == repeatFrames - 1 && !string.IsNullOrEmpty(saveHeroPngPath))
                {
                    File.Copy(framePath, saveHeroPngPath, overwrite: true);
                }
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

    private static GameObject BuildSettingsMenuPanel(Transform parent, Font font, out SettingsMenuUI menuUI)
    {
        GameObject panel = MakeUI("SettingsMenu", parent, out RectTransform pRt);
        pRt.anchorMin = new Vector2(0.08f, 0.06f);
        pRt.anchorMax = new Vector2(0.92f, 0.94f);
        pRt.offsetMin = Vector2.zero;
        pRt.offsetMax = Vector2.zero;
        panel.AddComponent<Image>().color = new Color(0.09f, 0.12f, 0.18f, 0.98f);
        menuUI = panel.AddComponent<SettingsMenuUI>();

        // Header
        GameObject hdr = MakeUI("Header", panel.transform, out RectTransform hRt);
        hRt.anchorMin = new Vector2(0f, 1f); hRt.anchorMax = new Vector2(1f, 1f);
        hRt.pivot = new Vector2(0.5f, 1f); hRt.sizeDelta = new Vector2(0f, 68f);
        hdr.AddComponent<Image>().color = new Color(0.12f, 0.17f, 0.26f, 1f);
        Text title = MakeText("Title", hdr.transform, font, "GAME SETTINGS", 24, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
        Stretch(title.rectTransform, 28, 28, 4, 24);
        Text subtitle = MakeText("Subtitle", hdr.transform, font, "Decoupled SettingsManager  •  Persistent Storage  •  Auto-Apply Before Scene Load", 13, FontStyle.Normal, new Color(0.62f, 0.78f, 0.96f), TextAnchor.LowerLeft);
        Stretch(subtitle.rectTransform, 28, 28, 34, 8);

        // Two-column content grid
        GameObject leftCol = MakeUI("AudioColumn", panel.transform, out RectTransform lcRt);
        lcRt.anchorMin = new Vector2(0.03f, 0.22f); lcRt.anchorMax = new Vector2(0.48f, 0.85f);
        lcRt.offsetMin = Vector2.zero; lcRt.offsetMax = Vector2.zero;
        leftCol.AddComponent<Image>().color = new Color(0.07f, 0.09f, 0.14f, 1f);

        Text audioHdr = MakeText("AudioHeader", leftCol.transform, font, "AUDIO", 15, FontStyle.Bold, new Color(0.40f, 0.82f, 1f), TextAnchor.UpperLeft);
        Stretch(audioHdr.rectTransform, 20, 20, 16, 16);

        Slider masterSl = MakeSliderRow(leftCol.transform, font, "Master Volume", -58f, new Color(0.32f, 0.76f, 0.56f), out Text masterTxt);
        Slider musicSl = MakeSliderRow(leftCol.transform, font, "Music Volume", -142f, new Color(0.24f, 0.62f, 0.96f), out Text musicTxt);
        Slider sfxSl = MakeSliderRow(leftCol.transform, font, "SFX Volume", -226f, new Color(0.95f, 0.54f, 0.22f), out Text sfxTxt);

        GameObject rightCol = MakeUI("VideoColumn", panel.transform, out RectTransform rcRt);
        rcRt.anchorMin = new Vector2(0.52f, 0.22f); rcRt.anchorMax = new Vector2(0.97f, 0.85f);
        rcRt.offsetMin = Vector2.zero; rcRt.offsetMax = Vector2.zero;
        rightCol.AddComponent<Image>().color = new Color(0.07f, 0.09f, 0.14f, 1f);

        Text videoHdr = MakeText("VideoHeader", rightCol.transform, font, "GRAPHICS & DISPLAY", 15, FontStyle.Bold, new Color(1f, 0.78f, 0.34f), TextAnchor.UpperLeft);
        Stretch(videoHdr.rectTransform, 20, 20, 16, 16);

        Dropdown gfxDrop = MakeDropdownRow(rightCol.transform, font, "Quality Preset", -56f);
        Dropdown fpsDrop = MakeDropdownRow(rightCol.transform, font, "Target Frame Rate", -124f);
        Dropdown resDrop = MakeDropdownRow(rightCol.transform, font, "Resolution", -192f);
        Toggle vsyncTog = MakeToggleRow(rightCol.transform, font, "Vertical Sync (VSync)", -266f);
        Toggle fullTog = MakeToggleRow(rightCol.transform, font, "Fullscreen Mode", -312f);

        // Live persisted telemetry bar
        GameObject telBar = MakeUI("TelemetryBar", panel.transform, out RectTransform tRt);
        tRt.anchorMin = new Vector2(0.03f, 0.12f); tRt.anchorMax = new Vector2(0.97f, 0.19f);
        tRt.offsetMin = Vector2.zero; tRt.offsetMax = Vector2.zero;
        telBar.AddComponent<Image>().color = new Color(0.05f, 0.07f, 0.11f, 1f);
        Text telTxt = MakeText("TelemetryText", telBar.transform, font, "Saved State", 13, FontStyle.Bold, new Color(0.75f, 0.92f, 0.80f), TextAnchor.MiddleCenter);
        Stretch(telTxt.rectTransform, 14, 14, 4, 4);

        // Footer buttons
        Button resetBtn = MakeButton("ResetButton", panel.transform, font, "Reset to Defaults", 190f, 42f, new Color(0.64f, 0.26f, 0.24f));
        RectTransform rBtnRt = resetBtn.GetComponent<RectTransform>();
        rBtnRt.anchorMin = new Vector2(0.03f, 0.03f); rBtnRt.anchorMax = new Vector2(0.03f, 0.03f);
        rBtnRt.pivot = new Vector2(0f, 0f); rBtnRt.anchoredPosition = Vector2.zero;

        Button closeBtn = MakeButton("CloseButton", panel.transform, font, "Close & Save", 170f, 42f, new Color(0.18f, 0.56f, 0.38f));
        RectTransform cBtnRt = closeBtn.GetComponent<RectTransform>();
        cBtnRt.anchorMin = new Vector2(0.97f, 0.03f); cBtnRt.anchorMax = new Vector2(0.97f, 0.03f);
        cBtnRt.pivot = new Vector2(1f, 0f); cBtnRt.anchoredPosition = Vector2.zero;

        menuUI.WireReferences(masterSl, masterTxt, musicSl, musicTxt, sfxSl, sfxTxt, gfxDrop, fpsDrop, vsyncTog, fullTog, resDrop, resetBtn, closeBtn, telTxt);
        return panel;
    }

    private static Slider MakeSliderRow(Transform parent, Font font, string label, float yOffset, Color fillCol, out Text valueTxt)
    {
        GameObject row = MakeUI(label, parent, out RectTransform rt);
        rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f); rt.sizeDelta = new Vector2(-40f, 64f); rt.anchoredPosition = new Vector2(0f, yOffset);

        Text lbl = MakeText("Label", row.transform, font, label, 14, FontStyle.Bold, Color.white, TextAnchor.UpperLeft);
        Stretch(lbl.rectTransform, 0, 0, 0, 32);

        valueTxt = MakeText("Value", row.transform, font, "100% (0.0 dB)", 13, FontStyle.Bold, fillCol, TextAnchor.UpperRight);
        Stretch(valueTxt.rectTransform, 0, 0, 0, 32);

        GameObject slObj = MakeUI("Slider", row.transform, out RectTransform sRt);
        sRt.anchorMin = new Vector2(0f, 0f); sRt.anchorMax = new Vector2(1f, 0f);
        sRt.pivot = new Vector2(0.5f, 0f); sRt.sizeDelta = new Vector2(0f, 22f); sRt.anchoredPosition = new Vector2(0f, 6f);
        slObj.AddComponent<Image>().color = new Color(0.14f, 0.18f, 0.26f, 1f);

        GameObject fillArea = MakeUI("FillArea", slObj.transform, out RectTransform faRt);
        Stretch(faRt, 0, 0, 0, 0);
        GameObject fill = MakeUI("Fill", fillArea.transform, out RectTransform fRt);
        Stretch(fRt, 0, 0, 0, 0);
        fill.AddComponent<Image>().color = fillCol;

        GameObject handleArea = MakeUI("HandleArea", slObj.transform, out RectTransform haRt);
        Stretch(haRt, 8, 8, 0, 0);
        GameObject handle = MakeUI("Handle", handleArea.transform, out RectTransform hRt);
        hRt.sizeDelta = new Vector2(16f, 26f);
        Image hImg = handle.AddComponent<Image>();
        hImg.color = Color.white;

        Slider sl = slObj.AddComponent<Slider>();
        sl.fillRect = fRt;
        sl.handleRect = hRt;
        sl.targetGraphic = hImg;
        sl.minValue = 0f; sl.maxValue = 1f; sl.value = 1f;
        return sl;
    }

    private static Dropdown MakeDropdownRow(Transform parent, Font font, string label, float yOffset)
    {
        GameObject row = MakeUI(label + "Row", parent, out RectTransform rt);
        rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f); rt.sizeDelta = new Vector2(-40f, 56f); rt.anchoredPosition = new Vector2(0f, yOffset);

        Text lbl = MakeText("Label", row.transform, font, label, 13, FontStyle.Bold, new Color(0.84f, 0.88f, 0.95f), TextAnchor.UpperLeft);
        Stretch(lbl.rectTransform, 0, 0, 0, 34);

        GameObject ddObj = MakeUI(label + "Dropdown", row.transform, out RectTransform dRt);
        dRt.anchorMin = new Vector2(0f, 0f); dRt.anchorMax = new Vector2(1f, 0f);
        dRt.pivot = new Vector2(0.5f, 0f); dRt.sizeDelta = new Vector2(0f, 32f);
        Image ddBg = ddObj.AddComponent<Image>();
        ddBg.color = new Color(0.14f, 0.19f, 0.28f, 1f);

        Text capTxt = MakeText("Label", ddObj.transform, font, "Option", 14, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
        Stretch(capTxt.rectTransform, 12, 32, 2, 2);

        Text arrow = MakeText("Arrow", ddObj.transform, font, "v", 13, FontStyle.Bold, new Color(0.75f, 0.85f, 1f), TextAnchor.MiddleRight);
        Stretch(arrow.rectTransform, 12, 12, 2, 2);

        // Dropdown Template (needed so clicking or calling Show() renders cleanly!)
        GameObject tmpl = MakeUI("Template", ddObj.transform, out RectTransform tRt);
        tRt.anchorMin = new Vector2(0f, 0f); tRt.anchorMax = new Vector2(1f, 0f);
        tRt.pivot = new Vector2(0.5f, 1f); tRt.sizeDelta = new Vector2(0f, 132f); tRt.anchoredPosition = new Vector2(0f, -2f);
        tmpl.AddComponent<Image>().color = new Color(0.11f, 0.15f, 0.23f, 1f);
        ScrollRect sr = tmpl.AddComponent<ScrollRect>();
        sr.horizontal = false;

        GameObject vp = MakeUI("Viewport", tmpl.transform, out RectTransform vpRt);
        Stretch(vpRt, 0, 0, 0, 0);
        vp.AddComponent<Image>().color = Color.white;
        Mask mask = vp.AddComponent<Mask>();
        mask.showMaskGraphic = false;

        GameObject content = MakeUI("Content", vp.transform, out RectTransform cRt);
        cRt.anchorMin = new Vector2(0f, 1f); cRt.anchorMax = new Vector2(1f, 1f);
        cRt.pivot = new Vector2(0.5f, 1f); cRt.sizeDelta = new Vector2(0f, 32f);

        GameObject item = MakeUI("Item", content.transform, out RectTransform iRt);
        iRt.anchorMin = new Vector2(0f, 0.5f); iRt.anchorMax = new Vector2(1f, 0.5f);
        iRt.sizeDelta = new Vector2(0f, 30f);
        Toggle itemTog = item.AddComponent<Toggle>();

        GameObject itemBg = MakeUI("Item Background", item.transform, out RectTransform ibRt);
        Stretch(ibRt, 0, 0, 0, 0);
        Image ibImg = itemBg.AddComponent<Image>();
        ibImg.color = new Color(0.15f, 0.21f, 0.31f, 1f);

        GameObject itemCheck = MakeUI("Item Checkmark", item.transform, out RectTransform icRt);
        icRt.anchorMin = new Vector2(0f, 0.5f); icRt.anchorMax = new Vector2(0f, 0.5f);
        icRt.sizeDelta = new Vector2(14f, 14f); icRt.anchoredPosition = new Vector2(14f, 0f);
        Image icImg = itemCheck.AddComponent<Image>();
        icImg.color = new Color(0.35f, 0.85f, 0.55f, 1f);

        Text itemLbl = MakeText("Item Label", item.transform, font, "Item", 13, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft);
        Stretch(itemLbl.rectTransform, 30, 10, 2, 2);

        itemTog.targetGraphic = ibImg;
        itemTog.graphic = icImg;
        sr.viewport = vpRt;
        sr.content = cRt;
        tmpl.SetActive(false);

        Dropdown dd = ddObj.AddComponent<Dropdown>();
        dd.targetGraphic = ddBg;
        dd.template = tRt;
        dd.captionText = capTxt;
        dd.itemText = itemLbl;
        return dd;
    }

    private static Toggle MakeToggleRow(Transform parent, Font font, string label, float yOffset)
    {
        GameObject row = MakeUI(label + "Toggle", parent, out RectTransform rt);
        rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f); rt.sizeDelta = new Vector2(-40f, 34f); rt.anchoredPosition = new Vector2(0f, yOffset);

        GameObject box = MakeUI("Background", row.transform, out RectTransform bRt);
        bRt.anchorMin = new Vector2(0f, 0.5f); bRt.anchorMax = new Vector2(0f, 0.5f);
        bRt.pivot = new Vector2(0f, 0.5f); bRt.sizeDelta = new Vector2(26f, 26f);
        Image bgImg = box.AddComponent<Image>();
        bgImg.color = new Color(0.16f, 0.21f, 0.30f, 1f);

        GameObject check = MakeUI("Checkmark", box.transform, out RectTransform cRt);
        Stretch(cRt, 5, 5, 5, 5);
        Image cImg = check.AddComponent<Image>();
        cImg.color = new Color(0.28f, 0.82f, 0.52f, 1f);

        Text lbl = MakeText("Label", row.transform, font, label, 14, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
        Stretch(lbl.rectTransform, 38, 0, 0, 0);

        Toggle tog = row.AddComponent<Toggle>();
        tog.targetGraphic = bgImg;
        tog.graphic = cImg;
        tog.isOn = true;
        return tog;
    }

    private static Button MakeButton(string name, Transform parent, Font font, string text, float w, float h, Color col)
    {
        GameObject obj = MakeUI(name, parent, out RectTransform rt);
        rt.sizeDelta = new Vector2(w, h);
        Image img = obj.AddComponent<Image>();
        img.color = col;
        Button btn = obj.AddComponent<Button>();
        btn.targetGraphic = img;
        Text t = MakeText("Label", obj.transform, font, text, 14, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
        Stretch(t.rectTransform, 8, 8, 2, 2);
        return btn;
    }

    private static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs/UI")) AssetDatabase.CreateFolder("Assets/Prefabs", "UI");
        if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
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
