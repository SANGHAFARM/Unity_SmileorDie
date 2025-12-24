using UnityEngine;
using SmileorDie.Player;
using SmileorDie.Cooking;
using SmileorDie.Core;

namespace SmileorDie.Map
{
    public class CoffeeMachine : MonoBehaviour, IInteractable
    {
        [Header("Visual")]
        [SerializeField] private SpriteRenderer spriteRenderer;

        [Header("Water Pouring UI")]
        [SerializeField] private WaterPouringUI waterPouringUI;

        private PlayerController currentPlayer;

        private void Start()
        {
            if (waterPouringUI == null)
            {
                waterPouringUI = FindFirstObjectByType<WaterPouringUI>();
            }
        }

        public bool CanInteract(PlayerController player)
        {
            // 미니게임 중이 아니고, 빈 컵을 들고 있을 때
            return !WaterPouringUI.IsMinigameActive && player.Inventory.HasEmptyCup;
        }

        public void Interact(PlayerController player)
        {
            if (!CanInteract(player)) return;

            currentPlayer = player;

            // 미니게임 시작
            if (waterPouringUI != null)
            {
                waterPouringUI.StartMinigame(player.Inventory);
            }
        }

        public string GetInteractionHint()
        {
            return "음료 제조 (E)";
        }
    }
}
