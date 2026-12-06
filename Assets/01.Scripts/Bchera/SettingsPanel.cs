using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Bchera
{
    public sealed class SettingsPanel : MonoBehaviour
    {
        [Header("패널 / 외형 (이미지는 각 Image에서 교체)")]
        [SerializeField] private GameObject panel;
        [SerializeField] private GameObject normalVisuals;
        [SerializeField] private GameObject destroyedVisuals;
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private bool openOnStart;
        [SerializeField] private bool allowEscape = true;
        [SerializeField] private bool isDestroyed;
        [SerializeField] private bool allowVolumeWhenDestroyed = true;

        [Header("음량 (0~1)")]
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Slider bgmSlider;
        [SerializeField] private TMP_Text masterValue;
        [SerializeField] private TMP_Text sfxValue;
        [SerializeField] private TMP_Text bgmValue;
        [SerializeField] private AudioMixer mixer;
        [SerializeField] private string masterParameter = "Master";
        [SerializeField] private string sfxParameter = "SFX";
        [SerializeField] private string bgmParameter = "BGM";
        [SerializeField] private bool rememberVolume = true;

        [Header("필요한 씬에서 입력 차단 / 복귀 연결")]
        public UnityEvent opened = new UnityEvent();
        public UnityEvent closed = new UnityEvent();

        private const string VolumeKey = "Bchera.Audio.";
        private GameObject previousSelection;
        private int openedFrame;
        private bool initialized;
        public bool IsOpen => panel != null && panel.activeSelf;
        public bool IsDestroyed => isDestroyed;

        private void Awake() => ApplyFont();

        private void OnEnable()
        {
            masterSlider.onValueChanged.AddListener(SetMasterVolume);
            sfxSlider.onValueChanged.AddListener(SetSfxVolume);
            bgmSlider.onValueChanged.AddListener(SetBgmVolume);
        }

        private void Start()
        {
            // AudioMixer는 Awake 대신 Start부터 변경한다.
            InitializeVolume();
            SetDestroyed(isDestroyed);
            if (openOnStart) ShowPanel();
        }

        private void Update()
        {
            if (allowEscape && !EndingUI.IsTransitioning && BcheraUI.EscapePressed
                && openedFrame != Time.frameCount) Toggle();
        }

        private void OnDisable()
        {
            masterSlider.onValueChanged.RemoveListener(SetMasterVolume);
            sfxSlider.onValueChanged.RemoveListener(SetSfxVolume);
            bgmSlider.onValueChanged.RemoveListener(SetBgmVolume);
            SaveVolume();
            if (IsOpen) Close();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) SaveVolume();
        }

        private void InitializeVolume()
        {
            if (initialized) return;
            initialized = true;
            masterSlider.SetValueWithoutNotify(ReadVolume("Master", masterSlider.value));
            sfxSlider.SetValueWithoutNotify(ReadVolume("SFX", sfxSlider.value));
            bgmSlider.SetValueWithoutNotify(ReadVolume("BGM", bgmSlider.value));
            SetMasterVolume(masterSlider.value);
            SetSfxVolume(sfxSlider.value);
            SetBgmVolume(bgmSlider.value);
        }

        private float ReadVolume(string channel, float fallback)
        {
            return Mathf.Clamp01(rememberVolume ? PlayerPrefs.GetFloat(VolumeKey + channel, fallback) : fallback);
        }

        public void Open()
        {
            if (EndingUI.IsTransitioning) return;
            ShowPanel();
        }

        private void ShowPanel()
        {
            if (IsOpen) return;
            InitializeVolume();
            previousSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            openedFrame = Time.frameCount;
            SetDestroyed(isDestroyed);
            panel.SetActive(true);
            opened.Invoke();
        }

        public void Close()
        {
            if (!IsOpen) return;
            SaveVolume();
            panel.SetActive(false);
            closed.Invoke();
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(previousSelection != null && previousSelection.activeInHierarchy
                    ? previousSelection : null);
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        public void SetDestroyed(bool destroyed)
        {
            isDestroyed = destroyed;
            if (normalVisuals != null) normalVisuals.SetActive(!destroyed);
            if (destroyedVisuals != null) destroyedVisuals.SetActive(destroyed);
            bool canAdjust = !destroyed || allowVolumeWhenDestroyed;
            masterSlider.interactable = sfxSlider.interactable = bgmSlider.interactable = canAdjust;
        }

        public void SetMasterVolume(float value) => ApplyVolume(masterParameter, value, masterValue);
        public void SetSfxVolume(float value) => ApplyVolume(sfxParameter, value, sfxValue);
        public void SetBgmVolume(float value) => ApplyVolume(bgmParameter, value, bgmValue);

        private void ApplyVolume(string parameter, float value, TMP_Text label)
        {
            value = Mathf.Clamp01(value);
            if (label != null) label.text = $"{Mathf.RoundToInt(value * 100)}%";
            if (mixer != null) mixer.SetFloat(parameter, value <= 0 ? -80f : 20f * Mathf.Log10(value));
        }

        public void SaveVolume()
        {
            if (!rememberVolume || !initialized) return;
            PlayerPrefs.SetFloat(VolumeKey + "Master", masterSlider.value);
            PlayerPrefs.SetFloat(VolumeKey + "SFX", sfxSlider.value);
            PlayerPrefs.SetFloat(VolumeKey + "BGM", bgmSlider.value);
            PlayerPrefs.Save();
        }

        [ContextMenu("공통 폰트 적용")]
        public void ApplyFont() => BcheraUI.ApplyFont(this, font);

        private void OnValidate()
        {
            ApplyFont();
        }
    }
}
