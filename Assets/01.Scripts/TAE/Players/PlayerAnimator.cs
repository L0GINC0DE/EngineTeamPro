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
        private ParticleSystem sparks;
        private Material sparkMaterial;

        public void SetMoving(bool moving)
        {
            if (Animator.GetBool(IsMoveHash) != moving)
                SetBoolean(IsMoveHash, moving);
        }

        public void PlayParrySwing(Vector2 contact, bool fullCharge)
        {
            PlayContactSparks(contact, fullCharge);
            if (parryEffect != null)
            {
                var effect = EffekseerSystem.PlayEffect(parryEffect, fullCharge ? transform.root.position : (Vector3)contact);
                effect.SetRotation(Quaternion.Euler(-90f, 0f, 0f));
                effect.SetScale(Vector3.one * (fullCharge ? 0.095f : 0.045f));
                effect.speed = 12f;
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

        private void PlayContactSparks(Vector2 contact, bool fullCharge)
        {
            if (sparks == null)
            {
                var emitter = new GameObject("Parry sparks");
                emitter.transform.SetParent(transform, false);
                sparks = emitter.AddComponent<ParticleSystem>();
                sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = sparks.main;
                main.loop = false;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 32;
                var emission = sparks.emission;
                emission.enabled = false;
                var renderer = sparks.GetComponent<ParticleSystemRenderer>();
                sparkMaterial = new Material(Shader.Find("Sprites/Default"));
                renderer.sharedMaterial = sparkMaterial;
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.lengthScale = 1.8f;
                renderer.velocityScale = 0.09f;
                renderer.sortingOrder = 5;
            }

            int count = fullCharge ? 12 : 6;
            for (int i = 0; i < count; i++)
            {
                float angle = (i + 0.5f) / count * Mathf.PI * 2f;
                sparks.Emit(new ParticleSystem.EmitParams
                {
                    position = contact,
                    velocity = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * (i % 2 == 0 ? 4.8f : 3.1f),
                    startLifetime = fullCharge ? 0.18f : 0.12f,
                    startSize = fullCharge ? 0.085f : 0.055f,
                    startColor = i % 2 == 0 ? new Color32(255, 238, 160, 255) : new Color32(255, 177, 50, 255)
                }, 1);
            }
            sparks.Play();
        }

        private void OnDestroy()
        {
            if (sparkMaterial != null) Destroy(sparkMaterial);
        }

        public void StopParrySwing()
        {
            DOTween.Kill(this);
            if (attackVisual != null)
                attackVisual.localRotation = Quaternion.identity;
        }
    }
}
