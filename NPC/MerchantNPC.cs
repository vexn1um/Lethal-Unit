
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using UnityEngine.EventSystems;
using System.Collections;

public class MerchantNPC : MonoBehaviour
{
    [Header("Настройки магазина")]
    public float interactDistance = 3f;
    public int basePrice = 10;

    [Header("Настройки UI")]
    public Vector2 panelSize = new Vector2(660, 720);
    public float promptHeight = 1.5f;

    [Header("Звуки")]
    public AudioClip moneySound;
    [Range(0f, 1f)] public float moneyVolume = 1f;

    private Transform playerTransform;
    private InventorySystem playerInventory;
    private MoneyManager moneyManager;
    private bool isMenuOpen = false;

    private GameObject merchantPanel;
    private Transform itemsContainer;
    private GameObject interactPrompt;

    private Camera mainCamera;
    private float floorY;

    private AudioSource audioSource;

    private static Canvas promptCanvas;

    void Start()
    {
        mainCamera = Camera.main;

        RaycastHit hit;

        if (Physics.Raycast(transform.position, Vector3.down, out hit, 5f))
            floorY = hit.point.y;
        else
            floorY = transform.position.y - 1f;

        CreateInteractPrompt();

        AudioSource[] oldSources = GetComponents<AudioSource>();

        foreach (var src in oldSources)
            Destroy(src);

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.spatialBlend = 0f;
        audioSource.playOnAwake = false;
        audioSource.volume = 1f;

        FindPlayer();
    }

    void FindPlayer()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (player != null)
        {
            playerTransform = player.transform;
            playerInventory = player.GetComponent<InventorySystem>();
            moneyManager = player.GetComponent<MoneyManager>();
        }
    }

    void OnDestroy()
    {
        if (interactPrompt != null)
            Destroy(interactPrompt);

        if (merchantPanel != null)
            Destroy(merchantPanel);
    }

    void Update()
    {
        if (playerTransform == null || mainCamera == null)
            return;

        float distance = Vector3.Distance(
            transform.position,
            playerTransform.position
        );

        if (isMenuOpen)
        {
            if (distance > interactDistance + 2f)
                CloseMenu();

            return;
        }

        if (distance <= interactDistance)
        {
            if (interactPrompt == null)
                CreateInteractPrompt();

            if (interactPrompt != null)
            {
                interactPrompt.SetActive(true);

                Vector3 promptWorldPos = new Vector3(
                    transform.position.x,
                    floorY + promptHeight,
                    transform.position.z
                );

                Vector3 screenPos =
                    mainCamera.WorldToScreenPoint(promptWorldPos);

                if (screenPos.z > 0)
                {
                    interactPrompt.transform.position = screenPos;
                }
                else
                {
                    interactPrompt.SetActive(false);
                }
            }

            if (Input.GetKeyDown(KeyCode.E) && !IsAnyLootNearby())
                OpenMenu();
        }
        else
        {
            if (interactPrompt != null)
                interactPrompt.SetActive(false);
        }
    }

    private bool IsAnyLootNearby()
    {
        Collider[] hitColliders =
            Physics.OverlapSphere(transform.position, interactDistance);

        foreach (var hitCollider in hitColliders)
        {
            if (hitCollider.GetComponent<LootItem>() != null)
                return true;
        }

        return false;
    }

    // Отдельный экранный Canvas, не связанный с продавцом
    void CreateInteractPrompt()
    {
        if (interactPrompt != null)
            return;

        if (promptCanvas == null)
        {
            GameObject canvasObject = new GameObject(
                "MerchantPromptCanvas"
            );

            promptCanvas = canvasObject.AddComponent<Canvas>();
            promptCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            promptCanvas.sortingOrder = 100;

            canvasObject.AddComponent<CanvasScaler>();
            canvasObject.AddComponent<GraphicRaycaster>();
        }

        interactPrompt = new GameObject("Merchant_Interact_Prompt");

        // Важно: буква создаётся на отдельном Canvas,
        // а не на Canvas продавца.
        interactPrompt.transform.SetParent(
            promptCanvas.transform,
            false
        );

        RectTransform rect =
            interactPrompt.AddComponent<RectTransform>();

        rect.sizeDelta = new Vector2(50, 50);

        Image bgImg = interactPrompt.AddComponent<Image>();
        bgImg.sprite = CreateCircleSprite(64, 0);
        bgImg.color = new Color(0, 0, 0, 0.7f);
        bgImg.raycastTarget = false;

        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(interactPrompt.transform, false);

        Text txt = textObj.AddComponent<Text>();
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.text = "E";
        txt.fontSize = 30;
        txt.fontStyle = FontStyle.Bold;
        txt.color = Color.white;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.raycastTarget = false;

        RectTransform txtRect = txt.GetComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.sizeDelta = Vector2.zero;

        interactPrompt.SetActive(false);
    }

    void OpenMenu()
    {
        isMenuOpen = true;

        FindPlayer();

        if (interactPrompt != null)
            interactPrompt.SetActive(false);

        GameObject oldPanel = GameObject.Find("MerchantPanel");

        if (oldPanel != null)
        {
            Destroy(oldPanel);
            StartCoroutine(CreateMenuNextFrame());
        }
        else
        {
            CreateMenuNow();
        }
    }

    IEnumerator CreateMenuNextFrame()
    {
        yield return null;
        CreateMenuNow();
    }

    void CreateMenuNow()
    {
        CreateUI();

        if (merchantPanel == null)
            return;

        merchantPanel.transform.SetAsLastSibling();

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        StartCoroutine(RefreshMenuDelayed());
    }

    IEnumerator RefreshMenuDelayed()
    {
        yield return null;
        PopulateCards();
    }

    public void CloseMenu()
    {
        isMenuOpen = false;

        if (merchantPanel != null)
        {
            Destroy(merchantPanel);
            merchantPanel = null;
            itemsContainer = null;
        }

        if (interactPrompt != null)
            interactPrompt.SetActive(false);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void CreateUI()
    {
        Canvas mainCanvas = FindFirstObjectByType<Canvas>();

        if (mainCanvas == null)
            return;

        merchantPanel = new GameObject("MerchantPanel");
        merchantPanel.transform.SetParent(mainCanvas.transform, false);

        RectTransform panelRect =
            merchantPanel.AddComponent<RectTransform>();

        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = panelSize;

        Image panelBg = merchantPanel.AddComponent<Image>();
        panelBg.color = new Color(0, 0, 0, 0.85f);

        GameObject titleObj = new GameObject("Title");
        titleObj.transform.SetParent(merchantPanel.transform, false);

        Text titleText = titleObj.AddComponent<Text>();
        titleText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        titleText.text = "Sell Items";
        titleText.fontSize = 30;
        titleText.fontStyle = FontStyle.Bold;
        titleText.color = new Color(0.8f, 0.7f, 0.2f);
        titleText.alignment = TextAnchor.MiddleCenter;

        RectTransform titleRect = titleText.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0, 1);
        titleRect.anchorMax = new Vector2(1, 1);
        titleRect.pivot = new Vector2(0.5f, 1);
        titleRect.anchoredPosition = new Vector2(0, -10);
        titleRect.sizeDelta = new Vector2(0, 50);

        GameObject scrollView = new GameObject("ScrollView");
        scrollView.transform.SetParent(merchantPanel.transform, false);

        RectTransform scrollRect =
            scrollView.AddComponent<RectTransform>();

        scrollRect.anchorMin = new Vector2(0, 0);
        scrollRect.anchorMax = new Vector2(1, 1);
        scrollRect.offsetMin = new Vector2(10, 60);
        scrollRect.offsetMax = new Vector2(-40, -70);

        Image scrollBg = scrollView.AddComponent<Image>();
        scrollBg.color = new Color(0, 0, 0, 0.5f);

        Mask mask = scrollView.AddComponent<Mask>();
        mask.showMaskGraphic = false;

        ScrollRect sr = scrollView.AddComponent<ScrollRect>();
        sr.horizontal = false;
        sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Clamped;
        sr.scrollSensitivity = 25f;

        GameObject content = new GameObject("Content");
        content.transform.SetParent(scrollView.transform, false);

        itemsContainer = content.transform;

        RectTransform contentRect =
            content.AddComponent<RectTransform>();

        contentRect.anchorMin = new Vector2(0, 1);
        contentRect.anchorMax = new Vector2(1, 1);
        contentRect.pivot = new Vector2(0.5f, 1);
        contentRect.sizeDelta = new Vector2(0, 0);

        GridLayoutGroup grid =
            content.AddComponent<GridLayoutGroup>();

        grid.cellSize = new Vector2(140, 160);
        grid.spacing = new Vector2(8, 8);
        grid.padding = new RectOffset(8, 8, 8, 8);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 4;
        grid.childAlignment = TextAnchor.UpperCenter;

        ContentSizeFitter csf =
            content.AddComponent<ContentSizeFitter>();

        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        sr.content = contentRect;

        GameObject scrollbarObj = new GameObject("Scrollbar");
        scrollbarObj.transform.SetParent(merchantPanel.transform, false);

        RectTransform sbRect =
            scrollbarObj.AddComponent<RectTransform>();

        sbRect.anchorMin = new Vector2(1, 0);
        sbRect.anchorMax = new Vector2(1, 1);
        sbRect.pivot = new Vector2(1, 0.5f);
        sbRect.anchoredPosition = new Vector2(-8, 0);
        sbRect.sizeDelta = new Vector2(25, -130);

        Image sbBg = scrollbarObj.AddComponent<Image>();
        sbBg.color = new Color(0.15f, 0.15f, 0.15f, 0.9f);

        Scrollbar sb = scrollbarObj.AddComponent<Scrollbar>();
        sb.direction = Scrollbar.Direction.BottomToTop;

        GameObject handleObj = new GameObject("Handle");
        handleObj.transform.SetParent(scrollbarObj.transform, false);

        RectTransform handleRect =
            handleObj.AddComponent<RectTransform>();

        handleRect.anchorMin = Vector2.zero;
        handleRect.anchorMax = Vector2.one;
        handleRect.sizeDelta = Vector2.zero;

        Image handleImg = handleObj.AddComponent<Image>();
        handleImg.color = new Color(0.8f, 0.8f, 0.8f, 1f);

        sb.handleRect = handleRect;
        sb.targetGraphic = handleImg;

        sr.verticalScrollbar = sb;
        sr.verticalScrollbarVisibility =
            ScrollRect.ScrollbarVisibility.Permanent;

        GameObject sellAllObj = new GameObject("SellAllButton");
        sellAllObj.transform.SetParent(merchantPanel.transform, false);

        RectTransform sellAllRect =
            sellAllObj.AddComponent<RectTransform>();

        sellAllRect.anchorMin = new Vector2(0.5f, 0);
        sellAllRect.anchorMax = new Vector2(0.5f, 0);
        sellAllRect.pivot = new Vector2(0.5f, 0);
        sellAllRect.anchoredPosition = new Vector2(0, 10);
        sellAllRect.sizeDelta = new Vector2(200, 40);

        Image sellAllImg = sellAllObj.AddComponent<Image>();
        sellAllImg.color = new Color(0.5f, 0.1f, 0.1f);

        Button sellAllBtn = sellAllObj.AddComponent<Button>();
        sellAllBtn.onClick.AddListener(SellAll);

        GameObject sellAllTextObj = new GameObject("Text");
        sellAllTextObj.transform.SetParent(sellAllObj.transform, false);

        Text sellAllText = sellAllTextObj.AddComponent<Text>();
        sellAllText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        sellAllText.text = "Sell All";
        sellAllText.fontSize = 20;
        sellAllText.color = Color.white;
        sellAllText.alignment = TextAnchor.MiddleCenter;

        RectTransform satRect =
            sellAllText.GetComponent<RectTransform>();

        satRect.anchorMin = Vector2.zero;
        satRect.anchorMax = Vector2.one;
        satRect.sizeDelta = Vector2.zero;

        GameObject closeBtnObj = new GameObject("CloseButton");
        closeBtnObj.transform.SetParent(merchantPanel.transform, false);

        RectTransform closeRect =
            closeBtnObj.AddComponent<RectTransform>();

        closeRect.anchorMin = new Vector2(1, 1);
        closeRect.anchorMax = new Vector2(1, 1);
        closeRect.pivot = new Vector2(1, 1);
        closeRect.anchoredPosition = new Vector2(-5, -5);
        closeRect.sizeDelta = new Vector2(30, 30);

        Image closeImg = closeBtnObj.AddComponent<Image>();
        closeImg.color = new Color(0.8f, 0.1f, 0.1f);

        Button closeBtn = closeBtnObj.AddComponent<Button>();
        closeBtn.onClick.AddListener(() => CloseMenu());

        GameObject closeTextObj = new GameObject("Text");
        closeTextObj.transform.SetParent(closeBtnObj.transform, false);

        Text closeText = closeTextObj.AddComponent<Text>();
        closeText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        closeText.text = "X";
        closeText.fontSize = 20;
        closeText.color = Color.white;
        closeText.alignment = TextAnchor.MiddleCenter;

        RectTransform ctRect =
            closeText.GetComponent<RectTransform>();

        ctRect.anchorMin = Vector2.zero;
        ctRect.anchorMax = Vector2.one;
        ctRect.sizeDelta = Vector2.zero;
    }

    void PopulateCards()
    {
        if (itemsContainer == null)
        {
            if (merchantPanel != null)
            {
                Transform foundContent =
                    merchantPanel.transform.Find("ScrollView/Content");

                if (foundContent != null)
                    itemsContainer = foundContent;
            }

            if (itemsContainer == null)
                return;
        }

        if (playerInventory == null)
        {
            FindPlayer();

            if (playerInventory == null)
                return;
        }

        foreach (Transform child in itemsContainer)
            Destroy(child.gameObject);

        Canvas.ForceUpdateCanvases();

        LayoutRebuilder.ForceRebuildLayoutImmediate(
            itemsContainer.GetComponent<RectTransform>()
        );

        List<Transform> allSlots = playerInventory.GetAllSlots();

        for (int i = 0; i < allSlots.Count; i++)
        {
            Transform slot = allSlots[i];

            if (slot.childCount > 0)
            {
                ItemData item =
                    slot.GetChild(0).GetComponent<ItemData>();

                if (item != null)
                {
                    int price = GetPriceFromPrefab(item.itemName, slot);

                    if (price > 0)
                        CreateItemCard(slot);
                }
            }
        }

        Canvas.ForceUpdateCanvases();

        LayoutRebuilder.ForceRebuildLayoutImmediate(
            itemsContainer.GetComponent<RectTransform>()
        );
    }

    void CreateItemCard(Transform originalSlot)
    {
        Transform itemTransform = originalSlot.GetChild(0);
        ItemData item = itemTransform.GetComponent<ItemData>();

        if (item == null)
            return;

        GameObject card = new GameObject("Card_" + item.itemName);
        card.transform.SetParent(itemsContainer, false);

        Image cardBg = card.AddComponent<Image>();
        cardBg.color = new Color(0, 0, 0, 0.7f);
        cardBg.raycastTarget = false;

        GameObject nameObj = new GameObject("Name");
        nameObj.transform.SetParent(card.transform, false);

        RectTransform nameRect =
            nameObj.AddComponent<RectTransform>();

        nameRect.anchorMin = new Vector2(0, 1);
        nameRect.anchorMax = new Vector2(1, 1);
        nameRect.pivot = new Vector2(0.5f, 1);
        nameRect.anchoredPosition = new Vector2(0, -2);
        nameRect.sizeDelta = new Vector2(0, 20);

        Text nameText = nameObj.AddComponent<Text>();
        nameText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        nameText.text = item.amount > 1
            ? item.itemName + " (x" + item.amount + ")"
            : item.itemName;

        nameText.fontSize = 12;
        nameText.color = Color.white;
        nameText.alignment = TextAnchor.MiddleCenter;
        nameText.raycastTarget = false;

        GameObject iconObj = new GameObject("Icon");
        iconObj.transform.SetParent(card.transform, false);

        RectTransform iconRect =
            iconObj.AddComponent<RectTransform>();

        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.anchoredPosition = new Vector2(0, 5);
        iconRect.sizeDelta = new Vector2(50, 50);

        Image iconImg = iconObj.AddComponent<Image>();

        Sprite foundSprite = null;

        Image originalIcon = itemTransform.GetComponent<Image>();

        if (originalIcon != null && originalIcon.sprite != null)
            foundSprite = originalIcon.sprite;
        else if (item.prefab3D != null)
        {
            LootItem lootScript =
                item.prefab3D.GetComponent<LootItem>();

            if (lootScript != null && lootScript.itemIcon != null)
                foundSprite = lootScript.itemIcon;
        }

        if (foundSprite != null)
        {
            iconImg.sprite = foundSprite;
            iconImg.color = Color.white;
        }
        else
        {
            iconImg.color = new Color(0, 1, 0, 0.5f);
        }

        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;

        GameObject priceObj = new GameObject("Price");
        priceObj.transform.SetParent(card.transform, false);

        RectTransform priceRect =
            priceObj.AddComponent<RectTransform>();

        priceRect.anchorMin = new Vector2(0, 0);
        priceRect.anchorMax = new Vector2(1, 0);
        priceRect.pivot = new Vector2(1, 0);
        priceRect.anchoredPosition = new Vector2(-5, 28);
        priceRect.sizeDelta = new Vector2(50, 20);

        Text priceText = priceObj.AddComponent<Text>();
        priceText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        priceText.fontSize = 14;
        priceText.fontStyle = FontStyle.Bold;
        priceText.color = new Color(0.2f, 1f, 0.2f);
        priceText.alignment = TextAnchor.MiddleRight;
        priceText.raycastTarget = false;

        int finalPrice = GetPriceFromPrefab(item.itemName, originalSlot);
        priceText.text = "$" + finalPrice.ToString();

        GameObject sellBtnObj = new GameObject("SellBtn");
        sellBtnObj.transform.SetParent(card.transform, false);

        RectTransform sellBtnRect =
            sellBtnObj.AddComponent<RectTransform>();

        sellBtnRect.anchorMin = new Vector2(0, 0);
        sellBtnRect.anchorMax = new Vector2(1, 0);
        sellBtnRect.pivot = new Vector2(0.5f, 0);
        sellBtnRect.anchoredPosition = new Vector2(0, 3);
        sellBtnRect.sizeDelta = new Vector2(-10, 22);

        Image sellImg = sellBtnObj.AddComponent<Image>();
        sellImg.color = new Color(0.1f, 0.1f, 0.1f);

        Button sellBtn = sellBtnObj.AddComponent<Button>();
        sellBtn.onClick.AddListener(
            () => SellSingleItem(item, nameText, card)
        );

        GameObject sellTextObj = new GameObject("Text");
        sellTextObj.transform.SetParent(sellBtnObj.transform, false);

        Text sellText = sellTextObj.AddComponent<Text>();
        sellText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        sellText.text = "Sell";
        sellText.fontSize = 12;
        sellText.color = new Color(0.8f, 0.7f, 0.2f);
        sellText.alignment = TextAnchor.MiddleCenter;
        sellText.raycastTarget = false;

        RectTransform stRect =
            sellText.GetComponent<RectTransform>();

        stRect.anchorMin = Vector2.zero;
        stRect.anchorMax = Vector2.one;
        stRect.sizeDelta = Vector2.zero;
    }

    void SellSingleItem(ItemData item, Text nameText, GameObject card)
    {
        if (item == null)
            return;

        int pricePerItem = GetPriceFromPrefab(item.itemName, null);

        if (moneyManager != null)
            moneyManager.AddMoney(pricePerItem);

        if (moneySound != null && audioSource != null)
            audioSource.PlayOneShot(moneySound, moneyVolume);

        item.amount--;

        if (item.amount <= 0)
        {
            item.gameObject.SetActive(false);
            Destroy(item.gameObject);
            Destroy(card);
        }
        else
        {
            if (nameText != null)
                nameText.text = item.itemName + " (x" + item.amount + ")";

            if (item.amountText != null)
            {
                item.amountText.text = "x" + item.amount;
                item.amountText.gameObject.SetActive(item.amount > 1);
            }
        }

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    public void SellAll()
    {
        if (playerInventory == null || moneyManager == null)
            return;

        int totalEarned = 0;
        List<Transform> allSlots = playerInventory.GetAllSlots();

        foreach (Transform slot in allSlots)
        {
            if (slot.childCount > 0)
            {
                Transform itemTransform = slot.GetChild(0);
                ItemData item = itemTransform.GetComponent<ItemData>();

                if (item != null)
                {
                    int pricePerItem =
                        GetPriceFromPrefab(item.itemName, slot);

                    if (pricePerItem > 0)
                    {
                        totalEarned += pricePerItem * item.amount;

                        item.gameObject.SetActive(false);
                        Destroy(itemTransform.gameObject);
                    }
                }
            }
        }

        if (totalEarned > 0)
        {
            moneyManager.AddMoney(totalEarned);

            if (moneySound != null && audioSource != null)
                audioSource.PlayOneShot(moneySound, moneyVolume);
        }

        StartCoroutine(RefreshAfterSellAll());
    }

    IEnumerator RefreshAfterSellAll()
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);

        yield return null;
        PopulateCards();
    }

    int GetPriceFromPrefab(string itemName, Transform originalSlot)
    {
        if (itemName.Contains("Ammo_Box_762") ||
            itemName.Contains("Ammo_Box_12"))
            return 0;

        if (itemName.Contains("Ammo_762") ||
            itemName.Contains("Ammo_12"))
            return 5;

        if (itemName.Contains("Гаечный ключ") ||
            itemName.Contains("Wrench") ||
            itemName.Contains("Гаечный"))
            return 24;

        if (itemName.Contains("Компонент") ||
            itemName.Contains("Component"))
            return 20;

        if (itemName.Contains("M249") ||
            itemName.Contains("LMG") ||
            itemName.Contains("Пулемет"))
            return 900;

        if (itemName.Contains("Томатный суп") ||
            itemName.Contains("Tomato"))
            return 20;

        if (itemName.Contains("Молоко") ||
            itemName.Contains("Milk"))
            return 15;

        if (itemName.Contains("Рамен") ||
            itemName.Contains("Ramen"))
            return 100;

        if (itemName.Contains("Тушенка") &&
            itemName.Contains("большая"))
            return 40;

        if (itemName.Contains("Тушенка"))
            return 25;

        if (itemName.Contains("Дробовик") ||
            itemName.Contains("Shotgun"))
            return 800;

        if (itemName.Contains("Нож") ||
            itemName.Contains("Knife"))
            return 60;

        if (itemName.Contains("Изолента") ||
            itemName.Contains("Tape"))
            return 30;

        if (itemName.Contains("Канистра") ||
            itemName.Contains("Gas Can") ||
            itemName.Contains("Canister"))
            return 85;

        if (itemName.Contains("Отвертка") ||
            itemName.Contains("Screwdriver"))
            return 25;

        if (itemName.Contains("Фонарик") ||
            itemName.Contains("Flashlight"))
            return 35;

        if (itemName.Contains("Обезболивающее") ||
            itemName.Contains("Painkiller"))
            return 70;

        if (itemName.Contains("Пластырь") ||
            itemName.Contains("Plaster") ||
            itemName.Contains("Bandage"))
            return 50;

        if (itemName.Contains("Повязка") ||
            itemName.Contains("Bandage"))
            return 40;

        if (itemName.Contains("Плита брони") ||
            itemName.Contains("Armor"))
            return 150;

        if (itemName.Contains("Стимулятор") ||
            itemName.Contains("Stimulator"))
            return 90;

        return basePrice;
    }

    Sprite CreateCircleSprite(int size, int thickness)
    {
        Texture2D texture = new Texture2D(
            size,
            size,
            TextureFormat.RGBA32,
            false
        );

        Vector2 center = new Vector2(size / 2f, size / 2f);
        float outerRadius = size / 2f;
        float innerRadius = outerRadius - thickness;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(
                    new Vector2(x, y),
                    center
                );

                bool inside = thickness == 0
                    ? dist <= outerRadius
                    : dist <= outerRadius && dist >= innerRadius;

                texture.SetPixel(
                    x,
                    y,
                    inside ? Color.white : Color.clear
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
}
