using System;
using System.Collections.Generic;
using UnityEngine;
using SmileorDie.Core;
using SmileorDie.Customer;

namespace SmileorDie.Player
{
    public class SmileSystem : MonoBehaviour
    {
        [Header("State")]
        [SerializeField] private bool isSmiling = false;

        [Header("Visual")]
        [SerializeField] private GameObject smileIndicator;

        public event Action<bool> OnSmilingChanged;

        public bool IsSmiling => isSmiling;

        private List<CustomerController> nearbyCustomers = new List<CustomerController>();

        private void Update()
        {
            if (!GameManager.Instance.IsWorking)
            {
                if (isSmiling)
                {
                    StopSmiling();
                }
                return;
            }

            if (isSmiling)
            {
                ProcessSmiling();
            }
            else
            {
                ProcessRecovery();
            }
        }

        public void StartSmiling()
        {
            if (!GameManager.Instance.CanSmile())
            {
                StopSmiling();
                return;
            }

            if (!isSmiling)
            {
                isSmiling = true;
                OnSmilingChanged?.Invoke(true);
                UpdateVisual();
            }
        }

        public void StopSmiling()
        {
            if (isSmiling)
            {
                isSmiling = false;
                OnSmilingChanged?.Invoke(false);
                UpdateVisual();
            }
        }

        private void ProcessSmiling()
        {
            var gm = GameManager.Instance;

            // 스마일 게이지 소모
            gm.DecreaseSmile(GameConstants.SmileDecreasePerSecond * Time.deltaTime);

            // 스마일 게이지가 0이 되면 스마일 해제
            if (!gm.CanSmile())
            {
                StopSmiling();
                return;
            }

            // 스마일 사용 중이면 항상 멘탈 감소
            gm.DecreaseMental(gm.MentalDecreaseRate * Time.deltaTime);
        }

        private void ProcessRecovery()
        {
            // 스마일 게이지 회복
            GameManager.Instance.RecoverSmile(Time.deltaTime);
        }

        private bool HasNearbyCustomersWaiting()
        {
            foreach (var customer in nearbyCustomers)
            {
                if (customer != null && customer.IsWaitingForDrink)
                {
                    return true;
                }
            }
            return false;
        }

        public bool IsCustomerInSmileRange(CustomerController customer)
        {
            if (customer == null) return false;

            float distance = Vector2.Distance(transform.position, customer.transform.position);
            return distance <= GameConstants.SmileEffectRange;
        }

        public bool IsAffectingCustomer(CustomerController customer)
        {
            return isSmiling && IsCustomerInSmileRange(customer);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.TryGetComponent<CustomerController>(out var customer))
            {
                if (!nearbyCustomers.Contains(customer))
                {
                    nearbyCustomers.Add(customer);
                }
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.TryGetComponent<CustomerController>(out var customer))
            {
                nearbyCustomers.Remove(customer);
            }
        }

        public void RegisterCustomer(CustomerController customer)
        {
            if (!nearbyCustomers.Contains(customer))
            {
                nearbyCustomers.Add(customer);
            }
        }

        public void UnregisterCustomer(CustomerController customer)
        {
            nearbyCustomers.Remove(customer);
        }

        private void UpdateVisual()
        {
            if (smileIndicator != null)
            {
                smileIndicator.SetActive(isSmiling);
            }
        }
    }
}
