using System.Collections.Generic;
using UnityEngine;
using SmileorDie.Core;
using SmileorDie.Map;

namespace SmileorDie.Customer
{
    public class CustomerSpawner : MonoBehaviour
    {
        [Header("Prefab")]
        [SerializeField] private GameObject customerPrefab;

        [Header("Spawn Points")]
        [SerializeField] private Transform spawnPoint;      // 출입문 위치
        [SerializeField] private Transform exitPoint;       // 퇴장 위치
        [SerializeField] private Transform kioskPoint;      // 키오스크 위치
        [SerializeField] private List<Transform> queuePoints; // 대기 줄 위치

        [Header("Tables")]
        [SerializeField] private List<Table> tables;

        [Header("State")]
        [SerializeField] private float spawnTimer;
        [SerializeField] private List<CustomerController> activeCustomers = new List<CustomerController>();
        [SerializeField] private Queue<CustomerController> kioskQueue = new Queue<CustomerController>();

        private OrderManager orderManager;

        public List<CustomerController> ActiveCustomers => activeCustomers;

        private void Start()
        {
            orderManager = FindFirstObjectByType<OrderManager>();
            ResetSpawnTimer();
        }

        private void Update()
        {
            if (!GameManager.Instance.IsWorking) return;

            // 스폰 타이머
            if (CanSpawnCustomer())
            {
                spawnTimer -= Time.deltaTime;
                if (spawnTimer <= 0)
                {
                    SpawnCustomer();
                    ResetSpawnTimer();
                }
            }
        }

        private bool CanSpawnCustomer()
        {
            // 빈 테이블이 있고, 최대 손님 수 미만일 때
            return GetAvailableTable() != null && activeCustomers.Count < GameConstants.MaxCustomers;
        }

        private void ResetSpawnTimer()
        {
            spawnTimer = Random.Range(GameConstants.MinSpawnInterval, GameConstants.MaxSpawnInterval);
        }

        private Table GetAvailableTable()
        {
            foreach (var table in tables)
            {
                if (!table.IsOccupied)
                {
                    return table;
                }
            }
            return null;
        }

        private void SpawnCustomer()
        {
            if (customerPrefab == null || spawnPoint == null) return;

            GameObject customerObj = Instantiate(customerPrefab, spawnPoint.position, Quaternion.identity);
            customerObj.SetActive(true); // 프리팹이 비활성화 상태이므로 활성화
            CustomerController customer = customerObj.GetComponent<CustomerController>();

            if (customer != null)
            {
                // 일반/진상 손님 랜덤 (현재는 일반만)
                CustomerType type = CustomerType.Normal;

                customer.Initialize(type, kioskPoint, exitPoint);
                customer.OnOrderPlaced += OnCustomerOrderPlaced;
                customer.OnComplaint += OnCustomerComplaint;
                customer.OnLeaving += OnCustomerLeaving;

                activeCustomers.Add(customer);

                // 키오스크 줄 관리
                if (kioskQueue.Count > 0)
                {
                    // 이미 줄이 있으면 대기
                    kioskQueue.Enqueue(customer);
                    int queueIndex = kioskQueue.Count - 1;
                    if (queueIndex < queuePoints.Count)
                    {
                        customer.SetQueuePosition(queuePoints[queueIndex].position);
                    }
                }
                else
                {
                    kioskQueue.Enqueue(customer);
                }
            }
        }

        private void OnCustomerOrderPlaced(CustomerController customer)
        {
            // 주문 추가
            if (orderManager != null)
            {
                orderManager.AddOrder(customer.CurrentOrder);
            }

            // 빈 테이블 배정
            Table availableTable = GetAvailableTable();
            if (availableTable != null)
            {
                customer.AssignTable(availableTable);
            }

            // 키오스크 줄에서 제거하고 다음 손님 처리
            if (kioskQueue.Count > 0 && kioskQueue.Peek() == customer)
            {
                kioskQueue.Dequeue();
                ProcessNextInQueue();
            }
        }

        private void ProcessNextInQueue()
        {
            if (kioskQueue.Count > 0)
            {
                CustomerController nextCustomer = kioskQueue.Peek();
                // 키오스크로 이동 (도착하면 자동으로 주문 시작)
                nextCustomer.MoveToKiosk();

                // 나머지 손님들 줄 위치 업데이트
                int index = 0;
                foreach (var customer in kioskQueue)
                {
                    if (index > 0 && index - 1 < queuePoints.Count)
                    {
                        customer.SetQueuePosition(queuePoints[index - 1].position);
                    }
                    index++;
                }
            }
        }

        private void OnCustomerComplaint(CustomerController customer)
        {
            // 컴플레인 처리는 GameManager에서
            Debug.Log($"Customer complaint! Daily: {GameManager.Instance.DailyComplaints}, Total: {GameManager.Instance.TotalComplaints}");
        }

        private void OnCustomerLeaving(CustomerController customer)
        {
            customer.OnOrderPlaced -= OnCustomerOrderPlaced;
            customer.OnComplaint -= OnCustomerComplaint;
            customer.OnLeaving -= OnCustomerLeaving;

            activeCustomers.Remove(customer);

            // 주문 제거
            if (orderManager != null && customer.CurrentOrder != null)
            {
                orderManager.RemoveOrder(customer.CurrentOrder);
            }
        }

        public void DeliverDrinkToCustomer(CustomerController customer)
        {
            if (customer != null && customer.IsWaitingForDrink)
            {
                customer.ReceiveDrink();
                if (customer.CurrentOrder != null)
                {
                    customer.CurrentOrder.Complete();
                    orderManager?.RemoveOrder(customer.CurrentOrder);
                }
            }
        }
    }
}
