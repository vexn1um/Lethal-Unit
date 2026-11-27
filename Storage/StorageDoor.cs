
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class StorageDoor : MonoBehaviour
{
    [Header("Настройки двери")]
    public Transform doorTransform;
    public float doorOpenHeight = 5f;
    public float doorSpeed = 3f;

    [Header("Настройки игрока")]
    public float holdDuration = 2f;
    public float interactDistance = 3.5f;
    public float autoCloseDelay = 9.5f;

    [Header("Невидимая стена")]
    public GameObject invisibleWall;
    public float wallRaiseHeight = 9f;

    [Header("Монстр")]
    public MonsterAI monsterToKeepAlive;

    [Header("Генерация комнат")]
    public GameObject[] roomPrefabs;
    private GameObject currentRoomInstance;

    [Header("Выравнивание комнаты")]
    public Vector3 roomOffset = Vector3.zero;

    [Header("Генерация лута")]
    public GameObject[] lootPrefabs;
    private List<GameObject> spawnedLoot = new List<GameObject>();

    [Header("=== ЗВУКИ ===")]
    public AudioClip openSound;
    public AudioClip closeSound;

    [Header("=== ЗАХВАТ БАЗЫ ===")]
    public AudioClip captureSound;

    public static bool IsAnyBaseOwned = false;
    public bool isOwned = false;
    public bool isPlayerInsideRoom = false;

    [Header("Кнопка внутри (твоя плита)")]
    public Transform insideButtonObject;

    // НОВАЯ СИСТЕМА РУЧКИ
    [Header("Кнопка E на ручке двери")]
    public Transform doorHandlePoint;
    public float handleInteractDistance = 3f;

    private GameObject handleUI;
    private Image handleProgressCircle;
    private float handleHoldTimer = 0f;

    private Vector3 closedDoorPos;
    private Vector3 openDoorPos;
    private Vector3 invisibleWallStartPosition;

    private bool isOpen = false;
    private bool playerNearby = false;
    private bool isClosing = false;

    private float holdTimer = 0f;
    private float closeTimer = 0f;
    private float captureHoldTimer = 0f;

    private Transform playerTransform;
    private Camera mainCamera;
    private AudioSource audioSource;

    private GameObject doorUI;
    private Image progressCircle;

    private GameObject captureUI;
    private Image captureProgressCircle;

    private GameObject insideButtonUI;
    private Text insideButtonText;

    private Sprite circleSprite;
    private Sprite ringSprite;

    void Start()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
            playerTransform = player.transform;

        mainCamera = Camera.main;

        if (doorTransform != null)
        {
            closedDoorPos = doorTransform.localPosition;

            openDoorPos = new Vector3(
                closedDoorPos.x,
                closedDoorPos.y + doorOpenHeight,
                closedDoorPos.z
            );
        }

        if (invisibleWall != null)
        {
            invisibleWall.SetActive(true);
            invisibleWallStartPosition = invisibleWall.transform.position;
        }

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.spatialBlend = 1f;
        audioSource.minDistance = 3f;
        audioSource.maxDistance = 30f;
        audioSource.playOnAwake = false;

        circleSprite = CreateCircleSprite(128, 0);
        ringSprite = CreateCircleSprite(128, 15);

        CreateDoorUI();
        CreateCaptureUI();
        CreateHandleUI();
    }

    void RaiseInvisibleWall()
    {
        if (invisibleWall == null) return;

        invisibleWall.transform.position =
            invisibleWallStartPosition + Vector3.up * wallRaiseHeight;
    }

    void ResetInvisibleWall()
    {
        if (invisibleWall == null) return;

        invisibleWall.transform.position = invisibleWallStartPosition;
    }

    Sprite CreateCircleSprite(int size, int thickness)
    {
        Texture2D texture = new Texture2D(
            size, size, TextureFormat.RGBA32, false
        );

        Vector2 center = new Vector2(size / 2f, size / 2f);
        float outerRadius = size / 2f;
        float innerRadius = outerRadius - thickness;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(
                    new Vector2(x, y), center
                );

                bool inside = thickness == 0
                    ? dist <= outerRadius
                    : dist <= outerRadius && dist >= innerRadius;

                texture.SetPixel(
                    x, y, inside ? Color.white : Color.clear
                );
            }
        }

        texture.Apply();

        return Sprite.Create(
            texture,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f)
        );
    }

    // ==========================================
    // КНОПКА E СНАРУЖИ (ЧУЖОЙ СКЛАД)
    // ==========================================

    void CreateDoorUI()
    {
        Canvas mainCanvas = FindFirstObjectByType<Canvas>();
        if (mainCanvas == null) return;

        doorUI = new GameObject("Door_UI_Auto");
        doorUI.transform.SetParent(mainCanvas.transform, false);

        RectTransform canvasRect = doorUI.AddComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(80, 80);
        canvasRect.anchorMin = new Vector2(0.5f, 0.5f);
        canvasRect.anchorMax = new Vector2(0.5f, 0.5f);
        canvasRect.pivot = new Vector2(0.5f, 0.5f);

        GameObject bg = new GameObject("Background");
        bg.transform.SetParent(doorUI.transform, false);

        Image bgImg = bg.AddComponent<Image>();
        bgImg.sprite = circleSprite;
        bgImg.color = new Color(0, 0, 0, 0.6f);

        RectTransform bgRect = bg.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;

        GameObject progress = new GameObject("ProgressRing");
        progress.transform.SetParent(doorUI.transform, false);

        progressCircle = progress.AddComponent<Image>();
        progressCircle.sprite = ringSprite;
        progressCircle.color = Color.white;
        progressCircle.type = Image.Type.Filled;
        progressCircle.fillMethod = Image.FillMethod.Radial360;
        progressCircle.fillOrigin = (int)Image.Origin360.Top;
        progressCircle.fillAmount = 0f;

        RectTransform progRect = progress.GetComponent<RectTransform>();
        progRect.anchorMin = Vector2.zero;
        progRect.anchorMax = Vector2.one;
        progRect.sizeDelta = new Vector2(4, 4);

        GameObject textObj = new GameObject("Text_E");
        textObj.transform.SetParent(doorUI.transform, false);

        Text eText = textObj.AddComponent<Text>();
        eText.text = "E";
        eText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        eText.fontSize = 35;
        eText.alignment = TextAnchor.MiddleCenter;
        eText.color = Color.white;

        RectTransform txtRect = textObj.GetComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.sizeDelta = Vector2.zero;

        doorUI.SetActive(false);
    }

    // ==========================================
    // КНОПКА F (ЗАХВАТ)
    // ==========================================

    void CreateCaptureUI()
    {
        Canvas mainCanvas = FindFirstObjectByType<Canvas>();
        if (mainCanvas == null) return;

        captureUI = new GameObject("Capture_UI_Auto");
        captureUI.transform.SetParent(mainCanvas.transform, false);

        RectTransform canvasRect = captureUI.AddComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(80, 80);
        canvasRect.anchorMin = new Vector2(0.5f, 0.5f);
        canvasRect.anchorMax = new Vector2(0.5f, 0.5f);
        canvasRect.pivot = new Vector2(0.5f, 0.5f);

        GameObject bg = new GameObject("Background");
        bg.transform.SetParent(captureUI.transform, false);

        Image bgImg = bg.AddComponent<Image>();
        bgImg.sprite = circleSprite;
        bgImg.color = new Color(0, 0, 0, 0.6f);

        RectTransform bgRect = bg.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;

        GameObject progress = new GameObject("ProgressRing");
        progress.transform.SetParent(captureUI.transform, false);

        captureProgressCircle = progress.AddComponent<Image>();
        captureProgressCircle.sprite = ringSprite;
        captureProgressCircle.color = new Color(1f, 0.8f, 0.2f);
        captureProgressCircle.type = Image.Type.Filled;
        captureProgressCircle.fillMethod = Image.FillMethod.Radial360;
        captureProgressCircle.fillOrigin = (int)Image.Origin360.Top;
        captureProgressCircle.fillAmount = 0f;

        RectTransform progRect = progress.GetComponent<RectTransform>();
        progRect.anchorMin = Vector2.zero;
        progRect.anchorMax = Vector2.one;
        progRect.sizeDelta = new Vector2(4, 4);

        GameObject textObj = new GameObject("Text_F");
        textObj.transform.SetParent(captureUI.transform, false);

        Text fText = textObj.AddComponent<Text>();
        fText.text = "F";
        fText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        fText.fontSize = 35;
        fText.alignment = TextAnchor.MiddleCenter;
        fText.color = Color.white;

        RectTransform txtRect = textObj.GetComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.sizeDelta = Vector2.zero;

        captureUI.SetActive(false);
    }

    // ==========================================
    // НОВАЯ КНОПКА E НА РУЧКЕ ДВЕРИ
    // ==========================================

    void CreateHandleUI()
    {
        Canvas mainCanvas = FindFirstObjectByType<Canvas>();
        if (mainCanvas == null) return;

        handleUI = new GameObject("DoorHandle_UI");
        handleUI.transform.SetParent(mainCanvas.transform, false);

        RectTransform rect = handleUI.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(80, 80);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);

        GameObject bg = new GameObject("Background");
        bg.transform.SetParent(handleUI.transform, false);

        Image bgImg = bg.AddComponent<Image>();
        bgImg.sprite = circleSprite;
        bgImg.color = new Color(0, 0, 0, 0.7f);

        RectTransform bgRect = bg.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;

        GameObject progress = new GameObject("ProgressRing");
        progress.transform.SetParent(handleUI.transform, false);

        handleProgressCircle = progress.AddComponent<Image>();
        handleProgressCircle.sprite = ringSprite;
        handleProgressCircle.color = Color.white;
        handleProgressCircle.type = Image.Type.Filled;
        handleProgressCircle.fillMethod = Image.FillMethod.Radial360;
        handleProgressCircle.fillOrigin = (int)Image.Origin360.Top;
        handleProgressCircle.fillAmount = 0f;

        RectTransform progressRect = progress.GetComponent<RectTransform>();
        progressRect.anchorMin = Vector2.zero;
        progressRect.anchorMax = Vector2.one;
        progressRect.sizeDelta = new Vector2(4, 4);

        GameObject textObj = new GameObject("Text_E");
        textObj.transform.SetParent(handleUI.transform, false);

        Text eText = textObj.AddComponent<Text>();
        eText.text = "E";
        eText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        eText.fontSize = 35;
        eText.fontStyle = FontStyle.Bold;
        eText.alignment = TextAnchor.MiddleCenter;
        eText.color = Color.white;

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.sizeDelta = Vector2.zero;

        handleUI.SetActive(false);
    }

    // ==========================================
    // КНОПКА E ВНУТРИ (ПЛИТА)
    // ==========================================

    void CreateInsideButtonUI()
    {
        if (insideButtonUI != null) return;

        Canvas mainCanvas = FindFirstObjectByType<Canvas>();
        if (mainCanvas == null) return;

        insideButtonUI = new GameObject("InsideButton_UI");
        insideButtonUI.transform.SetParent(mainCanvas.transform, false);

        RectTransform canvasRect = insideButtonUI.AddComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(80, 80);
        canvasRect.anchorMin = new Vector2(0.5f, 0.5f);
        canvasRect.anchorMax = new Vector2(0.5f, 0.5f);
        canvasRect.pivot = new Vector2(0.5f, 0.5f);

        GameObject bg = new GameObject("Background");
        bg.transform.SetParent(insideButtonUI.transform, false);

        Image bgImg = bg.AddComponent<Image>();
        bgImg.sprite = circleSprite;
        bgImg.color = new Color(0, 0, 0, 0.6f);

        RectTransform bgRect = bg.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;

        GameObject textObj = new GameObject("Text_E");
        textObj.transform.SetParent(insideButtonUI.transform, false);

        insideButtonText = textObj.AddComponent<Text>();
        insideButtonText.text = "E";
        insideButtonText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        insideButtonText.fontSize = 35;
        insideButtonText.alignment = TextAnchor.MiddleCenter;
        insideButtonText.color = Color.white;

        RectTransform txtRect = textObj.GetComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.sizeDelta = Vector2.zero;

        insideButtonUI.SetActive(false);
    }

    // ==========================================
    // ГЛАВНЫЙ UPDATE
    // ==========================================

    void Update()
    {
        if (playerTransform == null ||
            doorTransform == null ||
            mainCamera == null ||
            doorUI == null)
            return;

        float distance = Vector3.Distance(
            doorTransform.position,
            playerTransform.position
        );

        playerNearby = distance <= interactDistance;

        bool showDoorUI =
            playerNearby && !isOwned && !isPlayerInsideRoom;

        bool showCaptureUI =
            playerNearby && !isOwned &&
            !isPlayerInsideRoom && !IsAnyBaseOwned;

        // ------------------------------------------
        // КНОПКА E СНАРУЖИ ДЛЯ ЧУЖОГО СКЛАДА
        // ------------------------------------------

        if (showDoorUI)
        {
            if (!doorUI.activeSelf)
                doorUI.SetActive(true);

            Vector3 worldPos =
                doorTransform.position + new Vector3(0, -4.9f, 0);

            Vector3 screenPos =
                mainCamera.WorldToScreenPoint(worldPos);

            if (screenPos.z > 0)
                doorUI.transform.position = screenPos;
            else
                doorUI.SetActive(false);
        }
        else
        {
            if (doorUI.activeSelf)
                doorUI.SetActive(false);
        }

        // ------------------------------------------
        // КНОПКА F ДЛЯ ЗАХВАТА
        // ------------------------------------------

        if (showCaptureUI)
        {
            if (!captureUI.activeSelf)
                captureUI.SetActive(true);

            Vector3 worldPos =
                doorTransform.position + new Vector3(0, -4.9f, 0);

            Vector3 screenPos =
                mainCamera.WorldToScreenPoint(worldPos);

            if (screenPos.z > 0)
                captureUI.transform.position =
                    screenPos + new Vector3(0, 90, 0);
            else
                captureUI.SetActive(false);
        }
        else
        {
            if (captureUI.activeSelf)
                captureUI.SetActive(false);
        }

        // ------------------------------------------
        // ЗАХВАТ СКЛАДА (F)
        // ------------------------------------------

        if (showCaptureUI)
        {
            if (Input.GetKey(KeyCode.F))
            {
                captureHoldTimer += Time.deltaTime;

                if (captureProgressCircle != null)
                    captureProgressCircle.fillAmount =
                        captureHoldTimer / holdDuration;

                if (captureHoldTimer >= holdDuration)
                {
                    CaptureBase();
                }
            }
            else
            {
                captureHoldTimer = 0f;

                if (captureProgressCircle != null)
                    captureProgressCircle.fillAmount = 0f;
            }
        }

        // ------------------------------------------
        // ОТКРЫТИЕ ЧУЖОГО СКЛАДА СНАРУЖИ (E)
        // ------------------------------------------

        if (showDoorUI && !isOpen)
        {
            if (Input.GetKey(KeyCode.E))
            {
                holdTimer += Time.deltaTime;

                if (progressCircle != null)
                    progressCircle.fillAmount =
                        holdTimer / holdDuration;

                if (holdTimer >= holdDuration)
                {
                    OpenDoor();
                }
            }
            else
            {
                holdTimer = 0f;

                if (progressCircle != null)
                    progressCircle.fillAmount = 0f;
            }
        }

        // ------------------------------------------
        // НОВАЯ КНОПКА E НА РУЧКЕ СВОЕГО СКЛАДА
        // ------------------------------------------

        bool showHandleUI =
            isOwned &&
            !isPlayerInsideRoom &&
            !isOpen &&
            doorHandlePoint != null;

        if (showHandleUI)
        {
            float handleDistance = Vector3.Distance(
                doorHandlePoint.position,
                playerTransform.position
            );

            if (handleDistance <= handleInteractDistance)
            {
                if (!handleUI.activeSelf)
                    handleUI.SetActive(true);

                Vector3 screenPos =
                    mainCamera.WorldToScreenPoint(
                        doorHandlePoint.position
                    );

                if (screenPos.z > 0)
                {
                    handleUI.transform.position = screenPos;

                    if (Input.GetKey(KeyCode.E))
                    {
                        handleHoldTimer += Time.deltaTime;

                        if (handleProgressCircle != null)
                        {
                            handleProgressCircle.fillAmount =
                                handleHoldTimer / holdDuration;
                        }

                        if (handleHoldTimer >= holdDuration)
                        {
                            OpenOwnedDoor();
                        }
                    }
                    else
                    {
                        handleHoldTimer = 0f;

                        if (handleProgressCircle != null)
                            handleProgressCircle.fillAmount = 0f;
                    }
                }
                else
                {
                    handleUI.SetActive(false);
                    handleHoldTimer = 0f;
                }
            }
            else
            {
                handleUI.SetActive(false);
                handleHoldTimer = 0f;

                if (handleProgressCircle != null)
                    handleProgressCircle.fillAmount = 0f;
            }
        }
        else
        {
            if (handleUI != null)
                handleUI.SetActive(false);

            handleHoldTimer = 0f;

            if (handleProgressCircle != null)
                handleProgressCircle.fillAmount = 0f;
        }

        // ------------------------------------------
        // КНОПКА E ВНУТРИ (ПЛИТА)
        // ------------------------------------------

        if (isOwned &&
            isPlayerInsideRoom &&
            insideButtonObject != null)
        {
            CreateInsideButtonUI();

            Vector3 buttonWorldPos = insideButtonObject.position;

            Vector3 screenPos =
                mainCamera.WorldToScreenPoint(buttonWorldPos);

            if (screenPos.z > 0)
            {
                insideButtonUI.transform.position = screenPos;

                float distToButton = Vector3.Distance(
                    buttonWorldPos,
                    playerTransform.position
                );

                if (distToButton <= 3f)
                {
                    insideButtonUI.SetActive(true);

                    if (Input.GetKeyDown(KeyCode.E))
                    {
                        ToggleDoorFromInside();
                    }
                }
                else
                {
                    insideButtonUI.SetActive(false);
                }
            }
            else
            {
                insideButtonUI.SetActive(false);
            }
        }
        else
        {
            if (insideButtonUI != null)
                insideButtonUI.SetActive(false);
        }

        // ------------------------------------------
        // ДВИЖЕНИЕ ДВЕРИ
        // ------------------------------------------

        if (isOpen)
        {
            doorTransform.localPosition = Vector3.MoveTowards(
                doorTransform.localPosition,
                openDoorPos,
                doorSpeed * Time.deltaTime
            );
        }
        else
        {
            doorTransform.localPosition = Vector3.MoveTowards(
                doorTransform.localPosition,
                closedDoorPos,
                doorSpeed * Time.deltaTime
            );

            if (isClosing &&
                Vector3.Distance(
                    doorTransform.localPosition,
                    closedDoorPos
                ) < 0.01f)
            {
                isClosing = false;
                DetachMonsterFromRoom();
                ClearContent();
            }
        }

        // ------------------------------------------
        // АВТОМАТИЧЕСКОЕ ЗАКРЫТИЕ ЧУЖОГО СКЛАДА
        // ------------------------------------------

        if (isOpen && !isOwned)
        {
            if (isPlayerInsideRoom)
            {
                closeTimer = autoCloseDelay;
            }
            else
            {
                closeTimer -= Time.deltaTime;

                if (closeTimer <= 0f)
                {
                    isOpen = false;
                    isClosing = true;

                    ResetInvisibleWall();

                    if (closeSound != null)
                        audioSource.PlayOneShot(closeSound);
                }
            }
        }
    }

    // ==========================================
    // ОТКРЫТИЕ ЧУЖОГО СКЛАДА
    // ==========================================

    void OpenDoor()
    {
        isOpen = true;
        isClosing = false;

        closeTimer = autoCloseDelay;

        RaiseInvisibleWall();

        holdTimer = 0f;

        if (progressCircle != null)
            progressCircle.fillAmount = 0f;

        if (openSound != null)
            audioSource.PlayOneShot(openSound);

        SpawnContent();
    }

    // ==========================================
    // ЗАХВАТ СКЛАДА
    // ==========================================

    void CaptureBase()
    {
        isOwned = true;
        IsAnyBaseOwned = true;

        Debug.Log("Склад захвачен! Теперь он ваш.");

        if (captureSound != null)
            audioSource.PlayOneShot(captureSound);

        ClearContent();

        isOpen = true;
        isClosing = false;

        // ЗВУК ОТКРЫТИЯ ПРИ ЗАХВАТЕ СКЛАДА НА F
        if (openSound != null)
            audioSource.PlayOneShot(openSound);

        if (invisibleWall != null)
            invisibleWall.SetActive(false);

        if (captureUI != null)
            captureUI.SetActive(false);

        if (doorUI != null)
            doorUI.SetActive(false);

        if (handleUI != null)
            handleUI.SetActive(false);

        captureHoldTimer = 0f;
    }

    // ==========================================
    // НОВОЕ: ОТКРЫТИЕ СВОЕГО СКЛАДА С РУЧКИ
    // ==========================================

    void OpenOwnedDoor()
    {
        if (!isOwned || isOpen)
            return;

        isOpen = true;
        isClosing = false;

        handleHoldTimer = 0f;

        if (handleProgressCircle != null)
            handleProgressCircle.fillAmount = 0f;

        if (handleUI != null)
            handleUI.SetActive(false);

        if (openSound != null)
            audioSource.PlayOneShot(openSound);

        Debug.Log("Собственное хранилище открыто с ручки!");

        // ВАЖНО:
        // SpawnContent() здесь НЕ вызывается.
        // Комнаты, лут и монстры не создаются повторно.
    }

    // ==========================================
    // УПРАВЛЕНИЕ ДВЕРЬЮ ИЗНУТРИ
    // ==========================================

    public void ToggleDoorFromInside()
    {
        if (isOpen)
        {
            isOpen = false;
            isClosing = true;

            ResetInvisibleWall();

            if (closeSound != null)
                audioSource.PlayOneShot(closeSound);
        }
        else
        {
            isOpen = true;
            isClosing = false;

            RaiseInvisibleWall();

            if (openSound != null)
                audioSource.PlayOneShot(openSound);
        }
    }

    // ==========================================
    // ОТДЕЛЕНИЕ МОНСТРА ОТ КОМНАТЫ
    // ==========================================

    void DetachMonsterFromRoom()
    {
        MonsterAI monster = monsterToKeepAlive;

        if (monster == null && currentRoomInstance != null)
        {
            monster = currentRoomInstance
                .GetComponentInChildren<MonsterAI>(true);
        }

        if (monster != null)
        {
            monster.transform.SetParent(null, true);
            monster.StartDespawnTimer();

            Debug.Log("Монстр отделён от комнаты!");

            monsterToKeepAlive = null;
        }
    }

    // ==========================================
    // ГЕНЕРАЦИЯ КОМНАТЫ, NPC И ЛУТА
    // ==========================================

    void SpawnContent()
    {
        ClearContent();

        if (roomPrefabs.Length > 0)
        {
            int randomIndex = Random.Range(0, roomPrefabs.Length);

            currentRoomInstance = Instantiate(
                roomPrefabs[randomIndex],
                transform.position,
                transform.rotation
            );

            currentRoomInstance.transform.SetParent(transform);

            currentRoomInstance.transform.localPosition = roomOffset;
            currentRoomInstance.transform.localRotation = Quaternion.identity;
            currentRoomInstance.transform.localScale = Vector3.one;

            MerchantNPC[] merchants =
                currentRoomInstance.GetComponentsInChildren<MerchantNPC>(true);

            foreach (MerchantNPC npc in merchants)
            {
                npc.gameObject.SetActive(true);
            }

            Transform[] pointsInRoom =
                currentRoomInstance.GetComponentsInChildren<Transform>();

            List<Transform> validPoints = new List<Transform>();

            foreach (Transform t in pointsInRoom)
            {
                if (t.name.Contains("LootPoint"))
                    validPoints.Add(t);
            }

            if (lootPrefabs.Length > 0 && validPoints.Count > 0)
            {
                foreach (Transform point in validPoints)
                {
                    GameObject randomPrefab =
                        lootPrefabs[Random.Range(0, lootPrefabs.Length)];

                    LootItem lootScript =
                        randomPrefab.GetComponent<LootItem>();

                    int chance = lootScript != null
                        ? lootScript.dropChance
                        : 65;

                    if (chance <= 0)
                        continue;

                    if (Random.Range(0, 100) < chance)
                    {
                        GameObject newLoot = Instantiate(
                            randomPrefab,
                            point.position,
                            point.rotation
                        );

                        newLoot.transform.position = point.position;
                        newLoot.transform.rotation = point.rotation;

                        newLoot.transform.SetParent(
                            currentRoomInstance.transform
                        );

                        spawnedLoot.Add(newLoot);
                    }
                }
            }
        }
    }

    // ==========================================
    // УДАЛЕНИЕ КОМНАТЫ И ЛУТА
    // ==========================================

    void ClearContent()
    {
        if (currentRoomInstance != null)
            Destroy(currentRoomInstance);

        foreach (GameObject loot in spawnedLoot)
        {
            if (loot != null)
                Destroy(loot);
        }

        spawnedLoot.Clear();
    }
}
