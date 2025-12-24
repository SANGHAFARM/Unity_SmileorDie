using UnityEngine;
using UnityEngine.EventSystems;

namespace SmileorDie.Cooking
{
    public class PourButtonHandler : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        private WaterPouringUI waterPouringUI;

        private void Start()
        {
            waterPouringUI = FindFirstObjectByType<WaterPouringUI>();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (waterPouringUI != null)
            {
                waterPouringUI.OnPourButtonDown();
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (waterPouringUI != null)
            {
                waterPouringUI.OnPourButtonUp();
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            // 에스프레소 단계에서는 클릭으로 추출 중지
            if (waterPouringUI != null)
            {
                waterPouringUI.OnActionButtonClick();
            }
        }
    }
}
