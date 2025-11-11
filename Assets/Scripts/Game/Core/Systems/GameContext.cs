using Cinemachine;
using UnityEngine;

namespace Game.Core.Systems
{
    public class GameContext : MonoBehaviour
    {
        public static GameContext Instance { get; private set; }

        [Header("References")]
        public GameObject Player;
        public CinemachineVirtualCameraBase MainCamera;

        private void Awake()
        {
            if (Instance != null)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
    }
}