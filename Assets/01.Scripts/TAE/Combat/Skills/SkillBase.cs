using _01.Scripts.TAE.Players;
using UnityEngine;

namespace _01.Scripts.TAE.Combat
{
    public abstract class SkillBase : ScriptableObject
    {
        public abstract bool TryActivate(RunPlayer player, float charge01);
        public virtual int FollowUpUses => 0;
        public virtual float FollowUpWindow => 0f;
        public bool HasFollowUp => FollowUpUses > 0 && FollowUpWindow > 0f;

        protected static float LerpWorld(float min, float max, float charge01, float unitsPerPixel)
            => Mathf.Lerp(min, max, charge01) * unitsPerPixel;

        protected static T CreateEffect<T>(string objectName, Transform parent, Vector3 position,
            Sprite sprite = null, Color? color = null) where T : Component
        {
            var go = new GameObject(objectName);
            if (parent != null)
                go.transform.SetParent(parent, false);
            else
                go.transform.position = position;

            if (sprite != null)
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingLayerName = "Agents";
                sr.sortingOrder = 10;
                if (color.HasValue) sr.color = color.Value;
            }

            return go.AddComponent<T>();
        }
    }
}
