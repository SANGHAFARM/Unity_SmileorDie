using UnityEngine;
using SmileorDie.Core;
using SmileorDie.Player;
using SmileorDie.Customer;

namespace SmileorDie.Map
{
    public class Table : MonoBehaviour, IInteractable
    {
        [Header("State")]
        [SerializeField] private bool isOccupied = false;
        [SerializeField] private bool hasDirtyCup = false;

        [Header("Positions")]
        [SerializeField] private Transform customerSeatTransform;
        [SerializeField] private Transform cupPosition;

        [Header("Visual")]
        [SerializeField] private GameObject dirtyCupVisual;
        [SerializeField] private SpriteRenderer spriteRenderer;

        private CustomerController currentCustomer;

        public bool IsOccupied => isOccupied;
        public bool HasDirtyCup => hasDirtyCup;
        public Vector3 CustomerSeatPosition => customerSeatTransform != null ? customerSeatTransform.position : transform.position;
        public CustomerController CurrentCustomer => currentCustomer;

        private void Start()
        {
            UpdateVisual();
        }

        public void SetOccupied(bool occupied, CustomerController customer = null)
        {
            isOccupied = occupied;
            currentCustomer = customer;
        }

        public void LeaveDirtyCup()
        {
            hasDirtyCup = true;
            UpdateVisual();
        }

        public bool CanInteract(PlayerController player)
        {
            // 더러운 컵 회수 가능
            if (hasDirtyCup && !player.Inventory.HasItem)
            {
                return true;
            }

            // 완성된 음료 전달 가능
            if (player.Inventory.HasCompletedDrink && currentCustomer != null && currentCustomer.IsWaitingForDrink)
            {
                return true;
            }

            return false;
        }

        public void Interact(PlayerController player)
        {
            // 더러운 컵 회수
            if (hasDirtyCup && !player.Inventory.HasItem)
            {
                if (player.Inventory.PickupDirtyCup())
                {
                    hasDirtyCup = false;
                    UpdateVisual();
                }
                return;
            }

            // 음료 전달
            if (player.Inventory.HasCompletedDrink && currentCustomer != null && currentCustomer.IsWaitingForDrink)
            {
                currentCustomer.ReceiveDrink();
                player.Inventory.DeliverDrink();
            }
        }

        public string GetInteractionHint()
        {
            if (hasDirtyCup)
            {
                return "컵 회수 (E)";
            }
            if (currentCustomer != null && currentCustomer.IsWaitingForDrink)
            {
                return "음료 전달 (E)";
            }
            return "";
        }

        private void UpdateVisual()
        {
            if (dirtyCupVisual != null)
            {
                dirtyCupVisual.SetActive(hasDirtyCup);
            }
        }
    }
}
