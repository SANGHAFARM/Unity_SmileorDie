using System.Collections.Generic;
using UnityEngine;
using TMPro;
using SmileorDie.Customer;

namespace SmileorDie.UI
{
    public class OrderListUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform orderListContainer;

        private OrderManager orderManager;
        private List<GameObject> orderItems = new List<GameObject>();
        private TextMeshProUGUI noOrdersText;

        private void Start()
        {
            orderManager = FindFirstObjectByType<OrderManager>();
            if (orderManager != null)
            {
                orderManager.OnOrdersChanged += UpdateOrderList;
            }

            // "주문 없음" 텍스트 생성
            CreateNoOrdersText();

            UpdateOrderList(new List<Order>());
        }

        private void CreateNoOrdersText()
        {
            if (orderListContainer == null) return;

            GameObject textObj = new GameObject("NoOrdersText");
            textObj.transform.SetParent(orderListContainer);

            var rect = textObj.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(0, 25);

            noOrdersText = textObj.AddComponent<TextMeshProUGUI>();
            noOrdersText.text = "주문 없음";
            noOrdersText.fontSize = 14;
            noOrdersText.color = new Color(0.7f, 0.7f, 0.7f);
            noOrdersText.alignment = TextAlignmentOptions.Left;
        }

        private void OnDestroy()
        {
            if (orderManager != null)
            {
                orderManager.OnOrdersChanged -= UpdateOrderList;
            }
        }

        private void UpdateOrderList(List<Order> orders)
        {
            // 기존 아이템 제거
            foreach (var item in orderItems)
            {
                Destroy(item);
            }
            orderItems.Clear();

            // 주문 없음 텍스트
            if (noOrdersText != null)
            {
                noOrdersText.gameObject.SetActive(orders.Count == 0);
            }

            // 새 아이템 생성
            float yOffset = 0;
            foreach (var order in orders)
            {
                if (order.IsCompleted) continue;

                if (orderListContainer != null)
                {
                    GameObject item = CreateOrderItem(order, yOffset);
                    orderItems.Add(item);
                    yOffset -= 22;
                }
            }
        }

        private GameObject CreateOrderItem(Order order, float yOffset)
        {
            GameObject textObj = new GameObject($"Order_{order.DrinkType}");
            textObj.transform.SetParent(orderListContainer);

            var rect = textObj.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(0, yOffset);
            rect.sizeDelta = new Vector2(0, 20);

            var tmp = textObj.AddComponent<TextMeshProUGUI>();
            tmp.text = $"- {order.GetDisplayName()}";
            tmp.fontSize = 14;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Left;

            return textObj;
        }
    }
}
