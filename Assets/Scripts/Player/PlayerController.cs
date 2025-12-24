using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using SmileorDie.Core;
using SmileorDie.Map;
using SmileorDie.Cooking;

namespace SmileorDie.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float moveSpeed = GameConstants.PlayerMoveSpeed;

        [Header("References")]
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private SmileSystem smileSystem;

        private Rigidbody2D rb;
        private Vector2 moveInput;
        private List<IInteractable> nearbyInteractables = new List<IInteractable>();

        // Input System
        private Keyboard keyboard;

        public PlayerInventory Inventory => inventory;
        public SmileSystem SmileSystem => smileSystem;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;

            if (inventory == null)
                inventory = GetComponent<PlayerInventory>();
            if (smileSystem == null)
                smileSystem = GetComponent<SmileSystem>();

            keyboard = Keyboard.current;
        }

        private void Update()
        {
            if (keyboard == null)
                keyboard = Keyboard.current;

            // 근무 중이 아니거나 미니게임/설거지 중이면 이동 불가
            if (!GameManager.Instance.IsWorking || WaterPouringUI.IsMinigameActive || Sink.IsWashing)
            {
                moveInput = Vector2.zero;
                return;
            }

            HandleInput();
        }

        private void FixedUpdate()
        {
            Move();
        }

        private void HandleInput()
        {
            if (keyboard == null) return;

            // 이동 입력 (WASD)
            moveInput = Vector2.zero;
            if (keyboard.wKey.isPressed) moveInput.y += 1;
            if (keyboard.sKey.isPressed) moveInput.y -= 1;
            if (keyboard.aKey.isPressed) moveInput.x -= 1;
            if (keyboard.dKey.isPressed) moveInput.x += 1;
            moveInput = moveInput.normalized;

            // 상호작용 (E키)
            if (keyboard.eKey.wasPressedThisFrame)
            {
                TryInteract();
            }

            // 스마일 (Space키)
            if (keyboard.spaceKey.isPressed)
            {
                smileSystem.StartSmiling();
            }
            else
            {
                smileSystem.StopSmiling();
            }
        }

        private void Move()
        {
            rb.linearVelocity = moveInput * moveSpeed;
        }

        private void TryInteract()
        {
            // 상호작용 가능한 대상 중 가장 가까운 것 찾기
            IInteractable bestInteractable = null;
            float bestDistance = float.MaxValue;

            foreach (var interactable in nearbyInteractables)
            {
                if (interactable == null) continue;

                // CanInteract가 true인 것 우선
                if (interactable.CanInteract(this))
                {
                    var interactableTransform = (interactable as Component)?.transform;
                    if (interactableTransform != null)
                    {
                        float distance = Vector2.Distance(transform.position, interactableTransform.position);
                        if (distance < bestDistance)
                        {
                            bestDistance = distance;
                            bestInteractable = interactable;
                        }
                    }
                }
            }

            if (bestInteractable != null)
            {
                bestInteractable.Interact(this);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            // 현재 오브젝트 또는 부모에서 IInteractable 찾기
            IInteractable interactable = other.GetComponent<IInteractable>();
            if (interactable == null && other.transform.parent != null)
            {
                interactable = other.transform.parent.GetComponent<IInteractable>();
            }

            if (interactable != null && !nearbyInteractables.Contains(interactable))
            {
                nearbyInteractables.Add(interactable);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            // 현재 오브젝트 또는 부모에서 IInteractable 찾기
            IInteractable interactable = other.GetComponent<IInteractable>();
            if (interactable == null && other.transform.parent != null)
            {
                interactable = other.transform.parent.GetComponent<IInteractable>();
            }

            if (interactable != null)
            {
                nearbyInteractables.Remove(interactable);
            }
        }

        public void SetNearbyInteractable(IInteractable interactable)
        {
            if (!nearbyInteractables.Contains(interactable))
            {
                nearbyInteractables.Add(interactable);
            }
        }

        public void ClearNearbyInteractable(IInteractable interactable)
        {
            nearbyInteractables.Remove(interactable);
        }
    }
}
