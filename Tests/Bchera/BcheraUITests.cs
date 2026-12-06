using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Bchera;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public class BcheraUITests
{
    private const string Scenes = "Assets/00.Scenes/Bchera/00.Scene/";
    private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic;
    private readonly Dictionary<string, float?> savedVolumes = new();
    private readonly List<Object> temporary = new();
    private Keyboard keyboard;
    private readonly InputTestFixture input = new InputTestFixture();

    private static T Get<T>(object target, string field) => (T)target.GetType().GetField(field, Fields).GetValue(target);
    private static void Set(object target, string field, object value) => target.GetType().GetField(field, Fields).SetValue(target, value);
    private static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>();

    [SetUp]
    public void SetUp()
    {
        input.Setup();
        foreach (string channel in new[] { "Master", "SFX", "BGM" })
        {
            string key = "Bchera.Audio." + channel;
            savedVolumes[key] = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetFloat(key) : (float?)null;
            PlayerPrefs.DeleteKey(key);
        }
        keyboard = InputSystem.AddDevice<Keyboard>();
        Time.timeScale = 1;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        Time.timeScale = 1;
        foreach (EndingUI ending in Object.FindObjectsByType<EndingUI>(FindObjectsSortMode.None)) Object.Destroy(ending.gameObject);
        foreach (CanvasGroup group in Object.FindObjectsByType<CanvasGroup>(FindObjectsSortMode.None))
            if (group.name == "Fade Overlay") Object.Destroy(group.gameObject);
        yield return null;
        Scene old = SceneManager.GetActiveScene();
        SceneManager.SetActiveScene(SceneManager.CreateScene("Bchera Test Cleanup"));
        if (old.IsValid() && old.isLoaded) yield return SceneManager.UnloadSceneAsync(old);
        foreach (Object item in temporary) if (item != null) Object.Destroy(item);
        temporary.Clear();
        yield return null;
        InputSystem.RemoveDevice(keyboard);
        input.TearDown();
        foreach (var pair in savedVolumes)
        {
            if (pair.Value.HasValue) PlayerPrefs.SetFloat(pair.Key, pair.Value.Value);
            else PlayerPrefs.DeleteKey(pair.Key);
        }
        PlayerPrefs.Save();
        savedVolumes.Clear();
    }

    private static IEnumerator Load(string name)
    {
        yield return SceneManager.LoadSceneAsync(Scenes + name + ".unity");
        yield return null;
    }

    private void PressKeys(params Key[] keys)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
    }

    [UnityTest]
    public IEnumerator TitleUsesRealCanvasButtonsAndReusableModal()
    {
        yield return Load("title");
        yield return new WaitUntil(() => !EndingUI.IsTransitioning, System.TimeSpan.FromSeconds(5),
            () => Assert.Fail("The title fade never finished."));
        TitleUI title = Find<TitleUI>();
        const string introScene = "Assets/00.Scenes/KTH/RPGScene.unity";
        const string continueScene = "Assets/00.Scenes/DLJ/MainGameFlow.unity";
        Assert.That(Get<string>(title, "newGameScene"), Is.EqualTo(introScene));
        Assert.That(Get<string>(title, "continueScene"), Is.EqualTo(continueScene));
        Assert.That(Application.CanStreamedLevelBeLoaded(introScene), Is.True);
        Assert.That(Application.CanStreamedLevelBeLoaded(continueScene), Is.True);
        CanvasGroup menu = Get<CanvasGroup>(title, "menu");
        Assert.That(menu.GetComponentsInChildren<Button>(true).Length, Is.EqualTo(4));
        SettingsPanel settings = Find<SettingsPanel>();
        Assert.That(settings.IsOpen, Is.False);
        Assert.That(Get<Button>(title, "continueButton").interactable, Is.False);
        menu.transform.Find("Settings").GetComponent<Button>().onClick.Invoke();
        Assert.That(settings.IsOpen, Is.True);
        Assert.That(menu.interactable, Is.False);
        int starts = 0;
        title.newGameRequested.AddListener(() => starts++);
        Set(title, "newGameScene", "");
        Set(title, "continueScene", "");
        title.NewGame();
        Assert.That(starts, Is.Zero, "Settings must block the title behind it.");
        settings.transform.Find("Panel/Window/Close").GetComponent<Button>().onClick.Invoke();
        Assert.That(settings.IsOpen, Is.False);
        Assert.That(menu.interactable, Is.True);
        title.NewGame();
        Assert.That(starts, Is.EqualTo(1));
        int loads = 0;
        title.continueRequested.AddListener(() => loads++);
        title.ContinueGame();
        Assert.That(loads, Is.Zero);
        title.SetContinueAvailable(true);
        title.ContinueGame();
        Assert.That(loads, Is.EqualTo(1));
    }

    [UnityTest]
    public IEnumerator StandaloneSettingsUsesEscapeAndRestoresItsState()
    {
        yield return Load("setting");
        SettingsPanel panel = Find<SettingsPanel>();
        Assert.That(panel.IsOpen, Is.True);
        yield return null;
        PressKeys(Key.Escape);
        yield return null;
        Assert.That(panel.IsOpen, Is.False);
        PressKeys();
        yield return null;
        PressKeys(Key.Escape);
        yield return null;
        Assert.That(panel.IsOpen, Is.True);
        PressKeys();
    }

    [UnityTest]
    public IEnumerator MouseClicksOpenSettingsAndChangeItsSlider()
    {
        yield return Load("title");
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        yield return null;
        TitleUI title = Find<TitleUI>();
        RectTransform button = (RectTransform)Get<CanvasGroup>(title, "menu").transform.Find("Settings");
        Vector2 point = RectTransformUtility.WorldToScreenPoint(null, button.position);
        InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
        yield return null;
        InputSystem.QueueStateEvent(mouse, new MouseState { position = point }.WithButton(MouseButton.Left));
        yield return null;
        InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
        yield return null;
        SettingsPanel settings = Find<SettingsPanel>();
        Assert.That(settings.IsOpen, Is.True, "Button must be clickable through the actual EventSystem.");
        Slider slider = Get<Slider>(settings, "masterSlider");
        point = RectTransformUtility.WorldToScreenPoint(null, slider.transform.position);
        InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
        yield return null;
        InputSystem.QueueStateEvent(mouse, new MouseState { position = point }.WithButton(MouseButton.Left));
        yield return null;
        InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
        yield return null;
        Assert.That(slider.value, Is.EqualTo(.5f).Within(.03f));
        InputSystem.RemoveDevice(mouse);
    }

    [UnityTest]
    public IEnumerator PrefabWorksInAnotherCanvasAndControlsTheActualMixer()
    {
        yield return Load("title");
        Object.Destroy(Find<SettingsPanel>().gameObject);
        yield return null;
        var canvas = new GameObject("Another Canvas", typeof(RectTransform), typeof(Canvas));
        temporary.Add(canvas);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/03.Prefabs/Bchera/SettingsPanel.prefab");
        GameObject instance = Object.Instantiate(prefab, canvas.transform);
        SettingsPanel panel = instance.GetComponent<SettingsPanel>();
        yield return null;
        RectTransform panelRect = (RectTransform)panel.transform;
        Assert.That(panelRect.anchorMin, Is.EqualTo(Vector2.zero));
        Assert.That(panelRect.anchorMax, Is.EqualTo(Vector2.one), "A dragged panel must stretch to the host Canvas.");
        panel.Open();
        Assert.That(panel.IsOpen, Is.True);
        Get<Slider>(panel, "masterSlider").value = .5f;
        Get<Slider>(panel, "sfxSlider").value = .25f;
        Get<Slider>(panel, "bgmSlider").value = 0;
        AudioMixer mixer = Get<AudioMixer>(panel, "mixer");
        Assert.That(mixer.GetFloat("Master", out float master), Is.True);
        mixer.GetFloat("SFX", out float sfx);
        mixer.GetFloat("BGM", out float bgm);
        Assert.That(master, Is.EqualTo(-6.0206f).Within(.01));
        Assert.That(sfx, Is.EqualTo(-12.0412f).Within(.01));
        Assert.That(bgm, Is.EqualTo(-80).Within(.01));
        Assert.That(Get<TMP_Text>(panel, "bgmValue").text, Is.EqualTo("0%"));
        panel.Close();
        Assert.That(PlayerPrefs.GetFloat("Bchera.Audio.SFX"), Is.EqualTo(.25f));
        Object.Destroy(instance);
        yield return null;
        instance = Object.Instantiate(prefab, canvas.transform);
        yield return null;
        Assert.That(Get<Slider>(instance.GetComponent<SettingsPanel>(), "sfxSlider").value, Is.EqualTo(.25f));
    }

    [UnityTest]
    public IEnumerator DestroyedSettingsCanStillOpenAndVolumePolicyIsEditable()
    {
        yield return Load("title");
        SettingsPanel panel = Find<SettingsPanel>();
        panel.SetDestroyed(true);
        panel.Open();
        Assert.That(panel.IsOpen, Is.True);
        Assert.That(Get<GameObject>(panel, "normalVisuals").activeSelf, Is.False);
        Assert.That(Get<GameObject>(panel, "destroyedVisuals").activeSelf, Is.True);
        Assert.That(Get<Slider>(panel, "masterSlider").interactable, Is.True);
        Set(panel, "allowVolumeWhenDestroyed", false);
        panel.SetDestroyed(true);
        Assert.That(Get<Slider>(panel, "masterSlider").interactable, Is.False);
        panel.Close();
        panel.Open();
        Assert.That(panel.IsOpen, Is.True);
        panel.SetDestroyed(false);
        Assert.That(Get<Slider>(panel, "masterSlider").interactable, Is.True);
    }

    [UnityTest]
    public IEnumerator OneFontSlotChangesTheWholeScreenAndNullKeepsIndividualFonts()
    {
        yield return Load("title");
        TitleUI title = Find<TitleUI>();
        TMP_FontAsset original = Get<TMP_FontAsset>(title, "font");
        TMP_FontAsset replacement = TMP_FontAsset.CreateFontAsset(original.sourceFontFile);
        temporary.Add(replacement);
        Set(title, "font", replacement);
        title.ApplyFont();
        foreach (TMP_Text text in Get<CanvasGroup>(title, "menu").GetComponentsInChildren<TMP_Text>(true))
            Assert.That(text.font, Is.SameAs(replacement));
        SettingsPanel settings = Find<SettingsPanel>();
        Assert.That(Get<TMP_Text>(settings, "masterValue").font, Is.SameAs(original), "Reusable settings owns its own font.");
        Set(title, "font", null);
        title.ApplyFont();
        Assert.That(Get<CanvasGroup>(title, "menu").GetComponentInChildren<TMP_Text>().font, Is.SameAs(replacement));
        Set(settings, "font", replacement);
        settings.ApplyFont();
        Assert.That(settings.GetComponentsInChildren<TMP_Text>(true).All(text => text.font == replacement), Is.True);
    }

    [UnityTest]
    public IEnumerator SpaceAcceleratesCreditsWithoutSkippingThem()
    {
        yield return Load("ending");
        EndingUI ending = Find<EndingUI>();
        TMP_Text credits = Get<TMP_Text>(ending, "credits");
        // 같은 프레임의 실제 진행 루틴을 두 번 진행해 에디터 프레임 지연을 배제한다.
        ending.StopAllCoroutines();
        var routine = (IEnumerator)typeof(EndingUI).GetMethod("PlayEnding", Fields).Invoke(ending, null);
        routine.MoveNext();
        float normalDistance = credits.rectTransform.anchoredPosition.y;
        float start = normalDistance;
        PressKeys(Key.Space);
        InputSystem.Update();
        Assert.That(keyboard.spaceKey.isPressed, Is.True);
        routine.MoveNext();
        float fastDistance = credits.rectTransform.anchoredPosition.y - start;
        Assert.That(fastDistance / normalDistance, Is.EqualTo(3f).Within(.01));
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("ending"));
        Assert.That(Get<GameObject>(ending, "thankYou").activeSelf, Is.False);
        PressKeys();
        InputSystem.Update();
        start = credits.rectTransform.anchoredPosition.y;
        routine.MoveNext();
        Assert.That(credits.rectTransform.anchoredPosition.y - start, Is.EqualTo(normalDistance).Within(.01));
    }

    [UnityTest]
    public IEnumerator EndingRunsOnceAtTimeScaleZeroAndReturnsToExistingTitle()
    {
        yield return Load("ending");
        EndingUI ending = Find<EndingUI>();
        Set(ending, "scrollSpeed", 100000f);
        Set(ending, "thankYouSeconds", .04f);
        Set(ending, "fadeSeconds", .08f);
        Time.timeScale = 0;
        ending.BeginEnding();
        ending.BeginEnding();
        Assert.That(Object.FindObjectsByType<EndingUI>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
        float deadline = Time.realtimeSinceStartup + 10;
        bool sawThanks = false;
        bool sawFade = false;
        while (EndingUI.IsTransitioning && Time.realtimeSinceStartup < deadline)
        {
            if (ending != null)
            {
                sawThanks |= Get<GameObject>(ending, "thankYou") != null && Get<GameObject>(ending, "thankYou").activeInHierarchy;
                sawFade |= Get<CanvasGroup>(ending, "fade").alpha > 0;
            }
            TitleUI title = Find<TitleUI>();
            if (title != null)
            {
                title.NewGame();
                Assert.That(Get<CanvasGroup>(title, "menu").interactable, Is.False);
            }
            yield return null;
        }
        Assert.That(EndingUI.IsTransitioning, Is.False);
        Assert.That(sawThanks && sawFade, Is.True);
        Assert.That(SceneManager.GetActiveScene().path, Is.EqualTo(Scenes + "title.unity"));
        yield return null;
        Assert.That(Find<EndingUI>(), Is.Null);
        Assert.That(GameObject.Find("Fade Overlay"), Is.Null);
        Assert.That(Get<CanvasGroup>(Find<TitleUI>(), "menu").interactable, Is.True);
        Assert.That(Find<SettingsPanel>().IsOpen, Is.False);
    }

    [UnityTest]
    public IEnumerator CanvasScreensCanBeRenderedForVisualReview()
    {
        yield return Load("title");
        yield return Capture("title");
        SettingsPanel settings = Find<SettingsPanel>();
        settings.Open();
        yield return Capture("settings");
        settings.SetDestroyed(true);
        yield return Capture("settings-destroyed");
        settings.Close();
        yield return Load("ending");
        EndingUI ending = Find<EndingUI>();
        ending.StopAllCoroutines();
        RectTransform viewport = Get<RectTransform>(ending, "viewport");
        RectTransform credits = Get<TMP_Text>(ending, "credits").rectTransform;
        credits.anchoredPosition = Vector2.up * ((viewport.rect.height + credits.rect.height) * .5f);
        yield return Capture("credits");
        viewport.gameObject.SetActive(false);
        Get<GameObject>(ending, "thankYou").SetActive(true);
        yield return Capture("thank-you");
    }

    private static IEnumerator Capture(string name)
    {
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../previews"));
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, name + ".png");
        Camera camera = Camera.main;
        RenderTexture target = RenderTexture.GetTemporary(1280, 720, 24);
        camera.targetTexture = target;
        Canvas[] roots = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(canvas => canvas.isRootCanvas).ToArray();
        foreach (Canvas canvas in roots)
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1;
        }
        yield return null;
        Canvas.ForceUpdateCanvases();
        RenderPipeline.SubmitRenderRequest(camera, new RenderPipeline.StandardRequest { destination = target });
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = target;
        var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
        image.Apply();
        File.WriteAllBytes(path, image.EncodeToPNG());
        Object.Destroy(image);
        RenderTexture.active = previous;
        camera.targetTexture = null;
        foreach (Canvas canvas in roots) canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        RenderTexture.ReleaseTemporary(target);
        Assert.That(File.Exists(path), Is.True, "Expected a rendered Canvas screenshot: " + path);
    }
}
