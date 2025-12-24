using System;
using UnityEngine;
using SmileorDie.Core;
using SmileorDie.Cooking;

namespace SmileorDie.Player
{
    public class PlayerInventory : MonoBehaviour
    {
        [Header("Current Item")]
        [SerializeField] private ItemType currentItem = ItemType.None;
        [SerializeField] private DrinkInProgress currentDrink;

        [Header("Visual")]
        [SerializeField] private GameObject cupVisual;  // 손에 들고 있는 컵 비주얼
        private SpriteRenderer cupRenderer;

        public event Action<ItemType> OnItemChanged;

        public ItemType CurrentItem => currentItem;
        public DrinkInProgress CurrentDrink => currentDrink;
        public bool HasItem => currentItem != ItemType.None;
        public bool HasEmptyCup => currentItem == ItemType.EmptyCup;
        public bool HasDrinkInProgress => currentItem == ItemType.CupInProgress;
        public bool HasCompletedDrink => currentItem == ItemType.CompletedDrink;
        public bool HasDirtyCup => currentItem == ItemType.DirtyCup;

        private void Start()
        {
            // 컵 비주얼이 없으면 자동 생성
            if (cupVisual == null)
            {
                CreateCupVisual();
            }
            else
            {
                cupRenderer = cupVisual.GetComponent<SpriteRenderer>();
            }
            UpdateVisual();
        }

        private void CreateCupVisual()
        {
            cupVisual = new GameObject("CupVisual");
            cupVisual.transform.SetParent(transform);
            cupVisual.transform.localPosition = new Vector3(0.3f, -0.2f, 0);  // 오른쪽 손 위치

            cupRenderer = cupVisual.AddComponent<SpriteRenderer>();
            cupRenderer.sprite = CreateSquareSprite();
            cupRenderer.color = Color.white;
            cupRenderer.sortingOrder = 10;  // 플레이어 위에 표시
            cupVisual.transform.localScale = new Vector3(0.2f, 0.25f, 1f);  // 작은 컵 크기
            cupVisual.SetActive(false);
        }

        private Sprite CreateSquareSprite()
        {
            Texture2D texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1);
        }

        public bool PickupEmptyCup()
        {
            if (HasItem) return false;

            currentItem = ItemType.EmptyCup;
            currentDrink = new DrinkInProgress(DrinkType.Americano);
            OnItemChanged?.Invoke(currentItem);
            UpdateVisual();
            return true;
        }

        public bool PickupDirtyCup()
        {
            if (HasItem) return false;

            currentItem = ItemType.DirtyCup;
            currentDrink = null;
            OnItemChanged?.Invoke(currentItem);
            UpdateVisual();
            return true;
        }

        public void StartMakingDrink()
        {
            if (currentItem == ItemType.EmptyCup)
            {
                currentItem = ItemType.CupInProgress;
                OnItemChanged?.Invoke(currentItem);
                UpdateVisual();
            }
        }

        public void CompleteDrink()
        {
            if (currentItem == ItemType.CupInProgress && currentDrink != null && currentDrink.IsComplete)
            {
                currentItem = ItemType.CompletedDrink;
                OnItemChanged?.Invoke(currentItem);
                UpdateVisual();
            }
        }

        /// <summary>
        /// 미니게임 완료 시 호출 - IsComplete 체크 없이 바로 완성
        /// </summary>
        public void CompleteMinigameDrink()
        {
            if (currentItem == ItemType.EmptyCup || currentItem == ItemType.CupInProgress)
            {
                currentItem = ItemType.CompletedDrink;
                OnItemChanged?.Invoke(currentItem);
                UpdateVisual();
            }
        }

        public bool DeliverDrink()
        {
            if (currentItem == ItemType.CompletedDrink)
            {
                ClearItem();
                return true;
            }
            return false;
        }

        public bool FinishDishwashing()
        {
            if (currentItem == ItemType.DirtyCup)
            {
                ClearItem();
                return true;
            }
            return false;
        }

        public void ClearItem()
        {
            currentItem = ItemType.None;
            currentDrink = null;
            OnItemChanged?.Invoke(currentItem);
            UpdateVisual();
        }

        private void UpdateVisual()
        {
            if (cupVisual != null)
            {
                // 아이템이 있을 때만 컵 비주얼 표시
                cupVisual.SetActive(HasItem);

                // 아이템 타입에 따라 컵 색상 변경
                if (cupRenderer != null)
                {
                    cupRenderer.color = currentItem switch
                    {
                        ItemType.EmptyCup => Color.white,              // 빈 컵: 하얀색
                        ItemType.CupInProgress => Color.white,         // 제조 중: 하얀색
                        ItemType.CompletedDrink => new Color(0.55f, 0.35f, 0.2f), // 완성된 음료: 갈색
                        ItemType.DirtyCup => Color.gray,               // 더러운 컵: 회색
                        _ => Color.clear
                    };
                }
            }
        }
    }
}
