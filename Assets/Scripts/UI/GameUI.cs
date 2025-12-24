using UnityEngine;
using UnityEngine.UI;
using TMPro;
using SmileorDie.Core;

namespace SmileorDie.UI
{
    public class GameUI : MonoBehaviour
    {
        [Header("Top Left - Stats")]
        [SerializeField] private Slider mentalGaugeSlider;
        [SerializeField] private Slider smileGaugeSlider;
        [SerializeField] private TextMeshProUGUI moneyText;

        [Header("Top Center - Phase & Time")]
        [SerializeField] private TextMeshProUGUI phaseText;
        [SerializeField] private TextMeshProUGUI timeText;
        [SerializeField] private TextMeshProUGUI dayText;

        [Header("Top Right - Complaints")]
        [SerializeField] private TextMeshProUGUI dailyComplaintText;
        [SerializeField] private TextMeshProUGUI totalComplaintText;

        [Header("Phase Overlay")]
        [SerializeField] private GameObject phaseOverlay;
        [SerializeField] private TextMeshProUGUI phaseOverlayText;

        [Header("Game Over / Clear")]
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private TextMeshProUGUI gameOverReasonText;
        [SerializeField] private GameObject gameClearPanel;

        private void Start()
        {
            var gm = GameManager.Instance;
            if (gm != null)
            {
                gm.OnMentalChanged += UpdateMentalGauge;
                gm.OnSmileChanged += UpdateSmileGauge;
                gm.OnMoneyChanged += UpdateMoney;
                gm.OnPhaseChanged += UpdatePhase;
                gm.OnDayChanged += UpdateDay;
                gm.OnComplaintChanged += UpdateComplaints;
                gm.OnGameOver += ShowGameOver;
                gm.OnGameClear += ShowGameClear;

                // 초기값 설정
                UpdateMentalGauge(gm.MentalGauge);
                UpdateSmileGauge(gm.SmileGauge);
                UpdateMoney(gm.CurrentMoney);
                UpdatePhase(gm.CurrentPhase);
                UpdateDay(gm.CurrentDay);
                UpdateComplaints(gm.DailyComplaints, gm.TotalComplaints);
            }

            // 게임오버/클리어 패널 숨기기
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (gameClearPanel != null) gameClearPanel.SetActive(false);
        }

        private void Update()
        {
            UpdateTime();
        }

        private void OnDestroy()
        {
            var gm = GameManager.Instance;
            if (gm != null)
            {
                gm.OnMentalChanged -= UpdateMentalGauge;
                gm.OnSmileChanged -= UpdateSmileGauge;
                gm.OnMoneyChanged -= UpdateMoney;
                gm.OnPhaseChanged -= UpdatePhase;
                gm.OnDayChanged -= UpdateDay;
                gm.OnComplaintChanged -= UpdateComplaints;
                gm.OnGameOver -= ShowGameOver;
                gm.OnGameClear -= ShowGameClear;
            }
        }

        private void UpdateMentalGauge(float value)
        {
            if (mentalGaugeSlider != null)
            {
                mentalGaugeSlider.maxValue = GameManager.Instance.MaxMentalGauge;
                mentalGaugeSlider.value = value;
            }
        }

        private void UpdateSmileGauge(float value)
        {
            if (smileGaugeSlider != null)
            {
                smileGaugeSlider.maxValue = GameConstants.MaxSmile;
                smileGaugeSlider.value = value;
            }
        }

        private void UpdateMoney(int value)
        {
            if (moneyText != null)
            {
                moneyText.text = $"₩{value:N0}";
            }
        }

        private void UpdatePhase(GamePhase phase)
        {
            if (phaseText != null)
            {
                phaseText.text = GameManager.Instance.GetPhaseDisplayName();
            }

            // 페이즈 전환 오버레이 표시
            ShowPhaseOverlay(phase);
        }

        private void ShowPhaseOverlay(GamePhase phase)
        {
            if (phaseOverlay == null || phaseOverlayText == null) return;

            string message = phase switch
            {
                GamePhase.Morning => "아침",
                GamePhase.MorningWork => "오전 근무 시작",
                GamePhase.Lunch => "점심시간",
                GamePhase.AfternoonWork => "오후 근무 시작",
                GamePhase.Settlement => "정산",
                GamePhase.Leisure => "여가활동",
                GamePhase.Sleep => "수면",
                _ => ""
            };

            if (!string.IsNullOrEmpty(message))
            {
                phaseOverlayText.text = message;
                phaseOverlay.SetActive(true);
                Invoke(nameof(HidePhaseOverlay), 1.5f);
            }
        }

        private void HidePhaseOverlay()
        {
            if (phaseOverlay != null)
            {
                phaseOverlay.SetActive(false);
            }
        }

        private void UpdateDay(int day)
        {
            if (dayText != null)
            {
                dayText.text = $"Day {day}/{GameConstants.TotalDays}";
            }
        }

        private void UpdateTime()
        {
            if (timeText == null) return;

            var gm = GameManager.Instance;
            if (gm == null || !gm.IsWorking)
            {
                timeText.text = "";
                return;
            }

            float remaining = gm.GetRemainingWorkTime();
            int minutes = Mathf.FloorToInt(remaining / 60);
            int seconds = Mathf.FloorToInt(remaining % 60);
            timeText.text = $"{minutes:00}:{seconds:00}";
        }

        private void UpdateComplaints(int daily, int total)
        {
            if (dailyComplaintText != null)
            {
                dailyComplaintText.text = $"오늘: {daily}/{GameConstants.MaxDailyComplaints}";
            }
            if (totalComplaintText != null)
            {
                totalComplaintText.text = $"누적: {total}/{GameConstants.MaxTotalComplaints}";
            }
        }

        private void ShowGameOver()
        {
            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(true);

                var gm = GameManager.Instance;
                string reason = "";

                if (gm.DailyComplaints >= GameConstants.MaxDailyComplaints)
                {
                    reason = "하루 컴플레인 한도 초과로 해고되었습니다.";
                }
                else if (gm.TotalComplaints >= GameConstants.MaxTotalComplaints)
                {
                    reason = "누적 컴플레인 한도 초과로 해고되었습니다.";
                }
                else
                {
                    reason = "목표 금액을 달성하지 못했습니다.";
                }

                if (gameOverReasonText != null)
                {
                    gameOverReasonText.text = reason;
                }
            }
        }

        private void ShowGameClear()
        {
            if (gameClearPanel != null)
            {
                gameClearPanel.SetActive(true);
            }
        }

        public void OnRestartButtonClicked()
        {
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (gameClearPanel != null) gameClearPanel.SetActive(false);

            GameManager.Instance?.StartNewGame();
        }
    }
}
