using _01.Scripts.TAE.Agents;
using _01.Scripts.TAE.Managers;
using UnityEngine;

public class HealAction : IPlayerAction
{
    public bool PlayAction(Player owner, PlayableUI playerUI, PlayableUI weaponUI)
    {
        if (owner == null || !owner.CanAct) return false;

        HealthModule health = owner.BattleUnit.HealthCompo;
        health.Heal(Mathf.RoundToInt(health.MaxHealth * 0.5f));
        PlayerUIManager.Instance?.AddDestructionStack(owner);
        TurnManager.Instance.EndTurn();
        return !TurnManager.Instance.IsPlayerTurn;
    }
}
