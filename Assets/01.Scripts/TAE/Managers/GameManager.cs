using _01.Scripts.TAE.CoreLib;
using _01.Scripts.TAE.Players;
using UnityEngine;

namespace _01.Scripts.TAE.Managers
{
    public class GameManager : MonoSingleton<GameManager>
    {
        public RunPlayer player;
        
        public void TimeStop(bool isTimeStop)
        {
            Time.timeScale = isTimeStop ? 0.015f : 1f;
            if (player != null)
                player.MoveCompo.StopInput(isTimeStop);
        }
    }
}