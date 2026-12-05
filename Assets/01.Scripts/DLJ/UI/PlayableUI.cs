using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public abstract class PlayableUI : MonoBehaviour
{
    private const float CooldownBrightness = .55f;

    public PlayableUISO UISo;
    public int Attack => UISo != null ? UISo.damage : 0;
    public int Defend => UISo != null ? UISo.defend : 0;
    public int Utility => UISo != null ? UISo.utility : 0;
    public bool IsOnCooldown { get; private set; }
    public bool IsDestroyed { get; private set; }
    public int DestructionStacks { get; private set; }
    public bool CanEquip => !IsDestroyed && !IsOnCooldown;

    [SerializeField] private Graphic additionalFocusGraphic;

    private static Sprite[] crackSprites;
    private Image crackOverlay;
    private CooldownLockView_DLJ cooldownOverlay;
    private readonly Dictionary<Graphic, Color> colorsBeforeCooldown = new();
    private int cooldownStartsOnTurn;
    private int cooldownUntilTurn;
    private bool showingCooldown;
    private bool hasShownCooldown;
    private bool originalCooldownInteractable;
    private PlayerUIFocusOutline_DLJ focusOutline;
    private PlayerUIFocusOutline_DLJ additionalFocusOutline;
    private CanvasGroup selectionGroup;
    private float? originalSelectionAlpha;
    private Navigation? originalNavigation;
    protected virtual Transform DestructionCrackSurface => transform;

    internal void QueueCooldown(int firstTurn, int turnCount)
    {
        cooldownStartsOnTurn = firstTurn;
        cooldownUntilTurn = firstTurn + turnCount;
        hasShownCooldown = false;
    }

    internal void RefreshCooldown(int playerTurn, bool playerCanAct, bool choosingEquipment)
    {
        IsOnCooldown = playerCanAct && playerTurn >= cooldownStartsOnTurn && playerTurn < cooldownUntilTurn;
        bool show = IsOnCooldown && choosingEquipment;
        if (show == showingCooldown) return;

        showingCooldown = show;
        if (TryGetComponent(out Selectable button))
        {
            if (show) originalCooldownInteractable = button.interactable;
            button.interactable = !show && originalCooldownInteractable;
        }

        if (show && cooldownOverlay == null && transform is RectTransform target)
            cooldownOverlay = CooldownLockView_DLJ.Create(target);

        if (cooldownOverlay != null)
        {
            cooldownOverlay.SetVisible(show, animate: !hasShownCooldown);
            hasShownCooldown |= show;
        }

        if (show)
        {
            DarkenCooldownGraphics(transform);
            Transform frame = DestructionCrackSurface;
            if (frame != null && !frame.IsChildOf(transform)) DarkenCooldownGraphics(frame);
        }
        else RestoreCooldownColors();
    }

    private void DarkenCooldownGraphics(Transform root)
    {
        foreach (Graphic graphic in root.GetComponentsInChildren<Graphic>(true))
        {
            if (cooldownOverlay != null && graphic.transform.IsChildOf(cooldownOverlay.transform)) continue;

            Color original = graphic.color;
            if (colorsBeforeCooldown.TryAdd(graphic, original))
                graphic.color = new Color(original.r * CooldownBrightness, original.g * CooldownBrightness,
                    original.b * CooldownBrightness, original.a);
        }
    }

    private void RestoreCooldownColors()
    {
        foreach (var entry in colorsBeforeCooldown)
            if (entry.Key != null) entry.Key.color = entry.Value;
        colorsBeforeCooldown.Clear();
    }

    internal void SetFocusOutline(Color? color, Material material = null)
    {
        var graphic = GetComponent<Selectable>()?.targetGraphic ?? GetComponent<Graphic>();
        UpdateFocusOutline(ref focusOutline, graphic, color, material);
        UpdateFocusOutline(ref additionalFocusOutline, additionalFocusGraphic, color, material);
    }

    private static void UpdateFocusOutline(ref PlayerUIFocusOutline_DLJ outline, Graphic graphic, Color? color, Material material)
    {
        if (!color.HasValue)
        {
            if (outline != null) outline.enabled = false;
            return;
        }

        if (outline == null)
        {
            if (graphic == null) return;
            outline = graphic.gameObject.AddComponent<PlayerUIFocusOutline_DLJ>();
            outline.effectDistance = new Vector2(3f, 3f);
        }

        outline.Show(color.Value, material);
    }

    internal void SetNavigationLocked(bool locked)
    {
        if (!TryGetComponent(out Selectable selectable)) return;
        if (locked)
        {
            originalNavigation ??= selectable.navigation;
            selectable.navigation = new Navigation { mode = Navigation.Mode.None };
        }
        else if (originalNavigation.HasValue)
        {
            selectable.navigation = originalNavigation.Value;
            originalNavigation = null;
        }
    }

    internal void SetSelectionOpacity(float opacity)
    {
        if (opacity >= 1f && !originalSelectionAlpha.HasValue) return;

        if (selectionGroup == null && !TryGetComponent(out selectionGroup))
            selectionGroup = gameObject.AddComponent<CanvasGroup>();

        originalSelectionAlpha ??= selectionGroup.alpha;
        selectionGroup.alpha = originalSelectionAlpha.Value * opacity;
        if (opacity >= 1f) originalSelectionAlpha = null;
    }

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
        RestoreCooldownColors();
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
