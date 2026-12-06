using UnityEngine;

public enum UIType
{
    Attack,
    Defend,
    Act,
    Heal,
    HealthBar,
    Setting,
    TextBar
}

[CreateAssetMenu(fileName = "PlayableUISO", menuName = "Scriptable Objects/PlayableUISO")]
public class PlayableUISO : ScriptableObject
{
    [Header("UI")]
    public UIType uiType;
    public string displayName;
    [ColorUsage(false)] public Color selectionArrowColor = Color.white;
    
    [Header("Stats")]
    public int damage;
    public int defend;
    public int utility;

    [Header("Weapon Attack")]
    [Min(0f)] public float attackTimingMultiplier = 1.5f;
}
