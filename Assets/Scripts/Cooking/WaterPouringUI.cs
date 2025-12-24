using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using SmileorDie.Core;
using SmileorDie.Player;

namespace SmileorDie.Cooking
{
    public enum MinigamePhase
    {
        None,
        WaterPouring,
        EspressoExtraction
    }

    public class WaterPouringUI : MonoBehaviour
    {
        [Header("Panel")]
        [SerializeField] private GameObject waterPouringPanel;

        [Header("Water Phase - Cup Visual")]
        [SerializeField] private RectTransform cupContainer;
        [SerializeField] private Image cupBackground;
        [SerializeField] private Image waterFill;
        [SerializeField] private RectTransform successZone;

        [Header("Water Phase - Dispenser")]
        [SerializeField] private Image dispenserImage;
        [SerializeField] private Image waterStream;

        [Header("Water Phase - Gauge Marks")]
        [SerializeField] private TextMeshProUGUI mark100;
        [SerializeField] private TextMeshProUGUI mark200;
        [SerializeField] private TextMeshProUGUI mark300;
        [SerializeField] private TextMeshProUGUI mark400;

        [Header("Espresso Phase - Machine")]
        [SerializeField] private GameObject espressoPhaseContainer;
        [SerializeField] private Image coffeeMachineImage;
        [SerializeField] private Image espressoStream;
        [SerializeField] private RectTransform espressoCupContainer;
        [SerializeField] private Image espressoCupBackground;
        [SerializeField] private Image espressoFill;

        [Header("Espresso Phase - Progress Bar")]
        [SerializeField] private RectTransform espressoProgressBar;
        [SerializeField] private Image espressoProgressFill;
        [SerializeField] private RectTransform espressoSuccessZone;

        [Header("Buttons")]
        [SerializeField] private Button pourButton;
        [SerializeField] private Button cancelButton;

        [Header("Texts")]
        [SerializeField] private TextMeshProUGUI resultText;
        [SerializeField] private TextMeshProUGUI phaseText;
        [SerializeField] private TextMeshProUGUI pourButtonText;

        [Header("Water Settings")]
        [SerializeField] private float waterFillSpeed = 200f;  // ml per second
        [SerializeField] private float waterMaxCapacity = 500f;
        [SerializeField] private float waterSuccessMin = 250f;
        [SerializeField] private float waterSuccessMax = 350f;

        [Header("Espresso Settings")]
        [SerializeField] private float espressoFillSpeed = 30f;  // per second (0-100)
        [SerializeField] private float espressoMaxValue = 100f;
        [SerializeField] private float espressoSuccessRange = 5f;  // ±5

        private MinigamePhase currentPhase = MinigamePhase.None;
        private float currentAmount = 0f;
        private bool isPouring = false;
        private bool isActive = false;
        private bool isShowingResult = false;
        private PlayerInventory playerInventory;
        private Keyboard keyboard;

        // Espresso specific
        private float espressoTargetPoint = 0f;
        private bool espressoStopped = false;

        public static bool IsMinigameActive { get; private set; } = false;

        public event Action OnDrinkCompleted;

        private void Awake()
        {
            keyboard = Keyboard.current;
            if (waterPouringPanel != null)
            {
                waterPouringPanel.SetActive(false);
            }
        }

        private void Update()
        {
            if (!isActive || isShowingResult) return;

            // 키보드 입력 체크
            if (keyboard == null)
                keyboard = Keyboard.current;

            if (currentPhase == MinigamePhase.WaterPouring)
            {
                UpdateWaterPhase();
            }
            else if (currentPhase == MinigamePhase.EspressoExtraction)
            {
                UpdateEspressoPhase();
            }
        }

        private void UpdateWaterPhase()
        {
            if (keyboard != null)
            {
                if (keyboard.spaceKey.isPressed)
                {
                    StartPouring();
                }
                else if (keyboard.spaceKey.wasReleasedThisFrame && isPouring)
                {
                    StopPouring();
                }
            }

            // 물 붓기 처리
            if (isPouring)
            {
                currentAmount += waterFillSpeed * Time.unscaledDeltaTime;
                UpdateWaterVisuals();

                // 넘치면 즉시 실패
                if (currentAmount >= waterMaxCapacity)
                {
                    currentAmount = waterMaxCapacity;
                    UpdateWaterVisuals();
                    StartCoroutine(ShowResultAndClose(false));
                }
            }
        }

        private void UpdateEspressoPhase()
        {
            if (espressoStopped) return;

            // 스페이스바 또는 버튼으로 추출 중지
            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
            {
                StopEspressoExtraction();
                return;
            }

            // 에스프레소 추출 진행
            currentAmount += espressoFillSpeed * Time.unscaledDeltaTime;
            UpdateEspressoVisuals();

            // 100까지 다 차면 자동 실패
            if (currentAmount >= espressoMaxValue)
            {
                currentAmount = espressoMaxValue;
                UpdateEspressoVisuals();
                StartCoroutine(ShowResultAndClose(false));
            }
        }

        public void StartMinigame(PlayerInventory inventory)
        {
            playerInventory = inventory;
            isActive = true;
            isShowingResult = false;
            IsMinigameActive = true;

            // UI 표시
            if (waterPouringPanel != null)
            {
                waterPouringPanel.SetActive(true);
            }

            if (resultText != null)
            {
                resultText.gameObject.SetActive(false);
            }

            // 물 붓기 단계로 시작
            StartWaterPhase();
        }

        private void StartWaterPhase()
        {
            currentPhase = MinigamePhase.WaterPouring;
            currentAmount = 0f;
            isPouring = false;

            // 물 붓기 UI 표시
            ShowWaterPhaseUI(true);
            ShowEspressoPhaseUI(false);

            if (waterStream != null)
            {
                waterStream.gameObject.SetActive(false);
            }

            if (waterFill != null)
            {
                waterFill.fillAmount = 0f;
            }

            if (phaseText != null)
            {
                phaseText.text = "물 채우기";
                phaseText.gameObject.SetActive(true);
            }

            // 버튼 텍스트 변경
            if (pourButtonText != null)
            {
                pourButtonText.text = "물 붓기\n(홀드)";
            }

            UpdateWaterVisuals();
        }

        private void StartEspressoPhase()
        {
            currentPhase = MinigamePhase.EspressoExtraction;
            currentAmount = 0f;
            espressoStopped = false;

            // 랜덤 타겟 포인트 설정 (50~75 사이)
            espressoTargetPoint = UnityEngine.Random.Range(50f, 75f);

            // 에스프레소 UI 표시
            ShowWaterPhaseUI(false);
            ShowEspressoPhaseUI(true);

            // 추출 포인트 위치 설정 (빨간 선)
            if (espressoSuccessZone != null)
            {
                float targetPos = espressoTargetPoint / espressoMaxValue;
                espressoSuccessZone.anchorMin = new Vector2(targetPos, 0);
                espressoSuccessZone.anchorMax = new Vector2(targetPos, 1);
                espressoSuccessZone.sizeDelta = new Vector2(4, 0);  // 4px 너비의 선
            }

            if (espressoStream != null)
            {
                espressoStream.gameObject.SetActive(true);
            }

            if (espressoFill != null)
            {
                espressoFill.fillAmount = 0f;
            }

            if (espressoProgressFill != null)
            {
                espressoProgressFill.fillAmount = 0f;
            }

            if (phaseText != null)
            {
                phaseText.text = "에스프레소 추출";
            }

            // 버튼 텍스트 변경
            if (pourButtonText != null)
            {
                pourButtonText.text = "추출\n(클릭)";
            }

            UpdateEspressoVisuals();
        }

        private void ShowWaterPhaseUI(bool show)
        {
            if (cupContainer != null) cupContainer.gameObject.SetActive(show);
            if (dispenserImage != null) dispenserImage.gameObject.SetActive(show);
            if (mark100 != null) mark100.gameObject.SetActive(show);
            if (mark200 != null) mark200.gameObject.SetActive(show);
            if (mark300 != null) mark300.gameObject.SetActive(show);
            if (mark400 != null) mark400.gameObject.SetActive(show);
        }

        private void ShowEspressoPhaseUI(bool show)
        {
            if (espressoPhaseContainer != null)
            {
                espressoPhaseContainer.SetActive(show);
            }
            else
            {
                // 개별 요소들 제어
                if (coffeeMachineImage != null) coffeeMachineImage.gameObject.SetActive(show);
                if (espressoCupContainer != null) espressoCupContainer.gameObject.SetActive(show);
                if (espressoProgressBar != null) espressoProgressBar.gameObject.SetActive(show);
            }
        }

        public void StartPouring()
        {
            if (!isActive || isShowingResult || currentPhase != MinigamePhase.WaterPouring) return;
            if (isPouring) return;

            isPouring = true;
            if (waterStream != null)
            {
                waterStream.gameObject.SetActive(true);
            }
        }

        public void StopPouring()
        {
            if (!isPouring || currentPhase != MinigamePhase.WaterPouring) return;

            isPouring = false;
            if (waterStream != null)
            {
                waterStream.gameObject.SetActive(false);
            }

            // 결과 확인
            bool success = currentAmount >= waterSuccessMin && currentAmount <= waterSuccessMax;
            if (success)
            {
                // 성공 시 에스프레소 단계로 전환
                StartCoroutine(TransitionToEspresso());
            }
            else
            {
                StartCoroutine(ShowResultAndClose(false));
            }
        }

        private IEnumerator TransitionToEspresso()
        {
            isShowingResult = true;

            if (resultText != null)
            {
                resultText.gameObject.SetActive(true);
                resultText.text = "성공!";
                resultText.color = Color.green;
            }

            yield return new WaitForSecondsRealtime(1f);

            if (resultText != null)
            {
                resultText.gameObject.SetActive(false);
            }

            isShowingResult = false;
            StartEspressoPhase();
        }

        public void StopEspressoExtraction()
        {
            if (espressoStopped || currentPhase != MinigamePhase.EspressoExtraction) return;

            espressoStopped = true;

            if (espressoStream != null)
            {
                espressoStream.gameObject.SetActive(false);
            }

            // 성공 범위 체크
            float minSuccess = espressoTargetPoint - espressoSuccessRange;
            float maxSuccess = espressoTargetPoint + espressoSuccessRange;
            bool success = currentAmount >= minSuccess && currentAmount <= maxSuccess;

            StartCoroutine(ShowResultAndClose(success));
        }

        public void OnPourButtonDown()
        {
            if (currentPhase == MinigamePhase.WaterPouring)
            {
                StartPouring();
            }
        }

        public void OnPourButtonUp()
        {
            if (currentPhase == MinigamePhase.WaterPouring)
            {
                StopPouring();
            }
        }

        public void OnActionButtonClick()
        {
            if (currentPhase == MinigamePhase.EspressoExtraction && !espressoStopped)
            {
                StopEspressoExtraction();
            }
        }

        public void CancelMinigame()
        {
            if (isShowingResult) return;

            CloseMinigame();
        }

        private void CloseMinigame()
        {
            isActive = false;
            isPouring = false;
            espressoStopped = false;
            currentPhase = MinigamePhase.None;
            IsMinigameActive = false;

            // 결과 표시 후 게임 재개
            GameManager.Instance.ResumeGame();

            if (waterPouringPanel != null)
            {
                waterPouringPanel.SetActive(false);
            }
        }

        private IEnumerator ShowResultAndClose(bool success)
        {
            isShowingResult = true;
            isPouring = false;

            // 결과 표시 중에는 게임 일시정지
            GameManager.Instance.PauseGame();

            if (waterStream != null)
            {
                waterStream.gameObject.SetActive(false);
            }

            if (espressoStream != null)
            {
                espressoStream.gameObject.SetActive(false);
            }

            // 결과 텍스트 표시
            if (resultText != null)
            {
                resultText.gameObject.SetActive(true);
                if (success)
                {
                    resultText.text = "성공!";
                    resultText.color = Color.green;
                }
                else
                {
                    resultText.text = "실패...";
                    resultText.color = Color.red;
                }
            }

            // 1.5초 대기 (unscaled time 사용)
            yield return new WaitForSecondsRealtime(1.5f);

            // 에스프레소 단계에서 성공 시에만 음료 완성
            if (success && currentPhase == MinigamePhase.EspressoExtraction && playerInventory != null)
            {
                playerInventory.CompleteMinigameDrink();
                OnDrinkCompleted?.Invoke();
            }
            // 실패 시에는 빈 컵 상태 유지 (아무것도 하지 않음)

            CloseMinigame();
        }

        private void UpdateWaterVisuals()
        {
            float fillRatio = currentAmount / waterMaxCapacity;

            if (waterFill != null)
            {
                waterFill.fillAmount = fillRatio;
            }
        }

        private void UpdateEspressoVisuals()
        {
            float fillRatio = currentAmount / espressoMaxValue;

            // 프로그레스 바 업데이트
            if (espressoProgressFill != null)
            {
                espressoProgressFill.fillAmount = fillRatio;
            }

            // 에스프레소 컵 채우기 업데이트
            if (espressoFill != null)
            {
                espressoFill.fillAmount = fillRatio;
            }
        }
    }
}
