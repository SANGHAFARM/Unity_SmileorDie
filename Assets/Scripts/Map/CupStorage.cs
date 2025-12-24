using UnityEngine;
using TMPro;
using SmileorDie.Player;
using SmileorDie.Core;

namespace SmileorDie.Map
{
    public class CupStorage : MonoBehaviour, IInteractable
    {
        [Header("Visual")]
        [SerializeField] private SpriteRenderer spriteRenderer;

        [Header("Cup Count")]
        [SerializeField] private int maxCups = 3;
        [SerializeField] private int currentCups = 3;

        [Header("UI")]
        [SerializeField] private TextMeshPro cupCountText;

        public int CurrentCups => currentCups;
        public int MaxCups => maxCups;
        public bool HasCups => currentCups > 0;

        private void Start()
        {
            // 카운트 텍스트가 없으면 생성
            if (cupCountText == null)
            {
                CreateCupCountText();
            }
            UpdateCupCountDisplay();
        }

        private void CreateCupCountText()
        {
            GameObject textObj = new GameObject("CupCountText");
            textObj.transform.SetParent(transform);
            textObj.transform.localPosition = new Vector3(0, -0.7f, 0);

            cupCountText = textObj.AddComponent<TextMeshPro>();
            cupCountText.fontSize = 3;
            cupCountText.alignment = TextAlignmentOptions.Center;
            cupCountText.color = Color.white;
            cupCountText.sortingOrder = 10;
        }

        public bool CanInteract(PlayerController player)
        {
            // 손에 아무것도 없고, 컵이 남아있을 때만 컵 획득 가능
            return !player.Inventory.HasItem && HasCups;
        }

        public void Interact(PlayerController player)
        {
            if (CanInteract(player))
            {
                currentCups--;
                player.Inventory.PickupEmptyCup();
                UpdateCupCountDisplay();
                Debug.Log($"빈 컵을 획득했습니다! 남은 컵: {currentCups}/{maxCups}");
            }
        }

        public void ReturnCup()
        {
            if (currentCups < maxCups)
            {
                currentCups++;
                UpdateCupCountDisplay();
                Debug.Log($"컵이 반환되었습니다! 남은 컵: {currentCups}/{maxCups}");
            }
        }

        private void UpdateCupCountDisplay()
        {
            if (cupCountText != null)
            {
                cupCountText.text = $"{currentCups}/{maxCups}";

                // 컵이 없으면 빨간색으로 표시
                if (currentCups == 0)
                {
                    cupCountText.color = Color.red;
                }
                else if (currentCups == 1)
                {
                    cupCountText.color = Color.yellow;
                }
                else
                {
                    cupCountText.color = Color.white;
                }
            }
        }

        public string GetInteractionHint()
        {
            if (!HasCups)
            {
                return "컵 없음!";
            }
            return $"컵 가져오기 (E) [{currentCups}/{maxCups}]";
        }
    }
}
