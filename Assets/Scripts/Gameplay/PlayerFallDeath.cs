using UnityEngine;
using EmotionsGame.Core;
using EmotionsGame.Health;

namespace EmotionsGame.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class PlayerFallDeath : MonoBehaviour
    {
        [SerializeField] private float killY = -5f;
        [SerializeField] private bool triggerGameOver = true;

        private PlayerHealth playerHealth;
        private bool triggered;

        private void Awake()
        {
            playerHealth = GetComponent<PlayerHealth>();
            if (playerHealth == null)
            {
                playerHealth = GetComponentInParent<PlayerHealth>();
            }
        }

        private void Update()
        {
            if (triggered || !GameState.Running)
            {
                return;
            }

            if (transform.position.y > killY)
            {
                return;
            }

            triggered = true;

            if (playerHealth != null)
            {
                playerHealth.Kill();
                return;
            }

            if (triggerGameOver)
            {
                GameFlowController.Instance?.GameOver();
            }
        }

        private void OnEnable()
        {
            triggered = false;
            if (playerHealth == null)
            {
                playerHealth = GetComponent<PlayerHealth>();
                if (playerHealth == null)
                {
                    playerHealth = GetComponentInParent<PlayerHealth>();
                }
            }
        }

        private void OnValidate()
        {
            // killY can be any value below level geometry.
        }
    }
}
