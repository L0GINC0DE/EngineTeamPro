using UnityEngine;

public class SettingUI : DisplayActionUI
{
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject destroyedPanel;

    protected override bool CanUse => true;
    protected override void Display()
    {
        GameObject panel = IsDestroyed ? destroyedPanel : settingsPanel;
        if (panel != null) panel.SetActive(true);
    }

    public override void SetDestroyed(bool destroyed)
    {
        base.SetDestroyed(destroyed);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (destroyedPanel != null) destroyedPanel.SetActive(false);
    }
}
