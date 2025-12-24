using System.Collections;
using UnityEngine;
using SmileorDie.Player;
using SmileorDie.Core;

namespace SmileorDie.Map
{
    public class Sink : MonoBehaviour, IInteractable
    {
        [Header("Visual")]
        [SerializeField] private SpriteRenderer spriteRenderer;

        private bool isWashing = false;
        private PlayerController currentPlayer;
        private GameObject progressBar;
        private Transform progressFill;
        private SpriteRenderer fillRenderer;

        // 설거지 중 이동 제한용
        public static bool IsWashing { get; private set; } = false;

        public bool CanInteract(PlayerController player)
        {
            // 빈 컵이 아닌 컵을 들고 있을 때 설거지 가능 (제조 중, 완성된 음료, 더러운 컵)
            var inv = player.Inventory;
            bool hasWashableCup = inv.HasDrinkInProgress || inv.HasCompletedDrink || inv.HasDirtyCup;
            return hasWashableCup && !isWashing;
        }

        public void Interact(PlayerController player)
        {
            if (!CanInteract(player)) return;

            currentPlayer = player;
            StartCoroutine(WashDishesCoroutine());
        }

        public string GetInteractionHint()
        {
            if (isWashing)
            {
                return "설거지 중...";
            }
            return "컵 세척 (E)";
        }

        private IEnumerator WashDishesCoroutine()
        {
            isWashing = true;
            IsWashing = true;

            // 프로그레스 바 동적 생성
            CreateProgressBar();

            float elapsed = 0f;
            float duration = GameConstants.DishwashingTime;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;

                // 프로그레스 바 업데이트
                float progress = elapsed / duration;
                UpdateProgressBar(progress);

                yield return null;
            }

            // 설거지 완료
            if (currentPlayer != null)
            {
                // 모든 종류의 컵 처리 (제조 중, 완성된 음료, 더러운 컵)
                currentPlayer.Inventory.ClearItem();

                // 컵 보관함에 컵 반환
                var cupStorage = FindFirstObjectByType<CupStorage>();
                if (cupStorage != null)
                {
                    cupStorage.ReturnCup();
                }

                Debug.Log("설거지 완료! 컵이 보관함으로 반환됨");
            }

            // 프로그레스 바 제거
            if (progressBar != null)
            {
                Destroy(progressBar);
                progressBar = null;
            }

            isWashing = false;
            IsWashing = false;
        }

        private void CreateProgressBar()
        {
            if (currentPlayer == null) return;

            // 프로그레스 바 컨테이너
            progressBar = new GameObject("DishwashingProgressBar");
            progressBar.transform.SetParent(currentPlayer.transform);
            progressBar.transform.localPosition = new Vector3(0, 0.7f, 0);

            // 배경
            GameObject bg = new GameObject("Background");
            bg.transform.SetParent(progressBar.transform);
            bg.transform.localPosition = Vector3.zero;
            bg.transform.localScale = new Vector3(0.8f, 0.1f, 1);
            var bgSr = bg.AddComponent<SpriteRenderer>();
            bgSr.sprite = CreateSquareSprite();
            bgSr.color = Color.black;
            bgSr.sortingOrder = 100;

            // 채우기
            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(progressBar.transform);
            fill.transform.localPosition = new Vector3(-0.35f, 0, 0);  // 왼쪽에서 시작
            fill.transform.localScale = new Vector3(0f, 0.06f, 1);
            fillRenderer = fill.AddComponent<SpriteRenderer>();
            fillRenderer.sprite = CreateSquareSprite();
            fillRenderer.color = Color.cyan;
            fillRenderer.sortingOrder = 101;
            progressFill = fill.transform;
        }

        private void UpdateProgressBar(float progress)
        {
            if (progressFill != null)
            {
                // 왼쪽에서 오른쪽으로 채워지도록
                progressFill.localScale = new Vector3(0.7f * progress, 0.06f, 1);
                progressFill.localPosition = new Vector3(-0.35f + (0.35f * progress), 0, 0);
            }

            if (fillRenderer != null)
            {
                // 노란색 → 초록색으로 그라데이션
                fillRenderer.color = Color.Lerp(Color.yellow, Color.green, progress);
            }
        }

        private Sprite CreateSquareSprite()
        {
            Texture2D texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1);
        }
    }
}
