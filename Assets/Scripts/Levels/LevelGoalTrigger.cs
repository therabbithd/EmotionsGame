using UnityEngine;
using EmotionsGame.Core;

namespace EmotionsGame.Levels
{
    [DisallowMultipleComponent]
    public sealed class LevelGoalTrigger : MonoBehaviour
    {
        [SerializeField] private string playerTag = "Player";

        private bool triggered;

        private void OnTriggerEnter(Collider other)
        {
            if (triggered || other == null)
            {
                return;
            }

            if (!string.IsNullOrEmpty(playerTag) && !other.CompareTag(playerTag))
            {
                return;
            }

            triggered = true;
            GameFlowController.Instance?.CompleteLevel();
        }
    }
}
