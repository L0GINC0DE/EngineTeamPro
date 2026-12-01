using System;
using UnityEngine;
using UnityEngine.UI;

public abstract class PlayableUI : MonoBehaviour
{
    public PlayableUISO UISo;
    public int Attack => UISo != null ? UISo.damage : 0;
    public int Defend => UISo != null ? UISo.defend : 0;
    public int Utility => UISo != null ? UISo.utility : 0;
    public bool IsOnCooldown { get; set; }
    public bool IsDestroyed { get; private set; }
    public int DestructionStacks { get; private set; }
    public bool CanEquip => !IsDestroyed && !IsOnCooldown;

    private static Sprite[] crackSprites;
    private Image crackOverlay;
    protected virtual Transform DestructionCrackSurface => transform;

    internal void SetDestructionStacks(int count)
    {
        DestructionStacks = count;
        if (count == 0)
        {
            if (crackOverlay != null) crackOverlay.enabled = false;
            return;
        }

        if (crackSprites == null)
        {
            crackSprites = Resources.LoadAll<Sprite>("DestructionCracks_DLJ");
            Array.Sort(crackSprites, (a, b) => string.CompareOrdinal(a.name, b.name));
        }
        if (crackSprites.Length == 0) return;

        if (crackOverlay == null)
        {
            var overlay = new GameObject("Destruction Crack", typeof(RectTransform), typeof(Image));
            overlay.layer = gameObject.layer;
            crackOverlay = overlay.GetComponent<Image>();
            crackOverlay.raycastTarget = false;
        }
        FitDestructionCrack();
        crackOverlay.sprite = crackSprites[Mathf.Min(count, crackSprites.Length) - 1];
        crackOverlay.color = new Color(1f, 1f, 1f, 1f - 1f / (count + 2f));
        crackOverlay.enabled = true;
    }

    protected void FitDestructionCrack()
    {
        if (crackOverlay == null) return;

        RectTransform rect = crackOverlay.rectTransform;
        Transform surface = DestructionCrackSurface;
        if (rect.parent == surface) return;

        rect.SetParent(surface, false);
        if (surface != transform) rect.SetAsFirstSibling();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private void OnDestroy()
    {
        if (crackOverlay != null && !crackOverlay.transform.IsChildOf(transform))
            Destroy(crackOverlay.gameObject);
    }

    public virtual void SetDestroyed(bool destroyed)
    {
        IsDestroyed = destroyed;
    }

    public virtual void Select()
    {
        if (CanEquip) PlayerUIManager.Instance?.SelectPlayableUI(this);
    }
}
