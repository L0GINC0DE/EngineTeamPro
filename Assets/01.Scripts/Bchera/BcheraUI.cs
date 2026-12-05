using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Bchera
{
    internal static class BcheraUI
    {
        public static bool EscapePressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.Escape);
#endif
            }
        }

        public static bool SpaceHeld
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Keyboard.current != null && Keyboard.current.spaceKey.isPressed;
#else
                return Input.GetKey(KeyCode.Space);
#endif
            }
        }

        public static void ApplyFont(Component root, TMP_FontAsset font)
        {
            if (font == null) return;
            foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
                text.font = font;
        }

        public static bool CanLoad(string scene)
        {
            return !string.IsNullOrWhiteSpace(scene) && Application.CanStreamedLevelBeLoaded(scene);
        }

        public static void LoadScene(string scene)
        {
            if (CanLoad(scene)) SceneManager.LoadScene(scene);
            else Debug.LogWarning($"씬을 Build Profiles의 Scene List에 등록해주세요: {scene}");
        }
    }
}
