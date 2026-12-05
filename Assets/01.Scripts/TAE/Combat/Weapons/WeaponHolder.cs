using _01.Scripts.TAE.CoreLib;
using _01.Scripts.TAE.Data;
using UnityEngine;

namespace _01.Scripts.TAE.Combat
{
    public class WeaponHolder : MonoBehaviour
    {
        [SerializeField] private UIWeapon weaponPrefab;
        [SerializeField] private UIDataListSO weaponDataList;

        private StageFlow stageFlow;

        public NotifyValue<UIWeapon> CurrentWeapon { get; } = new();

        private void Awake()
        {
            stageFlow = FindFirstObjectByType<StageFlow>();
            CurrentWeapon.OnValueChanged += HandleWeaponChange;
            if (weaponPrefab == null || weaponDataList == null || weaponDataList.uiDataList == null ||
                weaponDataList.uiDataList.Count == 0)
                return;

            if (weaponPrefab.transform.IsChildOf(transform))
                weaponPrefab.gameObject.SetActive(false);

            foreach (UIDataSO data in weaponDataList.uiDataList)
            {
                if (data == null) continue;

                UIWeapon weapon = Instantiate(weaponPrefab, transform);
                weapon.InitWeapon(data);
                weapon.gameObject.SetActive(false);
            }
        }

        private void Start()
        {
            if (stageFlow != null &&
                TryChangeWeapon(weaponDataList?.uiDataList?.Find(data => data != null && data.uiType == stageFlow.EquippedUI)))
                return;

            SelectNextUnlocked(1);
        }

        public bool IsUnlocked(UIType type) =>
            stageFlow != null ? stageFlow.IsUIUnlocked(type) : type == UIType.HealthBar;

        public void SelectNextUnlocked(int step)
        {
            var list = weaponDataList?.uiDataList;
            if (list == null || list.Count == 0) return;

            int index = list.IndexOf(CurrentWeapon.Value?.UIData);
            if (index < 0 && step < 0) index = 0;

            for (int i = 0; i < list.Count; i++)
            {
                index = (index + step + list.Count) % list.Count;
                if (TryChangeWeapon(list[index])) return;
            }
        }

        public bool TryChangeWeapon(UIDataSO data)
        {
            if (data == null || !IsUnlocked(data.uiType))
                return false;

            for (int i = 0; i < transform.childCount; i++)
            {
                if (!transform.GetChild(i).TryGetComponent(out UIWeapon weapon) ||
                    weapon == weaponPrefab || weapon.UIData != data)
                    continue;

                weapon.SetSpriteOverride();
                CurrentWeapon.Value = weapon;
                if (stageFlow != null && stageFlow.EquippedUI != data.uiType)
                    stageFlow.SelectUI(data.uiType);
                return true;
            }

            return false;
        }

        private void HandleWeaponChange(UIWeapon previous, UIWeapon next)
        {
            previous?.gameObject.SetActive(false);
            next?.gameObject.SetActive(true);
        }
    }
}
