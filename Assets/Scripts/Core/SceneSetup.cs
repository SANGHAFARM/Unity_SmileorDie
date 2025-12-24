using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Events;
using TMPro;
using SmileorDie.Customer;
using SmileorDie.Map;
using SmileorDie.Player;
using SmileorDie.Cooking;
using SmileorDie.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace SmileorDie.Core
{
    /// <summary>
    /// 씬 자동 설정 도구
    /// 오브젝트 우클릭 → "Setup Scene"으로 게임 오브젝트 자동 생성
    /// </summary>
    public class SceneSetup : MonoBehaviour
    {
        // 생성된 오브젝트 참조 저장
        private Transform spawnPoint;
        private Transform exitPoint;
        private Transform kioskPoint;
        private List<Transform> queuePoints = new List<Transform>();
        private List<Table> tables = new List<Table>();
        private GameObject customerPrefab;

        [ContextMenu("Setup Scene")]
        public void SetupScene()
        {
            // 기존 오브젝트 정리
            ClearExistingObjects();

            CreateGameManager();
            CreatePlayer();
            CreateMapObjects();
            CreateCustomerSystem();
            CreateUI();

            Debug.Log("Scene setup complete! Please save the scene.");
        }

        private void ClearExistingObjects()
        {
            // 기존 맵 제거
            var existingMap = GameObject.Find("Map");
            if (existingMap != null) DestroyImmediate(existingMap);

            var existingSpawner = FindFirstObjectByType<CustomerSpawner>();
            if (existingSpawner != null) DestroyImmediate(existingSpawner.gameObject);

            var existingPrefab = GameObject.Find("CustomerPrefab");
            if (existingPrefab != null) DestroyImmediate(existingPrefab);

            tables.Clear();
            queuePoints.Clear();
        }

        private void CreateGameManager()
        {
            if (FindFirstObjectByType<GameManager>() != null) return;

            GameObject gmObj = new GameObject("GameManager");
            gmObj.AddComponent<GameManager>();
        }

        private void CreatePlayer()
        {
            if (FindFirstObjectByType<PlayerController>() != null) return;

            GameObject playerObj = new GameObject("Player");
            playerObj.transform.position = new Vector3(0, 2, 0);

            // Sprite
            var sr = playerObj.AddComponent<SpriteRenderer>();
            // 플레이어 스프라이트 로드
#if UNITY_EDITOR
            var playerSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/PlayerWorker.aseprite");
            if (playerSprite != null)
            {
                sr.sprite = playerSprite;
            }
            else
            {
                sr.sprite = CreateSquareSprite();
                Debug.LogWarning("PlayerWorker 스프라이트를 찾을 수 없습니다. 기본 도형을 사용합니다.");
            }
#else
            sr.sprite = CreateSquareSprite();
#endif
            sr.color = Color.white;  // 기본 색상: 하얀색
            sr.sortingOrder = 5;

            // Physics
            var rb = playerObj.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0;
            rb.freezeRotation = true;

            var col = playerObj.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.8f, 0.8f);

            // 스마일 범위용 트리거 (별도 자식 오브젝트)
            GameObject smileRange = new GameObject("SmileRange");
            smileRange.transform.SetParent(playerObj.transform);
            smileRange.transform.localPosition = Vector3.zero;
            var smileCol = smileRange.AddComponent<CircleCollider2D>();
            smileCol.radius = GameConstants.SmileEffectRange;
            smileCol.isTrigger = true;

            // 상호작용 범위용 트리거
            GameObject interactRange = new GameObject("InteractRange");
            interactRange.transform.SetParent(playerObj.transform);
            interactRange.transform.localPosition = Vector3.zero;
            var interactCol = interactRange.AddComponent<CircleCollider2D>();
            interactCol.radius = 1.2f;
            interactCol.isTrigger = true;

            // Components (SmileSystem을 먼저 추가해야 PlayerController.Awake에서 찾을 수 있음)
            var smile = playerObj.AddComponent<SmileSystem>();
            var inv = playerObj.AddComponent<PlayerInventory>();
            var pc = playerObj.AddComponent<PlayerController>();

#if UNITY_EDITOR
            // PlayerController에 참조 연결
            var pcSO = new SerializedObject(pc);
            pcSO.FindProperty("inventory").objectReferenceValue = inv;
            pcSO.FindProperty("smileSystem").objectReferenceValue = smile;
            pcSO.ApplyModifiedProperties();
#endif
        }

        private void CreateMapObjects()
        {
            // 맵 컨테이너
            GameObject mapContainer = new GameObject("Map");

            // 벽/바닥 (배경)
            CreateBackground(mapContainer.transform);

            // 주방 영역 (상단)
            CreateKitchenArea(mapContainer.transform);

            // 홀 영역 (하단)
            CreateHallArea(mapContainer.transform);

            // 벽 (이동 제한)
            CreateWalls(mapContainer.transform);
        }

        private void CreateBackground(Transform parent)
        {
            // 주방 배경
            GameObject kitchen = new GameObject("KitchenFloor");
            kitchen.transform.SetParent(parent);
            kitchen.transform.position = new Vector3(0, 3, 1);
            var kitchenSr = kitchen.AddComponent<SpriteRenderer>();
            kitchenSr.sprite = CreateSquareSprite();
            kitchenSr.color = new Color(0.9f, 0.85f, 0.8f);
            kitchen.transform.localScale = new Vector3(16, 3, 1);
            kitchenSr.sortingOrder = -10;

            // 홀 배경
            GameObject hall = new GameObject("HallFloor");
            hall.transform.SetParent(parent);
            hall.transform.position = new Vector3(0, -1.5f, 1);
            var hallSr = hall.AddComponent<SpriteRenderer>();
            hallSr.sprite = CreateSquareSprite();
            hallSr.color = new Color(0.85f, 0.8f, 0.75f);
            hall.transform.localScale = new Vector3(16, 6, 1);
            hallSr.sortingOrder = -10;

            // 카운터 (중단 구분선) - 일부만 막음
            GameObject counter = new GameObject("Counter");
            counter.transform.SetParent(parent);
            counter.transform.position = new Vector3(4, 1.5f, 0);
            var counterSr = counter.AddComponent<SpriteRenderer>();
            counterSr.sprite = CreateSquareSprite();
            counterSr.color = new Color(0.55f, 0.35f, 0.2f);
            counter.transform.localScale = new Vector3(6, 0.5f, 1);
            counter.AddComponent<BoxCollider2D>();

            // 주방-홀 연결 통로 표시
            GameObject doorway = new GameObject("Doorway");
            doorway.transform.SetParent(parent);
            doorway.transform.position = new Vector3(-2, 1.5f, 0);
            var doorSr = doorway.AddComponent<SpriteRenderer>();
            doorSr.sprite = CreateSquareSprite();
            doorSr.color = new Color(0.7f, 0.65f, 0.6f);
            doorway.transform.localScale = new Vector3(2, 0.5f, 1);
            doorSr.sortingOrder = -5;
        }

        private void CreateKitchenArea(Transform parent)
        {
            // 싱크대 (상단 좌측)
            CreateInteractableWithCollision<Sink>(parent, "Sink", new Vector3(-5, 3.5f, 0), Color.gray, new Vector2(1.5f, 1));

            // 컵 보관대 (싱크대 바로 옆)
            CreateInteractableWithCollision<CupStorage>(parent, "CupStorage", new Vector3(-3, 3.5f, 0), Color.white, new Vector2(1.5f, 1));

            // 커피머신 (상단 중앙)
            CreateInteractableWithCollision<CoffeeMachine>(parent, "CoffeeMachine", new Vector3(0, 3.5f, 0), new Color(0.4f, 0.25f, 0.15f), new Vector2(1.5f, 1));
        }

        private void CreateHallArea(Transform parent)
        {
            // 키오스크
            GameObject kiosk = new GameObject("Kiosk");
            kiosk.transform.SetParent(parent);
            kiosk.transform.position = new Vector3(6, 0f, 0);
            var kioskSr = kiosk.AddComponent<SpriteRenderer>();
            kioskSr.sprite = CreateSquareSprite();
            kioskSr.color = Color.gray;
            kiosk.transform.localScale = new Vector3(0.5f, 1.5f, 1);
            kiosk.AddComponent<BoxCollider2D>(); // 물리적 콜리전

            // 키오스크 앞 위치 (손님 주문 위치)
            GameObject kioskPointObj = new GameObject("KioskPoint");
            kioskPointObj.transform.SetParent(parent);
            kioskPointObj.transform.position = new Vector3(5, 0f, 0);
            kioskPoint = kioskPointObj.transform;

            // 대기줄 위치들
            for (int i = 0; i < 3; i++)
            {
                GameObject queuePointObj = new GameObject($"QueuePoint_{i}");
                queuePointObj.transform.SetParent(parent);
                queuePointObj.transform.position = new Vector3(4 - i, 0f, 0);
                queuePoints.Add(queuePointObj.transform);
            }

            // 테이블 3개
            tables.Add(CreateTable(parent, "Table_1", new Vector3(-4, -2.5f, 0)));
            tables.Add(CreateTable(parent, "Table_2", new Vector3(0, -2.5f, 0)));
            tables.Add(CreateTable(parent, "Table_3", new Vector3(4, -2.5f, 0)));

            // 출입문 (퇴장 위치)
            GameObject exitDoor = new GameObject("ExitDoor");
            exitDoor.transform.SetParent(parent);
            exitDoor.transform.position = new Vector3(0, -4.5f, 0);
            exitPoint = exitDoor.transform;

            // 스폰 포인트 (입장 위치)
            GameObject spawnPointObj = new GameObject("SpawnPoint");
            spawnPointObj.transform.SetParent(parent);
            spawnPointObj.transform.position = new Vector3(0, -5.5f, 0);
            spawnPoint = spawnPointObj.transform;
        }

        private void CreateWalls(Transform parent)
        {
            // 상단 벽
            CreateWall(parent, "WallTop", new Vector3(0, 4.5f, 0), new Vector2(16, 1));
            // 하단 벽
            CreateWall(parent, "WallBottom", new Vector3(0, -5f, 0), new Vector2(16, 1));
            // 좌측 벽
            CreateWall(parent, "WallLeft", new Vector3(-8, 0, 0), new Vector2(1, 10));
            // 우측 벽
            CreateWall(parent, "WallRight", new Vector3(8, 0, 0), new Vector2(1, 10));

            // 주방-홀 구분 벽 (왼쪽 부분)
            CreateWall(parent, "WallKitchenLeft", new Vector3(-5.5f, 1.5f, 0), new Vector2(4, 0.5f));
        }

        private void CreateWall(Transform parent, string name, Vector3 position, Vector2 size)
        {
            GameObject wall = new GameObject(name);
            wall.transform.SetParent(parent);
            wall.transform.position = position;
            var col = wall.AddComponent<BoxCollider2D>();
            col.size = size;
        }

        private Table CreateTable(Transform parent, string name, Vector3 position)
        {
            GameObject table = new GameObject(name);
            table.transform.SetParent(parent);
            table.transform.position = position;

            var sr = table.AddComponent<SpriteRenderer>();
            sr.sprite = CreateSquareSprite();
            sr.color = new Color(0.55f, 0.35f, 0.2f);
            table.transform.localScale = new Vector3(1.5f, 0.67f, 1);  // Y축 2/3로 축소

            // 물리적 콜리전
            var col = table.AddComponent<BoxCollider2D>();

            // 상호작용용 트리거 (자식 오브젝트)
            GameObject triggerObj = new GameObject("InteractTrigger");
            triggerObj.transform.SetParent(table.transform);
            triggerObj.transform.localPosition = Vector3.zero;
            var triggerCol = triggerObj.AddComponent<BoxCollider2D>();
            triggerCol.size = new Vector2(1.5f, 1.5f);
            triggerCol.isTrigger = true;

            var tableComp = table.AddComponent<Table>();

            // 손님 자리
            GameObject seat = new GameObject("CustomerSeat");
            seat.transform.SetParent(table.transform);
            seat.transform.localPosition = new Vector3(0, -1.2f, 0);

            // 더러운 컵 비주얼 (밝은 갈색)
            GameObject dirtyCup = new GameObject("DirtyCupVisual");
            dirtyCup.transform.SetParent(table.transform);
            dirtyCup.transform.localPosition = new Vector3(0, 0.2f, 0);
            var cupSr = dirtyCup.AddComponent<SpriteRenderer>();
            cupSr.sprite = CreateSquareSprite();
            cupSr.color = new Color(0.7f, 0.5f, 0.3f);  // 밝은 갈색
            dirtyCup.transform.localScale = new Vector3(0.25f, 0.3f, 1);
            cupSr.sortingOrder = 5;
            dirtyCup.SetActive(false);

#if UNITY_EDITOR
            // Table 컴포넌트에 참조 연결
            var tableSO = new SerializedObject(tableComp);
            tableSO.FindProperty("customerSeatTransform").objectReferenceValue = seat.transform;
            tableSO.FindProperty("dirtyCupVisual").objectReferenceValue = dirtyCup;
            tableSO.FindProperty("spriteRenderer").objectReferenceValue = sr;
            tableSO.ApplyModifiedProperties();
#endif

            return tableComp;
        }

        private T CreateInteractableWithCollision<T>(Transform parent, string name, Vector3 position, Color color, Vector2 size) where T : Component
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent);
            obj.transform.position = position;

            var sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = CreateSquareSprite();
            sr.color = color;
            obj.transform.localScale = new Vector3(size.x, size.y, 1);

            // 물리적 콜리전 (통과 불가)
            var col = obj.AddComponent<BoxCollider2D>();

            // 상호작용용 트리거 (자식 오브젝트)
            GameObject triggerObj = new GameObject("InteractTrigger");
            triggerObj.transform.SetParent(obj.transform);
            triggerObj.transform.localPosition = Vector3.zero;
            var triggerCol = triggerObj.AddComponent<BoxCollider2D>();
            triggerCol.size = new Vector2(1.5f, 1.5f);
            triggerCol.isTrigger = true;

            return obj.AddComponent<T>();
        }

        private void CreateCustomerSystem()
        {
            GameObject spawnerObj = new GameObject("CustomerSpawner");
            var spawner = spawnerObj.AddComponent<CustomerSpawner>();
            spawnerObj.AddComponent<OrderManager>();

            // 손님 프리팹 생성
            customerPrefab = CreateCustomerPrefab();

#if UNITY_EDITOR
            // CustomerSpawner에 참조 연결 (SerializedField에 접근)
            var so = new SerializedObject(spawner);
            so.FindProperty("customerPrefab").objectReferenceValue = customerPrefab;
            so.FindProperty("spawnPoint").objectReferenceValue = spawnPoint;
            so.FindProperty("exitPoint").objectReferenceValue = exitPoint;
            so.FindProperty("kioskPoint").objectReferenceValue = kioskPoint;

            // queuePoints 리스트
            var queueProp = so.FindProperty("queuePoints");
            queueProp.ClearArray();
            for (int i = 0; i < queuePoints.Count; i++)
            {
                queueProp.InsertArrayElementAtIndex(i);
                queueProp.GetArrayElementAtIndex(i).objectReferenceValue = queuePoints[i];
            }

            // tables 리스트
            var tablesProp = so.FindProperty("tables");
            tablesProp.ClearArray();
            for (int i = 0; i < tables.Count; i++)
            {
                tablesProp.InsertArrayElementAtIndex(i);
                tablesProp.GetArrayElementAtIndex(i).objectReferenceValue = tables[i];
            }

            so.ApplyModifiedProperties();
#endif
        }

        private GameObject CreateCustomerPrefab()
        {
            GameObject prefab = new GameObject("CustomerPrefab");

            var sr = prefab.AddComponent<SpriteRenderer>();
            sr.sprite = CreateSquareSprite();
            sr.color = new Color(1f, 0.6f, 0f); // 주황색
            sr.sortingOrder = 3;
            prefab.transform.localScale = new Vector3(0.8f, 0.8f, 1);

            var col = prefab.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.8f, 0.8f);

            var customer = prefab.AddComponent<CustomerController>();

            // 인내심 바 (부모 스케일 0.8 보정을 위해 1/0.8 = 1.25 적용)
            GameObject patienceBar = new GameObject("PatienceBar");
            patienceBar.transform.SetParent(prefab.transform);
            patienceBar.transform.localPosition = new Vector3(0, 0.8f, 0);
            patienceBar.transform.localScale = new Vector3(1.25f, 1.25f, 1);  // 부모 스케일 보정

            GameObject bg = new GameObject("Background");
            bg.transform.SetParent(patienceBar.transform);
            bg.transform.localPosition = Vector3.zero;
            bg.transform.localScale = new Vector3(0.8f, 0.16f, 1);  // Y축 2배
            var bgSr = bg.AddComponent<SpriteRenderer>();
            bgSr.sprite = CreateSquareSprite();
            bgSr.color = Color.black;
            bgSr.sortingOrder = 100;

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(patienceBar.transform);
            fill.transform.localPosition = Vector3.zero;
            fill.transform.localScale = new Vector3(0.75f, 0.1f, 1);  // Y축 2배
            var fillSr = fill.AddComponent<SpriteRenderer>();
            fillSr.sprite = CreateSquareSprite();
            fillSr.color = Color.green;
            fillSr.sortingOrder = 101;

#if UNITY_EDITOR
            // CustomerController에 참조 연결
            var so = new SerializedObject(customer);
            so.FindProperty("spriteRenderer").objectReferenceValue = sr;
            so.FindProperty("patienceBarPivot").objectReferenceValue = patienceBar.transform;
            so.FindProperty("patienceBarFill").objectReferenceValue = fillSr;
            so.ApplyModifiedProperties();
#endif

            patienceBar.SetActive(false);

            // 비활성화 (프리팹으로 사용)
            prefab.SetActive(false);

            return prefab;
        }

        private void CreateUI()
        {
            // 기존 UI 제거
            var existingCanvas = GameObject.Find("GameCanvas");
            if (existingCanvas != null) DestroyImmediate(existingCanvas);

            // 기존 EventSystem 제거
            var existingEventSystem = GameObject.Find("EventSystem");
            if (existingEventSystem != null) DestroyImmediate(existingEventSystem);

            // EventSystem 생성 (UI 클릭에 필수!)
            GameObject eventSystemObj = new GameObject("EventSystem");
            eventSystemObj.AddComponent<EventSystem>();
            eventSystemObj.AddComponent<InputSystemUIInputModule>();

            // Canvas 생성
            GameObject canvasObj = new GameObject("GameCanvas");
            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            canvasObj.AddComponent<CanvasScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();

            // GameUI 컴포넌트 추가
            var gameUI = canvasObj.AddComponent<GameUI>();

            // === 좌측 상단 패널 (멘탈, 스마일, 돈) ===
            GameObject leftPanel = CreateUIPanel(canvasObj.transform, "LeftPanel",
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -20), new Vector2(250, 150));

            // 멘탈 게이지
            var mentalSlider = CreateSlider(leftPanel.transform, "MentalGauge",
                new Vector2(0, 1), new Vector2(0, -10), new Vector2(200, 25), new Color(0.8f, 0.2f, 0.2f));

            // 스마일 게이지
            var smileSlider = CreateSlider(leftPanel.transform, "SmileGauge",
                new Vector2(0, 1), new Vector2(0, -45), new Vector2(200, 25), new Color(1f, 0.8f, 0.2f));

            // 돈 텍스트
            var moneyText = CreateText(leftPanel.transform, "MoneyText",
                new Vector2(0, 1), new Vector2(10, -80), "₩0", 20, TextAlignmentOptions.Left);

            // === 중앙 상단 패널 (페이즈, 시간, 날짜) ===
            GameObject centerPanel = CreateUIPanel(canvasObj.transform, "CenterPanel",
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(200, 100));

            var dayText = CreateText(centerPanel.transform, "DayText",
                new Vector2(0.5f, 1), new Vector2(0, -10), "Day 1/10", 18, TextAlignmentOptions.Center);

            var phaseText = CreateText(centerPanel.transform, "PhaseText",
                new Vector2(0.5f, 1), new Vector2(0, -35), "오전 근무", 24, TextAlignmentOptions.Center);

            var timeText = CreateText(centerPanel.transform, "TimeText",
                new Vector2(0.5f, 1), new Vector2(0, -65), "03:00", 20, TextAlignmentOptions.Center);

            // === 우측 상단 패널 (컴플레인) ===
            GameObject rightPanel = CreateUIPanel(canvasObj.transform, "RightPanel",
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, -20), new Vector2(200, 80));

            var dailyComplaintText = CreateText(rightPanel.transform, "DailyComplaintText",
                new Vector2(1, 1), new Vector2(-10, -15), "오늘: 0/3", 18, TextAlignmentOptions.Right);

            var totalComplaintText = CreateText(rightPanel.transform, "TotalComplaintText",
                new Vector2(1, 1), new Vector2(-10, -40), "누적: 0/10", 18, TextAlignmentOptions.Right);

            // === 주문 목록 (좌측) ===
            GameObject orderPanel = CreateUIPanel(canvasObj.transform, "OrderPanel",
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -180), new Vector2(200, 150));

            var orderTitle = CreateText(orderPanel.transform, "OrderTitle",
                new Vector2(0, 1), new Vector2(10, -10), "[주문 목록]", 16, TextAlignmentOptions.Left);

            GameObject orderListContainer = new GameObject("OrderListContainer");
            orderListContainer.transform.SetParent(orderPanel.transform);
            var orderListRect = orderListContainer.AddComponent<RectTransform>();
            orderListRect.anchorMin = new Vector2(0, 0);
            orderListRect.anchorMax = new Vector2(1, 1);
            orderListRect.offsetMin = new Vector2(10, 10);
            orderListRect.offsetMax = new Vector2(-10, -35);

            // OrderListUI 추가
            var orderListUI = canvasObj.AddComponent<OrderListUI>();

            // === 페이즈 오버레이 ===
            GameObject phaseOverlay = CreateUIPanel(canvasObj.transform, "PhaseOverlay",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400, 100));
            var overlayImage = phaseOverlay.GetComponent<Image>();
            if (overlayImage != null) overlayImage.color = new Color(0, 0, 0, 0.7f);

            var phaseOverlayText = CreateText(phaseOverlay.transform, "PhaseOverlayText",
                new Vector2(0.5f, 0.5f), Vector2.zero, "오전 근무 시작", 32, TextAlignmentOptions.Center);
            phaseOverlay.SetActive(false);

            // === 게임오버 패널 ===
            GameObject gameOverPanel = CreateUIPanel(canvasObj.transform, "GameOverPanel",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600, 300));
            var gameOverPanelImage = gameOverPanel.GetComponent<Image>();
            if (gameOverPanelImage != null) gameOverPanelImage.color = new Color(0, 0, 0, 0.9f);

            var gameOverTitle = CreateText(gameOverPanel.transform, "GameOverTitle",
                new Vector2(0.5f, 0.7f), Vector2.zero, "GAME OVER", 48, TextAlignmentOptions.Center);
            gameOverTitle.color = Color.red;

            var gameOverReasonText = CreateText(gameOverPanel.transform, "GameOverReasonText",
                new Vector2(0.5f, 0.4f), Vector2.zero, "", 24, TextAlignmentOptions.Center);

            gameOverPanel.SetActive(false);

            // === GameUI에 참조 연결 ===
#if UNITY_EDITOR
            var so = new SerializedObject(gameUI);
            so.FindProperty("mentalGaugeSlider").objectReferenceValue = mentalSlider;
            so.FindProperty("smileGaugeSlider").objectReferenceValue = smileSlider;
            so.FindProperty("moneyText").objectReferenceValue = moneyText;
            so.FindProperty("phaseText").objectReferenceValue = phaseText;
            so.FindProperty("timeText").objectReferenceValue = timeText;
            so.FindProperty("dayText").objectReferenceValue = dayText;
            so.FindProperty("dailyComplaintText").objectReferenceValue = dailyComplaintText;
            so.FindProperty("totalComplaintText").objectReferenceValue = totalComplaintText;
            so.FindProperty("phaseOverlay").objectReferenceValue = phaseOverlay;
            so.FindProperty("phaseOverlayText").objectReferenceValue = phaseOverlayText;
            so.FindProperty("gameOverPanel").objectReferenceValue = gameOverPanel;
            so.FindProperty("gameOverReasonText").objectReferenceValue = gameOverReasonText;
            so.ApplyModifiedProperties();

            var orderSO = new SerializedObject(orderListUI);
            orderSO.FindProperty("orderListContainer").objectReferenceValue = orderListContainer.transform;
            orderSO.ApplyModifiedProperties();
#endif

            // === WaterPouringUI 생성 (기존 CookingUI 대체) ===
            CreateWaterPouringUI(canvasObj.transform);

            Debug.Log("UI created successfully!");
        }

        private void CreateCookingUI(Transform canvasTransform)
        {
            // CookingUI 컴포넌트 추가
            var cookingUI = canvasTransform.gameObject.AddComponent<CookingUI>();

            // 쿠킹 패널 (화면 중앙)
            GameObject cookingPanel = new GameObject("CookingPanel");
            cookingPanel.transform.SetParent(canvasTransform, false);

            var panelRect = cookingPanel.AddComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.anchoredPosition = Vector2.zero;
            panelRect.sizeDelta = new Vector2(500, 350);
            panelRect.localScale = Vector3.one;

            var panelImage = cookingPanel.AddComponent<Image>();
            panelImage.color = new Color(0.2f, 0.15f, 0.1f, 0.95f);

            // 타이틀
            var titleText = CreateText(cookingPanel.transform, "Title",
                new Vector2(0.5f, 1), new Vector2(0, -25), "음료 제조", 28, TextAlignmentOptions.Center);

            // 재료 버튼들 생성 (3개: 얼음, 물, 에스프레소)
            string[] ingredients = { "얼음", "물", "에스프레소" };
            float buttonSpacing = 140f;
            float startX = -buttonSpacing;

            var ingredientButtons = new List<CookingUI.IngredientButton>();

            for (int i = 0; i < ingredients.Length; i++)
            {
                Vector2 pos = new Vector2(startX + (i * buttonSpacing), 20);
                var btnData = CreateIngredientButton(cookingPanel.transform, ingredients[i], pos);
                ingredientButtons.Add(btnData);
            }

            // 안내 텍스트
            var hintText = CreateText(cookingPanel.transform, "HintText",
                new Vector2(0.5f, 0), new Vector2(0, 70), "순서: 얼음 -> 물 -> 에스프레소", 14, TextAlignmentOptions.Center);

            // 취소 버튼
            GameObject cancelBtn = CreateButton(cookingPanel.transform, "CancelButton",
                new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(120, 40), "취소", new Color(0.6f, 0.2f, 0.2f));

            cookingPanel.SetActive(false);

            // CookingUI에 참조 연결
#if UNITY_EDITOR
            var cookingSO = new SerializedObject(cookingUI);
            cookingSO.FindProperty("cookingPanel").objectReferenceValue = cookingPanel;

            var buttonsProp = cookingSO.FindProperty("ingredientButtons");
            buttonsProp.arraySize = ingredientButtons.Count;
            for (int i = 0; i < ingredientButtons.Count; i++)
            {
                var element = buttonsProp.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("button").objectReferenceValue = ingredientButtons[i].button;
                element.FindPropertyRelative("nameText").objectReferenceValue = ingredientButtons[i].nameText;
                element.FindPropertyRelative("orderText").objectReferenceValue = ingredientButtons[i].orderText;
                element.FindPropertyRelative("rectTransform").objectReferenceValue = ingredientButtons[i].rectTransform;
            }

            cookingSO.ApplyModifiedProperties();

            // 취소 버튼 이벤트 연결
            var cancelButton = cancelBtn.GetComponent<Button>();
            if (cancelButton != null)
            {
                UnityEditor.Events.UnityEventTools.AddPersistentListener(
                    cancelButton.onClick,
                    cookingUI.CancelCooking
                );
            }
#endif
        }

        private CookingUI.IngredientButton CreateIngredientButton(Transform parent, string ingredientName, Vector2 position)
        {
            GameObject btnObj = new GameObject($"Btn_{ingredientName}");
            btnObj.transform.SetParent(parent, false);

            var rect = btnObj.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(120, 120);
            rect.localScale = Vector3.one;

            var image = btnObj.AddComponent<Image>();
            image.color = new Color(0.9f, 0.85f, 0.7f);
            image.raycastTarget = true;

            var button = btnObj.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = new Color(0.9f, 0.85f, 0.7f);
            colors.highlightedColor = new Color(1f, 0.95f, 0.8f);
            colors.pressedColor = new Color(0.7f, 0.65f, 0.5f);
            colors.selectedColor = new Color(0.9f, 0.85f, 0.7f);
            button.colors = colors;

            // 재료 이름 텍스트
            GameObject nameObj = new GameObject("NameText");
            nameObj.transform.SetParent(btnObj.transform, false);
            var nameRect = nameObj.AddComponent<RectTransform>();
            nameRect.anchorMin = Vector2.zero;
            nameRect.anchorMax = Vector2.one;
            nameRect.offsetMin = Vector2.zero;
            nameRect.offsetMax = Vector2.zero;
            nameRect.localScale = Vector3.one;
            var nameText = nameObj.AddComponent<TextMeshProUGUI>();
            nameText.text = ingredientName;
            nameText.fontSize = 18;
            nameText.color = Color.black;
            nameText.alignment = TextAlignmentOptions.Center;
            nameText.raycastTarget = false;

            // 순서 표시 텍스트 (처음엔 숨김)
            GameObject orderObj = new GameObject("OrderText");
            orderObj.transform.SetParent(btnObj.transform, false);
            var orderRect = orderObj.AddComponent<RectTransform>();
            orderRect.anchorMin = new Vector2(1, 1);
            orderRect.anchorMax = new Vector2(1, 1);
            orderRect.pivot = new Vector2(1, 1);
            orderRect.anchoredPosition = new Vector2(-5, -5);
            orderRect.sizeDelta = new Vector2(30, 30);
            orderRect.localScale = Vector3.one;
            var orderText = orderObj.AddComponent<TextMeshProUGUI>();
            orderText.text = "";
            orderText.fontSize = 24;
            orderText.color = new Color(0.2f, 0.8f, 0.2f);
            orderText.alignment = TextAlignmentOptions.Center;
            orderText.fontStyle = FontStyles.Bold;
            orderText.raycastTarget = false;
            orderObj.SetActive(false);

            return new CookingUI.IngredientButton
            {
                button = button,
                nameText = nameText,
                orderText = orderText,
                ingredientName = ingredientName,
                rectTransform = rect
            };
        }

        private void CreateWaterPouringUI(Transform canvasTransform)
        {
            // WaterPouringUI 컴포넌트 추가
            var waterPouringUI = canvasTransform.gameObject.AddComponent<WaterPouringUI>();

            // 메인 패널 (큰 창)
            GameObject panel = new GameObject("WaterPouringPanel");
            panel.transform.SetParent(canvasTransform, false);

            var panelRect = panel.AddComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.anchoredPosition = Vector2.zero;
            panelRect.sizeDelta = new Vector2(900, 650);
            panelRect.localScale = Vector3.one;

            var panelImage = panel.AddComponent<Image>();
            panelImage.color = new Color(0.15f, 0.15f, 0.2f, 0.95f);

            // 페이즈 텍스트 (상단)
            var phaseTextObj = CreateText(panel.transform, "PhaseText",
                new Vector2(0.5f, 1), new Vector2(0, -30), "물 채우기", 32, TextAlignmentOptions.Center);

            // ========================================
            // === 물 붓기 단계 UI ===
            // ========================================

            // === 정수기 (상단) ===
            GameObject dispenser = new GameObject("Dispenser");
            dispenser.transform.SetParent(panel.transform, false);
            var dispenserRect = dispenser.AddComponent<RectTransform>();
            dispenserRect.anchorMin = new Vector2(0.5f, 0.8f);
            dispenserRect.anchorMax = new Vector2(0.5f, 0.8f);
            dispenserRect.sizeDelta = new Vector2(80, 60);
            dispenserRect.anchoredPosition = Vector2.zero;
            var dispenserImage = dispenser.AddComponent<Image>();
            dispenserImage.color = new Color(0.5f, 0.5f, 0.55f);

            // 물줄기 (정수기 아래)
            GameObject waterStream = new GameObject("WaterStream");
            waterStream.transform.SetParent(panel.transform, false);
            var streamRect = waterStream.AddComponent<RectTransform>();
            streamRect.anchorMin = new Vector2(0.5f, 0.5f);
            streamRect.anchorMax = new Vector2(0.5f, 0.5f);
            streamRect.sizeDelta = new Vector2(8, 120);
            streamRect.anchoredPosition = new Vector2(0, 60);
            var streamImage = waterStream.AddComponent<Image>();
            streamImage.color = new Color(0.3f, 0.6f, 1f, 0.8f);
            waterStream.SetActive(false);

            // === 컵 컨테이너 (물 500ml) ===
            GameObject cupContainer = new GameObject("CupContainer");
            cupContainer.transform.SetParent(panel.transform, false);
            var cupContainerRect = cupContainer.AddComponent<RectTransform>();
            cupContainerRect.anchorMin = new Vector2(0.5f, 0.35f);
            cupContainerRect.anchorMax = new Vector2(0.5f, 0.35f);
            cupContainerRect.sizeDelta = new Vector2(160, 280);
            cupContainerRect.anchoredPosition = Vector2.zero;

            // 컵 배경 (흰색 테두리)
            GameObject cupBg = new GameObject("CupBackground");
            cupBg.transform.SetParent(cupContainer.transform, false);
            var cupBgRect = cupBg.AddComponent<RectTransform>();
            cupBgRect.anchorMin = Vector2.zero;
            cupBgRect.anchorMax = Vector2.one;
            cupBgRect.sizeDelta = Vector2.zero;
            cupBgRect.offsetMin = Vector2.zero;
            cupBgRect.offsetMax = Vector2.zero;
            var cupBgImage = cupBg.AddComponent<Image>();
            cupBgImage.color = new Color(0.9f, 0.9f, 0.9f);

            // 컵 내부 (어두운 배경)
            GameObject cupInner = new GameObject("CupInner");
            cupInner.transform.SetParent(cupContainer.transform, false);
            var cupInnerRect = cupInner.AddComponent<RectTransform>();
            cupInnerRect.anchorMin = Vector2.zero;
            cupInnerRect.anchorMax = Vector2.one;
            cupInnerRect.offsetMin = new Vector2(5, 5);
            cupInnerRect.offsetMax = new Vector2(-5, -5);
            var cupInnerImage = cupInner.AddComponent<Image>();
            cupInnerImage.color = new Color(0.2f, 0.2f, 0.25f);

            // 성공 범위 표시 (250-350ml = 50%-70%)
            GameObject successZone = new GameObject("SuccessZone");
            successZone.transform.SetParent(cupContainer.transform, false);
            var successRect = successZone.AddComponent<RectTransform>();
            successRect.anchorMin = new Vector2(0, 0.5f);
            successRect.anchorMax = new Vector2(1, 0.7f);
            successRect.offsetMin = new Vector2(5, 0);
            successRect.offsetMax = new Vector2(-5, 0);
            var successImage = successZone.AddComponent<Image>();
            successImage.color = new Color(1f, 0.7f, 0.3f, 0.3f);

            // 물 채우기 (아래에서 위로)
            GameObject waterFill = new GameObject("WaterFill");
            waterFill.transform.SetParent(cupContainer.transform, false);
            var waterRect = waterFill.AddComponent<RectTransform>();
            waterRect.anchorMin = Vector2.zero;
            waterRect.anchorMax = Vector2.one;
            waterRect.offsetMin = new Vector2(5, 5);
            waterRect.offsetMax = new Vector2(-5, -5);
            waterRect.pivot = new Vector2(0.5f, 0);
            var waterImage = waterFill.AddComponent<Image>();
            waterImage.sprite = CreateUISprite();
            waterImage.color = new Color(0.3f, 0.6f, 1f);
            waterImage.type = Image.Type.Filled;
            waterImage.fillMethod = Image.FillMethod.Vertical;
            waterImage.fillOrigin = 0;
            waterImage.fillAmount = 0;

            // 눈금 표시
            string[] markLabels = { "100", "200", "300", "400" };
            float[] markPositions = { 0.2f, 0.4f, 0.6f, 0.8f };
            TextMeshProUGUI[] marks = new TextMeshProUGUI[4];

            for (int i = 0; i < 4; i++)
            {
                GameObject markLine = new GameObject($"MarkLine{markLabels[i]}");
                markLine.transform.SetParent(cupContainer.transform, false);
                var lineRect = markLine.AddComponent<RectTransform>();
                lineRect.anchorMin = new Vector2(0, markPositions[i]);
                lineRect.anchorMax = new Vector2(1, markPositions[i]);
                lineRect.sizeDelta = new Vector2(0, 2);
                lineRect.offsetMin = new Vector2(5, -1);
                lineRect.offsetMax = new Vector2(-5, 1);
                var lineImage = markLine.AddComponent<Image>();
                lineImage.color = new Color(0.4f, 0.4f, 0.4f);

                GameObject markTextObj = new GameObject($"Mark{markLabels[i]}");
                markTextObj.transform.SetParent(cupContainer.transform, false);
                var markRect = markTextObj.AddComponent<RectTransform>();
                markRect.anchorMin = new Vector2(1, markPositions[i]);
                markRect.anchorMax = new Vector2(1, markPositions[i]);
                markRect.sizeDelta = new Vector2(50, 20);
                markRect.anchoredPosition = new Vector2(30, 0);
                marks[i] = markTextObj.AddComponent<TextMeshProUGUI>();
                marks[i].text = markLabels[i];
                marks[i].fontSize = 14;
                marks[i].alignment = TextAlignmentOptions.Left;
                marks[i].color = Color.white;
            }

            // ========================================
            // === 에스프레소 단계 UI ===
            // ========================================
            GameObject espressoContainer = new GameObject("EspressoPhaseContainer");
            espressoContainer.transform.SetParent(panel.transform, false);
            var espressoContainerRect = espressoContainer.AddComponent<RectTransform>();
            espressoContainerRect.anchorMin = Vector2.zero;
            espressoContainerRect.anchorMax = Vector2.one;
            espressoContainerRect.offsetMin = Vector2.zero;
            espressoContainerRect.offsetMax = Vector2.zero;
            espressoContainer.SetActive(false);

            // 커피 머신 (상단)
            GameObject coffeeMachine = new GameObject("CoffeeMachine");
            coffeeMachine.transform.SetParent(espressoContainer.transform, false);
            var coffeeMachineRect = coffeeMachine.AddComponent<RectTransform>();
            coffeeMachineRect.anchorMin = new Vector2(0.5f, 0.65f);
            coffeeMachineRect.anchorMax = new Vector2(0.5f, 0.65f);
            coffeeMachineRect.sizeDelta = new Vector2(120, 100);
            coffeeMachineRect.anchoredPosition = Vector2.zero;
            var coffeeMachineImage = coffeeMachine.AddComponent<Image>();
            coffeeMachineImage.color = new Color(0.3f, 0.2f, 0.15f);

            // 에스프레소 추출 노즐
            GameObject nozzle = new GameObject("Nozzle");
            nozzle.transform.SetParent(coffeeMachine.transform, false);
            var nozzleRect = nozzle.AddComponent<RectTransform>();
            nozzleRect.anchorMin = new Vector2(0.5f, 0);
            nozzleRect.anchorMax = new Vector2(0.5f, 0);
            nozzleRect.sizeDelta = new Vector2(20, 15);
            nozzleRect.anchoredPosition = new Vector2(0, -7);
            var nozzleImage = nozzle.AddComponent<Image>();
            nozzleImage.color = new Color(0.2f, 0.15f, 0.1f);

            // 에스프레소 스트림
            GameObject espressoStream = new GameObject("EspressoStream");
            espressoStream.transform.SetParent(espressoContainer.transform, false);
            var espStreamRect = espressoStream.AddComponent<RectTransform>();
            espStreamRect.anchorMin = new Vector2(0.5f, 0.45f);
            espStreamRect.anchorMax = new Vector2(0.5f, 0.45f);
            espStreamRect.sizeDelta = new Vector2(6, 60);
            espStreamRect.anchoredPosition = Vector2.zero;
            var espStreamImage = espressoStream.AddComponent<Image>();
            espStreamImage.color = new Color(0.4f, 0.25f, 0.15f, 0.9f);
            espressoStream.SetActive(false);

            // 에스프레소 컵 컨테이너 (100ml - 작은 컵)
            GameObject espressoCupContainer = new GameObject("EspressoCupContainer");
            espressoCupContainer.transform.SetParent(espressoContainer.transform, false);
            var espCupContainerRect = espressoCupContainer.AddComponent<RectTransform>();
            espCupContainerRect.anchorMin = new Vector2(0.5f, 0.3f);
            espCupContainerRect.anchorMax = new Vector2(0.5f, 0.3f);
            espCupContainerRect.sizeDelta = new Vector2(60, 80);  // 작은 에스프레소 컵
            espCupContainerRect.anchoredPosition = Vector2.zero;

            // 에스프레소 컵 배경
            GameObject espCupBg = new GameObject("EspressoCupBackground");
            espCupBg.transform.SetParent(espressoCupContainer.transform, false);
            var espCupBgRect = espCupBg.AddComponent<RectTransform>();
            espCupBgRect.anchorMin = Vector2.zero;
            espCupBgRect.anchorMax = Vector2.one;
            espCupBgRect.offsetMin = Vector2.zero;
            espCupBgRect.offsetMax = Vector2.zero;
            var espCupBgImage = espCupBg.AddComponent<Image>();
            espCupBgImage.color = new Color(0.9f, 0.9f, 0.9f);

            // 에스프레소 컵 내부
            GameObject espCupInner = new GameObject("EspressoCupInner");
            espCupInner.transform.SetParent(espressoCupContainer.transform, false);
            var espCupInnerRect = espCupInner.AddComponent<RectTransform>();
            espCupInnerRect.anchorMin = Vector2.zero;
            espCupInnerRect.anchorMax = Vector2.one;
            espCupInnerRect.offsetMin = new Vector2(3, 3);
            espCupInnerRect.offsetMax = new Vector2(-3, -3);
            var espCupInnerImage = espCupInner.AddComponent<Image>();
            espCupInnerImage.color = new Color(0.15f, 0.1f, 0.08f);

            // 에스프레소 채우기
            GameObject espressoFill = new GameObject("EspressoFill");
            espressoFill.transform.SetParent(espressoCupContainer.transform, false);
            var espFillRect = espressoFill.AddComponent<RectTransform>();
            espFillRect.anchorMin = Vector2.zero;
            espFillRect.anchorMax = Vector2.one;
            espFillRect.offsetMin = new Vector2(3, 3);
            espFillRect.offsetMax = new Vector2(-3, -3);
            var espFillImage = espressoFill.AddComponent<Image>();
            espFillImage.sprite = CreateUISprite();
            espFillImage.color = new Color(0.4f, 0.25f, 0.15f);
            espFillImage.type = Image.Type.Filled;
            espFillImage.fillMethod = Image.FillMethod.Vertical;
            espFillImage.fillOrigin = 0;
            espFillImage.fillAmount = 0;

            // 에스프레소 프로그레스 바 (상단 가로)
            GameObject espProgressBar = new GameObject("EspressoProgressBar");
            espProgressBar.transform.SetParent(espressoContainer.transform, false);
            var espProgressRect = espProgressBar.AddComponent<RectTransform>();
            espProgressRect.anchorMin = new Vector2(0.5f, 0.85f);
            espProgressRect.anchorMax = new Vector2(0.5f, 0.85f);
            espProgressRect.sizeDelta = new Vector2(600, 40);
            espProgressRect.anchoredPosition = Vector2.zero;

            // 프로그레스 바 배경
            GameObject espProgressBg = new GameObject("Background");
            espProgressBg.transform.SetParent(espProgressBar.transform, false);
            var espProgressBgRect = espProgressBg.AddComponent<RectTransform>();
            espProgressBgRect.anchorMin = Vector2.zero;
            espProgressBgRect.anchorMax = Vector2.one;
            espProgressBgRect.offsetMin = Vector2.zero;
            espProgressBgRect.offsetMax = Vector2.zero;
            var espProgressBgImage = espProgressBg.AddComponent<Image>();
            espProgressBgImage.color = new Color(0.2f, 0.2f, 0.2f);

            // 프로그레스 바 추출 포인트 (빨간 선, 랜덤 위치에 동적 설정)
            GameObject espSuccessZone = new GameObject("EspressoSuccessZone");
            espSuccessZone.transform.SetParent(espProgressBar.transform, false);
            var espSuccessRect = espSuccessZone.AddComponent<RectTransform>();
            espSuccessRect.anchorMin = new Vector2(0.75f, 0);  // 기본값, 런타임에 변경됨
            espSuccessRect.anchorMax = new Vector2(0.75f, 1);  // 선이므로 min과 max의 x가 같음
            espSuccessRect.sizeDelta = new Vector2(4, 0);  // 4px 너비의 선
            espSuccessRect.offsetMin = Vector2.zero;
            espSuccessRect.offsetMax = Vector2.zero;
            var espSuccessImage = espSuccessZone.AddComponent<Image>();
            espSuccessImage.color = Color.red;

            // 프로그레스 바 채우기
            GameObject espProgressFill = new GameObject("Fill");
            espProgressFill.transform.SetParent(espProgressBar.transform, false);
            var espProgressFillRect = espProgressFill.AddComponent<RectTransform>();
            espProgressFillRect.anchorMin = Vector2.zero;
            espProgressFillRect.anchorMax = Vector2.one;
            espProgressFillRect.offsetMin = new Vector2(3, 3);
            espProgressFillRect.offsetMax = new Vector2(-3, -3);
            var espProgressFillImage = espProgressFill.AddComponent<Image>();
            espProgressFillImage.sprite = CreateUISprite();
            espProgressFillImage.color = new Color(0.8f, 0.6f, 0.2f);
            espProgressFillImage.type = Image.Type.Filled;
            espProgressFillImage.fillMethod = Image.FillMethod.Horizontal;
            espProgressFillImage.fillOrigin = 0;  // Left
            espProgressFillImage.fillAmount = 0;

            // 프로그레스 바 눈금 (0, 50, 100)
            string[] espMarks = { "0", "50", "100" };
            float[] espMarkPos = { 0f, 0.5f, 1f };
            for (int i = 0; i < espMarks.Length; i++)
            {
                GameObject espMarkText = new GameObject($"Mark{espMarks[i]}");
                espMarkText.transform.SetParent(espProgressBar.transform, false);
                var espMarkRect = espMarkText.AddComponent<RectTransform>();
                espMarkRect.anchorMin = new Vector2(espMarkPos[i], 0);
                espMarkRect.anchorMax = new Vector2(espMarkPos[i], 0);
                espMarkRect.sizeDelta = new Vector2(40, 20);
                espMarkRect.anchoredPosition = new Vector2(0, -15);
                var espMarkTmp = espMarkText.AddComponent<TextMeshProUGUI>();
                espMarkTmp.text = espMarks[i];
                espMarkTmp.fontSize = 12;
                espMarkTmp.alignment = TextAlignmentOptions.Center;
                espMarkTmp.color = Color.white;
            }

            // ========================================
            // === 공통 UI ===
            // ========================================

            // 결과 텍스트 (처음엔 숨김)
            var resultTextObj = CreateText(panel.transform, "ResultText",
                new Vector2(0.5f, 0.5f), Vector2.zero, "", 48, TextAlignmentOptions.Center);
            resultTextObj.gameObject.SetActive(false);

            // 물 붓기/추출 버튼 (우측 하단)
            GameObject pourBtn = CreateButton(panel.transform, "PourButton",
                new Vector2(1, 0), new Vector2(-100, 80), new Vector2(160, 100), "물 붓기\n(홀드)", new Color(0.2f, 0.5f, 0.8f));

            // 취소 버튼 (중앙 하단)
            GameObject cancelBtn = CreateButton(panel.transform, "CancelButton",
                new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(120, 50), "취소", new Color(0.6f, 0.2f, 0.2f));

            panel.SetActive(false);

            // PourButtonHandler 컴포넌트로 홀드/클릭 이벤트 처리
            var pourButton = pourBtn.GetComponent<Button>();
            pourBtn.AddComponent<PourButtonHandler>();

#if UNITY_EDITOR
            // WaterPouringUI에 참조 연결
            var so = new SerializedObject(waterPouringUI);

            // 패널
            so.FindProperty("waterPouringPanel").objectReferenceValue = panel;

            // 물 붓기 단계
            so.FindProperty("cupContainer").objectReferenceValue = cupContainerRect;
            so.FindProperty("cupBackground").objectReferenceValue = cupBgImage;
            so.FindProperty("waterFill").objectReferenceValue = waterImage;
            so.FindProperty("successZone").objectReferenceValue = successRect;
            so.FindProperty("dispenserImage").objectReferenceValue = dispenserImage;
            so.FindProperty("waterStream").objectReferenceValue = streamImage;
            so.FindProperty("mark100").objectReferenceValue = marks[0];
            so.FindProperty("mark200").objectReferenceValue = marks[1];
            so.FindProperty("mark300").objectReferenceValue = marks[2];
            so.FindProperty("mark400").objectReferenceValue = marks[3];

            // 에스프레소 단계
            so.FindProperty("espressoPhaseContainer").objectReferenceValue = espressoContainer;
            so.FindProperty("coffeeMachineImage").objectReferenceValue = coffeeMachineImage;
            so.FindProperty("espressoStream").objectReferenceValue = espStreamImage;
            so.FindProperty("espressoCupContainer").objectReferenceValue = espCupContainerRect;
            so.FindProperty("espressoCupBackground").objectReferenceValue = espCupBgImage;
            so.FindProperty("espressoFill").objectReferenceValue = espFillImage;
            so.FindProperty("espressoProgressBar").objectReferenceValue = espProgressRect;
            so.FindProperty("espressoProgressFill").objectReferenceValue = espProgressFillImage;
            so.FindProperty("espressoSuccessZone").objectReferenceValue = espSuccessRect;

            // 버튼 및 텍스트
            so.FindProperty("pourButton").objectReferenceValue = pourButton;
            so.FindProperty("cancelButton").objectReferenceValue = cancelBtn.GetComponent<Button>();
            so.FindProperty("resultText").objectReferenceValue = resultTextObj;
            so.FindProperty("phaseText").objectReferenceValue = phaseTextObj;
            so.FindProperty("pourButtonText").objectReferenceValue = pourBtn.GetComponentInChildren<TextMeshProUGUI>();

            so.ApplyModifiedProperties();

            // 취소 버튼 이벤트 연결
            var cancelButton = cancelBtn.GetComponent<Button>();
            if (cancelButton != null)
            {
                UnityEditor.Events.UnityEventTools.AddPersistentListener(
                    cancelButton.onClick,
                    waterPouringUI.CancelMinigame
                );
            }
#endif
        }

        private GameObject CreateButton(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, string text, Color bgColor)
        {
            GameObject btnObj = new GameObject(name);
            btnObj.transform.SetParent(parent);

            var rect = btnObj.AddComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            var image = btnObj.AddComponent<Image>();
            image.color = bgColor;

            var button = btnObj.AddComponent<Button>();

            var btnText = CreateText(btnObj.transform, "Text",
                new Vector2(0.5f, 0.5f), Vector2.zero, text, 16, TextAlignmentOptions.Center);

            return btnObj;
        }

        private GameObject CreateUIPanel(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            GameObject panel = new GameObject(name);
            panel.transform.SetParent(parent);

            var rect = panel.AddComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            var image = panel.AddComponent<Image>();
            image.color = new Color(0, 0, 0, 0.3f);

            return panel;
        }

        private Slider CreateSlider(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color fillColor)
        {
            GameObject sliderObj = new GameObject(name);
            sliderObj.transform.SetParent(parent);

            var rect = sliderObj.AddComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            // Background
            GameObject bg = new GameObject("Background");
            bg.transform.SetParent(sliderObj.transform);
            var bgRect = bg.AddComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.sizeDelta = Vector2.zero;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;
            var bgImage = bg.AddComponent<Image>();
            bgImage.color = new Color(0.2f, 0.2f, 0.2f);

            // Fill Area
            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sliderObj.transform);
            var fillAreaRect = fillArea.AddComponent<RectTransform>();
            fillAreaRect.anchorMin = Vector2.zero;
            fillAreaRect.anchorMax = Vector2.one;
            fillAreaRect.offsetMin = new Vector2(5, 5);
            fillAreaRect.offsetMax = new Vector2(-5, -5);

            // Fill
            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform);
            var fillRect = fill.AddComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = new Vector2(1, 1);
            fillRect.sizeDelta = Vector2.zero;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            var fillImage = fill.AddComponent<Image>();
            fillImage.color = fillColor;

            var slider = sliderObj.AddComponent<Slider>();
            slider.fillRect = fillRect;
            slider.targetGraphic = fillImage;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0;
            slider.maxValue = 100;
            slider.value = 100;
            slider.interactable = false;

            return slider;
        }

        private TextMeshProUGUI CreateText(Transform parent, string name, Vector2 anchor, Vector2 position, string text, int fontSize, TextAlignmentOptions alignment)
        {
            GameObject textObj = new GameObject(name);
            textObj.transform.SetParent(parent);

            var rect = textObj.AddComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(200, 30);

            var tmp = textObj.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = alignment;
            tmp.color = Color.white;

            return tmp;
        }

        private Sprite CreateSquareSprite()
        {
            Texture2D texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1);
        }

        private Sprite CreateUISprite()
        {
            // UI Image의 Filled 모드에 사용할 스프라이트
            Texture2D texture = new Texture2D(4, 4);
            for (int x = 0; x < 4; x++)
            {
                for (int y = 0; y < 4; y++)
                {
                    texture.SetPixel(x, y, Color.white);
                }
            }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
        }
    }
}
