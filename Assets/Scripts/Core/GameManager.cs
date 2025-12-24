using System;
using UnityEngine;

namespace SmileorDie.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Game State")]
        [SerializeField] private int currentDay = 1;
        [SerializeField] private int currentMoney = 0;
        [SerializeField] private GamePhase currentPhase = GamePhase.Morning;
        [SerializeField] private float phaseTimer = 0f;

        [Header("Player Stats")]
        [SerializeField] private float mentalGauge = GameConstants.MaxMental;
        [SerializeField] private float smileGauge = GameConstants.MaxSmile;
        [SerializeField] private float maxMentalGauge = GameConstants.MaxMental;
        [SerializeField] private float mentalDecreaseRate = GameConstants.MentalDecreasePerSecond;

        [Header("Complaint Stats")]
        [SerializeField] private int dailyComplaints = 0;
        [SerializeField] private int totalComplaints = 0;

        [Header("Leisure Effects")]
        [SerializeField] private bool hasEatenToday = false;
        [SerializeField] private int movieLevel = 0; // 영화 감상 레벨

        [Header("Debug")]
        [SerializeField] private bool debugStartWorking = true; // 체크하면 바로 근무 시작

        [Header("Pause")]
        [SerializeField] private bool isPaused = false;

        [Header("Game Over")]
        [SerializeField] private bool isGameOver = false;

        // Events
        public event Action<GamePhase> OnPhaseChanged;
        public event Action<int> OnDayChanged;
        public event Action<float> OnMentalChanged;
        public event Action<float> OnSmileChanged;
        public event Action<int> OnMoneyChanged;
        public event Action<int, int> OnComplaintChanged; // daily, total
        public event Action OnGameOver;
        public event Action OnGameClear;

        // Properties
        public int CurrentDay => currentDay;
        public int CurrentMoney => currentMoney;
        public GamePhase CurrentPhase => currentPhase;
        public float PhaseTimer => phaseTimer;
        public float MentalGauge => mentalGauge;
        public float SmileGauge => smileGauge;
        public float MaxMentalGauge => maxMentalGauge;
        public float MentalDecreaseRate => mentalDecreaseRate;
        public int DailyComplaints => dailyComplaints;
        public int TotalComplaints => totalComplaints;
        public bool IsWorking => currentPhase == GamePhase.MorningWork || currentPhase == GamePhase.AfternoonWork;
        public bool IsPaused => isPaused;
        public bool IsGameOver => isGameOver;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            StartNewGame();
        }

        private void Update()
        {
            // 일시정지 중이면 업데이트 안 함
            if (isPaused) return;

            if (IsWorking)
            {
                UpdateWorkPhase();
            }
        }

        public void PauseGame()
        {
            isPaused = true;
        }

        public void ResumeGame()
        {
            isPaused = false;
        }

        public void StartNewGame()
        {
            currentDay = 1;
            currentMoney = 0;
            mentalGauge = GameConstants.MaxMental;
            smileGauge = GameConstants.MaxSmile;
            maxMentalGauge = GameConstants.MaxMental;
            mentalDecreaseRate = GameConstants.MentalDecreasePerSecond;
            dailyComplaints = 0;
            totalComplaints = 0;
            hasEatenToday = false;
            movieLevel = 0;
            isGameOver = false;
            isPaused = false;

            // 디버그 모드면 바로 근무 시작, 아니면 아침부터
            if (debugStartWorking)
            {
                SetPhase(GamePhase.MorningWork);
            }
            else
            {
                SetPhase(GamePhase.Morning);
            }

            OnDayChanged?.Invoke(currentDay);
            OnMoneyChanged?.Invoke(currentMoney);
            OnMentalChanged?.Invoke(mentalGauge);
            OnSmileChanged?.Invoke(smileGauge);
            OnComplaintChanged?.Invoke(dailyComplaints, totalComplaints);
        }

        private void UpdateWorkPhase()
        {
            phaseTimer -= Time.deltaTime;

            if (phaseTimer <= 0)
            {
                if (currentPhase == GamePhase.MorningWork)
                {
                    SetPhase(GamePhase.Lunch);
                }
                else if (currentPhase == GamePhase.AfternoonWork)
                {
                    SetPhase(GamePhase.Settlement);
                }
            }
        }

        public void SetPhase(GamePhase newPhase)
        {
            currentPhase = newPhase;
            OnPhaseChanged?.Invoke(newPhase);

            switch (newPhase)
            {
                case GamePhase.Morning:
                    // 아침 페이즈 - 잠시 후 오전 근무로 전환
                    Invoke(nameof(StartMorningWork), 2f);
                    break;

                case GamePhase.MorningWork:
                    phaseTimer = GameConstants.WorkDurationSeconds;
                    break;

                case GamePhase.Lunch:
                    // 점심 페이즈 - 잠시 후 오후 근무로 전환
                    Invoke(nameof(StartAfternoonWork), 2f);
                    break;

                case GamePhase.AfternoonWork:
                    phaseTimer = GameConstants.WorkDurationSeconds;
                    break;

                case GamePhase.Settlement:
                    ProcessSettlement();
                    break;

                case GamePhase.Leisure:
                    // 여가활동 선택 UI 표시 (UI 시스템에서 처리)
                    break;

                case GamePhase.Sleep:
                    ProcessSleep();
                    break;
            }
        }

        private void StartMorningWork()
        {
            SetPhase(GamePhase.MorningWork);
        }

        private void StartAfternoonWork()
        {
            SetPhase(GamePhase.AfternoonWork);
        }

        private void ProcessSettlement()
        {
            // 일당 지급
            AddMoney(GameConstants.DailyWage);

            // 잠시 후 여가활동 선택으로 전환
            Invoke(nameof(GoToLeisure), 2f);
        }

        private void GoToLeisure()
        {
            SetPhase(GamePhase.Leisure);
        }

        private void ProcessSleep()
        {
            // 멘탈 회복
            float recovery = GameConstants.MentalRecoveryOnSleep;
            if (hasEatenToday)
            {
                recovery += GameConstants.MentalRecoveryBonusFromEating;
            }
            AddMental(recovery);

            // 스마일 게이지 완전 회복
            smileGauge = GameConstants.MaxSmile;
            OnSmileChanged?.Invoke(smileGauge);

            // 다음 날 준비
            hasEatenToday = false;
            dailyComplaints = 0;
            OnComplaintChanged?.Invoke(dailyComplaints, totalComplaints);

            // 다음 날로
            Invoke(nameof(StartNextDay), 2f);
        }

        private void StartNextDay()
        {
            currentDay++;
            OnDayChanged?.Invoke(currentDay);

            if (currentDay > GameConstants.TotalDays)
            {
                // 게임 종료 - 목표 달성 여부 확인
                if (currentMoney >= GameConstants.TargetMoney)
                {
                    OnGameClear?.Invoke();
                }
                else
                {
                    OnGameOver?.Invoke();
                }
            }
            else
            {
                SetPhase(GamePhase.Morning);
            }
        }

        #region Mental & Smile Management

        public void DecreaseMental(float amount)
        {
            mentalGauge = Mathf.Max(0, mentalGauge - amount);
            OnMentalChanged?.Invoke(mentalGauge);
        }

        public void AddMental(float amount)
        {
            mentalGauge = Mathf.Min(maxMentalGauge, mentalGauge + amount);
            OnMentalChanged?.Invoke(mentalGauge);
        }

        public void DecreaseSmile(float amount)
        {
            smileGauge = Mathf.Max(0, smileGauge - amount);
            OnSmileChanged?.Invoke(smileGauge);
        }

        public void RecoverSmile(float deltaTime)
        {
            // 스마일 회복 속도 = 멘탈 / 10, 최소 1
            float recoveryRate = Mathf.Max(GameConstants.MinSmileRecoveryPerSecond, mentalGauge / 10f);
            smileGauge = Mathf.Min(GameConstants.MaxSmile, smileGauge + recoveryRate * deltaTime);
            OnSmileChanged?.Invoke(smileGauge);
        }

        public bool CanSmile()
        {
            return smileGauge > 0;
        }

        #endregion

        #region Money Management

        public void AddMoney(int amount)
        {
            currentMoney += amount;
            OnMoneyChanged?.Invoke(currentMoney);
        }

        public bool SpendMoney(int amount)
        {
            if (currentMoney >= amount)
            {
                currentMoney -= amount;
                OnMoneyChanged?.Invoke(currentMoney);
                return true;
            }
            return false;
        }

        #endregion

        #region Complaint Management

        public void AddComplaint()
        {
            dailyComplaints++;
            totalComplaints++;
            OnComplaintChanged?.Invoke(dailyComplaints, totalComplaints);

            // 해고 체크
            if (dailyComplaints >= GameConstants.MaxDailyComplaints ||
                totalComplaints >= GameConstants.MaxTotalComplaints)
            {
                TriggerGameOver();
            }
        }

        public void TriggerGameOver()
        {
            if (isGameOver) return;

            isGameOver = true;
            isPaused = true;
            OnGameOver?.Invoke();
        }

        #endregion

        #region Leisure Activities

        public bool DoLeisureActivity(LeisureType type)
        {
            int cost = type switch
            {
                LeisureType.Movie => GameConstants.MovieCost,
                LeisureType.Game => GameConstants.GameCost,
                LeisureType.Eating => GameConstants.EatingCost,
                _ => 0
            };

            if (!SpendMoney(cost))
            {
                return false;
            }

            switch (type)
            {
                case LeisureType.Movie:
                    // 멘탈 감소율 감소 (최소값 체크는 나중에)
                    movieLevel++;
                    mentalDecreaseRate = Mathf.Max(0.1f, mentalDecreaseRate - GameConstants.MovieMentalDecreaseReduction);
                    break;

                case LeisureType.Game:
                    // 멘탈 최대치 증가
                    maxMentalGauge += GameConstants.GameMentalMaxIncrease;
                    break;

                case LeisureType.Eating:
                    // 오늘 외식 효과 적용
                    hasEatenToday = true;
                    break;
            }

            // 수면으로 전환
            SetPhase(GamePhase.Sleep);
            return true;
        }

        public void SkipLeisure()
        {
            SetPhase(GamePhase.Sleep);
        }

        #endregion

        public float GetRemainingWorkTime()
        {
            return phaseTimer;
        }

        public string GetPhaseDisplayName()
        {
            return currentPhase switch
            {
                GamePhase.Morning => "아침",
                GamePhase.MorningWork => "오전 근무",
                GamePhase.Lunch => "점심",
                GamePhase.AfternoonWork => "오후 근무",
                GamePhase.Settlement => "정산",
                GamePhase.Leisure => "여가활동",
                GamePhase.Sleep => "수면",
                _ => ""
            };
        }
    }
}
