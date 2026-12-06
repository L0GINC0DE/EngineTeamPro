using TMPro;
using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Bchera
{
    public sealed class TitleUI : MonoBehaviour
    {
        [Header("Canvas UI")]
        [SerializeField] private CanvasGroup menu;
        [SerializeField] private SettingsPanel settings;
        [SerializeField] private Button continueButton;
        [SerializeField] private TMP_FontAsset font;

        [Header("게임 시작 연결")]
        [Tooltip("비워두면 아래 newGameRequested 이벤트만 호출합니다.")]
        [SerializeField] private string newGameScene;
        [Tooltip("비워두면 새 게임 씬을 사용합니다.")]
        [SerializeField] private string continueScene;
        [Tooltip("저장 시스템이 SetContinueAvailable(bool)로 갱신합니다.")]
        [SerializeField] private bool continueAvailable;
        public UnityEvent newGameRequested = new UnityEvent();
        public UnityEvent continueRequested = new UnityEvent();
        public static Func<bool> CheckContinueAvailable { private get; set; }
        public static Action<bool> SelectContinueMode { private get; set; }

        private bool startingGame;

        private void Awake()
        {
            ApplyFont();
            if (CheckContinueAvailable != null)
                continueAvailable = CheckContinueAvailable();
        }
        private void OnEnable()
        {
            if (settings != null)
            {
                settings.opened.AddListener(RefreshMenu);
                settings.closed.AddListener(RefreshMenu);
            }
            RefreshMenu();
        }

        private void OnDisable()
        {
            if (settings == null) return;
            settings.opened.RemoveListener(RefreshMenu);
            settings.closed.RemoveListener(RefreshMenu);
        }

        private void Update() => RefreshMenu();

        public void SetContinueAvailable(bool available)
        {
            continueAvailable = available;
            RefreshMenu();
        }

        private bool CanUseMenu => !startingGame && !EndingUI.IsTransitioning && (settings == null || !settings.IsOpen);

        private void RefreshMenu()
        {
            menu.interactable = menu.blocksRaycasts = CanUseMenu;
            continueButton.interactable = continueAvailable;
        }

        public void NewGame()
        {
            if (!CanUseMenu) return;
            SelectContinueMode?.Invoke(false);
            newGameRequested.Invoke();
            StartFlow(newGameScene);
        }

        private void StartFlow(string scene)
        {
            if (string.IsNullOrWhiteSpace(scene)) return;
            if (!BcheraUI.CanLoad(scene))
            {
                Debug.LogWarning($"씬을 Scene List에 등록해주세요: {scene}", this);
                return;
            }
            startingGame = true;
            RefreshMenu();
            BcheraUI.LoadScene(scene);
        }

        public void ContinueGame()
        {
            if (!CanUseMenu || !continueAvailable) return;
            SelectContinueMode?.Invoke(true);
            continueRequested.Invoke();
            StartFlow(string.IsNullOrWhiteSpace(continueScene) ? newGameScene : continueScene);
        }

        public void OpenSettings()
        {
            if (CanUseMenu && settings != null) settings.Open();
        }

        public void QuitGame()
        {
            if (!CanUseMenu) return;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#elif !UNITY_WEBGL
            Application.Quit();
#endif
        }

        [ContextMenu("공통 폰트 적용")]
        public void ApplyFont() => BcheraUI.ApplyFont(menu != null ? menu : this, font);
        private void OnValidate() => ApplyFont();
    }
}
