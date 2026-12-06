using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace Bchera.Editor
{
    // 에디터에서만 사용하는 최초 배치 도구. 런타임에는 저장된 Canvas / Prefab을 사용한다.
    public static class BcheraUIBuilder
    {
        public const string SceneFolder = "Assets/00.Scenes/Bchera/00.Scene/";
        public const string PrefabPath = "Assets/03.Prefabs/Bchera/SettingsPanel.prefab";
        private const string IntroScene = "Assets/00.Scenes/KTH/RPGScene.unity";
        private const string GameplayScene = "Assets/00.Scenes/DLJ/MainGameFlow.unity";
        private const string FirstBattleScene = "Assets/00.Scenes/DLJ/PlayerTest.unity";
        private static TMP_FontAsset Font => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/02.Sprites/DLJ/Dialogue/Galmuri11 SDF.asset");
        private static readonly Color Background = new Color(.08f, .09f, .12f);
        private static readonly Color Surface = new Color(.18f, .20f, .25f);
        private static readonly Color ButtonColor = new Color(.28f, .31f, .38f);

        [MenuItem("Bchera/Rebuild UI Scenes and Settings Prefab")]
        private static void RebuildFromMenu()
        {
            if (!EditorUtility.DisplayDialog("Bchera UI 재생성", "설정 프리팹과 Bchera의 세 씬을 기본 배치로 덮어씁니다. 계속할까요?", "재생성", "취소")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        public static void Build()
        {
            BuildSettingsPrefab();
            BuildTitle();
            BuildSettingsScene();
            BuildEnding();
            RegisterScenes();
            AssetDatabase.SaveAssets();
            Debug.Log("Bchera UI scenes and SettingsPanel prefab generated.");
        }

        private static void BuildSettingsPrefab()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RectTransform root = Rect("SettingsPanel", null);
            Full(root);
            Canvas canvas = root.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 100;
            root.gameObject.AddComponent<GraphicRaycaster>();
            SettingsPanel settings = root.gameObject.AddComponent<SettingsPanel>();
            RectTransform panel = Rect("Panel", root);
            Full(panel);
            Image dimmer = Image("Dimmer", panel, new Color(0, 0, 0, .7f));
            Full(dimmer.rectTransform);
            Image window = Image("Window", panel, Surface);
            Place(window.rectTransform, 0, 0, 760, 560);
            Image normal = Image("Normal Background", window.transform, Surface);
            Full(normal.rectTransform);
            normal.raycastTarget = false;
            Image damaged = Image("Destroyed Background", window.transform, new Color(.23f, .15f, .16f));
            Full(damaged.rectTransform);
            damaged.raycastTarget = false;
            // 별도 아트가 없는 파괴 외형. 추후 이 Image나 자식 오브젝트를 교체한다.
            for (int i = 0; i < 3; i++)
            {
                Image crack = Image("Crack Placeholder " + (i + 1), damaged.transform, new Color(.5f, .35f, .35f));
                Place(crack.rectTransform, 240 + i * 22, 180 - i * 45, 2, 70);
                crack.rectTransform.localRotation = Quaternion.Euler(0, 0, i % 2 == 0 ? 28 : -30);
                crack.raycastTarget = false;
            }
            TMP_Text heading = Text("Heading", window.transform, "설정", 40);
            Place(heading.rectTransform, 0, 200, 600, 60);
            Slider master = VolumeRow(window.transform, "Master", "마스터 사운드", 95, out TMP_Text masterValue);
            Slider sfx = VolumeRow(window.transform, "SFX", "효과음", 0, out TMP_Text sfxValue);
            Slider bgm = VolumeRow(window.transform, "BGM", "배경음", -95, out TMP_Text bgmValue);
            Button close = Button("Close", window.transform, "닫기 (ESC)", 0, -210, 280, 60);
            UnityEventTools.AddPersistentListener(close.onClick, settings.Close);
            Set(settings, "panel", panel.gameObject);
            Set(settings, "normalVisuals", normal.gameObject);
            Set(settings, "destroyedVisuals", damaged.gameObject);
            Set(settings, "font", Font);
            Set(settings, "masterSlider", master);
            Set(settings, "sfxSlider", sfx);
            Set(settings, "bgmSlider", bgm);
            Set(settings, "masterValue", masterValue);
            Set(settings, "sfxValue", sfxValue);
            Set(settings, "bgmValue", bgmValue);
            Set(settings, "mixer", AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/csiimnida/CSILib/SoundManager/AudioMixer.mixer"));
            damaged.gameObject.SetActive(false);
            panel.gameObject.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root.gameObject, PrefabPath);
            EditorSceneManager.CloseScene(scene, true);
        }

        private static void BuildTitle()
        {
            RectTransform canvas = NewScene();
            RectTransform menu = Rect("Menu", canvas);
            Full(menu);
            CanvasGroup group = menu.gameObject.AddComponent<CanvasGroup>();
            TMP_Text heading = Text("Game Title", menu, "게임 제목", 64);
            Place(heading.rectTransform, 0, 260, 1100, 120);
            Button newGame = Button("New Game", menu, "새로 하기", 0, 80);
            Button resume = Button("Continue", menu, "이어하기", 0, -20);
            Button settingsButton = Button("Settings", menu, "설정", 0, -120);
            Button quit = Button("Quit", menu, "나가기", 0, -220);
            SettingsPanel settings = SettingsInstance(canvas);
            TitleUI title = canvas.gameObject.AddComponent<TitleUI>();
            Set(title, "menu", group);
            Set(title, "settings", settings);
            Set(title, "continueButton", resume);
            Set(title, "font", Font);
            Set(title, "newGameScene", IntroScene);
            Set(title, "continueScene", GameplayScene);
            UnityEventTools.AddPersistentListener(newGame.onClick, title.NewGame);
            UnityEventTools.AddPersistentListener(resume.onClick, title.ContinueGame);
            UnityEventTools.AddPersistentListener(settingsButton.onClick, title.OpenSettings);
            UnityEventTools.AddPersistentListener(quit.onClick, title.QuitGame);
            resume.interactable = false;
            SaveScene("title");
        }

        private static void BuildSettingsScene()
        {
            RectTransform canvas = NewScene();
            SettingsPanel settings = SettingsInstance(canvas);
            Set(settings, "openOnStart", true);
            SaveScene("setting");
        }

        private static void BuildEnding()
        {
            RectTransform canvas = NewScene();
            RectTransform viewport = Rect("Credits Viewport", canvas);
            Full(viewport);
            viewport.offsetMin = new Vector2(160, 100);
            viewport.offsetMax = new Vector2(-160, -100);
            viewport.gameObject.AddComponent<RectMask2D>();
            TMP_Text credits = Text("Credits", viewport, "CREDITS\n\n제작\n제작진 이름\n\n기획\n담당자 이름\n\n프로그래밍\n담당자 이름\n\n아트 · 사운드\n담당자 이름\n\n함께해 주신 모든 분들", 36);
            credits.lineSpacing = 30;
            credits.rectTransform.anchorMin = new Vector2(0, 0);
            credits.rectTransform.anchorMax = new Vector2(1, 0);
            credits.rectTransform.pivot = new Vector2(.5f, 1);
            credits.rectTransform.sizeDelta = new Vector2(-80, 900);
            credits.rectTransform.anchoredPosition = Vector2.zero;
            TMP_Text thanks = Text("Thank You", canvas, "플레이 해주셔서 감사합니다", 48);
            Full(thanks.rectTransform);
            thanks.rectTransform.offsetMin = new Vector2(100, 100);
            thanks.rectTransform.offsetMax = new Vector2(-100, -100);
            thanks.gameObject.SetActive(false);

            RectTransform overlay = Canvas("Fade Overlay", 30000);
            Image black = Image("Black", overlay, Color.black);
            Full(black.rectTransform);
            CanvasGroup fade = overlay.gameObject.AddComponent<CanvasGroup>();
            fade.alpha = 0;
            fade.blocksRaycasts = false;
            var flow = new GameObject("Ending Flow").AddComponent<EndingUI>();
            Set(flow, "viewport", viewport);
            Set(flow, "credits", credits);
            Set(flow, "thankYou", thanks.gameObject);
            Set(flow, "fade", fade);
            Set(flow, "textRoot", canvas);
            Set(flow, "font", Font);
            SaveScene("ending");
        }

        private static RectTransform NewScene()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(0, 0, -10);
            camera.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
            camera.GetComponent<Camera>().backgroundColor = Background;
            RectTransform canvas = Canvas("Canvas", 0);
            Image background = Image("Background", canvas, Background);
            Full(background.rectTransform);
            background.raycastTarget = false;
            var events = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            events.AddComponent<InputSystemUIInputModule>();
#else
            events.AddComponent<StandaloneInputModule>();
#endif
            // 설정은 마우스로 조작. 다른 메뉴도 기본은 마우스 클릭이다.
            events.GetComponent<EventSystem>().sendNavigationEvents = false;
            return canvas;
        }

        private static RectTransform Canvas(string name, int sortingOrder)
        {
            RectTransform rect = Rect(name, null);
            Canvas canvas = rect.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            CanvasScaler scaler = rect.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            rect.gameObject.AddComponent<GraphicRaycaster>();
            return rect;
        }

        private static SettingsPanel SettingsInstance(Transform canvas)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), canvas);
            Full((RectTransform)instance.transform);
            return instance.GetComponent<SettingsPanel>();
        }

        private static Slider VolumeRow(Transform parent, string name, string label, float y, out TMP_Text value)
        {
            RectTransform row = Rect(name + " Row", parent);
            Place(row, 0, y, 650, 70);
            TMP_Text caption = Text("Label", row, label, 28);
            Place(caption.rectTransform, -210, 0, 230, 60);
            caption.alignment = TextAlignmentOptions.Left;
            value = Text("Value", row, "100%", 26);
            Place(value.rectTransform, 270, 0, 110, 60);
            RectTransform sliderRoot = Rect("Slider", row);
            Place(sliderRoot, 55, 0, 290, 45);
            Slider slider = sliderRoot.gameObject.AddComponent<Slider>();
            Image track = Image("Track", sliderRoot, new Color(.09f, .1f, .13f));
            Full(track.rectTransform);
            track.rectTransform.offsetMin = new Vector2(0, 15);
            track.rectTransform.offsetMax = new Vector2(0, -15);
            RectTransform fillArea = Rect("Fill Area", sliderRoot);
            Full(fillArea);
            fillArea.offsetMin = new Vector2(10, 15);
            fillArea.offsetMax = new Vector2(-10, -15);
            Image fill = Image("Fill", fillArea, new Color(.62f, .68f, .78f));
            Full(fill.rectTransform);
            RectTransform handleArea = Rect("Handle Area", sliderRoot);
            Full(handleArea);
            handleArea.offsetMin = new Vector2(10, 3.5f);
            handleArea.offsetMax = new Vector2(-10, -3.5f);
            Image handle = Image("Handle", handleArea, Color.white);
            handle.rectTransform.sizeDelta = new Vector2(22, 0);
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.minValue = 0;
            slider.maxValue = 1;
            slider.value = 1;
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            return slider;
        }

        private static Button Button(string name, Transform parent, string caption, float x, float y, float width = 400, float height = 76)
        {
            Image image = Image(name, parent, ButtonColor);
            Place(image.rectTransform, x, y, width, height);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1.2f, 1.2f, 1.2f);
            colors.pressedColor = new Color(.7f, .7f, .7f);
            colors.disabledColor = new Color(.5f, .5f, .5f, .55f);
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            TMP_Text text = Text("Label", image.transform, caption, 30);
            Full(text.rectTransform);
            return button;
        }

        private static TMP_Text Text(string name, Transform parent, string content, float size)
        {
            RectTransform rect = Rect(name, parent);
            TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = Font;
            text.text = content;
            text.fontSize = size;
            text.color = Color.white;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }

        private static Image Image(string name, Transform parent, Color color)
        {
            Image image = Rect(name, parent).gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.gameObject.layer = LayerMask.NameToLayer("UI");
            if (parent != null) rect.SetParent(parent, false);
            return rect;
        }

        private static void Full(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void Set(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Set(Object target, string field, string value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).stringValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Set(Object target, string field, bool value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).boolValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SaveScene(string name) => EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), SceneFolder + name + ".unity");

        private static void RegisterScenes()
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            string[] requiredScenes =
            {
                SceneFolder + "title.unity",
                SceneFolder + "setting.unity",
                SceneFolder + "ending.unity",
                FirstBattleScene,
                IntroScene,
                GameplayScene
            };
            foreach (string path in requiredScenes)
            {
                EditorBuildSettingsScene existing = scenes.FirstOrDefault(scene => scene.path == path);
                if (existing != null) existing.enabled = true;
                else scenes.Add(new EditorBuildSettingsScene(path, true));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
