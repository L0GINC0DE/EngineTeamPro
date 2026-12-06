using UnityEngine;
using UnityEngine.InputSystem;

namespace _01.Scripts.KTH
{
    public sealed class ForestWalkPlayer : MonoBehaviour
    {
        [SerializeField] private Camera viewCamera;
        [SerializeField] private SpriteRenderer forest;
        [SerializeField] private SpriteRenderer character;
        [SerializeField, Min(0f)] private float speed = 4f;

        private void Update()
        {
            float halfWidth = viewCamera.orthographicSize * viewCamera.aspect;
            Vector3 position = transform.position;
            Vector3 forestScale = forest.transform.localScale;
            forestScale.x = halfWidth * 2f / forest.sprite.bounds.size.x;
            forest.transform.localScale = forestScale;

            var keyboard = Keyboard.current;
            float direction = 0f;
            if (keyboard != null)
            {
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) direction -= 1f;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) direction += 1f;
            }

            if (direction != 0f)
                character.flipX = direction < 0f;

            float center = viewCamera.transform.position.x;
            float limit = Mathf.Max(0f, halfWidth - character.bounds.extents.x);
            position.x = Mathf.Clamp(position.x + direction * speed * Time.deltaTime,
                center - limit, center + limit);
            transform.position = position;
        }
    }
}
