#if UNITY_EDITOR
using Telekinetic.Core;
using Telekinetic.Player;
using Telekinetic.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Telekinetic.EditorTools
{
    /// <summary>
    /// Generates the HUD canvas inside GameScene and the title canvas inside
    /// MainMenu.unity. Avoids manual UI assembly in the editor.
    /// </summary>
    public static class UIBuilder
    {
        private const string GameSceneName = "GameScene";
        private const string MainMenuScenePath = "Assets/_Project/Scenes/MainMenu.unity";

        // ---------- HUD ----------

        [MenuItem("Telekinetic/Build HUD")]
        public static void BuildHud()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid())
            {
                Debug.LogError("[Telekinetic] No active scene.");
                return;
            }

            DestroyByName("HUD_Canvas");
            EnsureEventSystem();

            var canvas = CreateCanvas("HUD_Canvas", sortOrder: 10);
            var rootRect = canvas.GetComponent<RectTransform>();

            // --- top bar: wave + score ---
            var waveText = CreateText(rootRect, "WaveText",  "WAVE 1 / 5",  40, TextAlignmentOptions.TopLeft);
            AnchorTopLeft(waveText.rectTransform, new Vector2(40, -20), new Vector2(600, 60));

            var scoreText = CreateText(rootRect, "ScoreText", "SCORE  0", 40, TextAlignmentOptions.TopRight);
            AnchorTopRight(scoreText.rectTransform, new Vector2(-40, -20), new Vector2(600, 60));

            // --- crosshair ---
            var crosshair = CreateImage(rootRect, "Crosshair", new Color(1, 1, 1, 0.7f));
            var crossRect = crosshair.rectTransform;
            crossRect.anchorMin = crossRect.anchorMax = new Vector2(0.5f, 0.5f);
            crossRect.anchoredPosition = Vector2.zero;
            crossRect.sizeDelta = new Vector2(24, 24);

            // --- HP bar (bottom-left) ---
            var hpBar = BuildBar(rootRect, "HPBar", new Color(0.8f, 0.2f, 0.2f, 1f),
                anchor: new Vector2(0f, 0f), position: new Vector2(40, 40), size: new Vector2(420, 36));
            var hpLabel = CreateText(rootRect, "HPLabel", "HP  200 / 200", 24, TextAlignmentOptions.Left);
            AnchorBottomLeft(hpLabel.rectTransform, new Vector2(40, 84), new Vector2(420, 32));

            // --- Energy bar (bottom-right) ---
            var energyBar = BuildBar(rootRect, "EnergyBar", new Color(0.2f, 0.5f, 1f, 1f),
                anchor: new Vector2(1f, 0f), position: new Vector2(-40, 40), size: new Vector2(420, 36));
            var energyLabel = CreateText(rootRect, "EnergyLabel", "E  100 / 100", 24, TextAlignmentOptions.Right);
            AnchorBottomRight(energyLabel.rectTransform, new Vector2(-40, 84), new Vector2(420, 32));

            // --- wave announcer (centre, large) ---
            var announcerGo = new GameObject("WaveAnnouncer", typeof(RectTransform), typeof(CanvasGroup));
            announcerGo.transform.SetParent(rootRect, false);
            var announcerRect = (RectTransform)announcerGo.transform;
            announcerRect.anchorMin = announcerRect.anchorMax = new Vector2(0.5f, 0.5f);
            announcerRect.anchoredPosition = new Vector2(0, 120);
            announcerRect.sizeDelta = new Vector2(1200, 200);
            var announcerGroup = announcerGo.GetComponent<CanvasGroup>();
            announcerGroup.alpha = 0f;
            var announcerLabel = CreateText(announcerRect, "Label", "WAVE 1", 140, TextAlignmentOptions.Center);
            StretchFill(announcerLabel.rectTransform);
            announcerLabel.fontStyle = FontStyles.Bold;
            announcerLabel.color = new Color(1f, 0.9f, 0.5f, 1f);

            var announcer = announcerGo.AddComponent<WaveAnnouncer>();
            var soAnn = new SerializedObject(announcer);
            soAnn.FindProperty("group").objectReferenceValue = announcerGroup;
            soAnn.FindProperty("label").objectReferenceValue = announcerLabel;
            soAnn.ApplyModifiedPropertiesWithoutUndo();

            // --- narrative terminal (bottom centre, above HP/E bars) ---
            BuildNarrativePanel(rootRect);

            // --- panels ---
            var pausePanel    = BuildModalPanel(rootRect, "PausePanel",    "PAUSED",    "Continue", HudButton.Action.Continue, "Main Menu", HudButton.Action.MainMenu);
            var gameOverPanel = BuildModalPanel(rootRect, "GameOverPanel", "GAME OVER", "Restart",  HudButton.Action.Restart,  "Main Menu", HudButton.Action.MainMenu);
            var winPanel      = BuildModalPanel(rootRect, "WinPanel",      "VICTORY",   "Restart",  HudButton.Action.Restart,  "Main Menu", HudButton.Action.MainMenu);
            pausePanel.SetActive(false);
            gameOverPanel.SetActive(false);
            winPanel.SetActive(false);

            // --- HUDController + CrosshairController ---
            var hudCtrl = canvas.gameObject.AddComponent<HUDController>();
            var soHud = new SerializedObject(hudCtrl);
            soHud.FindProperty("hpFill").objectReferenceValue = hpBar.fill;
            soHud.FindProperty("hpLabel").objectReferenceValue = hpLabel;
            soHud.FindProperty("energyFill").objectReferenceValue = energyBar.fill;
            soHud.FindProperty("energyLabel").objectReferenceValue = energyLabel;
            soHud.FindProperty("scoreText").objectReferenceValue = scoreText;
            soHud.FindProperty("waveText").objectReferenceValue = waveText;
            soHud.ApplyModifiedPropertiesWithoutUndo();

            var glove = Object.FindAnyObjectByType<TelekineticGlove>();
            var crossCtrl = crosshair.gameObject.AddComponent<CrosshairController>();
            var soCross = new SerializedObject(crossCtrl);
            soCross.FindProperty("glove").objectReferenceValue = glove;
            soCross.FindProperty("crosshairImage").objectReferenceValue = crosshair;
            soCross.ApplyModifiedPropertiesWithoutUndo();

            // --- bind panels to GameManager ---
            var gm = Object.FindAnyObjectByType<GameManager>();
            if (gm != null)
            {
                var soGm = new SerializedObject(gm);
                soGm.FindProperty("pausePanel").objectReferenceValue = pausePanel;
                soGm.FindProperty("gameOverPanel").objectReferenceValue = gameOverPanel;
                soGm.FindProperty("winPanel").objectReferenceValue = winPanel;
                soGm.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                Debug.LogWarning("[Telekinetic] GameManager not in scene yet — panels won't be auto-bound. Run 'Setup Damage System' before 'Build HUD'.");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[Telekinetic] HUD built. Save the scene (Ctrl+S).");
        }

        // ---------- Main Menu ----------

        [MenuItem("Telekinetic/Build Main Menu")]
        public static void BuildMainMenu()
        {
            var scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);

            // Remove every root object — full reset.
            foreach (var go in scene.GetRootGameObjects())
                Object.DestroyImmediate(go);

            // Camera (rendering ScreenSpaceOverlay is fine without a camera, but Unity logs a warning,
            // so we add a minimal one).
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.06f, 0.1f, 1f);
            camGo.AddComponent<AudioListener>();

            EnsureEventSystem();
            var canvas = CreateCanvas("MainMenu_Canvas", sortOrder: 0);
            var root = canvas.GetComponent<RectTransform>();

            // Title.
            var title = CreateText(root, "Title", "TELEKINETIC", 130, TextAlignmentOptions.Center);
            AnchorCenter(title.rectTransform, new Vector2(0, 200), new Vector2(1200, 200));
            title.fontStyle = FontStyles.Bold;
            title.color = new Color(0.9f, 0.95f, 1f, 1f);

            // Subtitle.
            var subtitle = CreateText(root, "Subtitle", "Hold the void. Throw the storm.", 32, TextAlignmentOptions.Center);
            AnchorCenter(subtitle.rectTransform, new Vector2(0, 90), new Vector2(1000, 60));
            subtitle.color = new Color(1f, 1f, 1f, 0.6f);

            // Buttons.
            BuildMenuButton(root, "StartButton", "Start Game", new Vector2(0, -40),  HudButton.Action.StartGame);
            BuildMenuButton(root, "OptionsButton", "Options",    new Vector2(0, -130), HudButton.Action.StartGame, interactable: false);
            BuildMenuButton(root, "QuitButton",  "Quit",       new Vector2(0, -220), HudButton.Action.Quit);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Telekinetic] Main Menu built and saved.");
        }

        // ====================================================================
        // ============ helpers ===============================================
        // ====================================================================

        private static Canvas CreateCanvas(string name, int sortOrder)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        private static void EnsureEventSystem()
        {
            var existing = Object.FindAnyObjectByType<EventSystem>();
            if (existing != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            _ = go; // suppress unused warning
        }

        private static TMP_Text CreateText(RectTransform parent, string name, string text, float fontSize, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = fontSize;
            t.alignment = align;
            t.color = Color.white;
            t.raycastTarget = false;
            return t;
        }

        private static Image CreateImage(RectTransform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private struct BarRefs { public Image background; public Image fill; }

        private static BarRefs BuildBar(RectTransform parent, string name, Color fillColor,
            Vector2 anchor, Vector2 position, Vector2 size)
        {
            var root = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchorMin = root.anchorMax = anchor;
            root.pivot = anchor;
            root.anchoredPosition = position;
            root.sizeDelta = size;

            var bg = CreateImage(root, "Background", new Color(0, 0, 0, 0.55f));
            StretchFill(bg.rectTransform);

            var fill = CreateImage(root, "Fill", fillColor);
            var fillRect = fill.rectTransform;
            fillRect.anchorMin = new Vector2(0, 0);
            fillRect.anchorMax = new Vector2(1, 1);
            fillRect.pivot = new Vector2(0, 0.5f);
            fillRect.offsetMin = new Vector2(4, 4);
            fillRect.offsetMax = new Vector2(-4, -4);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 1f;
            return new BarRefs { background = bg, fill = fill };
        }

        private static void BuildNarrativePanel(RectTransform parent)
        {
            var panelGo = new GameObject("NarrativePanel", typeof(RectTransform), typeof(CanvasGroup));
            panelGo.transform.SetParent(parent, false);
            var rect = (RectTransform)panelGo.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0, 130);
            rect.sizeDelta = new Vector2(1200, 180);

            var group = panelGo.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            var bg = CreateImage(rect, "Background", new Color(0.05f, 0.08f, 0.1f, 0.82f));
            StretchFill(bg.rectTransform);

            var border = CreateImage(rect, "BorderAccent", new Color(0.2f, 0.85f, 0.95f, 0.9f));
            var borderRect = border.rectTransform;
            borderRect.anchorMin = new Vector2(0, 1);
            borderRect.anchorMax = new Vector2(1, 1);
            borderRect.pivot = new Vector2(0.5f, 1);
            borderRect.anchoredPosition = Vector2.zero;
            borderRect.sizeDelta = new Vector2(0, 4);

            var speaker = CreateText(rect, "SpeakerLabel", "ARIA", 28, TextAlignmentOptions.TopLeft);
            speaker.color = new Color(0.45f, 0.95f, 1f, 1f);
            speaker.fontStyle = FontStyles.Bold;
            var speakerRect = speaker.rectTransform;
            speakerRect.anchorMin = new Vector2(0, 1);
            speakerRect.anchorMax = new Vector2(1, 1);
            speakerRect.pivot = new Vector2(0, 1);
            speakerRect.anchoredPosition = new Vector2(28, -18);
            speakerRect.sizeDelta = new Vector2(-56, 36);

            var content = CreateText(rect, "ContentText", string.Empty, 30, TextAlignmentOptions.TopLeft);
            content.color = new Color(0.8f, 1f, 0.85f, 1f);
            content.textWrappingMode = TextWrappingModes.Normal;
            var contentRect = content.rectTransform;
            contentRect.anchorMin = new Vector2(0, 0);
            contentRect.anchorMax = new Vector2(1, 1);
            contentRect.pivot = new Vector2(0, 1);
            contentRect.anchoredPosition = new Vector2(28, -60);
            contentRect.sizeDelta = new Vector2(-56, -76);
        }

        private static GameObject BuildModalPanel(
            RectTransform parent, string name, string title,
            string primaryLabel, HudButton.Action primaryAction,
            string secondaryLabel, HudButton.Action secondaryAction)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;

            // Dark overlay covering the whole screen.
            var overlay = CreateImage(rect, "Overlay", new Color(0, 0, 0, 0.65f));
            StretchFill(overlay.rectTransform);
            overlay.raycastTarget = true;

            // Centred title.
            var t = CreateText(rect, "Title", title, 110, TextAlignmentOptions.Center);
            AnchorCenter(t.rectTransform, new Vector2(0, 150), new Vector2(1000, 200));
            t.fontStyle = FontStyles.Bold;

            BuildMenuButton(rect, "PrimaryButton",   primaryLabel,   new Vector2(0, -10),  primaryAction);
            BuildMenuButton(rect, "SecondaryButton", secondaryLabel, new Vector2(0, -110), secondaryAction);

            return go;
        }

        private static void BuildMenuButton(RectTransform parent, string name, string label, Vector2 anchoredPosition, HudButton.Action action, bool interactable = true)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = new Vector2(360, 70);

            var img = go.GetComponent<Image>();
            img.color = new Color(0.15f, 0.18f, 0.25f, 0.95f);

            var btn = go.GetComponent<Button>();
            btn.interactable = interactable;
            var colors = btn.colors;
            colors.normalColor = new Color(0.15f, 0.18f, 0.25f, 1f);
            colors.highlightedColor = new Color(0.25f, 0.35f, 0.5f, 1f);
            colors.pressedColor = new Color(0.1f, 0.1f, 0.15f, 1f);
            colors.disabledColor = new Color(0.15f, 0.18f, 0.25f, 0.4f);
            btn.colors = colors;

            var labelGo = CreateText(rect, "Label", label, 38, TextAlignmentOptions.Center);
            StretchFill(labelGo.rectTransform);

            var hud = go.AddComponent<HudButton>();
            var so = new SerializedObject(hud);
            so.FindProperty("action").enumValueIndex = (int)action;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AnchorTopLeft(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void AnchorTopRight(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1, 1);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void AnchorBottomLeft(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 0);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void AnchorBottomRight(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1, 0);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void AnchorCenter(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void StretchFill(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void DestroyByName(string name)
        {
            var go = GameObject.Find(name);
            if (go != null) Object.DestroyImmediate(go);
        }
    }
}
#endif
