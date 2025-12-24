using System;
using UnityEngine;
using SmileorDie.Core;
using SmileorDie.Map;
using SmileorDie.Player;

namespace SmileorDie.Customer
{
    public class CustomerController : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private CustomerType customerType = CustomerType.Normal;
        [SerializeField] private float moveSpeed = GameConstants.CustomerMoveSpeed;

        [Header("State")]
        [SerializeField] private CustomerState currentState = CustomerState.Entering;
        [SerializeField] private float patienceTime;
        [SerializeField] private float currentPatience;
        [SerializeField] private float orderTime;
        [SerializeField] private float drinkTime;

        [Header("References")]
        [SerializeField] private Order currentOrder;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Transform patienceBarPivot;
        [SerializeField] private SpriteRenderer patienceBarFill;

        // Targets
        private Vector3 targetPosition;
        private Table assignedTable;
        private Transform kioskPosition;
        private Transform exitPosition;

        // Events
        public event Action<CustomerController> OnOrderPlaced;
        public event Action<CustomerController> OnComplaint;
        public event Action<CustomerController> OnLeaving;

        // Properties
        public CustomerState CurrentState => currentState;
        public CustomerType CustomerType => customerType;
        public Order CurrentOrder => currentOrder;
        public Table AssignedTable => assignedTable;
        public bool IsWaitingForDrink => currentState == CustomerState.WaitingForDrink;
        public float PatienceRatio => patienceTime > 0 ? currentPatience / patienceTime : 0;

        private SmileSystem playerSmileSystem;
        private bool isBeingSmiled = false;

        private void Start()
        {
            // 플레이어 SmileSystem 찾기
            var player = FindFirstObjectByType<PlayerController>();
            if (player != null)
            {
                playerSmileSystem = player.SmileSystem;
            }

            UpdateVisual();
        }

        private void Update()
        {
            // 일시정지 중이면 업데이트 안 함
            if (GameManager.Instance.IsPaused) return;

            switch (currentState)
            {
                case CustomerState.Entering:
                case CustomerState.MovingToKiosk:
                case CustomerState.MovingToTable:
                case CustomerState.WaitingInLine:  // 대기줄에서도 이동
                case CustomerState.Leaving:
                    MoveToTarget();
                    break;

                case CustomerState.Ordering:
                    ProcessOrdering();
                    break;

                case CustomerState.WaitingForDrink:
                    ProcessWaiting();
                    break;

                case CustomerState.Drinking:
                    ProcessDrinking();
                    break;
            }

            UpdatePatienceBar();
        }

        public void Initialize(CustomerType type, Transform kiosk, Transform exit)
        {
            customerType = type;
            kioskPosition = kiosk;
            exitPosition = exit;

            // 외형 설정
            if (spriteRenderer != null)
            {
                spriteRenderer.color = type == CustomerType.Normal
                    ? new Color(1f, 0.6f, 0f) // 주황색
                    : Color.red;              // 빨간색
            }

            // 키오스크로 이동 시작
            SetState(CustomerState.MovingToKiosk);
            targetPosition = kioskPosition.position;
        }

        public void SetQueuePosition(Vector3 position)
        {
            targetPosition = position;
            SetState(CustomerState.WaitingInLine);
        }

        public void StartOrdering()
        {
            SetState(CustomerState.Ordering);
            orderTime = UnityEngine.Random.Range(GameConstants.MinOrderTime, GameConstants.MaxOrderTime);
        }

        public void MoveToKiosk()
        {
            // 대기줄에서 키오스크로 이동
            targetPosition = kioskPosition.position;
            SetState(CustomerState.MovingToKiosk);
        }

        public void AssignTable(Table table)
        {
            assignedTable = table;
            table.SetOccupied(true, this);  // 테이블에 손님 참조 전달
            targetPosition = table.CustomerSeatPosition;
            SetState(CustomerState.MovingToTable);
        }

        public void ReceiveDrink()
        {
            if (currentState != CustomerState.WaitingForDrink) return;

            SetState(CustomerState.Drinking);
            drinkTime = UnityEngine.Random.Range(GameConstants.MinDrinkTime, GameConstants.MaxDrinkTime);

            // 인내심 바 숨기기
            if (patienceBarPivot != null)
            {
                patienceBarPivot.gameObject.SetActive(false);
            }

            // 음료를 받으면 노란색으로 변경 (만족 표시)
            if (spriteRenderer != null)
            {
                spriteRenderer.color = new Color(1f, 0.9f, 0.2f); // 노란색
            }
        }

        private void SetState(CustomerState newState)
        {
            currentState = newState;

            if (newState == CustomerState.WaitingForDrink)
            {
                // 인내심 게이지 초기화
                patienceTime = UnityEngine.Random.Range(GameConstants.MinPatienceTime, GameConstants.MaxPatienceTime);
                currentPatience = patienceTime;

                if (patienceBarPivot != null)
                {
                    patienceBarPivot.gameObject.SetActive(true);
                }
            }
        }

        private void MoveToTarget()
        {
            Vector3 direction = (targetPosition - transform.position);
            if (direction.magnitude < 0.1f)
            {
                OnReachedTarget();
                return;
            }

            transform.position += direction.normalized * moveSpeed * Time.deltaTime;
        }

        private void OnReachedTarget()
        {
            switch (currentState)
            {
                case CustomerState.MovingToKiosk:
                    StartOrdering();
                    break;

                case CustomerState.MovingToTable:
                    SetState(CustomerState.WaitingForDrink);
                    break;

                case CustomerState.Leaving:
                    // 손님 제거
                    OnLeaving?.Invoke(this);
                    Destroy(gameObject);
                    break;
            }
        }

        private void ProcessOrdering()
        {
            orderTime -= Time.deltaTime;

            if (orderTime <= 0)
            {
                // 주문 완료
                currentOrder = new Order(DrinkType.Americano, this);
                OnOrderPlaced?.Invoke(this);
            }
        }

        private void ProcessWaiting()
        {
            // 스마일 효과 체크
            isBeingSmiled = playerSmileSystem != null && playerSmileSystem.IsAffectingCustomer(this);

            if (isBeingSmiled)
            {
                // 스마일 중이면 인내심 회복 (감소 속도의 8배로)
                currentPatience += Time.deltaTime * 8f;
                currentPatience = Mathf.Min(currentPatience, patienceTime);  // 최대치 제한
            }
            else
            {
                // 감소 배율 계산
                float decreaseMultiplier = 1f;

                if (assignedTable != null && assignedTable.HasDirtyCup)
                {
                    decreaseMultiplier *= GameConstants.PatienceMultiplierWithDirtyCup;
                }

                // 인내심 감소
                currentPatience -= Time.deltaTime * decreaseMultiplier;

                if (currentPatience <= 0)
                {
                    // 컴플레인!
                    TriggerComplaint();
                }
            }
        }

        private void ProcessDrinking()
        {
            drinkTime -= Time.deltaTime;

            if (drinkTime <= 0)
            {
                // 음료 소비 완료, 퇴장
                LeaveTable();
            }
        }

        private void TriggerComplaint()
        {
            OnComplaint?.Invoke(this);
            GameManager.Instance.AddComplaint();
            LeaveTable();
        }

        private void LeaveTable()
        {
            if (assignedTable != null)
            {
                // 테이블에 더러운 컵 남기기 (음료를 받았을 경우에만)
                if (currentState == CustomerState.Drinking)
                {
                    assignedTable.LeaveDirtyCup();
                }
                assignedTable.SetOccupied(false, null);  // 손님 참조 제거
                assignedTable = null;
            }

            // 인내심 바 숨기기
            if (patienceBarPivot != null)
            {
                patienceBarPivot.gameObject.SetActive(false);
            }

            targetPosition = exitPosition.position;
            SetState(CustomerState.Leaving);
        }

        private void UpdateVisual()
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.color = customerType == CustomerType.Normal
                    ? new Color(1f, 0.6f, 0f)
                    : Color.red;
            }
        }

        private void UpdatePatienceBar()
        {
            if (patienceBarFill != null && currentState == CustomerState.WaitingForDrink)
            {
                float ratio = PatienceRatio;
                // Y축 스케일은 원래 값 유지 (0.05f)
                Vector3 currentScale = patienceBarFill.transform.localScale;
                patienceBarFill.transform.localScale = new Vector3(0.75f * ratio, currentScale.y, 1f);

                // 색상 변경 (녹색 -> 빨강)
                patienceBarFill.color = Color.Lerp(Color.red, Color.green, ratio);
            }
        }

        private void OnDestroy()
        {
            if (assignedTable != null)
            {
                assignedTable.SetOccupied(false);
            }
        }
    }
}
