using System.Collections;
using _01.Scripts.TAE.Agents;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class ParryTests
{
    [Test]
    public void LegacyReductionWorksWithoutEquipmentStats()
    {
        var attack = new KTH_AttackBundle { baseDamage = 20f, parryable = false };

        var result = KTH_DefenseCalculator.Calculate(attack, true, 1, null);

        Assert.That(result.damage, Is.EqualTo(10));
        Assert.That(result.succeeded, Is.True);
        Assert.That(result.parried, Is.False);
    }

    [TestCase(DLJ_ParryMode.Unparryable, true, 20, 0)]
    [TestCase(DLJ_ParryMode.Block, true, 0, 0)]
    [TestCase(DLJ_ParryMode.Block, false, 20, 0)]
    [TestCase(DLJ_ParryMode.Reduce, true, 10, 0)]
    [TestCase(DLJ_ParryMode.Reduce, false, 20, 0)]
    [TestCase(DLJ_ParryMode.Counter, true, 0, 30)]
    [TestCase(DLJ_ParryMode.Counter, false, 20, 0)]
    public void AttackModeControlsDamageAndCounter(DLJ_ParryMode mode, bool succeeded,
        int playerDamage, int counterDamage)
    {
        var attack = new KTH_AttackBundle { baseDamage = 20, parryMode = mode, counterMultiplier = 1.5f };
        var result = KTH_DefenseCalculator.Calculate(attack, succeeded, 1, null);

        Assert.That(result.damage, Is.EqualTo(playerDamage));
        Assert.That(result.counterDamage, Is.EqualTo(counterDamage));
    }

    [Test]
    public void SerializedParryWindowAppliesToBothAttackSettings()
    {
        const string attack = "{\"parryWindow\":0.12}";

        Assert.That(JsonUtility.FromJson<KTH_AttackBundle>(attack).Profile().Window, Is.EqualTo(0.12f));
        Assert.That(JsonUtility.FromJson<DLJ_ParryProfile>(attack).Window, Is.EqualTo(0.12f));
    }

    [Test]
    public void UnparryableContactDoesNotSpendInputAndCounterHitsAttackerOnce()
    {
        var defender = new GameObject("Defender");
        var attacker = new GameObject("Attacker");
        try
        {
            var health = defender.AddComponent<HealthModule>();
            var attackerHealth = attacker.AddComponent<HealthModule>();
            var parry = defender.AddComponent<KTH_ParryModule>();
            var boss = attacker.AddComponent<KTH_Boss>();
            parry.Press();

            var unblockable = new KTH_AttackBundle { baseDamage = 8, parryMode = DLJ_ParryMode.Unparryable };
            KTH_Throw.Judge(boss, unblockable, Vector3.right)();
            Assert.That(health.CurrentHealth, Is.EqualTo(42));

            var counter = new KTH_AttackBundle { baseDamage = 12, parryMode = DLJ_ParryMode.Counter };
            var hit = KTH_Throw.Judge(boss, counter, Vector3.right);
            hit();
            hit();
            Assert.That(health.CurrentHealth, Is.EqualTo(42));
            Assert.That(attackerHealth.CurrentHealth, Is.EqualTo(38));
        }
        finally
        {
            Object.DestroyImmediate(defender);
            Object.DestroyImmediate(attacker);
        }
    }

    [UnityTest]
    public IEnumerator ASecondContactNeedsAnotherPress()
    {
        var defender = new GameObject("Defender");
        try
        {
            var health = defender.AddComponent<HealthModule>();
            var parry = defender.AddComponent<KTH_ParryModule>();
            var attack = new KTH_AttackBundle
            {
                baseDamage = 20, inputCount = 2, parryWindow = 0.04f
            };
            parry.Press();
            var incoming = parry.BeginBundle(attack, 1, Vector3.right);
            incoming.Hit();
            incoming.Hit();
            Assert.That(health.CurrentHealth, Is.EqualTo(50));

            yield return new WaitForSeconds(0.08f);
            yield return null;
            Assert.That(health.CurrentHealth, Is.EqualTo(30));
        }
        finally
        {
            Object.DestroyImmediate(defender);
        }
    }

    [Test]
    public void LateInputCanBlockButDisablingParryStillAppliesDamage()
    {
        var defender = new GameObject("Defender");
        try
        {
            var health = defender.AddComponent<HealthModule>();
            var parry = defender.AddComponent<KTH_ParryModule>();
            var attack = new KTH_AttackBundle();

            parry.BeginBundle(attack, 1, Vector3.right).Hit();
            parry.Press();
            Assert.That(health.CurrentHealth, Is.EqualTo(50));

            parry.BeginBundle(attack, 1, Vector3.right).Hit();
            parry.enabled = false;
            Assert.That(health.CurrentHealth, Is.EqualTo(40));
        }
        finally
        {
            Object.DestroyImmediate(defender);
        }
    }

    [Test]
    public void ImmediateContactUsesTheSameTimingAndResolvesWithoutWaiting()
    {
        var defender = new GameObject("Defender");
        try
        {
            var parry = defender.AddComponent<DLJ_Parry>();
            var profile = new DLJ_ParryProfile(DLJ_ParryMode.Block);
            bool? succeeded = null;

            parry.Press();
            parry.JudgeContact(profile, false, result => succeeded = result);
            Assert.That(succeeded, Is.True);

            parry.JudgeContact(profile, false, result => succeeded = result);
            Assert.That(succeeded, Is.False);
        }
        finally
        {
            Object.DestroyImmediate(defender);
        }
    }
}
