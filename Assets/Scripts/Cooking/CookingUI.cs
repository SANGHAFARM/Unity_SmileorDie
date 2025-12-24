using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using SmileorDie.Core;
using SmileorDie.Player;

namespace SmileorDie.Cooking
{
    public class CookingUI : MonoBehaviour
    {
        [Header("UI Elements")]
        [SerializeField] private GameObject cookingPanel;
        [SerializeField] private List<IngredientButton> ingredientButtons;

        [Header("References")]
        [SerializeField] private PlayerInventory playerInventory;

        private DrinkInProgress currentDrink;
        private bool isActive = false;

        public event Action OnDrinkCompleted;
        public event Action OnCookingCanceled;

        public bool IsActive => isActive;

        // 전역 요리 상태 (플레이어 이동 제한용)
        public static bool IsCookingActive { get; private set; } = false;

        [Serializable]
        public class IngredientButton
        {
            public Button button;
            public TextMeshProUGUI nameText;
            public TextMeshProUGUI orderText;
            public string ingredientName;
            public RectTransform rectTransform;
        }

        private void Awake()
        {
            if (cookingPanel != null)
            {
                cookingPanel.SetActive(false);
            }
        }

        public void StartCooking(DrinkInProgress drink)
        {
            if (drink == null) return;

            currentDrink = drink;
            isActive = true;
            IsCookingActive = true;

            if (cookingPanel != null)
            {
                cookingPanel.SetActive(true);
            }

            SetupIngredientButtons();
            RandomizeButtonPositions();

            Debug.Log("Cooking started!");
        }

        public void StopCooking()
        {
            isActive = false;
            IsCookingActive = false;
            currentDrink = null;

            if (cookingPanel != null)
            {
                cookingPanel.SetActive(false);
            }

            Debug.Log("Cooking stopped!");
        }

        private void SetupIngredientButtons()
        {
            // 재료 이름 설정: 얼음, 물, 에스프레소
            string[] ingredients = { "얼음", "물", "에스프레소" };

            for (int i = 0; i < ingredientButtons.Count && i < ingredients.Length; i++)
            {
                var btn = ingredientButtons[i];
                btn.ingredientName = ingredients[i];

                if (btn.nameText != null)
                {
                    btn.nameText.text = ingredients[i];
                }

                if (btn.orderText != null)
                {
                    btn.orderText.text = "";
                    btn.orderText.gameObject.SetActive(false);
                }

                if (btn.button != null)
                {
                    btn.button.interactable = true;
                    int index = i;
                    btn.button.onClick.RemoveAllListeners();
                    btn.button.onClick.AddListener(() => OnIngredientClicked(index));
                }
            }

            Debug.Log($"Setup {ingredientButtons.Count} ingredient buttons");
        }

        private void RandomizeButtonPositions()
        {
            // 버튼 위치를 랜덤하게 섞기
            List<Vector2> positions = new List<Vector2>();

            foreach (var btn in ingredientButtons)
            {
                if (btn.rectTransform != null)
                {
                    positions.Add(btn.rectTransform.anchoredPosition);
                }
            }

            // Fisher-Yates 셔플
            for (int i = positions.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (positions[i], positions[j]) = (positions[j], positions[i]);
            }

            // 새 위치 적용
            for (int i = 0; i < ingredientButtons.Count && i < positions.Count; i++)
            {
                if (ingredientButtons[i].rectTransform != null)
                {
                    ingredientButtons[i].rectTransform.anchoredPosition = positions[i];
                }
            }
        }

        private void OnIngredientClicked(int buttonIndex)
        {
            if (currentDrink == null || !isActive) return;

            var btn = ingredientButtons[buttonIndex];
            string ingredient = btn.ingredientName;

            if (currentDrink.TryAddIngredient(ingredient))
            {
                // 성공 - 순서 숫자 표시
                if (btn.orderText != null)
                {
                    btn.orderText.text = currentDrink.CurrentStep.ToString();
                    btn.orderText.gameObject.SetActive(true);
                }

                // 버튼 비활성화
                if (btn.button != null)
                {
                    btn.button.interactable = false;
                }

                // 완성 체크
                if (currentDrink.IsComplete)
                {
                    OnDrinkCompleted?.Invoke();
                    // 잠시 후 UI 닫기
                    Invoke(nameof(StopCooking), 0.5f);
                }
            }
            else
            {
                // 실패 - 잘못된 순서
                Debug.Log($"Wrong ingredient! Expected: {currentDrink.GetNextIngredient()}, Got: {ingredient}");
                // 피드백 효과 추가 가능
            }
        }

        public void CancelCooking()
        {
            OnCookingCanceled?.Invoke();
            StopCooking();
        }
    }
}
