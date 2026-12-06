using _01.Scripts.TAE.Agents;
using DG.Tweening;
using Effekseer;
using UnityEngine;

namespace _01.Scripts.TAE.Players
{
    public class PlayerAnimator : AgentAnimator
    {
        private static readonly int IsMoveHash = UnityEngine.Animator.StringToHash("IsMove");

        [SerializeField] private Transform attackVisual;
        [SerializeField] private EffekseerEffectAsset parryEffect;

        public void SetMoving(bool moving)
        {
            if (Animator.GetBool(IsMoveHash) != moving)
                SetBoolean(IsMoveHash, moving);
        }

        public void PlayParrySwing()
        {
            if (parryEffect != null)
            {
                var effect = EffekseerSystem.PlayEffect(parryEffect, transform.root.position);
                effect.SetRotation(Quaternion.Euler(-90f, 0f, 0f));
                effect.SetScale(Vector3.one * 0.08f);
                effect.speed = 8f;
                effect.SetAllColor(new Color(1f, 0.88f, 0.25f));
            }

            if (attackVisual == null)
                return;

            DOTween.Kill(this);
            attackVisual.localRotation = Quaternion.Euler(0f, 0f, 50f);
            DOTween.Sequence()
                .SetId(this)
                .Append(attackVisual.DOLocalRotate(new Vector3(0f, 0f, -55f), 0.12f).SetEase(Ease.OutQuad))
                .Append(attackVisual.DOLocalRotate(Vector3.zero, 0.10f));
        }

        public void StopParrySwing()
        {
            DOTween.Kill(this);
            if (attackVisual != null)
                attackVisual.localRotation = Quaternion.identity;
        }
    }
}
