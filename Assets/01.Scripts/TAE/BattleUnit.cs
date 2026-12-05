using _01.Scripts.TAE.Agents;
using UnityEngine;

namespace _01.Scripts.TAE
{
    public enum UnitType { Player, Enemy, Boss }

    [RequireComponent(typeof(HealthModule))]
    public class BattleUnit : MonoBehaviour
    {
        public UnitType type;
        public Attacker AttackCompo { get; private set; }
        public HealthModule HealthCompo { get; private set; }
        public bool IsAlive => isActiveAndEnabled && HealthCompo != null && !HealthCompo.IsDead;

        private void Awake()
        {
            AttackCompo = GetComponent<Attacker>();
            if (AttackCompo == null && !TryGetComponent<Player>(out _))
                AttackCompo = gameObject.AddComponent<Attacker>();
            HealthCompo = GetComponent<HealthModule>();
        }
    }
}
