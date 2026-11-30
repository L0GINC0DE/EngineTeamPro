using _01.Scripts.TAE.CoreLib;
using _01.Scripts.TAE.Data;
using UnityEngine;

namespace _01.Scripts.TAE.Combat
{
    public class WeaponHolder : MonoBehaviour
    {
        [SerializeField] private UIWeapon weaponPrefab;
        [SerializeField] private UIDataListSO weaponDataList;

        public NotifyValue<UIWeapon> CurrentWeapon { get; } = new();
        public UIDataListSO WeaponDataList => weaponDataList;

        private void Awake()
        {
            CurrentWeapon.OnValueChanged += HandleWeaponChange;
            if (weaponPrefab == null || weaponDataList == null || weaponDataList.uiDataList == null ||
                weaponDataList.uiDataList.Count == 0)
                return;

            if (weaponPrefab.transform.IsChildOf(transform))
                weaponPrefab.gameObject.SetActive(false);

            foreach (UIDataSO data in weaponDataList.uiDataList)
            {
                UIWeapon weapon = Instantiate(weaponPrefab, transform);
                weapon.InitWeapon(data);
                weapon.gameObject.SetActive(false);
            }

            TryChangeWeapon(weaponDataList.uiDataList[0]);
        }

        public bool TryChangeWeapon(UIDataSO data)
        {
            if (data == null)
                return false;

            for (int i = 0; i < transform.childCount; i++)
            {
                if (!transform.GetChild(i).TryGetComponent(out UIWeapon weapon) ||
                    weapon == weaponPrefab || weapon.UIData != data)
                    continue;

                weapon.SetSpriteOverride();
                CurrentWeapon.Value = weapon;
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
