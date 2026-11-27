using System;
using UnityEngine;
using UnityEngine.UI;

public class BuildZoneMenu : MonoBehaviour
{
    [Header("Тип комнаты")]
    [SerializeField] private bool isBaseRoom = true;

    [Header("Владение базой (старое поле)")]
    [SerializeField] private bool baseOwned = false;

    [Header("StorageDoor базы")]
    [SerializeField] private StorageDoor storageDoor;

    [Header("Игрок")]
    [SerializeField] private string playerTag = "Player";

    [Header("Canvas")]
    [SerializeField] private Canvas mainCanvas;

    [Header("Мебель из FurnitureData")]
    [SerializeField] private FurnitureData[] furnitureItems;

    [Header("Положение кнопки")]
    [SerializeField] private Vector2 editButtonPosition =
        new Vector2(35f, 100f);

    [SerializeField] private Vector2 editButtonSize =
        new Vector2(270f, 55f);

    private bool playerInside;

    private bool lastOwnershipState;

    private GameObject editButtonObject;
    private GameObject furniturePanelObject;
    private GameObject furnitureContentObject;

    private Button editButton;

    private Font uiFont;

    public FurnitureData SelectedFurniture { get; private set; }

    public event Action<FurnitureData> OnFurnitureSelected;

    private FurniturePlacement furniturePlacement;

    // =========================================================
    // ИНИЦИАЛИЗАЦИЯ
    // =========================================================

    private void Awake()
    {
        Collider zoneCollider = GetComponent<Collider>();

        if (zoneCollider == null)
        {
            Debug.LogError(
                "BuildZoneMenu: На объекте BuildZone нет Collider!"
            );
        }
        else
        {
            zoneCollider.isTrigger = true;
        }

        // Обычная комната — меню редактирования отключено.
        if (!isBaseRoom)
        {
            Debug.Log(
                gameObject.name +
                ": обычная комната. Редактирование базы отключено."
            );

            return;
        }

        // Пытаемся найти StorageDoor автоматически.
        ResolveStorageDoor();

        // Без StorageDoor нельзя подтвердить,
        // что эта комната является принадлежащей базой.
        if (storageDoor == null)
        {
            Debug.LogWarning(
                gameObject.name +
                ": StorageDoor не найден. " +
                "Меню редактирования отключено. " +
                "Укажи StorageDoor в Inspector."
            );

            return;
        }

        if (mainCanvas == null)
        {
            mainCanvas = FindAnyObjectByType<Canvas>();
        }

        uiFont = Resources.GetBuiltinResource<Font>(
            "LegacyRuntime.ttf"
        );

        if (mainCanvas == null)
        {
            Debug.LogError(
                "BuildZoneMenu: Canvas не найден!"
            );

            return;
        }

        furniturePlacement = GetComponent<FurniturePlacement>();

        if (furniturePlacement == null)
        {
            Debug.LogError(
                "BuildZoneMenu: Добавь FurniturePlacement " +
                "на объект BuildZone!"
            );
        }
        else
        {
            furniturePlacement.OnPlacementEnded +=
                OnPlacementEnded;
        }

        lastOwnershipState = storageDoor.isOwned;

        CreateUI();

        HideAllUI();

        Debug.Log(
            "BuildZoneMenu: UI создан. " +
            "Владение базой: " +
            storageDoor.isOwned
        );
    }

    // =========================================================
    // ПОИСК STORAGE DOOR
    // =========================================================

    private void ResolveStorageDoor()
    {
        if (storageDoor != null)
            return;

        // Проверяем родителей.
        storageDoor = GetComponentInParent<StorageDoor>();

        if (storageDoor != null)
        {
            Debug.Log(
                gameObject.name +
                ": StorageDoor найден в родителях."
            );

            return;
        }

        // Проверяем дочерние объекты.
        storageDoor = GetComponentInChildren<StorageDoor>(true);

        if (storageDoor != null)
        {
            Debug.Log(
                gameObject.name +
                ": StorageDoor найден среди дочерних объектов."
            );

            return;
        }

        // Проверяем объекты в корне комнаты.
        Transform roomRoot = transform.root;

        StorageDoor[] doors =
            roomRoot.GetComponentsInChildren<StorageDoor>(true);

        if (doors.Length == 1)
        {
            storageDoor = doors[0];

            Debug.Log(
                gameObject.name +
                ": StorageDoor автоматически найден в корне комнаты."
            );
        }
        else if (doors.Length > 1)
        {
            Debug.LogWarning(
                gameObject.name +
                ": Найдено несколько StorageDoor. " +
                "Укажи нужный StorageDoor вручную в Inspector."
            );
        }
    }

    // =========================================================
    // ПРОВЕРКА ВЛАДЕНИЯ
    // =========================================================

    private bool IsBaseOwnedNow()
    {
        if (!isBaseRoom)
            return false;

        if (storageDoor == null)
            return false;

        return storageDoor.isOwned;
    }

    private bool CanUseBuildZone()
    {
        return isBaseRoom && storageDoor != null;
    }

    // =========================================================
    // ОБНОВЛЕНИЕ
    // =========================================================

    private void Update()
    {
        if (!CanUseBuildZone())
            return;

        if (!playerInside)
            return;

        bool currentOwnership = IsBaseOwnedNow();

        // Если владение изменилось, обновляем интерфейс.
        if (currentOwnership != lastOwnershipState)
        {
            lastOwnershipState = currentOwnership;

            Debug.Log(
                gameObject.name +
                ": Владение базой изменилось: " +
                currentOwnership
            );

            if (!currentOwnership)
            {
                // Если владение потеряно,
                // закрываем меню и отменяем размещение.
                if (furniturePlacement != null)
                {
                    furniturePlacement.CancelPlacement();
                }

                SelectedFurniture = null;

                HideAllUI();
            }
            else
            {
                // Если база захвачена,
                // показываем кнопку редактирования.
                UpdateEditButton();
            }
        }

        // Постоянно контролируем возможность редактирования.
        if (!currentOwnership)
        {
            HideAllUI();
        }
    }

    // =========================================================
    // УНИЧТОЖЕНИЕ
    // =========================================================

    private void OnDestroy()
    {
        if (furniturePlacement != null)
        {
            furniturePlacement.OnPlacementEnded -=
                OnPlacementEnded;
        }
    }

    // =========================================================
    // ТРИГГЕР
    // =========================================================

    private void OnTriggerEnter(Collider other)
    {
        if (!CanUseBuildZone())
            return;

        if (!IsPlayer(other))
            return;

        playerInside = true;

        lastOwnershipState = IsBaseOwnedNow();

        Debug.Log(
            "Игрок вошёл в BuildZone. " +
            "Владение базой: " +
            IsBaseOwnedNow()
        );

        UpdateEditButton();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!CanUseBuildZone())
            return;

        if (!IsPlayer(other))
            return;

        playerInside = false;

        if (furniturePlacement != null)
        {
            furniturePlacement.CancelPlacement();
        }

        SelectedFurniture = null;

        HideAllUI();

        Debug.Log("Игрок покинул BuildZone.");
    }

    // =========================================================
    // ПРОВЕРКА ИГРОКА
    // =========================================================

    private bool IsPlayer(Collider other)
    {
        if (other.CompareTag(playerTag))
            return true;

        if (other.transform.root.CompareTag(playerTag))
            return true;

        return false;
    }

    // =========================================================
    // ВЛАДЕНИЕ БАЗОЙ
    // =========================================================

    // Оставлен для совместимости с другими скриптами.
    // Теперь настоящее владение определяется через StorageDoor.

    public void SetBaseOwned(bool owned)
    {
        if (!isBaseRoom)
            return;

        baseOwned = owned;

        // Если StorageDoor найден,
        // он является главным источником владения.
        if (storageDoor != null)
        {
            lastOwnershipState = storageDoor.isOwned;
        }

        Debug.Log(
            "BuildZoneMenu: SetBaseOwned вызван. " +
            "Владение StorageDoor: " +
            IsBaseOwnedNow()
        );

        UpdateEditButton();
    }

    public bool IsBaseOwned()
    {
        return IsBaseOwnedNow();
    }

    // =========================================================
    // ОБНОВЛЕНИЕ КНОПКИ
    // =========================================================

    private void UpdateEditButton()
    {
        if (!CanUseBuildZone())
            return;

        if (editButtonObject == null)
            return;

        if (playerInside && IsBaseOwnedNow())
        {
            editButtonObject.SetActive(true);

            if (furniturePanelObject != null &&
                !furniturePanelObject.activeSelf)
            {
                furniturePanelObject.SetActive(false);
            }
        }
        else
        {
            HideAllUI();
        }
    }

    private void OnPlacementEnded()
    {
        if (!CanUseBuildZone())
            return;

        SelectedFurniture = null;

        UpdateEditButton();

        Debug.Log(
            "BuildZoneMenu: Размещение завершено или отменено."
        );
    }

    // =========================================================
    // СОЗДАНИЕ ИНТЕРФЕЙСА
    // =========================================================

    private void CreateUI()
    {
        if (!CanUseBuildZone())
            return;

        CreateEditButton();
        CreateFurniturePanel();
    }

    private void CreateEditButton()
    {
        editButtonObject = CreateButtonObject(
            "EditBaseButton",
            "РЕДАКТИРОВАТЬ БАЗУ",
            mainCanvas.transform
        );

        RectTransform rect =
            editButtonObject.GetComponent<RectTransform>();

        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(0f, 0.5f);

        rect.pivot = new Vector2(0f, 0.5f);

        rect.anchoredPosition = editButtonPosition;
        rect.sizeDelta = editButtonSize;

        editButton = editButtonObject.GetComponent<Button>();

        editButton.onClick.AddListener(
            OpenFurniturePanel
        );
    }

    // =========================================================
    // ПАНЕЛЬ МЕБЕЛИ
    // =========================================================

    private void CreateFurniturePanel()
    {
        furniturePanelObject = new GameObject(
            "FurniturePanel"
        );

        furniturePanelObject.transform.SetParent(
            mainCanvas.transform,
            false
        );

        Image panelImage =
            furniturePanelObject.AddComponent<Image>();

        panelImage.color = new Color(
            0.09f, 0.09f, 0.09f, 0.97f
        );

        RectTransform panelRect =
            furniturePanelObject.GetComponent<RectTransform>();

        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);

        panelRect.pivot = new Vector2(0.5f, 0.5f);

        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(620f, 480f);

        CreateText(
            "FurnitureTitle",
            "РЕДАКТИРОВАНИЕ БАЗЫ",
            furniturePanelObject.transform,
            new Vector2(0f, 205f),
            new Vector2(500f, 45f),
            26,
            TextAnchor.MiddleCenter
        );

        CreateText(
            "FurnitureSubtitle",
            "Выберите мебель для вашей базы",
            furniturePanelObject.transform,
            new Vector2(0f, 165f),
            new Vector2(500f, 30f),
            17,
            TextAnchor.MiddleCenter
        );

        CreateFurnitureScrollView();

        GameObject closeButtonObject = CreateButtonObject(
            "CloseFurnitureButton",
            "ЗАКРЫТЬ",
            furniturePanelObject.transform
        );

        RectTransform closeRect =
            closeButtonObject.GetComponent<RectTransform>();

        closeRect.anchorMin = new Vector2(0.5f, 0f);
        closeRect.anchorMax = new Vector2(0.5f, 0f);

        closeRect.pivot = new Vector2(0.5f, 0f);

        closeRect.anchoredPosition = new Vector2(0f, 20f);
        closeRect.sizeDelta = new Vector2(220f, 50f);

        Button closeButton =
            closeButtonObject.GetComponent<Button>();

        closeButton.onClick.AddListener(
            CloseFurniturePanel
        );

        PopulateFurnitureList();
    }

    // =========================================================
    // SCROLL VIEW
    // =========================================================

    private void CreateFurnitureScrollView()
    {
        GameObject scrollObject = new GameObject(
            "FurnitureScrollView"
        );

        scrollObject.transform.SetParent(
            furniturePanelObject.transform,
            false
        );

        RectTransform scrollRectTransform =
            scrollObject.AddComponent<RectTransform>();

        scrollRectTransform.anchorMin = Vector2.zero;
        scrollRectTransform.anchorMax = Vector2.one;

        scrollRectTransform.offsetMin = new Vector2(25f, 85f);
        scrollRectTransform.offsetMax = new Vector2(-25f, -85f);

        Image scrollBackground =
            scrollObject.AddComponent<Image>();

        scrollBackground.color = new Color(
            0.12f, 0.12f, 0.12f, 1f
        );

        ScrollRect scroll =
            scrollObject.AddComponent<ScrollRect>();

        scroll.horizontal = false;
        scroll.vertical = true;

        scroll.movementType =
            ScrollRect.MovementType.Clamped;

        // Viewport
        GameObject viewportObject = new GameObject(
            "Viewport"
        );

        viewportObject.transform.SetParent(
            scrollObject.transform,
            false
        );

        RectTransform viewportRect =
            viewportObject.AddComponent<RectTransform>();

        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;

        viewportRect.offsetMin = Vector2.zero;
        viewportRect.offsetMax = Vector2.zero;

        Image viewportImage =
            viewportObject.AddComponent<Image>();

        viewportImage.color = Color.white;

        Mask viewportMask =
            viewportObject.AddComponent<Mask>();

        viewportMask.showMaskGraphic = false;

        // Content
        furnitureContentObject = new GameObject(
            "FurnitureContent"
        );

        furnitureContentObject.transform.SetParent(
            viewportObject.transform,
            false
        );

        RectTransform contentRect =
            furnitureContentObject.AddComponent<RectTransform>();

        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);

        contentRect.pivot = new Vector2(0.5f, 1f);

        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = Vector2.zero;

        VerticalLayoutGroup layout =
            furnitureContentObject.AddComponent<VerticalLayoutGroup>();

        layout.padding = new RectOffset(10, 10, 10, 10);
        layout.spacing = 10f;

        layout.childAlignment = TextAnchor.UpperCenter;

        layout.childControlWidth = true;
        layout.childControlHeight = false;

        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter =
            furnitureContentObject.AddComponent<ContentSizeFitter>();

        fitter.verticalFit =
            ContentSizeFitter.FitMode.PreferredSize;

        fitter.horizontalFit =
            ContentSizeFitter.FitMode.Unconstrained;

        scroll.viewport = viewportRect;
        scroll.content = contentRect;
    }

    // =========================================================
    // ЗАПОЛНЕНИЕ КАТАЛОГА
    // =========================================================

    private void PopulateFurnitureList()
    {
        if (!CanUseBuildZone())
            return;

        if (furnitureContentObject == null)
            return;

        for (int i =
             furnitureContentObject.transform.childCount - 1;
             i >= 0;
             i--)
        {
            Destroy(
                furnitureContentObject.transform
                    .GetChild(i).gameObject
            );
        }

        if (furnitureItems == null ||
            furnitureItems.Length == 0)
        {
            CreateText(
                "EmptyFurnitureMessage",
                "Добавь FurnitureData в список Furniture Items",
                furnitureContentObject.transform,
                Vector2.zero,
                new Vector2(450f, 80f),
                18,
                TextAnchor.MiddleCenter
            );

            return;
        }

        int displayedItems = 0;

        foreach (FurnitureData furniture in furnitureItems)
        {
            if (furniture == null)
                continue;

            // Крафтовые предметы не продаём через меню базы.
            if (furniture.acquisition ==
                FurnitureAcquisition.Craft)
            {
                continue;
            }

            CreateFurnitureCard(furniture);

            displayedItems++;
        }

        if (displayedItems == 0)
        {
            CreateText(
                "NoFurnitureMessage",
                "Нет мебели для покупки",
                furnitureContentObject.transform,
                Vector2.zero,
                new Vector2(450f, 80f),
                18,
                TextAnchor.MiddleCenter
            );
        }
    }

    // =========================================================
    // КАРТОЧКА МЕБЕЛИ
    // =========================================================

    private void CreateFurnitureCard(FurnitureData furniture)
    {
        GameObject cardObject = new GameObject(
            "FurnitureCard_" + furniture.furnitureId
        );

        cardObject.transform.SetParent(
            furnitureContentObject.transform,
            false
        );

        Image cardImage =
            cardObject.AddComponent<Image>();

        cardImage.color = new Color(
            0.18f, 0.18f, 0.18f, 1f
        );

        RectTransform cardRect =
            cardObject.GetComponent<RectTransform>();

        cardRect.sizeDelta = new Vector2(0f, 100f);

        LayoutElement cardLayout =
            cardObject.AddComponent<LayoutElement>();

        cardLayout.preferredHeight = 100f;
        cardLayout.minHeight = 100f;

        // Иконка
        GameObject iconObject = new GameObject(
            "FurnitureIcon"
        );

        iconObject.transform.SetParent(
            cardObject.transform,
            false
        );

        Image iconImage =
            iconObject.AddComponent<Image>();

        iconImage.sprite = furniture.icon;
        iconImage.preserveAspect = true;

        RectTransform iconRect =
            iconObject.GetComponent<RectTransform>();

        iconRect.anchorMin = new Vector2(0f, 0.5f);
        iconRect.anchorMax = new Vector2(0f, 0.5f);

        iconRect.pivot = new Vector2(0f, 0.5f);

        iconRect.anchoredPosition = new Vector2(15f, 0f);
        iconRect.sizeDelta = new Vector2(75f, 75f);

        // Название
        CreateText(
            "FurnitureName",
            furniture.displayName,
            cardObject.transform,
            new Vector2(55f, 20f),
            new Vector2(250f, 35f),
            20,
            TextAnchor.MiddleLeft
        );

        // Цена
        string priceText = "$" + furniture.price;

        if (furniture.acquisition ==
            FurnitureAcquisition.Free)
        {
            priceText = "Бесплатно";
        }

        CreateText(
            "FurniturePrice",
            priceText,
            cardObject.transform,
            new Vector2(55f, -20f),
            new Vector2(250f, 30f),
            17,
            TextAnchor.MiddleLeft
        );

        // Кнопка выбора
        GameObject selectButtonObject =
            CreateButtonObject(
                "SelectFurnitureButton",
                "ВЫБРАТЬ",
                cardObject.transform
            );

        RectTransform selectRect =
            selectButtonObject.GetComponent<RectTransform>();

        selectRect.anchorMin = new Vector2(1f, 0.5f);
        selectRect.anchorMax = new Vector2(1f, 0.5f);

        selectRect.pivot = new Vector2(1f, 0.5f);

        selectRect.anchoredPosition =
            new Vector2(-15f, 0f);

        selectRect.sizeDelta =
            new Vector2(140f, 45f);

        Button selectButton =
            selectButtonObject.GetComponent<Button>();

        selectButton.onClick.AddListener(
            () => SelectFurniture(furniture)
        );
    }

    // =========================================================
    // ВЫБОР МЕБЕЛИ
    // =========================================================

    private void SelectFurniture(FurnitureData furniture)
    {
        if (!CanUseBuildZone())
            return;

        if (!playerInside || !IsBaseOwnedNow())
        {
            Debug.LogWarning(
                "Нельзя выбрать мебель: база не принадлежит игроку."
            );

            return;
        }

        if (furniture == null)
            return;

        if (furniture.prefab == null)
        {
            Debug.LogError(
                "У мебели " +
                furniture.displayName +
                " не назначен Prefab!"
            );

            return;
        }

        if (furniturePlacement == null)
        {
            Debug.LogError(
                "FurniturePlacement отсутствует на BuildZone!"
            );

            return;
        }

        SelectedFurniture = furniture;

        OnFurnitureSelected?.Invoke(furniture);

        furniturePlacement.StartPlacement(furniture);

        furniturePanelObject.SetActive(false);
        editButtonObject.SetActive(false);

        Debug.Log(
            "Выбрана мебель: " +
            furniture.displayName
        );
    }

    // =========================================================
    // ОТКРЫТЬ / ЗАКРЫТЬ
    // =========================================================

    private void OpenFurniturePanel()
    {
        if (!CanUseBuildZone())
            return;

        if (!playerInside || !IsBaseOwnedNow())
        {
            Debug.LogWarning(
                "Нельзя открыть меню: база не принадлежит игроку " +
                "или игрок не внутри."
            );

            HideAllUI();

            return;
        }

        if (furniturePanelObject != null)
            furniturePanelObject.SetActive(true);

        if (editButtonObject != null)
            editButtonObject.SetActive(false);

        PopulateFurnitureList();

        Debug.Log("Каталог мебели открыт.");
    }

    private void CloseFurniturePanel()
    {
        if (furniturePanelObject != null)
            furniturePanelObject.SetActive(false);

        SelectedFurniture = null;

        UpdateEditButton();

        Debug.Log("Каталог мебели закрыт.");
    }

    // =========================================================
    // СКРЫТИЕ ИНТЕРФЕЙСА
    // =========================================================

    private void HideAllUI()
    {
        if (editButtonObject != null)
            editButtonObject.SetActive(false);

        if (furniturePanelObject != null)
            furniturePanelObject.SetActive(false);
    }

    // =========================================================
    // СОЗДАНИЕ КНОПОК
    // =========================================================

    private GameObject CreateButtonObject(
        string objectName,
        string buttonText,
        Transform parent
    )
    {
        GameObject buttonObject = new GameObject(
            objectName
        );

        buttonObject.transform.SetParent(
            parent,
            false
        );

        Image buttonImage =
            buttonObject.AddComponent<Image>();

        buttonImage.color = new Color(
            0.12f, 0.12f, 0.12f, 0.95f
        );

        Button button =
            buttonObject.AddComponent<Button>();

        ColorBlock colors = button.colors;

        colors.normalColor = new Color(
            0.12f, 0.12f, 0.12f, 0.95f
        );

        colors.highlightedColor = new Color(
            0.22f, 0.22f, 0.22f, 1f
        );

        colors.pressedColor = new Color(
            0.07f, 0.07f, 0.07f, 1f
        );

        colors.selectedColor = colors.normalColor;

        button.colors = colors;

        GameObject textObject = CreateText(
            "ButtonText",
            buttonText,
            buttonObject.transform,
            Vector2.zero,
            Vector2.zero,
            18,
            TextAnchor.MiddleCenter
        );

        RectTransform textRect =
            textObject.GetComponent<RectTransform>();

        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;

        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        return buttonObject;
    }

    // =========================================================
    // СОЗДАНИЕ ТЕКСТА
    // =========================================================

    private GameObject CreateText(
        string objectName,
        string textValue,
        Transform parent,
        Vector2 position,
        Vector2 size,
        int fontSize,
        TextAnchor alignment
    )
    {
        GameObject textObject = new GameObject(
            objectName
        );

        textObject.transform.SetParent(
            parent,
            false
        );

        Text text =
            textObject.AddComponent<Text>();

        text.text = textValue;
        text.font = uiFont;
        text.fontSize = fontSize;
        text.color = Color.white;
        text.alignment = alignment;

        text.horizontalOverflow =
            HorizontalWrapMode.Wrap;

        text.verticalOverflow =
            VerticalWrapMode.Overflow;

        RectTransform rect =
            textObject.GetComponent<RectTransform>();

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);

        rect.pivot = new Vector2(0.5f, 0.5f);

        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        return textObject;
    }
}