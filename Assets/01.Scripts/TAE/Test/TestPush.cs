using _01.Scripts.TAE.Players;
using UnityEngine;

namespace _01.Scripts.TAE.Test
{
    
    public enum PushDirType {None, Right, Left }

    public class TestPush : MonoBehaviour
    {
        [field: SerializeField] public PushDirType DirType { get; private set; }
        public float power;

        private void OnTriggerStay2D(Collider2D other)
        {
            if (other.TryGetComponent(out PlatformPlayer player))
            {
                player.MoveCompo.SetPlatformPush(DirType == PushDirType.Left ? -power : power);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.TryGetComponent(out PlatformPlayer player))
            {
                player.MoveCompo.SetPlatformPush(0f);
            }
        }
    }
}