using System;
using UnityEngine;
using UnityEngine.Playables;

public class KTH_TimeLineDial : MonoBehaviour
{
    [SerializeField]private RPGDialogueSO dialogue;

    [SerializeField]private RPGDialogueView  view;
    [SerializeField]private GameObject dialogueWindow;
    private PlayableDirector pd;

    private bool isWaiting = false;

    private void Awake()
    {
        pd = GetComponent<PlayableDirector>();
    }

    public void ShowDialogue()
    {
        ShowDialogue(dialogue);
    }
    
    public void ShowDialogue(RPGDialogueSO so)
    {
        if (!view.TryBeginDialogue(so))
        {
            return;
        }
        
        isWaiting = true;
        pd.playableGraph.GetRootPlayable(0).SetSpeed(0);
    }

    private void Update()
    {
        if (!isWaiting || dialogueWindow.activeSelf)
        {
            return;
        }

        isWaiting = false;
        pd.playableGraph.GetRootPlayable(0).SetSpeed(1);
    }
}
