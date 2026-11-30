using UnityEngine;

namespace _01.Scripts.TAE.Combat
{
    public sealed class NormalBullet : Bullet
    {
        [SerializeField] private bool destructible = true;

        protected override bool Destructible => destructible;
    }
}
