using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class KTH_TalkUI : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text bossText;
    [SerializeField] private Button[] buttons;

    [SerializeField] private float fadeTime = 0.25f;
    [SerializeField] private float charsPerSec = 40f;
    [SerializeField] private float buttonDelay = 0.08f;

    private CanvasGroup group;
    private CanvasGroup[] buttonGroups;
    private Vector3 panelScale;
    private Vector3[] buttonScales;
    private Sequence seq;
    private bool ready;

    private void Awake()
    {
        group = panel.TryGetComponent(out CanvasGroup g) ? g : panel.AddComponent<CanvasGroup>();
        panelScale = panel.transform.localScale;

        buttonGroups = new CanvasGroup[buttons.Length];
        buttonScales = new Vector3[buttons.Length];
        for (int i = 0; i < buttons.Length; i++)
        {
            GameObject b = buttons[i].gameObject;
            buttonGroups[i] = b.TryGetComponent(out CanvasGroup bg) ? bg : b.AddComponent<CanvasGroup>();
            buttonScales[i] = b.transform.localScale;
        }

        panel.SetActive(false);
    }

    private void Update()
    {
        if (panel.activeSelf && ready && EventSystem.current.currentSelectedGameObject == null)
            Select(buttons[0]);
    }

    public void Show(Color selectColor,KTH_TextSo so, Action<bool> onSelect)
    {
        seq?.Kill();
        ready = false;
        panel.SetActive(true);

        group.alpha = 0f;
        panel.transform.localScale = panelScale * 0.9f;

        bossText.text = so.text;
        bossText.ForceMeshUpdate();
        int chars = bossText.textInfo.characterCount;
        bossText.maxVisibleCharacters = 0;
        float textTime = chars / Mathf.Max(1f, charsPerSec);

        seq = DOTween.Sequence().SetLink(panel).SetUpdate(true);
        seq.Append(group.DOFade(1f, fadeTime));
        seq.Join(panel.transform.DOScale(panelScale, fadeTime).SetEase(Ease.OutBack));
        seq.Append(DOTween.To(() => bossText.maxVisibleCharacters, v => bossText.maxVisibleCharacters = v, chars, textTime)
            .SetEase(Ease.Linear));

        for (int i = 0; i < buttons.Length; i++)
        {
            int index = i;
            buttons[i].GetComponentInChildren<TMP_Text>().text = so.choices[i];
            buttons[i].onClick.RemoveAllListeners();
            ColorBlock cb = buttons[i].colors;
            cb.selectedColor = selectColor;
            buttons[i].colors = cb;
            buttons[i].onClick.AddListener(() =>
            {
                if (!ready) return;
                ready = false;
                EventSystem.current.SetSelectedGameObject(null);

                seq?.Kill();
                seq = DOTween.Sequence().SetLink(panel).SetUpdate(true)
                    .Append(group.DOFade(0f, fadeTime))
                    .Join(panel.transform.DOScale(panelScale * 0.95f, fadeTime).SetEase(Ease.InQuad))
                    .OnComplete(() =>
                    {
                        panel.SetActive(false);
                        panel.transform.localScale = panelScale;
                        onSelect(index == so.answer);
                    });
            });

            buttonGroups[i].alpha = 0f;
            buttons[i].transform.localScale = buttonScales[i] * 0.8f;
            float at = fadeTime + textTime + i * buttonDelay;
            seq.Insert(at, buttonGroups[i].DOFade(1f, 0.2f));
            seq.Insert(at, buttons[i].transform.DOScale(buttonScales[i], 0.25f).SetEase(Ease.OutBack));
        }

        seq.OnComplete(() =>
        {
            ready = true;
            Select(buttons[0]);
        });
    }

    private void Select(Button button)
    {
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(button.gameObject);
    }
}
