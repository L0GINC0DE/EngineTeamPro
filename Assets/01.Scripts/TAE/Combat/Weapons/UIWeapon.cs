using System;
using _01.Scripts.TAE.Data;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

namespace _01.Scripts.TAE.Combat
{
    public class UIWeapon : MonoBehaviour
    {
        [field: SerializeField] public UIDataSO UIData { get; private set; }

        public UnityEvent OnAttackEvent;
        [FormerlySerializedAs("uiWeaponSpriteRenderer")]
        [SerializeField] private SpriteRenderer weaponSprite;
        
        [SerializeField] private float attackCoolTime;
        [SerializeField] private int damage;
        [SerializeField] private float kbPower;

        public DamageCaster Caster { get; private set; }

        private float lastAttackTime;

        private Quaternion SpriteRot => Quaternion.Euler(UIData.weaponSpriteRotation);

        public void InitWeapon(UIDataSO data)
        {
            UIData = data;
            Caster = transform.root.GetComponent<DamageCaster>();

            SetSpriteOverride();
            ApplyAttackRange();
        }

        public void SetSpriteOverride()
        {
            if (UIData == null || weaponSprite == null)
                return;

            weaponSprite.sprite = UIData.uiSprite;
            weaponSprite.transform.SetLocalPositionAndRotation(UIData.weaponSpritePos, SpriteRot);
            gameObject.name = UIData.uiName;
        }

        private void OnEnable() => ApplyAttackRange();

        private void OnValidate()
        {
            if (!Application.isPlaying)
                SetSpriteOverride();
        }

        private void ApplyAttackRange()
        {
            if (isActiveAndEnabled && Caster != null && UIData != null)
                Caster.SetRange(UIData.attackRange);
        }

        public void Attack()
        {
            if (Caster == null || UIData == null ||
                Time.time < lastAttackTime + UIData.swingCoolTime)
                return;

            lastAttackTime = Time.time;

            if (Caster.CastDamage(UIData.damage, UIData.knockbackPower))
                OnAttackEvent?.Invoke();
        }
    }
}
