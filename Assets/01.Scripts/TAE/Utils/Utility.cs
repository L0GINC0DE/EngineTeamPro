using System;
using UnityEngine;

namespace _01.Scripts.TAE.Utils
{
    public class Utility : MonoBehaviour
    {
        private static Camera _mainCam;

        private void Awake()
        {
            _mainCam = Camera.main;
        }

        public static (Vector2 center, Vector2 size, float angle) GetWorldBox(BoxCollider2D box)
        {
            Transform transform = box.transform;
            Vector3 scale = transform.lossyScale;
            Vector2 size = new(box.size.x * Mathf.Abs(scale.x), box.size.y * Mathf.Abs(scale.y));
            return (transform.TransformPoint(box.offset), size, transform.eulerAngles.z);
        }

        public static Rect GetWorldRect(Vector2 origin, Vector2 minOffset, Vector2 maxOffset, float unitsPerPixel)
        {
            Vector2 min = origin + minOffset * unitsPerPixel;
            Vector2 max = origin + maxOffset * unitsPerPixel;
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        public static Vector3 GetPos(Vector3 pos)
        {
            return _mainCam.WorldToScreenPoint(pos);
        }

        public static Vector3 GetViewPort(Vector3 screen)
        {
            return _mainCam.WorldToViewportPoint(screen);
        }
    }
}