using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class KTH_RhythmGame : MonoBehaviour
{
    private enum NoteType { Tap, Double, Shift, Hold }

    private class Note
    {
        public NoteType type;
        public int lane;
        public int shiftTo;
        public float time;
        public float holdEnd;
        public int hp = 1;
        public bool shifted;
        public float shiftStart;
        public float shiftFromX;
        public bool holding;
        public bool done;
        public RectTransform rt;
    }

    [SerializeField] private GameObject panel;
    [SerializeField] private RectTransform[] lanes = new RectTransform[3];
    [SerializeField] private RectTransform judgeLine;
    [SerializeField] private RectTransform notePrefab;
    [SerializeField] private TMP_Text judgeText;
    [SerializeField] private KeyCode[] keys = { KeyCode.LeftArrow, KeyCode.DownArrow, KeyCode.RightArrow };

    [SerializeField] private float bpm = 120f;
    [SerializeField] private int fallBeats = 6;
    [SerializeField] private float startDelay = 0.5f;
    [SerializeField, Range(0.05f, 1f)] private float hopTime = 0.4f;

    [SerializeField] private float perfectWindow = 0.08f;
    [SerializeField] private float goodWindow = 0.18f;

    [SerializeField] private Color tapColor = Color.white;
    [SerializeField] private Color doubleColor = new(0.55f, 0.55f, 0.55f);
    [SerializeField] private Color shiftColor = new(0.8f, 0.8f, 0.8f);
    [SerializeField] private Color holdColor = new(1f, 1f, 1f, 0.7f);

    [SerializeField] private float introTime = 0.35f;
    [SerializeField] private float laneDelay = 0.08f;

    private readonly List<Note> notes = new();
    private Action<int, int, int> onEnd;
    private float timer;
    private float beatLen;
    private int lastBeat;
    private int perfect, good, miss, combo;
    private bool playing;

    private CanvasGroup group;
    private CanvasGroup[] laneGroups;
    private Vector3 panelScale;
    private Vector3 judgeScale;
    private Sequence seq;

    private void Awake()
    {
        group = panel.TryGetComponent(out CanvasGroup g) ? g : panel.AddComponent<CanvasGroup>();
        panelScale = panel.transform.localScale;
        judgeScale = judgeLine.localScale;

        laneGroups = new CanvasGroup[lanes.Length];
        for (int i = 0; i < lanes.Length; i++)
        {
            GameObject l = lanes[i].gameObject;
            laneGroups[i] = l.TryGetComponent(out CanvasGroup lg) ? lg : l.AddComponent<CanvasGroup>();
        }

        panel.SetActive(false);
        for (int i = 0; i < lanes.Length && i < keys.Length; i++)
            MakeKeyLabel(lanes[i], keys[i]);
    }

    private void MakeKeyLabel(RectTransform lane, KeyCode key)
    {
        GameObject go = new GameObject("Key", typeof(RectTransform));
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(lane, false);

        float line = lane.InverseTransformPoint(judgeLine.position).y;
        float bottom = lane.rect.yMin;
        rt.sizeDelta = new Vector2(lane.rect.width, Mathf.Max(20f, line - bottom));
        rt.localPosition = new Vector3(0, (line + bottom) * 0.5f, 0);

        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        if (judgeText != null) tmp.font = judgeText.font;
        tmp.text = KeyName(key);
        tmp.fontSize = 28;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(1f, 1f, 1f, 0.8f);
        tmp.raycastTarget = false;
    }

    private static string KeyName(KeyCode key)
    {
        return key switch
        {
            KeyCode.LeftArrow => "←",
            KeyCode.RightArrow => "→",
            KeyCode.UpArrow => "↑",
            KeyCode.DownArrow => "↓",
            _ => key.ToString()
        };
    }

    public void Play(int count, Action<int, int, int> onEnd)
    {
        this.onEnd = onEnd;
        beatLen = 60f / bpm;
        timer = 0f;
        lastBeat = -1;
        perfect = good = miss = combo = 0;

        foreach (Note n in notes)
            if (n.rt != null) Destroy(n.rt.gameObject);
        MakeChart(count);

        if (judgeText != null) judgeText.text = "";
        for (Transform t = panel.transform; t != null && !t.gameObject.activeInHierarchy; t = t.parent)
            t.gameObject.SetActive(true);
        playing = false;

        seq?.Kill();
        judgeLine.DOKill();
        group.alpha = 0f;
        panel.transform.localScale = panelScale * 0.9f;
        judgeLine.localScale = new Vector3(0f, judgeScale.y, judgeScale.z);

        seq = DOTween.Sequence().SetLink(panel).SetUpdate(true);
        seq.Append(group.DOFade(1f, introTime));
        seq.Join(panel.transform.DOScale(panelScale, introTime).SetEase(Ease.OutBack));

        for (int i = 0; i < laneGroups.Length; i++)
        {
            laneGroups[i].alpha = 0f;
            seq.Insert(introTime * 0.5f + i * laneDelay, laneGroups[i].DOFade(1f, 0.2f));
        }

        float lineAt = introTime * 0.5f + laneGroups.Length * laneDelay;
        seq.Insert(lineAt, judgeLine.DOScale(judgeScale, 0.25f).SetEase(Ease.OutCubic));
        seq.OnComplete(() => playing = true);
    }

    private void MakeChart(int count)
    {
        notes.Clear();
        float[] free = new float[lanes.Length];
        float beat = 0f;

        for (int i = 0; i < count; i++)
        {
            int lane = FreeLane(free, beat);
            if (lane < 0)
            {
                beat += 1f;
                i--;
                continue;
            }

            Note n = new Note { lane = lane, type = RandomType() };
            n.time = startDelay + (fallBeats + beat) * beatLen;

            if (n.type == NoteType.Shift)
            {
                n.shiftTo = lane == 0 ? 1 : lane == lanes.Length - 1 ? lane - 1 : lane + (UnityEngine.Random.value < 0.5f ? -1 : 1);
                if (free[n.shiftTo] > beat) n.type = NoteType.Tap;
                else free[n.shiftTo] = beat + 1f;
            }

            if (n.type == NoteType.Double)
            {
                n.hp = 2;
                free[lane] = beat + 3f;
            }
            else if (n.type == NoteType.Hold)
            {
                float len = UnityEngine.Random.Range(2, 4);
                n.holdEnd = n.time + len * beatLen;
                free[lane] = beat + len + 1f;
            }
            else
            {
                free[lane] = beat + 1f;
            }

            notes.Add(n);

            float r = UnityEngine.Random.value;
            beat += r < 0.15f ? 0.5f : r < 0.85f ? 1f : 2f;
        }
    }

    private int FreeLane(float[] free, float beat)
    {
        List<int> list = new();
        for (int i = 0; i < free.Length; i++)
            if (free[i] <= beat) list.Add(i);
        return list.Count == 0 ? -1 : list[UnityEngine.Random.Range(0, list.Count)];
    }

    private NoteType RandomType()
    {
        float r = UnityEngine.Random.value;
        if (r < 0.5f) return NoteType.Tap;
        if (r < 0.65f) return NoteType.Double;
        if (r < 0.8f) return NoteType.Shift;
        return NoteType.Hold;
    }

    private void Update()
    {
        if (!playing) return;
        timer += Time.deltaTime;

        int beat = Mathf.FloorToInt((timer - startDelay) / beatLen);
        if (beat != lastBeat && beat >= 0)
        {
            lastBeat = beat;
            judgeLine.DOKill(true);
            judgeLine.DOPunchScale(new Vector3(0.04f, 1f, 0f), 0.15f, 1);
        }

        for (int i = 0; i < lanes.Length && i < keys.Length; i++)
            if (Input.GetKeyDown(keys[i])) Press(i);

        foreach (Note n in notes)
        {
            if (n.done) continue;
            float left = (n.time - timer) / beatLen;

            if (n.rt == null)
            {
                if (left > fallBeats) continue;
                Spawn(n);
            }

            if (n.type == NoteType.Shift && !n.shifted && left <= 2f)
            {
                n.shifted = true;
                n.shiftStart = timer;
                n.shiftFromX = lanes[n.shiftTo].InverseTransformPoint(lanes[n.lane].position).x;
                n.lane = n.shiftTo;
                n.rt.SetParent(lanes[n.lane], false);
            }

            if (n.holding) Hold(n);
            else if (timer > n.time + goodWindow)
            {
                int left2 = n.type == NoteType.Hold ? 2 : n.hp;
                for (int k = 0; k < left2; k++) Grade(n.lane, 2);
                Finish(n);
            }

            if (!n.done) Move(n);
        }

        if (notes.TrueForAll(n => n.done)) End();
    }

    private void Spawn(Note n)
    {
        n.rt = Instantiate(notePrefab, lanes[n.lane]);
        n.rt.GetComponent<Image>().color = n.type switch
        {
            NoteType.Double => doubleColor,
            NoteType.Shift => shiftColor,
            NoteType.Hold => holdColor,
            _ => tapColor
        };
    }

    private void Move(Note n)
    {
        float head = Y(n.lane, n.holding ? 0f : (n.time - timer) / beatLen);
        float h = notePrefab.sizeDelta.y;

        if (n.type == NoteType.Hold)
        {
            float tail = Y(n.lane, (n.holdEnd - timer) / beatLen);
            float size = Mathf.Max(h, tail - head + h);
            n.rt.sizeDelta = new Vector2(n.rt.sizeDelta.x, size);
            n.rt.localPosition = new Vector3(0, head - h * 0.5f + size * 0.5f, 0);
            return;
        }

        float x = 0f;
        if (n.shifted)
        {
            float t = (timer - n.shiftStart) / Mathf.Max(0.01f, hopTime * beatLen);
            x = Mathf.Lerp(n.shiftFromX, 0f, Smooth(t));
        }
        n.rt.localPosition = new Vector3(x, head, 0);
    }

    private float Y(int lane, float beatsLeft)
    {
        float f = Mathf.Floor(beatsLeft);
        float frac = beatsLeft - f;
        float step = frac < hopTime ? f + 1f - Smooth(1f - frac / hopTime) : f + 1f;
        step = Mathf.Clamp(step, 0f, fallBeats);

        RectTransform l = lanes[lane];
        float top = l.rect.yMax;
        float line = l.InverseTransformPoint(judgeLine.position).y;
        return Mathf.LerpUnclamped(line, top, step / fallBeats);
    }

    private static float Smooth(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    private void Press(int lane)
    {
        Note target = null;
        foreach (Note n in notes)
        {
            if (n.done || n.holding || n.lane != lane || n.rt == null) continue;
            if (Mathf.Abs(n.time - timer) > goodWindow) continue;
            target = n;
            break;
        }
        if (target == null) return;

        Grade(lane, Mathf.Abs(target.time - timer) <= perfectWindow ? 0 : 1);

        switch (target.type)
        {
            case NoteType.Double:
                target.hp--;
                if (target.hp > 0) target.time += 2f * beatLen;
                else Finish(target);
                break;
            case NoteType.Hold:
                target.holding = true;
                break;
            default:
                Finish(target);
                break;
        }
    }

    private void Hold(Note n)
    {
        bool down = Input.GetKey(keys[n.lane]);

        if (timer >= n.holdEnd)
        {
            Grade(n.lane, 0);
            Finish(n);
        }
        else if (!down)
        {
            Grade(n.lane, timer >= n.holdEnd - goodWindow ? 1 : 2);
            Finish(n);
        }
    }

    private void Grade(int lane, int grade)
    {
        if (grade == 0) perfect++;
        else if (grade == 1) good++;
        else miss++;

        combo = grade == 2 ? 0 : combo + 1;
        if (grade != 2) Flash(lane);

        if (judgeText != null)
        {
            string g = grade == 0 ? "Perfect" : grade == 1 ? "Good" : "Miss";
            judgeText.text = combo > 1 ? $"{g}\n{combo}" : g;
            judgeText.transform.DOKill(true);
            judgeText.transform.DOPunchScale(Vector3.one * 0.2f, 0.15f, 1);
        }
    }

    private void Flash(int lane)
    {
        RectTransform l = lanes[lane];
        GameObject go = new GameObject("Hit", typeof(RectTransform), typeof(Image));
        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(l, false);
        rt.sizeDelta = new Vector2(l.rect.width, notePrefab.sizeDelta.y);
        rt.localPosition = new Vector3(0, l.InverseTransformPoint(judgeLine.position).y, 0);

        Image img = go.GetComponent<Image>();
        img.raycastTarget = false;
        img.DOFade(0f, 0.2f).SetLink(go);
        rt.DOScale(new Vector3(1.3f, 2f, 1f), 0.2f).SetLink(go).OnComplete(() => Destroy(go));
    }

    private void Finish(Note n)
    {
        n.done = true;
        n.holding = false;
        if (n.rt != null) Destroy(n.rt.gameObject);
    }

    private void End()
    {
        playing = false;

        seq?.Kill();
        seq = DOTween.Sequence().SetLink(panel).SetUpdate(true)
            .Append(group.DOFade(0f, introTime))
            .Join(panel.transform.DOScale(panelScale * 1.05f, introTime).SetEase(Ease.InQuad))
            .OnComplete(() =>
            {
                panel.SetActive(false);
                panel.transform.localScale = panelScale;
                onEnd?.Invoke(perfect, good, miss);
            });
    }
}
