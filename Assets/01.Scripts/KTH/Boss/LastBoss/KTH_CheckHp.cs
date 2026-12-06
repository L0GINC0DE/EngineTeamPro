using _01.Scripts.TAE.Agents;
using UnityEngine;

public class KTH_CheckHp : MonoBehaviour
{
    [SerializeField] private KTH_Boss phase1;
    [SerializeField] private KTH_Boss phase2;
    [SerializeField] private HealthModule hm;
    [Range(0, 1)]
    [SerializeField] private float phaseRatio = 0.5f;
    [SerializeField] private string phaseTrigger = "IsPhaseShift";

    private bool changed;

    private void Awake()
    {
        phase1.enabled = true;
        phase2.enabled = false;
        hm = GetComponent<HealthModule>();
    }

    private void OnEnable()
    {
        hm.ModifyIncomingDamage = ResolveDamage;
        hm.OnHealthChanged += Check;
    }

    private void OnDisable()
    {
        if (hm.ModifyIncomingDamage == ResolveDamage) hm.ModifyIncomingDamage = null;
        hm.OnHealthChanged -= Check;
    }

    private int ResolveDamage(int damage)
    {
        int current = hm.CurrentHealth;
        if (changed) return current;

        // Leave the boss alive when the hit triggers the phase change.
        if (current == 1) EnterSecondPhase();
        return Mathf.Min(damage, current - 1);
    }

    private void Check(int prev, int next)
    {
        if (changed || next > Mathf.Max(1f, hm.MaxHealth * phaseRatio)) return;

        EnterSecondPhase();
    }

    private void EnterSecondPhase()
    {
        changed = true;
        phase1.enabled = false;
        phase2.enabled = true;

        Animator animator = GetComponentInChildren<Animator>();
        if (animator != null && !string.IsNullOrEmpty(phaseTrigger))
            animator.SetTrigger(phaseTrigger);
    }
}
