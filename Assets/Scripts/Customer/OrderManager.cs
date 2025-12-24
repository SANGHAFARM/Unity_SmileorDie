using System;
using System.Collections.Generic;
using UnityEngine;

namespace SmileorDie.Customer
{
    public class OrderManager : MonoBehaviour
    {
        [SerializeField] private List<Order> activeOrders = new List<Order>();

        public event Action<List<Order>> OnOrdersChanged;

        public List<Order> ActiveOrders => activeOrders;

        public void AddOrder(Order order)
        {
            if (order != null && !activeOrders.Contains(order))
            {
                activeOrders.Add(order);
                OnOrdersChanged?.Invoke(activeOrders);
            }
        }

        public void RemoveOrder(Order order)
        {
            if (order != null && activeOrders.Contains(order))
            {
                activeOrders.Remove(order);
                OnOrdersChanged?.Invoke(activeOrders);
            }
        }

        public void ClearOrders()
        {
            activeOrders.Clear();
            OnOrdersChanged?.Invoke(activeOrders);
        }

        public Order GetFirstPendingOrder()
        {
            foreach (var order in activeOrders)
            {
                if (!order.IsCompleted)
                {
                    return order;
                }
            }
            return null;
        }
    }
}
