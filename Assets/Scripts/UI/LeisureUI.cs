using UnityEngine;
using UnityEngine.UI;
using TMPro;
using SmileorDie.Core;

namespace SmileorDie.UI
{
    public class LeisureUI : MonoBehaviour
    {
        [Header("Panel")]
        [SerializeField] private GameObject leisurePanel;

        [Header("Buttons")]
        [SerializeField] private Button movieButton;
        [SerializeField] private Button gameButton;
        [SerializeField] private Button eatingButton;
        [SerializeField] private Button skipButton;

        [Header("Texts")]
        [SerializeField] private TextMeshProUGUI movieCostText;
        [SerializeField] private TextMeshProUGUI gameCostText;
        [SerializeField] private TextMeshProUGUI eatingCostText;
        [SerializeField] private TextMeshProUGUI currentMoneyText;

        private void Start()
        {
            var gm = GameManager.Instance;
            if (gm != null)
            {
                gm.OnPhaseChanged += OnPhaseChanged;
            }

            // 버튼 이벤트 설정
            if (movieButton != null)
                movieButton.onClick.AddListener(() => OnLeisureSelected(LeisureType.Movie));
            if (gameButton != null)
                gameButton.onClick.AddListener(() => OnLeisureSelected(LeisureType.Game));
            if (eatingButton != null)
                eatingButton.onClick.AddListener(() => OnLeisureSelected(LeisureType.Eating));
            if (skipButton != null)
                skipButton.onClick.AddListener(OnSkipClicked);

            // 비용 텍스트 설정
            if (movieCostText != null)
                movieCostText.text = $"₩{GameConstants.MovieCost:N0}";
            if (gameCostText != null)
                gameCostText.text = $"₩{GameConstants.GameCost:N0}";
            if (eatingCostText != null)
                eatingCostText.text = $"₩{GameConstants.EatingCost:N0}";

            // 초기에는 숨기기
            if (leisurePanel != null)
                leisurePanel.SetActive(false);
        }

        private void OnDestroy()
        {
            var gm = GameManager.Instance;
            if (gm != null)
            {
                gm.OnPhaseChanged -= OnPhaseChanged;
            }
        }

        private void OnPhaseChanged(GamePhase phase)
        {
            if (leisurePanel != null)
            {
                leisurePanel.SetActive(phase == GamePhase.Leisure);

                if (phase == GamePhase.Leisure)
                {
                    UpdateButtonStates();
                }
            }
        }

        private void UpdateButtonStates()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            int money = gm.CurrentMoney;

            if (currentMoneyText != null)
                currentMoneyText.text = $"보유 금액: ₩{money:N0}";

            // 돈이 부족하면 버튼 비활성화
            if (movieButton != null)
                movieButton.interactable = money >= GameConstants.MovieCost;
            if (gameButton != null)
                gameButton.interactable = money >= GameConstants.GameCost;
            if (eatingButton != null)
                eatingButton.interactable = money >= GameConstants.EatingCost;
        }

        private void OnLeisureSelected(LeisureType type)
        {
            var gm = GameManager.Instance;
            if (gm != null)
            {
                if (gm.DoLeisureActivity(type))
                {
                    Debug.Log($"{type} 여가활동 선택됨");
                }
            }
        }

        private void OnSkipClicked()
        {
            var gm = GameManager.Instance;
            if (gm != null)
            {
                gm.SkipLeisure();
            }
        }
    }
}
