using UnityEngine;

public static class SpriteAnimation
{
    internal static void ShowSprite(SpriteRenderer renderer, Animator animator, Sprite sprite)
    {
        if (animator != null) animator.enabled = false;
        if (renderer != null) renderer.sprite = sprite;
    }

    internal static bool PlayState(Animator animator, string stateName)
    {
        if (animator == null || !animator.gameObject.activeInHierarchy || animator.runtimeAnimatorController == null)
            return false;

        int hash = Animator.StringToHash(stateName);
        bool wasEnabled = animator.enabled;
        animator.enabled = true;
        if (!animator.HasState(0, hash))
        {
            animator.enabled = wasEnabled;
            return false;
        }
        animator.Play(hash, 0, 0f);
        animator.Update(0f);
        return true;
    }
}
