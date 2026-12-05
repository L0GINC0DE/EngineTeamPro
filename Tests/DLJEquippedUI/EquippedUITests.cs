using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using _01.Scripts.TAE;
using _01.Scripts.TAE.Agents;
using _01.Scripts.TAE.Managers;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.U2D.Animation;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public class EquippedUITests
{
    readonly List<Object> owned = new();
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    GameObject Make(string name, params Type[] types) { var go = new GameObject(name, types); owned.Add(go); return go; }
    static void Set(object target, string field, object value) => target.GetType().GetField(field, Private).SetValue(target, value);
    EquippedUIView View(Transform parent, Transform anchor = null, float width = 86.4f, float offsetX = 0f)
    {
        var go = Make("Slot", typeof(RectTransform), typeof(CanvasGroup));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.sizeDelta = new Vector2(width, 42f);
        rect.anchoredPosition = new Vector2(offsetX, 0f);
        var view = go.AddComponent<EquippedUIView>();
        Set(view,"worldAnchor",anchor);
        return view;
    }
    T UI<T>(Transform parent = null) where T : PlayableUI
    {
        var go = Make(typeof(T).Name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var ui = go.AddComponent<T>();
        ui.UISo = ScriptableObject.CreateInstance<PlayableUISO>(); owned.Add(ui.UISo);
        var tex = new Texture2D(100, 42); owned.Add(tex);
        var sprite = Sprite.Create(tex, new Rect(0, 0, 100, 42), new Vector2(.5f,.5f), 100); owned.Add(sprite);
        go.GetComponent<Image>().sprite = sprite;
        go.GetComponent<Button>().onClick.AddListener(ui.Select);
        return ui;
    }
    [TearDown] public void Cleanup()
    {
        for (int i = owned.Count - 1; i >= 0; i--) if (owned[i] != null) Object.DestroyImmediate(owned[i]);
        owned.Clear();
    }

    private (Player player, BattleUnit enemy) StartAttackTurn(float takenModifier, SpriteRenderer playerVisual = null)
    {
        var battle = Make("Battle").AddComponent<TurnManager>();
        var playerGo = Make("Player");
        playerGo.SetActive(false);
        if (playerVisual != null) playerVisual.transform.SetParent(playerGo.transform, false);
        playerGo.AddComponent<_01.Scripts.TAE.Players.PlayerAttack>();
        var player = playerGo.AddComponent<Player>();
        Set(battle, "player", playerGo.GetComponent<BattleUnit>());
        playerGo.SetActive(true);

        var enemy = Make("Enemy").AddComponent<BattleUnit>();
        enemy.gameObject.AddComponent<KTH_DefenseStats>().takenModifier = takenModifier;
        battle.AddTurn(enemy);
        battle.StartTurn();
        return (player, enemy);
    }

    [TestCase(7, -0.5f, 46)]
    [TestCase(5, -0.4f, 47)]
    public void AttackActionUsesWeaponStatsWithoutAnAttacker(int weaponAttack,
        float takenModifier, int expectedHealth)
    {
        var (player, enemy) = StartAttackTurn(takenModifier);
        var body = UI<AttackUI>();
        var weapon = UI<DefendUI>();
        body.UISo.damage = 20;
        weapon.UISo.damage = weaponAttack;
        player.Equip(body, weapon);

        Assert.That(new AttackAction().PlayAction(player, body, weapon), Is.True);
        Assert.That(enemy.HealthCompo.CurrentHealth, Is.EqualTo(expectedHealth));
        Assert.That(player.GetComponent<Attacker>(), Is.Null);
    }

    [Test] public void PlayerWithoutAWeaponCannotDealFallbackDamage()
    {
        var (player, enemy) = StartAttackTurn(0f);

        Assert.That(new AttackAction().PlayAction(player, null, null), Is.False);
        Assert.That(player.AttackCompo.TryAttack(), Is.False);
        Assert.That(enemy.HealthCompo.CurrentHealth, Is.EqualTo(50));
        Assert.That(player.CanAct, Is.True);
    }

    [TestCase(ParryMode.Unparryable, false, 40)]
    [TestCase(ParryMode.Block, false, 40)]
    [TestCase(ParryMode.Block, true, 50)]
    [TestCase(ParryMode.Reduce, true, 45)]
    public void PlayerHitRingUsesTheResolvedParryAndTheBossShake(
        ParryMode mode, bool parried, int expectedHealth)
    {
        const string effectName = "Player hit effect";
        var visual = Make("Player visual", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
        var (player, enemy) = StartAttackTurn(0f, visual);
        var effect = Make(effectName, typeof(ParticleSystem)).GetComponent<ParticleSystem>();
        var ring = Make("Ring", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
        ring.transform.SetParent(effect.transform, false);
        ring.transform.localScale = Vector3.one * 2f;
        Set(TurnManager.Instance, "enemyHitParticles", effect);

        var parry = player.gameObject.AddComponent<KTH_ParryModule>();
        if (parried) parry.Press();
        var attack = new KTH_AttackBundle
        {
            parryMode = mode,
            parryWindow = parried ? ParryProfile.DefaultWindow : 0f
        };
        parry.BeginBundle(attack, 1, enemy.transform.position).Hit();

        var copies = Array.FindAll(Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None),
            particles => particles.name == effectName + "(Clone)");
        foreach (var copy in copies) owned.Add(copy.gameObject);
        Assert.That(copies, Has.Length.EqualTo(1));
        Assert.That(player.BattleUnit.HealthCompo.CurrentHealth, Is.EqualTo(expectedHealth));
        Assert.That(visual.transform.localPosition.x, Is.EqualTo(.12f).Within(.001f));
        var hitRing = copies[0].GetComponentInChildren<SpriteRenderer>();
        Assert.That(hitRing.color, Is.EqualTo(parried ? Color.yellow : Color.white));
        Assert.That(hitRing.transform.localScale, Is.EqualTo(Vector3.one * (parried ? 1.4f : 2f)));
        Assert.That(ring.color, Is.EqualTo(Color.white));
        Assert.That(ring.transform.localScale, Is.EqualTo(Vector3.one * 2f));
    }

#if UNITY_EDITOR
    [Test] public void ParryInputPlaysOnlyThePlayerAttackAnimation()
    {
        var (player, enemy) = StartAttackTurn(0f);
        var visual = Make("Parry visual", typeof(SpriteRenderer), typeof(SpriteLibrary), typeof(Animator));
        visual.transform.SetParent(player.transform, false);
        var appearance = visual.AddComponent<PlayerAppearance>();
        var weapon = Make("Parry weapon", typeof(SpriteRenderer));
        weapon.transform.SetParent(visual.transform, false);
        var motion = weapon.AddComponent<PlayerWeaponAnimation>();
        Set(appearance, "weapon", motion);
        Set(motion, "swordAttackPos", visual.transform);
        Set(motion, "swordAttackEndPos", enemy.transform);

        var sword = UI<AttackUI>().GetComponent<Image>().sprite;
        var shield = UI<DefendUI>().GetComponent<Image>().sprite;
        var library = ScriptableObject.CreateInstance<SpriteLibraryAsset>();
        library.AddCategoryLabel(sword, "Weapon", "Attack");
        library.AddCategoryLabel(shield, "Weapon", "Defend");
        visual.GetComponent<SpriteLibrary>().spriteLibraryAsset = library;
        appearance.ShowWeapon(UIType.Defend);

        var animator = visual.GetComponent<Animator>();
        var controller = new UnityEditor.Animations.AnimatorController();
        controller.AddLayer("Base Layer");
        var stateMachine = controller.layers[0].stateMachine;
        var ready = stateMachine.AddState("Ready");
        var cape = stateMachine.AddState("CapeFlare");
        var clip = new AnimationClip();
        clip.SetCurve(string.Empty, typeof(Transform), "localPosition.y", AnimationCurve.Constant(0f, 1f, 0f));
        ready.motion = clip;
        cape.motion = clip;
        animator.runtimeAnimatorController = controller;
        animator.Play("Base Layer.Ready");
        animator.Update(0f);
        owned.AddRange(new Object[] { library, clip, ready, cape, stateMachine, controller });

        var parry = player.gameObject.AddComponent<Parry>();
        TurnManager.Instance.EndTurn();
        Assert.That(TurnManager.Instance.CurrentUnit, Is.SameAs(enemy));
        parry.Press();

        Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.CapeFlare"), Is.True);
        Assert.That(weapon.GetComponent<SpriteRenderer>().sprite, Is.SameAs(shield));
        Assert.That(enemy.HealthCompo.CurrentHealth, Is.EqualTo(50));
        Assert.That(TurnManager.Instance.CurrentUnit, Is.SameAs(enemy));
        parry.JudgeContact(ParryProfile.Default, false, succeeded => Assert.That(succeeded, Is.True));
    }
#endif

    [UnityTest] public IEnumerator ParrySuccessLaunchesOneOrbFromTheWeaponEvenDuringHitStop()
    {
        const string orbName = "Parry Success Orb (DLJ)";
        var camera = Make("Battle camera", typeof(Camera)).GetComponent<Camera>();
        camera.tag = "MainCamera";
        camera.orthographic = true;
        camera.transform.position = new Vector3(0f, 0f, -10f);
        var (player, _) = StartAttackTurn(0f);
        var visual = Make("Parry visual", typeof(SpriteRenderer));
        visual.transform.SetParent(player.transform, false);
        var appearance = visual.AddComponent<PlayerAppearance>();
        var weapon = Make("Parry weapon", typeof(SpriteRenderer));
        weapon.transform.SetParent(visual.transform, false);
        weapon.transform.localPosition = new Vector3(1f, 0.5f);
        Set(appearance, "weapon", weapon.AddComponent<PlayerWeaponAnimation>());
        var parry = player.gameObject.AddComponent<Parry>();

        parry.Press();
        Assert.That(GameObject.Find(orbName), Is.Null);
        float previousTimeScale = Time.timeScale;
        try
        {
            Time.timeScale = 0f;
            parry.PlaySuccess();
            var orb = GameObject.Find(orbName);
            Assert.That(orb, Is.Not.Null);
            owned.Add(orb);
            Assert.That(orb.transform.position, Is.EqualTo(weapon.transform.position));
            Assert.That(orb.GetComponent<SpriteRenderer>().sprite, Is.Not.Null);
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.That(orb != null && orb.transform.position.y > weapon.transform.position.y, Is.True);
            yield return new WaitForSecondsRealtime(0.65f);
            Assert.That(orb == null, Is.True);
        }
        finally
        {
            Time.timeScale = previousTimeScale;
        }
    }

    [UnityTest] public IEnumerator OnlyJAtWeaponImpactStrengthensTheHit([Values(Key.J, Key.Z)] Key key)
    {
        var (player, enemy) = StartAttackTurn(-0.5f);
        var enemyVisual = Make("Enemy visual", typeof(SpriteRenderer));
        enemyVisual.transform.SetParent(enemy.transform, false);
        var shake = enemy.gameObject.AddComponent<BossHitShake_DLJ>();
        var hitEffect = Make("Enemy hit effect", typeof(ParticleSystem));
        var ring = Make("Ring", typeof(SpriteRenderer));
        ring.transform.SetParent(hitEffect.transform, false);
        Set(TurnManager.Instance, "enemyHitParticles", hitEffect.GetComponent<ParticleSystem>());

        var appearanceGo = Make("Appearance", typeof(SpriteRenderer), typeof(SpriteLibrary));
        appearanceGo.transform.SetParent(player.transform);
        var appearance = appearanceGo.AddComponent<PlayerAppearance>();
        var weaponGo = Make("Weapon", typeof(SpriteRenderer));
        weaponGo.transform.SetParent(appearanceGo.transform);
        var motion = weaponGo.AddComponent<PlayerWeaponAnimation>();
        Set(appearance, "weapon", motion);
        Set(motion, "hammerAttackPos", appearanceGo.transform);

        var weapon = UI<TextBarUI>();
        weapon.UISo.uiType = UIType.TextBar;
        weapon.UISo.damage = 7;
        var library = ScriptableObject.CreateInstance<SpriteLibraryAsset>();
        owned.Add(library);
        library.AddCategoryLabel(weapon.GetComponent<Image>().sprite, "Weapon", "TextBar");
        appearanceGo.GetComponent<SpriteLibrary>().spriteLibraryAsset = library;
        appearance.ShowWeapon(UIType.TextBar);
        player.Equip(null, weapon);

        var previousInputBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
        var previousBackgroundBehavior = InputSystem.settings.backgroundBehavior;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        _ = keyboard[key].wasPressedThisFrame;
        float timeScale = Time.timeScale;
        try
        {
            Time.timeScale = 0.1f;
            Assert.That(new AttackAction().PlayAction(player, null, weapon), Is.True);
            Assert.That(enemy.HealthCompo.CurrentHealth, Is.EqualTo(50));
            yield return null;

            InputSystem.Update();
            InputState.Change(keyboard, new KeyboardState(key));
            Assert.That(Keyboard.current, Is.SameAs(keyboard));
            Assert.That(keyboard[key].wasPressedThisFrame, Is.True);
            motion.OnWeaponImpact();

            var effect = GameObject.Find("Enemy hit effect(Clone)");
            Assert.That(effect, Is.Not.Null);
            owned.Add(effect);
            var hitRing = effect.GetComponentInChildren<SpriteRenderer>();
            bool timedHit = key == Key.J;
            Assert.That(enemy.HealthCompo.CurrentHealth, Is.EqualTo(timedHit ? 45 : 46));
            Assert.That(enemyVisual.transform.localPosition.x, Is.EqualTo(timedHit ? .18f : .12f).Within(.001f));
            Assert.That(hitRing.transform.localScale, Is.EqualTo(Vector3.one * (timedHit ? 1.5f : 1f)));
            Assert.That(hitRing.color, Is.EqualTo(timedHit ? new Color(1f, 1f, 0f) : Color.white));

            Set(shake, "hitTime", Time.unscaledTimeAsDouble - .35d);
            typeof(BossHitShake_DLJ).GetMethod("LateUpdate", Private).Invoke(shake, null);
            if (timedHit)
            {
                Assert.That(Mathf.Abs(enemyVisual.transform.localPosition.x), Is.GreaterThan(.01f));
                Set(shake, "hitTime", Time.unscaledTimeAsDouble - .46d);
                typeof(BossHitShake_DLJ).GetMethod("LateUpdate", Private).Invoke(shake, null);
            }
            Assert.That(enemyVisual.transform.localPosition.x, Is.EqualTo(0f).Within(.001f));
        }
        finally
        {
            Time.timeScale = timeScale;
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.backgroundBehavior = previousBackgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode = previousInputBehavior;
        }
    }

    [UnityTest] public IEnumerator EquippedButtonKeepsItsIdentityAndRestoresLayout()
    {
        var parent = Make("Original", typeof(RectTransform), typeof(Canvas));
        var ui = UI<AttackUI>(parent.transform);
        var rect = (RectTransform)ui.transform;
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.anchoredPosition3D = new Vector3(27, 13, 2); rect.sizeDelta = new Vector2(330,139);
        rect.localScale = new Vector3(2,3,1);
        var originalColor = new Color(.3f,.5f,.8f,1); ui.GetComponent<Image>().color = originalColor;
        var view = View(parent.transform);
        Assert.That(view.Attach(ui), Is.True);
        yield return null;
        Assert.That(ui.gameObject.activeInHierarchy, Is.True);
        Assert.That(ui.GetComponentInParent<Canvas>(), Is.SameAs(parent.GetComponent<Canvas>()),
            "The equipped button must stay in the original Canvas");
        Assert.That(ui.transform.parent, Is.EqualTo(view.transform));
        Assert.That(ui.GetComponent<Image>().color, Is.EqualTo(originalColor));
        int clicks = 0; ui.GetComponent<Button>().onClick.AddListener(() => clicks++);
        ui.GetComponent<Button>().onClick.Invoke();
        Assert.That(clicks, Is.EqualTo(1));
        view.Restore();
        Assert.That(ui.transform.parent, Is.EqualTo(parent.transform));
        Assert.That(rect.anchoredPosition3D, Is.EqualTo(new Vector3(27,13,2)));
        Assert.That(rect.sizeDelta, Is.EqualTo(new Vector2(330,139)));
        Assert.That(rect.localScale, Is.EqualTo(new Vector3(2,3,1)));
        Assert.That(rect.anchorMin, Is.EqualTo(Vector2.zero));
        Assert.That(rect.anchorMax, Is.EqualTo(Vector2.one));
        Assert.That(ui.GetComponent<Image>().color, Is.EqualTo(originalColor));
        Assert.That(view.transform.childCount, Is.Zero);
        view.Restore();
    }

    [UnityTest] public IEnumerator HealthBarContinuesUpdatingAfterAttachment()
    {
        var health = Make("Health").AddComponent<HealthModule>();
        var palette = Make("Palette", typeof(RectTransform), typeof(Canvas));
        var ui = UI<HealthBarUI>(palette.transform); ui.gameObject.SetActive(false);
        var oldSlider = Make("Old Slider", typeof(RectTransform), typeof(Slider));
        oldSlider.transform.SetParent(ui.transform, false);
        oldSlider.SetActive(false);
        var slider = Make("Slider", typeof(RectTransform), typeof(Slider)).GetComponent<Slider>();
        slider.transform.SetParent(ui.transform, false);
        Set(ui,"health",health); Set(ui,"content",slider.gameObject); ui.gameObject.SetActive(true);
        var view = View(palette.transform); view.Attach(ui);
        health.TakeDamage(17); yield return null;
        Assert.That(slider.value, Is.EqualTo(33));
        Assert.That(slider.maxValue, Is.EqualTo(50));
        Assert.That(ui.gameObject.activeInHierarchy, Is.True);
        view.Restore(); health.Heal(5);
        Assert.That(slider.value, Is.EqualTo(38));
        Assert.That(oldSlider.activeSelf, Is.False);
    }

    [UnityTest] public IEnumerator EquippedViewFollowsThePlayerAndUsesTheSharedRaycaster()
    {
        var events = Make("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();
        var camera = Make("Camera", typeof(Camera)).GetComponent<Camera>();
        camera.tag = "MainCamera"; camera.orthographic = true; camera.transform.position = new Vector3(0,0,-10);
        var palette = Make("Palette", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup), typeof(GraphicRaycaster));
        var canvas = palette.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = camera;
        canvas.planeDistance = 100f;
        var anchor = Make("Player anchor").transform;
        var view = View(palette.transform, anchor);
        var ui = UI<AttackUI>(palette.transform);
        view.Attach(ui);
        anchor.position = new Vector3(1,2,0);
        yield return null; yield return null; Canvas.ForceUpdateCanvases();
        var pointer = new PointerEventData(events) { position = camera.WorldToScreenPoint(anchor.position) };
        var hits = new List<RaycastResult>(); events.RaycastAll(pointer,hits);
        Vector2 buttonPosition = RectTransformUtility.WorldToScreenPoint(camera, ui.transform.position);
        Assert.That(Vector2.Distance(pointer.position, buttonPosition), Is.LessThan(1f), "Button must follow the player anchor");
        Assert.That(hits.Exists(hit => hit.gameObject == ui.gameObject), Is.True, "The shared Canvas must hit the equipped button");
        palette.GetComponent<CanvasGroup>().blocksRaycasts = false;
        hits.Clear(); events.RaycastAll(pointer,hits);
        Assert.That(hits.Exists(hit => hit.gameObject == ui.gameObject), Is.False);
    }

    [UnityTest] public IEnumerator PlainImageKeepsItsOriginalGraphic()
    {
        var palette = Make("Palette", typeof(RectTransform), typeof(Canvas));
        var ui = UI<TextBarUI>(palette.transform);
        var image = ui.GetComponent<Image>();
        image.sprite = null;
        var view = View(palette.transform); view.Attach(ui); yield return null;
        Assert.That(image.isActiveAndEnabled, Is.True);
        Assert.That(image.color.a, Is.EqualTo(1f));
    }

    [UnityTest] public IEnumerator DeletedSourceLeavesAnEmptySlot()
    {
        var palette = Make("Palette", typeof(RectTransform), typeof(Canvas));
        var ui = UI<AttackUI>(palette.transform);
        var view = View(palette.transform); view.Attach(ui); yield return null;
        Object.Destroy(ui.gameObject); yield return null; yield return null;
        Assert.That(view.transform.childCount, Is.Zero);
    }

    [UnityTest] public IEnumerator TurnPresentationDoesNotMoveEquippedDialogueAwayFromItsSlot()
    {
        var palette = Make("Palette", typeof(RectTransform), typeof(Canvas));
        var ui = UI<TextBarUI>(palette.transform);
        ((RectTransform)ui.transform).anchoredPosition = new Vector2(0,-700);
        var go = Make("Presentation"); go.SetActive(false);
        var presentation = go.AddComponent<PlayerTurnPresentation>();
        presentation.enabled = false;
        Set(presentation,"textBar",(RectTransform)ui.transform);
        Set(presentation,"textBarTargetPosition",new Vector2(0,-405));
        Set(presentation,"transitionDuration",.15f);
        go.SetActive(true);
        var move = typeof(PlayerTurnPresentation).GetMethod("MoveToTurnPosition", Private);
        move.Invoke(presentation, new object[]{true});
        yield return new WaitForSeconds(.02f);
        var view = View(palette.transform); view.Attach(ui);
        yield return new WaitForSeconds(.2f);
        Assert.That(((RectTransform)ui.transform).anchoredPosition, Is.EqualTo(Vector2.zero),
            "An existing turn tween must not drag the equipped dialogue away from its slot");
        move.Invoke(presentation, new object[]{false});
        yield return new WaitForSeconds(.2f);
        Assert.That(((RectTransform)ui.transform).anchoredPosition, Is.EqualTo(Vector2.zero),
            "The next turn must also leave the equipped dialogue in its slot");
    }

    [UnityTest] public IEnumerator FirstTurnFinishesDialogueBeforeRaisingTheButtons()
    {
        var (player, _) = StartAttackTurn(0f);
        var events = Make("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();
        var palette = Make("Palette", typeof(RectTransform), typeof(CanvasGroup));
        var row = (RectTransform)Make("Turn buttons", typeof(RectTransform)).transform;
        row.SetParent(palette.transform, false);
        row.anchoredPosition = new Vector2(0f, -120f);
        var attack = UI<AttackUI>(row);
        var act = UI<ActUI>(row);
        var setting = UI<SettingUI>(palette.transform);
        var area = (RectTransform)Make("Dialogue area", typeof(RectTransform)).transform;
        area.SetParent(palette.transform, false);
        area.anchoredPosition = new Vector2(0f, -160f);
        area.sizeDelta = new Vector2(1800f, 250f);
        var dialogue = UI<TextBarUI>(area);
        var labelObject = Make("Dialogue label", typeof(RectTransform));
        labelObject.SetActive(false);
        var label = labelObject.AddComponent<TextMeshProUGUI>();
        var focusLabel = Make("Focus label");
        focusLabel.SetActive(false);
        Set(dialogue, "focusLabel", focusLabel);
        Set(dialogue, "dialogueText", label);
        Set(dialogue, "nextAttack", "Incoming attack");
        Set(dialogue, "attackPreviewSeconds", .8f);

        var menu = Make("Action menu").AddComponent<DialogueActionMenu>();
        var choiceInput = typeof(DialogueActionMenu).GetProperty("ChoiceInputEnabled", Private);
        Set(act, "actionMenu", menu);
        Set(menu, "dialogue", dialogue);
        Set(menu, "prompt", "Choose an action");
        var choiceType = typeof(DialogueActionMenu).GetNestedType("Choice", BindingFlags.NonPublic);
        var choices = Array.CreateInstance(choiceType, 1);
        choices.SetValue(Activator.CreateInstance(choiceType), 0);
        Set(menu, "choices", choices);

        var presentationObject = Make("Presentation");
        presentationObject.SetActive(false);
        var presentation = presentationObject.AddComponent<PlayerTurnPresentation>();
        Set(presentation, "textBar", area);
        Set(presentation, "textBarTargetPosition", new Vector2(0f, 155f));
        Set(presentation, "transitionDuration", .25f);
        Set(presentation, "actionMenu", menu);
        Set(presentation, "turnButtons", row);
        Set(presentation, "turnButtonsTargetY", 95f);
        Set(presentation, "dialogueFocusRise", 145f);
        presentationObject.SetActive(true);

        var managerObject = Make("Player UI");
        managerObject.SetActive(false);
        var manager = managerObject.AddComponent<PlayerUIManager>();
        var group = palette.GetComponent<CanvasGroup>();
        Set(manager, "player", player);
        Set(manager, "buttonGroup", group);
        Set(manager, "dialogue", dialogue);
        Set(manager, "actionMenu", menu);
        Set(manager, "turnPresentation", presentation);
        managerObject.SetActive(true);

        yield return null;
        Assert.That(group.interactable, Is.False, "The first turn cannot accept input during the opening.");
        Assert.That(label.text, Is.Empty);
        Assert.That(focusLabel.activeSelf, Is.False);
        yield return WaitFor(() => label.text == "Incoming attack");
        Assert.That(label.enabled, Is.True);
        Assert.That(area.anchoredPosition.y, Is.EqualTo(155f).Within(.01f));
        Assert.That(row.anchoredPosition.y, Is.EqualTo(-120f));
        yield return WaitFor(() => label.maxVisibleCharacters > 0);
        Assert.That(label.maxVisibleCharacters, Is.LessThan(label.text.Length));
        yield return WaitFor(() => label.maxVisibleCharacters >= label.text.Length);
        Assert.That(group.interactable, Is.False);

        yield return WaitFor(() => row.anchoredPosition.y > -120f);
        Assert.That(area.anchoredPosition.y, Is.EqualTo(-160f).Within(.01f));
        Assert.That(group.interactable, Is.False);
        yield return WaitFor(() => group.interactable);
        Assert.That(row.anchoredPosition.y, Is.EqualTo(95f).Within(.01f));
        Assert.That(attack.GetComponent<Button>().IsInteractable(), Is.True);
        Assert.That(dialogue.GetComponent<Button>().IsInteractable(), Is.True);
        Assert.That(area.anchoredPosition.y, Is.EqualTo(-160f).Within(.01f));

        events.SetSelectedGameObject(setting.gameObject);
        Move(events, MoveDirection.Right, Vector2.right);
        Assert.That(events.currentSelectedGameObject, Is.EqualTo(dialogue.gameObject));
        yield return WaitFor(() => Mathf.Abs(area.anchoredPosition.y + 15f) < .01f);
        Assert.That(row.anchoredPosition.y, Is.EqualTo(195f).Within(.01f));
        Assert.That(label.enabled, Is.False);
        Assert.That(label.text, Is.EqualTo("Incoming attack"));
        Assert.That(focusLabel.activeSelf, Is.True);
        Move(events, MoveDirection.Right, Vector2.right);
        Assert.That(events.currentSelectedGameObject, Is.EqualTo(attack.gameObject));
        Move(events, MoveDirection.Left, Vector2.left);
        Assert.That(events.currentSelectedGameObject, Is.EqualTo(dialogue.gameObject));
        Move(events, MoveDirection.Left, Vector2.left);
        Assert.That(events.currentSelectedGameObject, Is.EqualTo(setting.gameObject));
        yield return WaitFor(() => Mathf.Abs(area.anchoredPosition.y + 160f) < .01f);
        Assert.That(row.anchoredPosition.y, Is.EqualTo(95f).Within(.01f));
        Assert.That(label.enabled, Is.True);
        Assert.That(focusLabel.activeSelf, Is.False);

        Move(events, MoveDirection.Right, Vector2.right);
        ExecuteEvents.Execute(events.currentSelectedGameObject, new BaseEventData(events), ExecuteEvents.submitHandler);
        Assert.That(manager.CurrentStep, Is.EqualTo(SelectionStep.Weapon));
        Assert.That(events.currentSelectedGameObject, Is.EqualTo(attack.gameObject));
        attack.GetComponent<Button>().onClick.Invoke();
        act.GetComponent<Button>().onClick.Invoke();
        Assert.That(player.BodyUI, Is.SameAs(dialogue));
        Assert.That(menu.IsOpen, Is.True);
        yield return WaitFor(() => row.anchoredPosition.y < 94f || area.anchoredPosition.y > -159f);
        Assert.That(area.anchoredPosition.y, Is.EqualTo(-160f).Within(.01f),
            "The first movement must lower the button row.");
        Assert.That(group.interactable, Is.False);
        yield return WaitFor(() => area.anchoredPosition.y > -159f);
        Assert.That(row.anchoredPosition.y, Is.EqualTo(-120f).Within(.01f));
        yield return WaitFor(() => (bool)choiceInput.GetValue(menu));
        Assert.That(area.anchoredPosition.y, Is.EqualTo(155f).Within(.01f));
        StringAssert.Contains("Choose an action", label.text);
        menu.Close();
        yield return null;
        Assert.That(group.interactable, Is.False);
        yield return WaitFor(() => row.anchoredPosition.y > -119f);
        Assert.That(area.anchoredPosition.y, Is.EqualTo(-160f).Within(.01f));
        yield return WaitFor(() => group.interactable);
        Assert.That(row.anchoredPosition.y, Is.EqualTo(95f).Within(.01f));

        var battle = TurnManager.Instance;
        Set(battle, "turnDelay", .1f);
        battle.EndTurn();
        yield return WaitFor(() => group.interactable && player.CanAct);
        yield return WaitFor(() => Mathf.Abs(area.anchoredPosition.y + 160f) < .01f);
        Assert.That(dialogue.GetComponent<Button>().IsInteractable(), Is.True);
        Assert.That(row.anchoredPosition.y, Is.EqualTo(95f).Within(.01f));

        events.SetSelectedGameObject(dialogue.gameObject);
        yield return WaitFor(() => area.anchoredPosition.y > -60f);
        events.SetSelectedGameObject(attack.gameObject);
        yield return WaitFor(() => Mathf.Abs(area.anchoredPosition.y + 160f) < .01f);

        string previousText = label.text;
        menu.Open();
        yield return WaitFor(() => row.anchoredPosition.y < 94f);
        Assert.That(label.text, Is.EqualTo(previousText));
        yield return WaitFor(() => label.text.Contains("Choose an action"));
        Assert.That(row.anchoredPosition.y, Is.EqualTo(-120f).Within(.01f));
        yield return WaitFor(() => (bool)choiceInput.GetValue(menu));
        Assert.That(area.anchoredPosition.y, Is.EqualTo(155f).Within(.01f));
        Assert.That(row.anchoredPosition.y, Is.EqualTo(-120f).Within(.01f));
        typeof(DialogueActionMenu).GetMethod("Choose", Private).Invoke(menu, null);
        Assert.That(battle.IsPlayerTurn, Is.False);
        yield return WaitFor(() => player.CanAct && group.interactable);
        Assert.That(row.anchoredPosition.y, Is.EqualTo(95f).Within(.01f));
    }

    [UnityTest] public IEnumerator JRevealsOpeningDialogueBeforeEnablingSelection([Values(false, true)] bool duringTyping)
    {
        var (player, _) = StartAttackTurn(0f);
        var events = Make("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();
        var palette = Make("Palette", typeof(RectTransform), typeof(CanvasGroup));
        var row = (RectTransform)Make("Turn buttons", typeof(RectTransform)).transform;
        row.SetParent(palette.transform, false);
        row.anchoredPosition = new Vector2(0f, -120f);
        var attack = UI<AttackUI>(row).GetComponent<Button>();
        var area = (RectTransform)Make("Dialogue area", typeof(RectTransform)).transform;
        area.SetParent(palette.transform, false);
        area.anchoredPosition = new Vector2(0f, -160f);
        var dialogue = UI<TextBarUI>(area);
        var labelObject = Make("Dialogue label", typeof(RectTransform));
        labelObject.SetActive(false);
        var label = labelObject.AddComponent<TextMeshProUGUI>();
        Set(dialogue, "dialogueText", label);
        Set(dialogue, "nextAttack", "Incoming attack");
        Set(dialogue, "attackPreviewSeconds", 2f);

        var presentationObject = Make("Presentation");
        presentationObject.SetActive(false);
        var presentation = presentationObject.AddComponent<PlayerTurnPresentation>();
        Set(presentation, "textBar", area);
        Set(presentation, "textBarTargetPosition", new Vector2(0f, 155f));
        Set(presentation, "turnButtons", row);
        presentationObject.SetActive(true);

        var managerObject = Make("Player UI");
        managerObject.SetActive(false);
        var manager = managerObject.AddComponent<PlayerUIManager>();
        var group = palette.GetComponent<CanvasGroup>();
        Set(manager, "player", player);
        Set(manager, "buttonGroup", group);
        Set(manager, "firstSelectedButton", attack);
        Set(manager, "dialogue", dialogue);
        Set(manager, "turnPresentation", presentation);
        managerObject.SetActive(true);

        var previousInputBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
        var previousBackgroundBehavior = InputSystem.settings.backgroundBehavior;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        _ = keyboard.jKey.wasPressedThisFrame;
        try
        {
            if (duringTyping)
                yield return WaitFor(() => label.maxVisibleCharacters > 0 && label.text == "Incoming attack");
            else
            {
                yield return null;
                Assert.That(label.text, Is.Empty);
            }

            Assert.That(group.interactable, Is.False);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.J));
            yield return null;
            yield return null;

            Assert.That(group.interactable, Is.False);
            Assert.That(label.text, Is.EqualTo("Incoming attack"));
            Assert.That(label.maxVisibleCharacters, Is.GreaterThanOrEqualTo(label.text.Length));
            Assert.That(area.anchoredPosition.y, Is.EqualTo(155f).Within(.01f));
            Assert.That(row.anchoredPosition.y, Is.EqualTo(-120f).Within(.01f));

            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return new WaitForSecondsRealtime(1.7f);
            Assert.That(group.interactable, Is.False);

            float skipTime = Time.realtimeSinceStartup;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.J));
            yield return WaitFor(() => area.anchoredPosition.y < 154f);
            Assert.That(Time.realtimeSinceStartup - skipTime, Is.LessThan(.75f));
            Assert.That(area.anchoredPosition.y, Is.GreaterThan(-160f));
            Assert.That(row.anchoredPosition.y, Is.EqualTo(-120f).Within(.01f));
            Assert.That(group.interactable, Is.False);

            yield return WaitFor(() => row.anchoredPosition.y > -119f);
            Assert.That(area.anchoredPosition.y, Is.EqualTo(-160f).Within(.01f));
            yield return WaitFor(() => group.interactable);
            Assert.That(row.anchoredPosition.y, Is.EqualTo(95f).Within(.01f));
            Assert.That(label.maxVisibleCharacters, Is.GreaterThanOrEqualTo(label.text.Length));
            Assert.That(events.currentSelectedGameObject, Is.EqualTo(attack.gameObject));
            Assert.That(manager.CurrentStep, Is.EqualTo(SelectionStep.Player));
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.editorInputBehaviorInPlayMode = previousInputBehavior;
            InputSystem.settings.backgroundBehavior = previousBackgroundBehavior;
        }
    }

    private static IEnumerator WaitFor(Func<bool> condition)
    {
        float timeout = Time.realtimeSinceStartup + 4f;
        while (!condition() && Time.realtimeSinceStartup < timeout) yield return null;
        Assert.That(condition(), Is.True, "The UI did not reach the expected stage of the turn.");
    }

    [UnityTest] public IEnumerator SelectionKeepsEquippedActionsUsableAndRestoresOnNextTurn()
    {
        Make("EventSystem", typeof(EventSystem));
        var battle = Make("Battle").AddComponent<TurnManager>();
        var playerGo = Make("Player"); playerGo.SetActive(false);
        var player = playerGo.AddComponent<Player>();
        var unit = playerGo.GetComponent<BattleUnit>(); unit.type = UnitType.Player;
        var enemy = Make("Enemy").AddComponent<BattleUnit>(); enemy.type = UnitType.Enemy;
        Set(battle,"player",unit); Set(battle,"turnDelay",.01f);
        var appearanceGo = Make("Visual", typeof(SpriteRenderer), typeof(UnityEngine.U2D.Animation.SpriteLibrary), typeof(PlayerAppearance));
        appearanceGo.transform.SetParent(playerGo.transform);
        playerGo.SetActive(true); battle.AddTurn(enemy); battle.StartTurn();
        var palette = Make("Palette", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
        var body = UI<HealthBarUI>(palette.transform); var weapon = UI<HealUI>(palette.transform);
        var spare = UI<DefendUI>(palette.transform);
        var unowned = UI<AttackUI>(palette.transform);
        unowned.gameObject.SetActive(false);
        var managerGo = Make("UIManager"); managerGo.SetActive(false);
        var manager = managerGo.AddComponent<PlayerUIManager>();
        Set(manager,"player",player); Set(manager,"buttonGroup",palette.GetComponent<CanvasGroup>());
        managerGo.SetActive(true); yield return null;
        manager.SelectPlayableUI(body);
        Assert.That(body.gameObject.activeInHierarchy, Is.True, "Equipping must not disable the real UI");
        Assert.That(manager.CurrentStep, Is.EqualTo(SelectionStep.Weapon));
        body.GetComponent<Button>().onClick.Invoke();
        Assert.That(manager.CurrentStep, Is.EqualTo(SelectionStep.Weapon), "A body slot cannot also become the weapon");
        manager.SelectPlayableUI(weapon);
        Assert.That(manager.CurrentStep, Is.EqualTo(SelectionStep.Action));
        manager.SelectPlayableUI(spare);
        Assert.That(spare.gameObject.activeSelf, Is.True, "Direct selection during action must not hide a third button");
        player.BattleUnit.HealthCompo.TakeDamage(30);
        weapon.GetComponent<Button>().onClick.Invoke();
        Assert.That(player.BodyUI, Is.SameAs(body)); Assert.That(player.WeaponUI, Is.SameAs(weapon));
        Assert.That(player.BattleUnit.HealthCompo.CurrentHealth, Is.EqualTo(45), "Equipped heal must execute its original action");
        var cracks = Array.FindAll(palette.GetComponentsInChildren<Image>(true), image => image.name == "Destruction Crack");
        Assert.That(cracks, Has.Length.EqualTo(1), "Healing must crack exactly one owned UI");
        Assert.That(cracks[0].transform.parent, Is.Not.EqualTo(unowned.transform));
        Assert.That(cracks[0].raycastTarget, Is.False);
        Assert.That(cracks[0].sprite.name, Is.EqualTo("Crack1"));
        yield return new WaitForSeconds(.1f);
        Assert.That(body.transform.parent, Is.EqualTo(palette.transform));
        Assert.That(weapon.transform.parent, Is.EqualTo(palette.transform));
        Assert.That(manager.CurrentStep, Is.EqualTo(SelectionStep.Player));
        manager.SelectPlayableUI(body); manager.enabled = false;
        Assert.That(body.transform.parent, Is.EqualTo(palette.transform));
    }

    [UnityTest] public IEnumerator RepeatedHealingDeepensTheCrackOnTheSameOwnedUI()
    {
        var battle = Make("Battle").AddComponent<TurnManager>();
        var playerGo = Make("Player"); playerGo.SetActive(false);
        var player = playerGo.AddComponent<Player>();
        var unit = playerGo.GetComponent<BattleUnit>(); unit.type = UnitType.Player;
        var enemy = Make("Enemy").AddComponent<BattleUnit>(); enemy.type = UnitType.Enemy;
        Set(battle, "player", unit); Set(battle, "turnDelay", .01f);
        playerGo.SetActive(true); battle.AddTurn(enemy); battle.StartTurn();

        var palette = Make("Palette", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
        var heal = UI<HealUI>(palette.transform);
        var managerGo = Make("UIManager"); managerGo.SetActive(false);
        var manager = managerGo.AddComponent<PlayerUIManager>();
        Set(manager, "player", player); Set(manager, "buttonGroup", palette.GetComponent<CanvasGroup>());
        managerGo.SetActive(true);

        var action = new HealAction();
        float opacity = 0f;
        for (int count = 1; count <= 4; count++)
        {
            yield return new WaitUntil(() => player.CanAct);
            Assert.That(action.PlayAction(player, null, null), Is.True);
            Assert.That(heal.DestructionStacks, Is.EqualTo(count));
            var crack = heal.transform.Find("Destruction Crack").GetComponent<Image>();
            Assert.That(crack.sprite.name, Is.EqualTo($"Crack{Math.Min(count, 3)}"));
            Assert.That(crack.color.a, Is.GreaterThan(opacity));
            Assert.That(heal.CanEquip, Is.True);
            opacity = crack.color.a;
        }
    }

    [UnityTest] public IEnumerator FocusMovesTheButtonAndBodyOutlinesBeforeSubmit()
    {
        var events = Make("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();
        var camera = Make("Battle camera", typeof(Camera)).GetComponent<Camera>();
        camera.tag = "MainCamera";
        camera.orthographic = true;
        camera.transform.position = new Vector3(0f, 0f, -10f);
        var (player, _) = StartAttackTurn(0f);
        var visual = Make("Visual", typeof(SpriteRenderer), typeof(SpriteLibrary), typeof(Animator));
        visual.transform.SetParent(player.transform);
        var bodyRenderer = visual.GetComponent<SpriteRenderer>();
        var appearance = visual.AddComponent<PlayerAppearance>();
        var weaponObject = Make("Weapon", typeof(SpriteRenderer), typeof(Animator));
        weaponObject.transform.SetParent(visual.transform, false);
        var weaponRenderer = weaponObject.GetComponent<SpriteRenderer>();
        Set(appearance, "weapon", weaponObject.AddComponent<PlayerWeaponAnimation>());

        var texture = new Texture2D(32, 32);
        var sheetPixels = new Color[32 * 32];
        Array.Fill(sheetPixels, Color.green);
        texture.SetPixels(sheetPixels);
        var framePixels = new Color[8 * 8];
        Array.Fill(framePixels, Color.red);
        texture.SetPixels(4, 4, 8, 8, framePixels);
        texture.Apply();
        var attackBody = Sprite.Create(texture, new Rect(4, 4, 8, 8), new Vector2(.25f, .5f));
        var defendBody = Sprite.Create(texture, new Rect(16, 4, 8, 8), new Vector2(.5f, .5f));
        var library = ScriptableObject.CreateInstance<SpriteLibraryAsset>();
        var outlineMaterial = new Material(Shader.Find("Sprites/Default"));
        owned.AddRange(new Object[] { texture, attackBody, defendBody, library, outlineMaterial });
        library.AddCategoryLabel(attackBody, "Body", "Attack");
        library.AddCategoryLabel(defendBody, "Body", "Defend");
        library.AddCategoryLabel(attackBody, "Weapon", "Attack");
        visual.GetComponent<SpriteLibrary>().spriteLibraryAsset = library;
#if UNITY_EDITOR
        var attackNextFrame = Sprite.Create(texture, new Rect(4, 16, 8, 8), new Vector2(.25f, .5f));
        var idle = new AnimationClip();
        UnityEditor.AnimationUtility.SetObjectReferenceCurve(idle,
            UnityEditor.EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite"),
            new[]
            {
                new UnityEditor.ObjectReferenceKeyframe { time = 0f, value = attackBody },
                new UnityEditor.ObjectReferenceKeyframe { time = .5f, value = attackNextFrame },
                new UnityEditor.ObjectReferenceKeyframe { time = 1f, value = attackNextFrame }
            });
        var controller = new UnityEditor.Animations.AnimatorController();
        controller.AddLayer("Base Layer");
        var stateMachine = controller.layers[0].stateMachine;
        var attackState = stateMachine.AddState("Attack");
        attackState.motion = idle;
        var swordIdleState = stateMachine.AddState("SwordIdle");
        swordIdleState.motion = idle;
        var animator = visual.GetComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.enabled = false;
        var weaponAnimator = weaponObject.GetComponent<Animator>();
        weaponAnimator.runtimeAnimatorController = controller;
        weaponAnimator.enabled = false;
        owned.AddRange(new Object[] { attackNextFrame, idle, attackState, swordIdleState, stateMachine, controller });
#endif

        var row = Make("Row", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
        var attack = UI<AttackUI>(row.transform);
        var defend = UI<DefendUI>(row.transform);
        var health = UI<HealthBarUI>(row.transform);
        health.UISo.uiType = UIType.HealthBar;
        var frame = Make("Health frame", typeof(Image)).GetComponent<Image>();
        frame.transform.SetParent(health.transform, false);
        var heart = Make("Health heart", typeof(Image)).GetComponent<Image>();
        heart.transform.SetParent(health.transform, false);
        health.GetComponent<Button>().targetGraphic = frame;
        typeof(PlayableUI).GetField("additionalFocusGraphic", Private).SetValue(health, heart);
        health.gameObject.SetActive(false);
        defend.UISo.uiType = UIType.Defend;
        attack.UISo.selectionArrowColor = Color.red;
        defend.UISo.selectionArrowColor = Color.blue;
        ((RectTransform)attack.transform).anchoredPosition = new Vector2(-150f, 65f);
        ((RectTransform)defend.transform).anchoredPosition = new Vector2(150f, -65f);
        var managerObject = Make("UIManager");
        managerObject.SetActive(false);
        var manager = managerObject.AddComponent<PlayerUIManager>();
        Set(manager, "player", player);
        Set(manager, "buttonGroup", row.GetComponent<CanvasGroup>());
        Set(manager, "firstSelectedButton", attack.GetComponent<Button>());
        Set(manager, "focusOutlineMaterial", outlineMaterial);
        var focusUIShader = Shader.Find("UI/DLJ/UIFocusOutlineCanvas_DLJ");
        Assert.That(focusUIShader, Is.Not.Null);
        Set(manager, "focusUIShader", focusUIShader);
        var attackImage = attack.GetComponent<Image>();
        Material originalUIMaterial = attackImage.material;
        managerObject.SetActive(true);

        yield return null;
        yield return null;
        var attackOutline = attack.GetComponent<Outline>();
        Assert.That(attackOutline != null && attackOutline.enabled, Is.True, "Initial focus draws the button outline");
        Assert.That(attackImage.material.shader, Is.SameAs(focusUIShader));
#if UNITY_EDITOR
        UnityEditor.ShaderUtil.CompilePass(attackImage.material, 0, true);
        Assert.That(UnityEditor.ShaderUtil.ShaderHasError(focusUIShader), Is.False);
        Assert.That(UnityEditor.AssetDatabase.TryGetGUIDAndLocalFileIdentifier(focusUIShader, out string _, out long shaderId), Is.True);
        Assert.That(shaderId, Is.EqualTo(-6465566751694194690L), "The scene must point to the imported Canvas shader");
#endif
        Canvas.ForceUpdateCanvases();
        var meshUVs = new List<Vector4>();
        attackImage.canvasRenderer.GetMesh().GetUVs(0, meshUVs);
        Assert.That(meshUVs.Exists(uv => uv.z == 1f), Is.True, "Outline geometry uses alpha-only texture sampling");
        Assert.That(meshUVs.Exists(uv => uv.z == 0f), Is.True, "Button geometry still samples the original color");
        var preview = Array.Find(visual.GetComponentsInChildren<SpriteRenderer>(),
            renderer => renderer != bodyRenderer && renderer != weaponRenderer);
        Assert.That(preview, Is.Not.Null);
        var arrow = row.transform.Find("Player Selection Arrow (DLJ)")?.GetComponent<Graphic>();
        Assert.That(arrow, Is.Not.Null, "Focus must draw the arrow before the player is confirmed");
        Assert.That(arrow.color, Is.EqualTo(Color.red));
        Assert.That(arrow.canvasRenderer.GetMesh().vertexCount, Is.GreaterThan(0));
        Assert.That(preview.sharedMaterial, Is.SameAs(outlineMaterial));
        Assert.That(preview.sprite.rect.Contains(attackBody.rect.min - Vector2.one), Is.True,
            "The preview includes transparent space outside the sprite's original rect");
        Assert.That(preview.sprite.rect.position + preview.sprite.pivot, Is.EqualTo(attackBody.rect.position + attackBody.pivot));
#if UNITY_EDITOR
        yield return new WaitForSeconds(.6f);
        Assert.That(preview.sprite.rect.center, Is.EqualTo(attackNextFrame.rect.center),
            "The focused outline follows the next idle animation frame");
        Assert.That(bodyRenderer.sprite, Is.Null, "Preview animation must leave the equipped renderer untouched");
        Assert.That(preview.sprite.rect.position + preview.sprite.pivot,
            Is.EqualTo(attackNextFrame.rect.position + attackNextFrame.pivot));
#endif
        var outlineProperties = new MaterialPropertyBlock();
        preview.GetPropertyBlock(outlineProperties);
        Assert.That(outlineProperties.GetFloat("_OutlineThickness"), Is.EqualTo(1f));

        Move(events, MoveDirection.Right, Vector2.right);
        yield return null;
        yield return null;
        Assert.That(attackOutline.enabled, Is.False);
        Assert.That(attackImage.material, Is.SameAs(originalUIMaterial));
        Assert.That(defend.GetComponent<Outline>().enabled, Is.True);
        Assert.That(preview.sprite.rect.center, Is.EqualTo(defendBody.rect.center));
        arrow = row.transform.Find("Player Selection Arrow (DLJ)")?.GetComponent<Graphic>();
        Assert.That(arrow, Is.Not.Null);
        Assert.That(arrow.color, Is.EqualTo(Color.blue), "The arrow must follow the new focus");
        Assert.That(bodyRenderer.sprite, Is.Null);
        Assert.That(player.BodyUI, Is.Null);
        Assert.That(manager.CurrentStep, Is.EqualTo(SelectionStep.Player));

        events.SetSelectedGameObject(null);
        yield return null;
        yield return null;
        Assert.That(defend.GetComponent<Outline>().enabled, Is.False);
        Assert.That(preview.enabled, Is.False);
        Assert.That(row.transform.Find("Player Selection Arrow (DLJ)"), Is.Null);

        events.SetSelectedGameObject(defend.gameObject);
        ExecuteEvents.Execute(defend.gameObject, new BaseEventData(events), ExecuteEvents.submitHandler);
        yield return null;
        yield return null;
        Assert.That(manager.CurrentStep, Is.EqualTo(SelectionStep.Weapon));
        Assert.That(bodyRenderer.sprite, Is.SameAs(defendBody));
        Assert.That(preview.enabled, Is.False, "Submitting keeps the equipped body and clears its focus preview");
        Assert.That(defend.GetComponent<Outline>().enabled, Is.False);
        Assert.That(attackOutline.enabled, Is.True, "The next focused button gets the outline after submit");
        Assert.That(weaponRenderer.sprite, Is.SameAs(attackBody));
        var weaponPreview = Array.Find(weaponObject.GetComponentsInChildren<SpriteRenderer>(true),
            renderer => renderer != weaponRenderer);
        Assert.That(weaponPreview, Is.Not.Null, "A focused weapon must have a visible outline renderer");
        Assert.That(weaponPreview.enabled, Is.True);
        Assert.That(weaponPreview.sharedMaterial, Is.SameAs(outlineMaterial));
        var outlinedWeapon = weaponPreview.sprite;
        Assert.That(outlinedWeapon.rect.size, Is.EqualTo(attackBody.rect.size + new Vector2(8f, 8f)));
        Assert.That(outlinedWeapon.pivot, Is.EqualTo(attackBody.pivot + new Vector2(4f, 4f)));
        Assert.That(outlinedWeapon.texture.GetPixel(4, 4), Is.EqualTo(Color.red));
        Assert.That(outlinedWeapon.texture.GetPixel(3, 4).a, Is.Zero, "The outline gutter must not include adjacent sprites");
        Assert.That(outlinedWeapon.texture.GetPixel(12, 4).a, Is.Zero);
        Assert.That(weaponRenderer.forceRenderingOff, Is.True);
        Assert.That(player.WeaponUI, Is.Null, "Focusing a weapon must not commit it");
        Assert.That(row.transform.Find("Player Selection Arrow (DLJ)").GetComponent<Graphic>().color,
            Is.EqualTo(Color.blue), "The equipped player keeps its arrow while choosing a weapon");
#if UNITY_EDITOR
        yield return new WaitForSeconds(.6f);
        Assert.That(weaponRenderer.sprite, Is.SameAs(attackNextFrame));
        Assert.That(weaponPreview.sprite, Is.Not.SameAs(outlinedWeapon));
        Assert.That(weaponPreview.sprite.rect.size, Is.EqualTo(attackNextFrame.rect.size + new Vector2(8f, 8f)));
#endif

        health.gameObject.SetActive(true);
        events.SetSelectedGameObject(health.gameObject);
        yield return null;
        yield return null;
        Assert.That(frame.GetComponent<Outline>().enabled, Is.True);
        Assert.That(heart.GetComponent<Outline>().enabled, Is.True);
        Assert.That(weaponRenderer.sprite, Is.Null, "Leaving a weapon candidate clears its preview");
        Assert.That(weaponPreview.enabled, Is.False);
        Assert.That(weaponRenderer.forceRenderingOff, Is.False);

        events.SetSelectedGameObject(attack.gameObject);
        yield return null;
        yield return null;
        Assert.That(frame.GetComponent<Outline>().enabled, Is.False);
        Assert.That(heart.GetComponent<Outline>().enabled, Is.False);
        ExecuteEvents.Execute(attack.gameObject, new BaseEventData(events), ExecuteEvents.submitHandler);
        yield return null;
        yield return null;
        Assert.That(manager.CurrentStep, Is.EqualTo(SelectionStep.Action));
        Assert.That(weaponRenderer.sprite, Is.SameAs(attackBody), "Confirming a weapon keeps it visible");
        Assert.That(weaponPreview.enabled, Is.False);
        Assert.That(weaponRenderer.forceRenderingOff, Is.False);
    }

    [UnityTest] public IEnumerator EquippedButtonsCanBeFocusedAndSubmittedAsActions()
    {
        var events = Make("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();
        var camera = Make("Camera", typeof(Camera)).GetComponent<Camera>();
        camera.tag = "MainCamera"; camera.orthographic = true; camera.orthographicSize = 5f;
        camera.transform.position = new Vector3(0,0,-10);
        var battle = Make("Battle").AddComponent<TurnManager>();
        var playerGo = Make("Player"); playerGo.SetActive(false);
        var player = playerGo.AddComponent<Player>();
        var unit = playerGo.GetComponent<BattleUnit>(); unit.type = UnitType.Player;
        var enemy = Make("Enemy").AddComponent<BattleUnit>(); enemy.type = UnitType.Enemy;
        Set(battle,"player",unit); Set(battle,"turnDelay",.01f);
        playerGo.SetActive(true); battle.AddTurn(enemy); battle.StartTurn();
        var palette = Make("Palette", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
        var canvas = palette.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 100f;
        canvas.scaleFactor = Screen.height / 1080f;
        var body = UI<DefendUI>(palette.transform); var weapon = UI<HealUI>(palette.transform);
        var top = UI<ActUI>(palette.transform); var bottom = UI<TextBarUI>(palette.transform);
        bottom.gameObject.SetActive(false);
        ((RectTransform)top.transform).anchoredPosition = new Vector2(0, 432f);
        ((RectTransform)bottom.transform).anchoredPosition = new Vector2(0, -432f);
        var managerGo = Make("UIManager"); managerGo.SetActive(false);
        var manager = managerGo.AddComponent<PlayerUIManager>();
        Set(manager,"player",player); Set(manager,"buttonGroup",palette.GetComponent<CanvasGroup>());
        managerGo.SetActive(true); yield return null; Canvas.ForceUpdateCanvases();

        manager.SelectPlayableUI(body); yield return null;
        events.SetSelectedGameObject(top.gameObject);
        Move(events, MoveDirection.Right, Vector2.right);
        Assert.That(events.currentSelectedGameObject, Is.EqualTo(weapon.gameObject),
            "Right from the last button must skip the equipped body");
        Move(events, MoveDirection.Left, Vector2.left);
        Assert.That(events.currentSelectedGameObject, Is.EqualTo(top.gameObject));
        Assert.That(battle.IsPlayerTurn, Is.True);

        manager.SelectPlayableUI(weapon); yield return null;
        Assert.That(events.currentSelectedGameObject, Is.EqualTo(top.gameObject));
        Move(events, MoveDirection.Left, Vector2.left);
        Assert.That(events.currentSelectedGameObject, Is.EqualTo(weapon.gameObject),
            "The equipped weapon becomes a focus target in the action step");
        Move(events, MoveDirection.Left, Vector2.left);
        Assert.That(events.currentSelectedGameObject, Is.EqualTo(body.gameObject),
            "The equipped body becomes a focus target in the action step");

        var pointer = new PointerEventData(events) { button = PointerEventData.InputButton.Left };
        ExecuteEvents.Execute(weapon.gameObject, pointer, ExecuteEvents.pointerDownHandler);
        Assert.That(events.currentSelectedGameObject, Is.EqualTo(weapon.gameObject));
        ExecuteEvents.Execute(body.gameObject, pointer, ExecuteEvents.pointerDownHandler);
        Assert.That(events.currentSelectedGameObject, Is.EqualTo(body.gameObject));

        Move(events, MoveDirection.Up, Vector2.up);
        Assert.That(events.currentSelectedGameObject, Is.EqualTo(body.gameObject),
            "Up must leave focus in place");
        Move(events, MoveDirection.Down, Vector2.down);
        Assert.That(events.currentSelectedGameObject, Is.EqualTo(body.gameObject),
            "Down must leave focus in place");
        Move(events, MoveDirection.Right, Vector2.right);
        Assert.That(events.currentSelectedGameObject, Is.EqualTo(weapon.gameObject));
        Move(events, MoveDirection.Left, Vector2.left);
        Assert.That(events.currentSelectedGameObject, Is.EqualTo(body.gameObject));
        yield return null;
        yield return null;
        Assert.That(events.currentSelectedGameObject, Is.EqualTo(body.gameObject));
        Assert.That(body.GetComponent<Outline>().enabled, Is.True);
        ExecuteEvents.Execute(events.currentSelectedGameObject, new BaseEventData(events), ExecuteEvents.submitHandler);
        Assert.That(player.BodyUI, Is.SameAs(body));
        Assert.That(player.DefenseStats.isDefending, Is.True, "Keyboard submit must execute the equipped defense");
        Assert.That(battle.IsPlayerTurn, Is.False);
        yield return new WaitForSeconds(.1f);
        Assert.That(body.transform.parent, Is.EqualTo(palette.transform));
    }

    [UnityTest] public IEnumerator KUndoesWeaponThenBodyAndRestoresFocus()
    {
        var events = Make("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();
        var (player, _) = StartAttackTurn(0f);
        var camera = Make("Battle camera", typeof(Camera)).GetComponent<Camera>();
        camera.tag = "MainCamera";
        camera.orthographic = true;
        camera.transform.position = new Vector3(0f, 0f, -10f);
        var palette = Make("Palette", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
        var body = UI<DefendUI>(palette.transform);
        var weapon = UI<HealUI>(palette.transform);
        var bodyButton = (RectTransform)body.transform;
        bodyButton.anchoredPosition = new Vector2(150f, 60f);
        var originalBodyPosition = bodyButton.anchoredPosition;
        var originalWeaponPosition = ((RectTransform)weapon.transform).anchoredPosition;
        var bodyGroup = body.gameObject.AddComponent<CanvasGroup>();
        var weaponGroup = weapon.gameObject.AddComponent<CanvasGroup>();
        var bodyColor = new Color(.7f, .6f, 1f, 1f);
        body.GetComponent<Image>().color = bodyColor;
        var paletteColor = new Color(.8f, .7f, .9f, 1f);
        body.UISo.selectionArrowColor = paletteColor;
        body.UISo.uiType = UIType.Defend;
        weapon.UISo.uiType = UIType.Heal;
        var appearanceGo = Make("Appearance", typeof(SpriteRenderer), typeof(SpriteLibrary));
        appearanceGo.transform.SetParent(player.transform);
        var appearance = appearanceGo.AddComponent<PlayerAppearance>();
        var weaponGo = Make("Weapon", typeof(SpriteRenderer));
        weaponGo.transform.SetParent(appearanceGo.transform);
        Set(appearance, "weapon", weaponGo.AddComponent<PlayerWeaponAnimation>());
        var bodyRenderer = appearanceGo.GetComponent<SpriteRenderer>();
        var weaponRenderer = weaponGo.GetComponent<SpriteRenderer>();
        var library = ScriptableObject.CreateInstance<SpriteLibraryAsset>();
        owned.Add(library);
        var idleSprite = Sprite.Create(body.GetComponent<Image>().sprite.texture,
            new Rect(0f, 0f, 25f, 42f), new Vector2(.5f, .5f), 100f);
        owned.Add(idleSprite);
        library.AddCategoryLabel(idleSprite, "Body", "Defend");
        library.AddCategoryLabel(weapon.GetComponent<Image>().sprite, "Weapon", "Heal");
        appearanceGo.GetComponent<SpriteLibrary>().spriteLibraryAsset = library;

        var managerGo = Make("UIManager");
        managerGo.SetActive(false);
        var manager = managerGo.AddComponent<PlayerUIManager>();
        Set(manager, "player", player);
        Set(manager, "buttonGroup", palette.GetComponent<CanvasGroup>());
        managerGo.SetActive(true);
        yield return null;
        Vector3 sourceCenter = bodyButton.TransformPoint(bodyButton.rect.center);
        manager.SelectPlayableUI(body);
        Assert.That(body.transform.parent, Is.EqualTo(palette.transform));
        Assert.That(bodyButton.anchoredPosition, Is.EqualTo(originalBodyPosition));
        Assert.That(bodyGroup.alpha, Is.EqualTo(.3f).Within(.01f));
        Assert.That(weaponGroup.alpha, Is.EqualTo(1f));
        Assert.That(bodyRenderer.color.a, Is.EqualTo(.5f).Within(.01f));
        Assert.That(bodyRenderer.forceRenderingOff, Is.False);
        var arrow = palette.transform.Find("Player Selection Arrow (DLJ)");
        Assert.That(arrow, Is.Not.Null);
        var arrowGraphic = arrow.GetComponent<Graphic>();
        Assert.That(arrowGraphic.color, Is.EqualTo(bodyColor * paletteColor));
        Assert.That(arrowGraphic.raycastTarget, Is.False);
        yield return null;
        var rect = arrowGraphic.rectTransform;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rect,
            camera.WorldToScreenPoint(bodyRenderer.bounds.center), null, out Vector2 playerCenter);
        Vector2 direction = (playerCenter - (Vector2)rect.InverseTransformPoint(sourceCenter)).normalized;
        Canvas.ForceUpdateCanvases();
        var renderer = arrow.GetComponent<CanvasRenderer>();
        Assert.That(renderer, Is.Not.Null);
        var mesh = renderer.GetMesh();
        Assert.That(mesh, Is.Not.Null);
        var vertices = mesh.vertices;
        Assert.That(vertices.Length, Is.GreaterThanOrEqualTo(24), "The guide should render several arrows.");
        Assert.That(Vector2.Dot(vertices[1] - vertices[0], direction), Is.GreaterThan(0f));
        Assert.That(Vector2.Dot(vertices[vertices.Length - 5] - vertices[1], direction), Is.GreaterThan(0f));

        Vector3 previousTip = vertices[1];
        bool movedTowardPlayer = false;
        bool completedLoop = false;
        yield return WaitFor(() =>
        {
            Canvas.ForceUpdateCanvases();
            Vector3 nextTip = renderer.GetMesh().vertices[1];
            float travel = Vector2.Dot(nextTip - previousTip, direction);
            previousTip = nextTip;
            movedTowardPlayer |= travel > .01f;
            completedLoop |= movedTowardPlayer && travel < -.01f;
            return completedLoop;
        });

        manager.SelectPlayableUI(weapon);
        Assert.That(weapon.transform.parent, Is.EqualTo(palette.transform));
        Assert.That(((RectTransform)weapon.transform).anchoredPosition, Is.EqualTo(originalWeaponPosition));
        Assert.That(bodyGroup.alpha, Is.EqualTo(1f));
        Assert.That(weaponGroup.alpha, Is.EqualTo(1f));
        Assert.That(manager.CurrentStep, Is.EqualTo(SelectionStep.Action));
        Assert.That(bodyRenderer.sprite != null && weaponRenderer.sprite != null, Is.True);
        Assert.That(bodyRenderer.color.a, Is.EqualTo(1f));
        Assert.That(arrow.gameObject.activeSelf, Is.False);

        var previousInputBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
        var previousBackgroundBehavior = InputSystem.settings.backgroundBehavior;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        _ = keyboard.kKey.wasPressedThisFrame;
        try
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.K));
            yield return null;
            Assert.That(manager.CurrentStep, Is.EqualTo(SelectionStep.Weapon));
            Assert.That(weapon.transform.parent, Is.EqualTo(palette.transform));
            Assert.That(body.transform.parent, Is.EqualTo(palette.transform));
            Assert.That(bodyGroup.alpha, Is.EqualTo(.3f).Within(.01f));
            Assert.That(weaponGroup.alpha, Is.EqualTo(1f));
            Assert.That(weaponRenderer.sprite, Is.Null);
            Assert.That(bodyRenderer.sprite, Is.Not.Null);
            Assert.That(bodyRenderer.color.a, Is.EqualTo(.5f).Within(.01f));
            Assert.That(arrow.gameObject.activeSelf, Is.True);
            Assert.That(events.currentSelectedGameObject, Is.EqualTo(weapon.gameObject));

            yield return null;
            Assert.That(manager.CurrentStep, Is.EqualTo(SelectionStep.Weapon), "Holding K must undo only one selection");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.K));
            yield return null;
            Assert.That(manager.CurrentStep, Is.EqualTo(SelectionStep.Player));
            Assert.That(body.transform.parent, Is.EqualTo(palette.transform));
            Assert.That(body.transform.GetSiblingIndex(), Is.Zero);
            Assert.That(weapon.transform.GetSiblingIndex(), Is.EqualTo(1));
            Assert.That(bodyRenderer.sprite, Is.Null);
            Assert.That(bodyGroup.alpha, Is.EqualTo(1f));
            Assert.That(bodyRenderer.color.a, Is.EqualTo(1f).Within(.01f));
            Assert.That(events.currentSelectedGameObject, Is.EqualTo(body.gameObject));
            Assert.That(player.CanAct, Is.True);
            Assert.That(arrow == null || !arrow.gameObject.activeSelf, Is.True);
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.editorInputBehaviorInPlayMode = previousInputBehavior;
            InputSystem.settings.backgroundBehavior = previousBackgroundBehavior;
        }
    }

    [Test] public void SettingsActionOpensTheCurrentPanelWithoutConsumingTheTurn()
    {
        var ui = UI<SettingUI>();
        var settings = Make("Settings");
        var destroyed = Make("Destroyed settings");
        Set(ui, "settingsPanel", settings);
        Set(ui, "destroyedPanel", destroyed);
        IPlayerAction action = ui;

        foreach (bool broken in new[] { false, true, false })
        {
            ui.SetDestroyed(broken);
            Assert.That(action.PlayAction(null, null, null), Is.False);
            Assert.That(settings.activeSelf, Is.EqualTo(!broken));
            Assert.That(destroyed.activeSelf, Is.EqualTo(broken));
        }
    }

    [UnityTest] public IEnumerator DialogueKeepsEnemyIntentWhenFocusChanges()
    {
        var (player, enemy) = StartAttackTurn(0f);
        var events = Make("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();
        var palette = Make("Palette", typeof(RectTransform), typeof(CanvasGroup));
        var attack = UI<AttackUI>(palette.transform).GetComponent<Button>();
        var defend = UI<DefendUI>(palette.transform).GetComponent<Button>();
        var dialogue = UI<TextBarUI>();
        var text = Make("Dialogue text");
        text.SetActive(false);
        var label = text.AddComponent<TextMeshProUGUI>();
        Set(dialogue, "dialogueText", label);
        Set(dialogue, "nextAttack", "Incoming attack");

        var managerObject = Make("Player UI");
        managerObject.SetActive(false);
        var manager = managerObject.AddComponent<PlayerUIManager>();
        Set(manager, "player", player);
        Set(manager, "buttonGroup", palette.GetComponent<CanvasGroup>());
        Set(manager, "firstSelectedButton", attack);
        Set(manager, "dialogue", dialogue);
        managerObject.SetActive(true);

        yield return WaitFor(() => label.text == "Incoming attack");
        Assert.That(events.currentSelectedGameObject, Is.EqualTo(attack.gameObject));
        events.SetSelectedGameObject(defend.gameObject);
        yield return null;
        Assert.That(events.currentSelectedGameObject, Is.EqualTo(defend.gameObject));
        Assert.That(label.text, Is.EqualTo("Incoming attack"));

        dialogue.SetEnemyIntent(enemy, "{enemy} changed its attack");
        yield return WaitFor(() => label.text == "Enemy changed its attack");
    }

    [Test] public void DialogueChoicesWrapHorizontally()
    {
        var dialogue = UI<TextBarUI>();
        var text = Make("Choice text");
        text.SetActive(false);
        var label = text.AddComponent<TextMeshProUGUI>();
        Set(dialogue, "dialogueText", label);
        var menu = Make("Dialogue menu").AddComponent<DialogueActionMenu>();
        Set(menu, "dialogue", dialogue);
        var choiceType = typeof(DialogueActionMenu).GetNestedType("Choice", BindingFlags.NonPublic);
        var choices = Array.CreateInstance(choiceType, 4);
        for (int i = 0; i < choices.Length; i++)
        {
            var choice = Activator.CreateInstance(choiceType);
            choiceType.GetField("label").SetValue(choice, $"Choice {i}");
            choices.SetValue(choice, i);
        }
        Set(menu, "choices", choices);
        menu.Open();
        var move = typeof(DialogueActionMenu).GetMethod("Move", Private);

        move.Invoke(menu, new object[] { Vector2.left });
        StringAssert.Contains("> Choice 3", label.text);
        move.Invoke(menu, new object[] { Vector2.right });
        StringAssert.Contains("> Choice 0", label.text);
        move.Invoke(menu, new object[] { Vector2.right });
        move.Invoke(menu, new object[] { Vector2.right });
        StringAssert.Contains("> Choice 2", label.text);
        move.Invoke(menu, new object[] { Vector2.up });
        StringAssert.Contains("> Choice 2", label.text);
        move.Invoke(menu, new object[] { Vector2.down });
        StringAssert.Contains("> Choice 2", label.text);
    }

    static void Move(EventSystem events, MoveDirection direction, Vector2 vector)
    {
        var axis = new AxisEventData(events) { moveDir = direction, moveVector = vector };
        ExecuteEvents.Execute(events.currentSelectedGameObject, axis, ExecuteEvents.moveHandler);
    }
}
