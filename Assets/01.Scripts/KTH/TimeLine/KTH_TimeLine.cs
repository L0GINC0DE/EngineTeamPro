using System;
using UnityEngine;
using UnityEngine.Playables;

public class KTH_TimeLine : MonoBehaviour
{
    private PlayableDirector pd;
    [SerializeField] private Vector3 size;
    [SerializeField] private LayerMask layer;
    [SerializeField] private RPGCMovement pm;
    private bool isStarted = false;
    
    private void Start()
    {
        pd = GetComponent<PlayableDirector>();
    }

    private void Update()
    {
        if (isStarted) return;
        
        Collider2D hit=Physics2D.OverlapBox(transform.position,size,0f,layer);

         if (hit != null)
         {
             isStarted=true;
             pm.enabled = false;
             pd.Play();
         }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(transform.position,size);
    }
}
