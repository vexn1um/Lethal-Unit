
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ChurchMerchantNPC : MonoBehaviour
{
    [System.Serializable]
    public class ShopItem
    {
        public string itemName = "Новый предмет";
        public Sprite icon;
        public int price = 10;
        public GameObject prefab3D;
    }

    [Header("ТОВАРЫ МАГАЗИНА")]
    public List<ShopItem> items = new List<ShopItem>();

    [Header("ПОИСК ИГРОКА")]
    public string playerTag = "Player";

    [Header("НАСТРОЙКИ ПРОДАВЦА")]
    public float interactDistance = 3f;

    [Header("КНОПКА E")]
    public float promptHeight = 1.5f;
    public Vector2 promptSize = new Vector2(50, 50);

    [Header("МАГАЗИН")]
    public Vector2 panelSize = new Vector2(660, 720);
    public string shopTitle = "МАГАЗИН";

    [Header("ЗВУК ПОКУПКИ")]
    public AudioClip purchaseSound;
    [Range(0f, 1f)]
    public float purchaseVolume = 1f;

    [Header("ЦВЕТА")]
    public Color backgroundColor = new Color(0.025f, 0.025f, 0.03f, 0.96f);
    public Color rowColor = new Color(0.12f, 0.12f, 0.14f, 1f);
    public Color buttonColor = new Color(0.20f, 0.20f, 0.22f, 1f);
    public Color textColor = Color.white;

    private Camera mainCamera;
    private float floorY;
    private bool isMenuOpen;

    private Transform playerTransform;
    private InventorySystem inventory;
    private MoneyManager moneyManager;

    private GameObject interactPrompt;
    private GameObject merchantPanel;
    private Transform itemsContainer;

    private AudioSource purchaseAudioSource;

    private static Canvas promptCanvas;

    void Start()
    {
        mainCamera = Camera.main;

        // Создаём источник звука автоматически
        purchaseAudioSource = GetComponent<AudioSource>();

        if (purchaseAudioSource == null)
            purchaseAudioSource = gameObject.AddComponent<AudioSource>();

        purchaseAudioSource.playOnAwake = false;
        purchaseAudioSource.spatialBlend = 0f;
        purchaseAudioSource.volume = purchaseVolume;

        RaycastHit hit;

        if (Physics.Raycast(transform.position, Vector3.down, out hit, 5f))
            floorY = hit.point.y;
        else
            floorY = transform.position.y - 1f;

        FindPlayer();
        CreateInteractPrompt();

        Debug.Log("ChurchMerchantNPC запущен. Товаров: " + items.Count);
    }

    void FindPlayer()
    {
        GameObject player = GameObject.FindGameObjectWithTag(playerTag);

        if (player == null)
        {
            playerTransform = null;
            inventory = null;
            moneyManager = null;
            return;
        }

        playerTransform = player.transform;
        inventory = player.GetComponent<InventorySystem>();
        moneyManager = player.GetComponent<MoneyManager>();

        if (inventory == null)
            Debug.LogError("На Player не найден InventorySystem!");

        if (moneyManager == null)
            Debug.LogError("На Player не найден MoneyManager!");
    }

    void Update()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (playerTransform == null)
        {
            FindPlayer();
            return;
        }

        if (mainCamera == null)
            return;

        float distance = Vector3.Distance(
            transform.position,
            playerTransform.position
        );

        if (isMenuOpen)
        {
            if (distance > interactDistance + 2f ||
                Input.GetKeyDown(KeyCode.Escape))
            {
                CloseMenu();
            }

            return;
        }

        if (distance <= interactDistance)
        {
            if (interactPrompt == null)
                CreateInteractPrompt();

            if (interactPrompt != null)
            {
                interactPrompt.SetActive(true);

                Vector3 worldPosition = new Vector3(
                    transform.position.x,
                    floorY + promptHeight,
                    transform.position.z
                );

                Vector3 screenPosition =
                    mainCamera.WorldToScreenPoint(worldPosition);

                if (screenPosition.z > 0)
                    interactPrompt.transform.position = screenPosition;
                else
                    interactPrompt.SetActive(false);
            }

            if (Input.GetKeyDown(KeyCode.E))
                OpenMenu();
        }
        else
        {
            if (interactPrompt != null)
                interactPrompt.SetActive(false);
        }
    }

    // =========================
    // КНОПКА E
    // =========================

    void CreateInteractPrompt()
    {
        if (interactPrompt != null)
            return;

        if (promptCanvas == null)
        {
            GameObject canvasObject =
                new GameObject("ChurchMerchantPromptCanvas");

            promptCanvas = canvasObject.AddComponent<Canvas>();
            promptCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            promptCanvas.sortingOrder = 100;

            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);

            canvasObject.AddComponent<GraphicRaycaster>();
        }

        interactPrompt = new GameObject("ChurchMerchant_Interact_Prompt");
        interactPrompt.transform.SetParent(promptCanvas.transform, false);

        RectTransform rect = interactPrompt.AddComponent<RectTransform>();
        rect.sizeDelta = promptSize;

        Image bgImg = interactPrompt.AddComponent<Image>();
        bgImg.sprite = CreateCircleSprite(64, 0);
        bgImg.color = new Color(0.005f, 0.005f, 0.005f, 0.95f);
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

        RectTransform textRect = txt.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        interactPrompt.SetActive(false);
    }

    Sprite CreateCircleSprite(int size, int thickness)
    {
        Texture2D texture = new Texture2D(
            size, size, TextureFormat.RGBA32, false
        );

        texture.filterMode = FilterMode.Bilinear;

        Vector2 center = new Vector2(size / 2f, size / 2f);
        float outerRadius = size / 2f;
        float innerRadius = outerRadius - thickness;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(
                    new Vector2(x, y), center
                );

                bool inside = thickness == 0
                    ? distance <= outerRadius
                    : distance <= outerRadius && distance >= innerRadius;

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

    // =========================
    // ОТКРЫТИЕ И ЗАКРЫТИЕ
    // =========================

    void OpenMenu()
    {
        if (isMenuOpen)
            return;

        FindPlayer();

        if (playerTransform == null ||
            inventory == null ||
            moneyManager == null)
        {
            Debug.LogError("Не найдены системы игрока!");
            return;
        }

        isMenuOpen = true;

        if (interactPrompt != null)
            interactPrompt.SetActive(false);

        CreateUI();

        merchantPanel.SetActive(true);

        PopulateItems();

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void CloseMenu()
    {
        isMenuOpen = false;

        if (merchantPanel != null)
            merchantPanel.SetActive(false);

        if (interactPrompt != null)
            interactPrompt.SetActive(false);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // =========================
    // СОЗДАНИЕ МАГАЗИНА
    // =========================

    void CreateUI()
    {
        if (merchantPanel != null)
            return;

        if (promptCanvas == null)
            CreateInteractPrompt();

        merchantPanel = new GameObject("ChurchMerchantPanel");
        merchantPanel.transform.SetParent(promptCanvas.transform, false);

        RectTransform panelRect =
            merchantPanel.AddComponent<RectTransform>();

        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = panelSize;

        Image panelImage = merchantPanel.AddComponent<Image>();
        panelImage.color = backgroundColor;

        // Заголовок
        Text title = CreateText(
            "Title", merchantPanel.transform,
            shopTitle, 30, Color.white
        );

        title.fontStyle = FontStyle.Bold;

        RectTransform titleRect = title.rectTransform;
        titleRect.anchorMin = new Vector2(0, 1);
        titleRect.anchorMax = new Vector2(1, 1);
        titleRect.pivot = new Vector2(0.5f, 1);
        titleRect.anchoredPosition = new Vector2(0, -10);
        titleRect.sizeDelta = new Vector2(0, 55);

        // Кнопка закрытия
        Button closeButton = CreateButton(
            "CloseButton", merchantPanel.transform,
            "X", new Vector2(35, 35)
        );

        RectTransform closeRect =
            closeButton.GetComponent<RectTransform>();

        closeRect.anchorMin = new Vector2(1, 1);
        closeRect.anchorMax = new Vector2(1, 1);
        closeRect.pivot = new Vector2(1, 1);
        closeRect.anchoredPosition = new Vector2(-8, -8);

        closeButton.onClick.AddListener(CloseMenu);

        // ScrollView
        GameObject scrollObject = new GameObject("ScrollView");
        scrollObject.transform.SetParent(merchantPanel.transform, false);

        RectTransform scrollRect =
            scrollObject.AddComponent<RectTransform>();

        scrollRect.anchorMin = Vector2.zero;
        scrollRect.anchorMax = Vector2.one;
        scrollRect.offsetMin = new Vector2(15, 15);
        scrollRect.offsetMax = new Vector2(-15, -75);

        Image scrollImage = scrollObject.AddComponent<Image>();
        scrollImage.color = new Color(0.04f, 0.04f, 0.05f, 1f);

        Mask mask = scrollObject.AddComponent<Mask>();
        mask.showMaskGraphic = false;

        ScrollRect scroll = scrollObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;

        // Viewport
        GameObject viewport = new GameObject("Viewport");
        viewport.transform.SetParent(scrollObject.transform, false);

        RectTransform viewportRect =
            viewport.AddComponent<RectTransform>();

        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.offsetMin = Vector2.zero;
        viewportRect.offsetMax = Vector2.zero;

        viewport.AddComponent<RectMask2D>();

        // Контейнер товаров
        GameObject content = new GameObject("Content");
        content.transform.SetParent(viewport.transform, false);

        RectTransform contentRect =
            content.AddComponent<RectTransform>();

        contentRect.anchorMin = new Vector2(0, 1);
        contentRect.anchorMax = new Vector2(1, 1);
        contentRect.pivot = new Vector2(0.5f, 1);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = new Vector2(0, 0);

        VerticalLayoutGroup vertical =
            content.AddComponent<VerticalLayoutGroup>();

        vertical.spacing = 10;
        vertical.padding = new RectOffset(10, 10, 10, 10);
        vertical.childAlignment = TextAnchor.UpperCenter;
        vertical.childControlWidth = true;
        vertical.childControlHeight = true;
        vertical.childForceExpandWidth = true;
        vertical.childForceExpandHeight = false;

        ContentSizeFitter fitter =
            content.AddComponent<ContentSizeFitter>();

        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        itemsContainer = content.transform;

        scroll.viewport = viewportRect;
        scroll.content = contentRect;

        scroll.movementType = ScrollRect.MovementType.Clamped;

        merchantPanel.SetActive(false);
    }

    // =========================
    // ЗАПОЛНЕНИЕ ТОВАРАМИ
    // =========================

    void PopulateItems()
    {
        if (itemsContainer == null)
        {
            Debug.LogError("Не найден контейнер товаров!");
            return;
        }

        for (int i = itemsContainer.childCount - 1; i >= 0; i--)
        {
            Destroy(itemsContainer.GetChild(i).gameObject);
        }

        Debug.Log("Заполнение магазина. Количество товаров: " + items.Count);

        if (items == null || items.Count == 0)
        {
            CreateText(
                "EmptyMessage",
                itemsContainer,
                "В МАГАЗИНЕ ПОКА НЕТ ТОВАРОВ",
                22,
                Color.white
            );

            Debug.LogWarning("Список Items пуст!");
            return;
        }

        int count = 0;

        foreach (ShopItem item in items)
        {
            if (item == null)
                continue;

            string name = string.IsNullOrWhiteSpace(item.itemName)
                ? "Без названия"
                : item.itemName;

            CreateItemRow(item, name);
            count++;
        }

        Canvas.ForceUpdateCanvases();

        LayoutRebuilder.ForceRebuildLayoutImmediate(
            itemsContainer.GetComponent<RectTransform>()
        );

        Debug.Log("Создано карточек товаров: " + count);
    }

    // =========================
    // КАРТОЧКА ТОВАРА
    // =========================

    void CreateItemRow(ShopItem item, string itemName)
    {
        GameObject row = new GameObject("Item_" + itemName);
        row.transform.SetParent(itemsContainer, false);

        RectTransform rowRect = row.AddComponent<RectTransform>();
        rowRect.sizeDelta = new Vector2(0, 100);

        Image rowImage = row.AddComponent<Image>();
        rowImage.color = rowColor;

        LayoutElement rowLayout = row.AddComponent<LayoutElement>();
        rowLayout.minHeight = 100;
        rowLayout.preferredHeight = 100;
        rowLayout.flexibleWidth = 1;

        HorizontalLayoutGroup horizontal =
            row.AddComponent<HorizontalLayoutGroup>();

        horizontal.spacing = 12;
        horizontal.padding = new RectOffset(10, 10, 8, 8);
        horizontal.childAlignment = TextAnchor.MiddleLeft;
        horizontal.childControlWidth = true;
        horizontal.childControlHeight = true;
        horizontal.childForceExpandWidth = false;
        horizontal.childForceExpandHeight = true;

        // Иконка
        GameObject iconObject = new GameObject("Icon");
        iconObject.transform.SetParent(row.transform, false);

        Image icon = iconObject.AddComponent<Image>();
        icon.sprite = item.icon;
        icon.preserveAspect = true;
        icon.color = item.icon != null
            ? Color.white
            : new Color(1, 1, 1, 0);

        LayoutElement iconLayout = iconObject.AddComponent<LayoutElement>();
        iconLayout.minWidth = 75;
        iconLayout.preferredWidth = 75;
        iconLayout.minHeight = 75;
        iconLayout.preferredHeight = 75;

        // Название
        Text name = CreateText(
            "Name", row.transform, itemName, 19, textColor
        );

        name.alignment = TextAnchor.MiddleLeft;
        name.horizontalOverflow = HorizontalWrapMode.Wrap;
        name.verticalOverflow = VerticalWrapMode.Truncate;

        LayoutElement nameLayout =
            name.gameObject.AddComponent<LayoutElement>();

        nameLayout.minWidth = 100;
        nameLayout.flexibleWidth = 1;

        // Цена
        Text price = CreateText(
            "Price", row.transform, "$" + item.price, 19, Color.white
        );

        LayoutElement priceLayout =
            price.gameObject.AddComponent<LayoutElement>();

        priceLayout.minWidth = 65;
        priceLayout.preferredWidth = 75;

        // Кнопка покупки
        Button buyButton = CreateButton(
            "BuyButton",
            row.transform,
            "КУПИТЬ",
            new Vector2(105, 45)
        );

        LayoutElement buyLayout =
            buyButton.gameObject.AddComponent<LayoutElement>();

        buyLayout.minWidth = 105;
        buyLayout.preferredWidth = 105;

        buyButton.onClick.AddListener(() => BuyItem(item));
    }

    // =========================
    // ПОКУПКА
    // =========================

    void BuyItem(ShopItem item)
    {
        if (item == null)
            return;

        if (item.prefab3D == null)
        {
            Debug.LogWarning(
                "У товара " + item.itemName + " не назначен Prefab 3D!"
            );
            return;
        }

        FindPlayer();

        if (inventory == null || moneyManager == null)
        {
            Debug.LogError("Не найдены InventorySystem или MoneyManager!");
            return;
        }

        if (item.price < 0)
        {
            Debug.LogWarning("У товара неправильная цена!");
            return;
        }

        // Проверяем деньги
        if (!moneyManager.SpendMoney(item.price))
        {
            Debug.Log("Недостаточно денег!");
            return;
        }

        // Добавляем предмет в инвентарь
        bool added = inventory.AddItem(
            item.itemName,
            item.icon,
            item.prefab3D
        );

        if (!added)
        {
            moneyManager.AddMoney(item.price);
            Debug.Log("Инвентарь заполнен! Деньги возвращены.");
            return;
        }

        // ЗВУК УСПЕШНОЙ ПОКУПКИ
        if (purchaseSound != null)
        {
            if (purchaseAudioSource == null)
                purchaseAudioSource = gameObject.AddComponent<AudioSource>();

            purchaseAudioSource.volume = purchaseVolume;
            purchaseAudioSource.PlayOneShot(purchaseSound);
        }

        Debug.Log("Успешно куплен предмет: " + item.itemName);
    }

    // =========================
    // СОЗДАНИЕ ТЕКСТА
    // =========================

    Text CreateText(
        string objectName,
        Transform parent,
        string value,
        int size,
        Color color)
    {
        GameObject obj = new GameObject(objectName);
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.AddComponent<RectTransform>();

        Text text = obj.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;

        return text;
    }

    // =========================
    // СОЗДАНИЕ КНОПКИ
    // =========================

    Button CreateButton(
        string objectName,
        Transform parent,
        string caption,
        Vector2 size)
    {
        GameObject obj = new GameObject(objectName);
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.sizeDelta = size;

        Image image = obj.AddComponent<Image>();
        image.color = buttonColor;

        Button button = obj.AddComponent<Button>();
        button.targetGraphic = image;

        Text label = CreateText(
            "Text", obj.transform, caption, 16, Color.white
        );

        RectTransform labelRect = label.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        return button;
    }

    // =========================
    // УДАЛЕНИЕ
    // =========================

    void OnDestroy()
    {
        if (interactPrompt != null)
            Destroy(interactPrompt);

        if (merchantPanel != null)
            Destroy(merchantPanel);
    }

    // =========================
    // РАДИУС В EDITOR
    // =========================

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactDistance);
    }
}
