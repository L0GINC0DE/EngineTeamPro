using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.U2D.Animation;

public class PlayerAppearance : MonoBehaviour
{
    private const int FocusPadding = 4;
    private const int ConfirmPulsePadding = 9;
    private const float ConfirmPulseDuration = .34f;
    private static readonly int OutlineThickness = Shader.PropertyToID("_OutlineThickness");
    private static readonly int PulseProgress = Shader.PropertyToID("_Progress");
    private static readonly int PulsePixelUVSize = Shader.PropertyToID("_PixelUVSize");
    private static readonly int TargetOutlineColor = Shader.PropertyToID("_TargetOutlineColor");

    [SerializeField] private SpriteRenderer bodyRenderer;
    [SerializeField] private PlayerWeaponAnimation weapon;

    [SerializeField] private Vector2 attackOffset;
    [SerializeField] private Vector2 defendOffset;
    [SerializeField] private Vector2 actOffset;
    [SerializeField] private Vector2 healOffset;
    [SerializeField] private Vector2 healthbarOffset;
    [SerializeField] private Vector2 settingOffset;
    [SerializeField] private Vector2 textbarOffset;

    private Animator bodyAnimator;
    private float? originalBodyAlpha;
    private float bodySelectionOpacity = 1f;
    private float bodyRevealOpacity = 1f;
    private Tween bodyReveal;
    private UIType? selectedBody;
    private UIType? focusedBody;
    private UIType? focusedWeapon;
    private SpriteRenderer focusRenderer;
    private SpriteRenderer focusAnimationSource;
    private Animator focusAnimator;
    private SpriteRenderer weaponFocusSource;
    private SpriteRenderer weaponFocusRenderer;
    private bool weaponWasHidden;
    private readonly Dictionary<(Sprite source, int padding, bool isolateFrame), Sprite> paddedSprites = new();
    private SpriteRenderer bodyPulse;
    private SpriteRenderer weaponPulse;
    private Material pulseMaterial;
    private SpriteRenderer actionOutline;
    private MaterialPropertyBlock actionOutlineProperties;
    private string capeState;
    public PlayerWeaponAnimation Weapon => weapon;
    internal SpriteRenderer BodyRenderer => bodyRenderer;
    internal SpriteRenderer ActionOutlineRenderer => actionOutline;
    internal SpriteRenderer FocusedBodyRenderer => focusRenderer != null && focusRenderer.enabled ? focusRenderer : null;
    internal SpriteRenderer FocusedWeaponRenderer => weaponFocusRenderer != null && weaponFocusRenderer.enabled
        ? weaponFocusRenderer : weaponFocusSource;
    internal bool IsCapePlaying => capeState != null;
    private bool BodyIsVisible => (bodyRenderer != null && bodyRenderer.sprite != null) || FocusedBodyRenderer != null;

    private void Awake()
    {
        if (bodyRenderer == null) bodyRenderer = GetComponent<SpriteRenderer>();
        bodyAnimator = bodyRenderer.GetComponent<Animator>();
    }

    public void ShowBody(UIType type)
    {
        Sprite sprite = GetBodySprite(type);
        if (sprite == null) return;
        bool wasVisible = BodyIsVisible;
        selectedBody = type;
        if (capeState == null && !SpriteAnimation.PlayState(bodyAnimator, BodyState(type)))
            SpriteAnimation.ShowSprite(bodyRenderer, bodyAnimator, sprite);
        if (!wasVisible && isActiveAndEnabled) FadeInBody();
    }

    private Sprite GetBodySprite(UIType type) => GetComponent<SpriteLibrary>()?.GetSprite("Body", type.ToString());
    private static string BodyState(UIType type) => "Base Layer." + type;

    internal void ShowFocusedBody(UIType? type, Material material)
    {
        if (material == null || bodyRenderer == null || !isActiveAndEnabled || IsCapePlaying) type = null;
        if (focusedBody == type) return;
        bool wasVisible = BodyIsVisible;
        focusedBody = type;

        if (focusRenderer != null)
        {
            focusAnimator.enabled = false;
            focusRenderer.enabled = false;
            focusRenderer.sprite = null;
        }
        if (!type.HasValue) return;

        Sprite source = GetBodySprite(type.Value);
        if (source == null) return;
        if (focusRenderer == null) CreateFocusPreview();

        ConfigureOverlayRenderer(focusRenderer, bodyRenderer, material);
        SpriteAnimation.ShowSprite(focusAnimationSource, focusAnimator, source);
        SpriteAnimation.PlayState(focusAnimator, BodyState(type.Value));
        SyncFocusFrame(focusRenderer, focusAnimationSource.sprite);
        if (!wasVisible) FadeInBody();
        else SetBodyRevealOpacity(bodyRevealOpacity);
        focusRenderer.enabled = true;
    }

    private void CreateFocusPreview()
    {
        focusRenderer = CreateFocusRenderer(bodyRenderer, "Player Focus Preview (DLJ)");

        // The animator writes raw frames here while the visible renderer adds transparent padding.
        var animationSource = new GameObject("Focus Animation Source (DLJ)", typeof(SpriteRenderer), typeof(Animator));
        animationSource.layer = focusRenderer.gameObject.layer;
        animationSource.transform.SetParent(focusRenderer.transform, false);
        focusAnimationSource = animationSource.GetComponent<SpriteRenderer>();
        focusAnimationSource.forceRenderingOff = true;
        focusAnimator = animationSource.GetComponent<Animator>();
        focusAnimator.enabled = false;
        focusAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        if (bodyAnimator != null)
        {
            focusAnimator.runtimeAnimatorController = bodyAnimator.runtimeAnimatorController;
            focusAnimator.updateMode = bodyAnimator.updateMode;
            focusAnimator.speed = bodyAnimator.speed;
        }
    }

    private static SpriteRenderer CreateFocusRenderer(SpriteRenderer source, string name)
    {
        var renderer = CreateOverlayRenderer(source, name);
        var properties = new MaterialPropertyBlock();
        properties.SetFloat(OutlineThickness, 1f);
        renderer.SetPropertyBlock(properties);
        return renderer;
    }

    private static SpriteRenderer CreateOverlayRenderer(SpriteRenderer source, string name)
    {
        var overlay = new GameObject(name, typeof(SpriteRenderer));
        overlay.layer = source.gameObject.layer;
        overlay.transform.SetParent(source.transform, false);
        return overlay.GetComponent<SpriteRenderer>();
    }

    private static void ConfigureOverlayRenderer(SpriteRenderer renderer, SpriteRenderer source, Material material)
    {
        renderer.sharedMaterial = material;
        renderer.sortingLayerID = source.sortingLayerID;
        renderer.sortingOrder = source.sortingOrder;
        renderer.flipX = source.flipX;
        renderer.flipY = source.flipY;
        renderer.maskInteraction = source.maskInteraction;
        renderer.spriteSortPoint = source.spriteSortPoint;
    }

    private void SyncFocusFrame(SpriteRenderer renderer, Sprite source, bool isolateFrame = false)
    {
        Sprite sprite = source != null && !source.packed ? GetPaddedFrame(source, FocusPadding, isolateFrame) : source;
        if (renderer.sprite != sprite) renderer.sprite = sprite;
    }

    private Sprite GetPaddedFrame(Sprite source, int padding, bool isolateFrame)
    {
        var key = (source, padding, isolateFrame);
        if (paddedSprites.TryGetValue(key, out Sprite sprite)) return sprite;

        Rect rect = source.rect;
        Texture2D texture = source.texture;
        Rect padded;
        Vector2 pivot;
        if (isolateFrame)
        {
            texture = CreatePaddedTexture(texture, rect, padding);
            padded = new Rect(0f, 0f, texture.width, texture.height);
            pivot = source.pivot + Vector2.one * padding;
        }
        else
        {
            padded = Rect.MinMaxRect(Mathf.Max(0f, rect.xMin - padding),
                Mathf.Max(0f, rect.yMin - padding), Mathf.Min(texture.width, rect.xMax + padding),
                Mathf.Min(texture.height, rect.yMax + padding));
            pivot = rect.position + source.pivot - padded.position;
        }
        sprite = Sprite.Create(texture, padded, new Vector2(pivot.x / padded.width, pivot.y / padded.height),
            source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        paddedSprites.Add(key, sprite);
        return sprite;
    }

    private static Texture2D CreatePaddedTexture(Texture2D source, Rect rect, int padding)
    {
        int x = Mathf.RoundToInt(rect.x);
        int y = Mathf.RoundToInt(rect.y);
        int width = Mathf.RoundToInt(rect.width);
        int height = Mathf.RoundToInt(rect.height);
        bool linear = !GraphicsFormatUtility.IsSRGBFormat(source.graphicsFormat);
        var padded = new Texture2D(width + 2 * padding, height + 2 * padding, TextureFormat.RGBA32, false, linear)
        {
            filterMode = source.filterMode,
            wrapMode = TextureWrapMode.Clamp
        };
        padded.SetPixels32(new Color32[padded.width * padded.height]);

        if (source.isReadable)
        {
            padded.SetPixels(padding, padding, width, height, source.GetPixels(x, y, width, height));
            padded.Apply(false);
        }
        else if (source.graphicsFormat == padded.graphicsFormat && source.mipmapCount == 1 &&
                 (SystemInfo.copyTextureSupport & CopyTextureSupport.Basic) != 0)
        {
            padded.Apply(false, true);
            Graphics.CopyTexture(source, 0, 0, x, y, width, height, padded, 0, 0, padding, padding);
        }
        else
        {
            var descriptor = new RenderTextureDescriptor(width, height, padded.graphicsFormat, 0);
            var cropped = RenderTexture.GetTemporary(descriptor);
            var previousTarget = RenderTexture.active;
            bool previousSrgbWrite = GL.sRGBWrite;
            try
            {
                GL.sRGBWrite = !linear && QualitySettings.activeColorSpace == ColorSpace.Linear;
                Graphics.Blit(source, cropped, new Vector2(rect.width / source.width, rect.height / source.height),
                    new Vector2(rect.x / source.width, rect.y / source.height));
                RenderTexture.active = cropped;
                padded.ReadPixels(new Rect(0f, 0f, width, height), padding, padding, false);
                padded.Apply(false, true);
            }
            finally
            {
                GL.sRGBWrite = previousSrgbWrite;
                RenderTexture.active = previousTarget;
                RenderTexture.ReleaseTemporary(cropped);
            }
        }

        return padded;
    }

    internal void PlayBodyConfirmPulse() =>
        PlayConfirmPulse(bodyRenderer, ref bodyPulse, "Body Confirm Pulse (DLJ)");

    internal void PlayWeaponConfirmPulse()
    {
        if (weapon != null && weapon.TryGetComponent(out SpriteRenderer renderer))
            PlayConfirmPulse(renderer, ref weaponPulse, "Weapon Confirm Pulse (DLJ)");
    }

    private void PlayConfirmPulse(SpriteRenderer source, ref SpriteRenderer overlay, string name)
    {
        if (!isActiveAndEnabled || source == null || !source.enabled || !source.gameObject.activeInHierarchy ||
            source.sprite == null || source.sprite.packed) return;

        if (!PrepareContourMaterial()) return;

        if (overlay == null) overlay = CreateOverlayRenderer(source, name);
        SpriteRenderer renderer = overlay;
        DOTween.Kill(renderer);
        ConfigureOverlayRenderer(renderer, source, pulseMaterial);
        renderer.sortingOrder = source.sortingOrder + 1;
        renderer.sprite = GetPaddedFrame(source.sprite, ConfirmPulsePadding, isolateFrame: true);

        var properties = new MaterialPropertyBlock();
        properties.SetVector(PulsePixelUVSize, renderer.sprite.texture.texelSize);
        void SetProgress(float progress)
        {
            properties.SetFloat(PulseProgress, progress);
            renderer.SetPropertyBlock(properties);
        }

        SetProgress(0f);
        renderer.enabled = true;
        DOVirtual.Float(0f, 1f, ConfirmPulseDuration, SetProgress)
            .SetTarget(renderer).SetUpdate(UpdateType.Late, true).SetEase(Ease.Linear).SetAutoKill(true)
            .OnKill(() =>
            {
                if (renderer == null) return;
                renderer.enabled = false;
                renderer.sprite = null;
            });
    }

    internal void ShowActionTarget(SpriteRenderer target, Color color, UIType? fallbackBody = null)
    {
        Sprite sprite = target != null ? target.sprite : null;
        if (sprite == null && fallbackBody.HasValue) sprite = GetBodySprite(fallbackBody.Value);
        if (!isActiveAndEnabled || target == null || !target.enabled || !target.gameObject.activeInHierarchy ||
            sprite == null || !PrepareContourMaterial())
        {
            if (actionOutline != null && actionOutline.enabled)
            {
                actionOutline.enabled = false;
                actionOutline.sprite = null;
            }
            return;
        }

        if (actionOutline == null)
        {
            actionOutline = CreateOverlayRenderer(target, "Action Target Outline (DLJ)");
            actionOutlineProperties = new MaterialPropertyBlock();
        }
        if (actionOutline.transform.parent != target.transform)
            actionOutline.transform.SetParent(target.transform, false);
        actionOutline.gameObject.layer = target.gameObject.layer;
        ConfigureOverlayRenderer(actionOutline, target, pulseMaterial);
        actionOutline.sortingOrder = target.sortingOrder + 1;
        SyncFocusFrame(actionOutline, sprite, isolateFrame: true);
        actionOutlineProperties.SetVector(PulsePixelUVSize, actionOutline.sprite.texture.texelSize);
        color.a = 1f;
        actionOutlineProperties.SetColor(TargetOutlineColor, color);
        actionOutline.SetPropertyBlock(actionOutlineProperties);
        actionOutline.enabled = true;
    }

    private bool PrepareContourMaterial()
    {
        if (pulseMaterial != null) return true;
        var shader = Resources.Load<Shader>("PlayerConfirmPulse_DLJ");
        if (shader == null) return false;
        pulseMaterial = new Material(shader);
        return true;
    }

    public void ShowWeapon(UIType type)
    {
        if (Weapon == null) return;
        Sprite sprite = GetComponent<SpriteLibrary>()?.GetSprite("Weapon", type.ToString());
        if (sprite == null) return;
        
        Vector2 offset = type switch
        {
            UIType.Attack => attackOffset,
            UIType.Defend => defendOffset,
            UIType.Act => actOffset,
            UIType.Heal => healOffset,
            UIType.HealthBar => healthbarOffset,
            UIType.Setting => settingOffset,
            UIType.TextBar => textbarOffset,
            _ => Vector2.zero
        };
        
        Weapon.Equip(type, sprite, offset);
    }

    internal void ShowFocusedWeapon(UIType? type, Material material = null)
    {
        if (focusedWeapon == type) return;
        ClearWeaponFocusOutline();
        if (focusedWeapon.HasValue && Weapon != null) Weapon.HideSelection();
        focusedWeapon = type;
        if (!type.HasValue || Weapon == null) return;

        ShowWeapon(type.Value);
        if (!Weapon.TryGetComponent(out SpriteRenderer source) || source.sprite == null) return;
        weaponFocusSource = source;
        if (material == null) return;

        if (weaponFocusRenderer == null) weaponFocusRenderer = CreateFocusRenderer(source, "Weapon Focus Preview (DLJ)");
        ConfigureOverlayRenderer(weaponFocusRenderer, source, material);
        weaponFocusRenderer.color = source.color;
        // Isolate the frame so the outline samples transparent pixels past the weapon's edges.
        SyncFocusFrame(weaponFocusRenderer, source.sprite, isolateFrame: true);
        weaponFocusRenderer.enabled = true;
        weaponWasHidden = source.forceRenderingOff;
        source.forceRenderingOff = true;
    }

    private void ClearWeaponFocusOutline()
    {
        if (weaponFocusRenderer != null && weaponFocusRenderer.enabled)
        {
            weaponFocusRenderer.enabled = false;
            weaponFocusRenderer.sprite = null;
            if (weaponFocusSource != null) weaponFocusSource.forceRenderingOff = weaponWasHidden;
        }
        weaponFocusSource = null;
    }

    public void HideSelection()
    {
        ClearWeaponFocusOutline();
        focusedWeapon = null;
        selectedBody = null;
        if (capeState == null) SpriteAnimation.ShowSprite(bodyRenderer, bodyAnimator, null);
        ResetBodyReveal();
        if (Weapon != null) Weapon.HideSelection();
    }

    internal void SetSelectionOpacity(float opacity)
    {
        bodySelectionOpacity = opacity;
        UpdateBodyOpacity();
    }

    private void FadeInBody()
    {
        bodyReveal?.Kill();
        SetBodyRevealOpacity(0f);
        bodyReveal = DOVirtual.Float(0f, 1f, PlayerUIManager.EquipmentRevealDuration, SetBodyRevealOpacity)
            .SetUpdate(UpdateType.Late, true).SetEase(Ease.OutSine).OnKill(() => bodyReveal = null);
    }

    private void ResetBodyReveal()
    {
        bodyReveal?.Kill();
        SetBodyRevealOpacity(1f);
    }

    private void SetBodyRevealOpacity(float opacity)
    {
        bodyRevealOpacity = opacity;
        if (focusRenderer != null)
        {
            var color = focusRenderer.color;
            color.a = opacity;
            focusRenderer.color = color;
        }
        UpdateBodyOpacity();
    }

    private void UpdateBodyOpacity()
    {
        float opacity = bodySelectionOpacity * bodyRevealOpacity;
        if (bodyRenderer == null || (opacity >= 1f && originalBodyAlpha == null)) return;

        var color = bodyRenderer.color;
        originalBodyAlpha ??= color.a;
        color.a = originalBodyAlpha.Value * opacity;
        bodyRenderer.color = color;
        if (opacity >= 1f) originalBodyAlpha = null;
    }

    internal bool PlayCape()
    {
        if (!isActiveAndEnabled) return false;

        string state = selectedBody.HasValue && selectedBody != UIType.Attack
            ? "Base Layer.CapeFlare_" + selectedBody : "Base Layer.CapeFlare";
        if (!SpriteAnimation.PlayState(bodyAnimator, state)) return false;
        capeState = state;
        return true;
    }

    private void LateUpdate()
    {
        if (focusRenderer != null && focusRenderer.enabled)
            SyncFocusFrame(focusRenderer, focusAnimationSource.sprite);
        if (weaponFocusRenderer != null && weaponFocusRenderer.enabled && weaponFocusSource != null)
            SyncFocusFrame(weaponFocusRenderer, weaponFocusSource.sprite, isolateFrame: true);
        if (capeState != null && (bodyAnimator == null || !bodyAnimator.isActiveAndEnabled ||
            !bodyAnimator.GetCurrentAnimatorStateInfo(0).IsName(capeState)))
            RestoreBody();
    }

    private void RestoreBody()
    {
        capeState = null;
        if (selectedBody is UIType type) ShowBody(type);
        else SpriteAnimation.ShowSprite(bodyRenderer, bodyAnimator, null);
    }

    private void OnDisable()
    {
        ShowActionTarget(null, Color.clear);
        if (bodyPulse != null) DOTween.Kill(bodyPulse);
        if (weaponPulse != null) DOTween.Kill(weaponPulse);
        ShowFocusedBody(null, null);
        ShowFocusedWeapon(null);
        ResetBodyReveal();
        SetSelectionOpacity(1f);
        if (Weapon != null) Weapon.CancelAttack();
        if (capeState != null) RestoreBody();
    }

    private void OnDestroy()
    {
        foreach (var frame in paddedSprites)
        {
            if (frame.Key.isolateFrame) Destroy(frame.Value.texture);
            Destroy(frame.Value);
        }
        if (focusRenderer != null) Destroy(focusRenderer.gameObject);
        if (weaponFocusRenderer != null) Destroy(weaponFocusRenderer.gameObject);
        if (bodyPulse != null) Destroy(bodyPulse.gameObject);
        if (weaponPulse != null) Destroy(weaponPulse.gameObject);
        if (actionOutline != null) Destroy(actionOutline.gameObject);
        if (pulseMaterial != null) Destroy(pulseMaterial);
    }
}
