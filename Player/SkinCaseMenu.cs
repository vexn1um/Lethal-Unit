
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class SkinCaseMenu : MonoBehaviour
{
    private const int SkinCount = 5;

    [Header("Деньги")]
    [SerializeField] private MoneyManager moneyManager;

    [Header("Кейс")]
    [SerializeField] private int casePrice = 8000;
    [SerializeField] private Sprite caseIcon;

    [Header("Иконки ножей (5 штук)")]
    [SerializeField] private Sprite[] knifeIcons = new Sprite[5];

    [Header("3D модели скинов (5 штук)")]
    [SerializeField] private GameObject[] knifePrefabs = new GameObject[5];

    [Header("Названия ножей (5 штук)")]
    [SerializeField] private string[] knifeNames =
    {
        "Керамбит градиент",
        "Керамбит обычный",
        "Керамбит красный",
        "Керамбит синий",
        "Керамбит розовый"
    };

    [Header("Шансы выпадения")]
    [SerializeField] private float[] dropWeights =
    {
        40f, 25f, 15f, 12f, 8f
    };

    [Header("Анимация открытия")]
    [SerializeField] private float spinDuration = 7f;
    [SerializeField] private int rouletteCardCount = 55;

    [Header("Звуки кейса")]
    [SerializeField] private AudioClip rouletteCellSound;
    [SerializeField, Range(0f, 1f)] private float rouletteSoundVolume = 0.65f;
    [SerializeField] private Vector2 roulettePitchRange = new Vector2(0.95f, 1.05f);

    [Header("Звук покупки кейса")]
    [SerializeField] private AudioClip purchaseCaseSound;
    [SerializeField, Range(0f, 1f)] private float purchaseSoundVolume = 0.8f;

    private AudioSource caseAudioSource;

    [Header("Размер меню")]
    [SerializeField] private Vector2 menuSize = new Vector2(950f, 650f);

    [Header("Инвентарь")]
    [SerializeField] private int inventoryColumns = 6;
    [SerializeField] private float inventoryCellSize = 65f;

    public static int SelectedSkinIndex { get; private set; } = -1;
    public static GameObject SelectedSkinPrefab { get; private set; }
    public static Sprite SelectedSkinIcon { get; private set; }
    public static string SelectedSkinName { get; private set; }

    private Canvas mainCanvas;
    private Font uiFont;

    private GameObject menuButtonObject;
    private GameObject mainPanelObject;
    private GameObject windowObject;

    private GameObject skinsPageObject;
    private GameObject settingsPageObject;

    private GameObject casePanelObject;
    private GameObject inventoryPanelObject;

    private GameObject rouletteViewport;
    private GameObject rouletteContent;

    private Text balanceText;
    private Text selectedSkinText;

    private Button buyButton;

    private Dictionary<int, int> ownedSkins = new Dictionary<int, int>();

    private readonly List<GameObject> rouletteCards = new List<GameObject>();

    private int selectedSkinIndex = -1;

    private bool menuOpen;
    private bool isRolling;

    private float nextBuyTime;
    private float buttonCooldown = 0.5f;

    private const float CardWidth = 115f;
    private const float CardHeight = 125f;
    private const float CardSpacing = 10f;

    private void OnValidate()
    {
        ResizeArrays();
    }

    private void ResizeArrays()
    {
        if (knifeIcons == null)
            knifeIcons = new Sprite[SkinCount];

        if (knifePrefabs == null)
            knifePrefabs = new GameObject[SkinCount];

        if (knifeNames == null)
            knifeNames = new string[SkinCount];

        if (dropWeights == null)
            dropWeights = new float[SkinCount];

        System.Array.Resize(ref knifeIcons, SkinCount);
        System.Array.Resize(ref knifePrefabs, SkinCount);
        System.Array.Resize(ref knifeNames, SkinCount);
        System.Array.Resize(ref dropWeights, SkinCount);

        string[] defaultNames =
        {
            "Керамбит градиент",
            "Керамбит обычный",
            "Керамбит красный",
            "Керамбит синий",
            "Керамбит розовый"
        };

        float[] defaultWeights =
        {
            40f, 25f, 15f, 12f, 8f
        };

        for (int i = 0; i < SkinCount; i++)
        {
            if (string.IsNullOrEmpty(knifeNames[i]))
                knifeNames[i] = defaultNames[i];

            if (dropWeights[i] <= 0f)
                dropWeights[i] = defaultWeights[i];
        }
    }

    private void Start()
    {
        ResizeArrays();

        if (moneyManager == null)
            moneyManager = FindAnyObjectByType<MoneyManager>();

        mainCanvas = FindAnyObjectByType<Canvas>();

        uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        if (mainCanvas == null)
        {
            Debug.LogError("SkinCaseMenu: Canvas не найден!");
            return;
        }

        CreateMenuButton();
        CreateMainMenu();

        caseAudioSource = GetComponent<AudioSource>();

        if (caseAudioSource == null)
            caseAudioSource = gameObject.AddComponent<AudioSource>();

        caseAudioSource.playOnAwake = false;
        caseAudioSource.loop = false;
        caseAudioSource.spatialBlend = 0f;

        mainPanelObject.SetActive(false);

        UpdateBalanceText();
        UpdateInventory();
    }

    private void CreateMenuButton()
    {
        menuButtonObject = new GameObject("RoundMenuButton");
        menuButtonObject.transform.SetParent(mainCanvas.transform, false);

        Image image = menuButtonObject.AddComponent<Image>();
        image.sprite = CreateCircleSprite(128);
        image.color = new Color(0.38f, 0.38f, 0.42f, 0.95f);

        Button button = menuButtonObject.AddComponent<Button>();

        RectTransform rect = menuButtonObject.GetComponent<RectTransform>();

        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(20f, -20f);
        rect.sizeDelta = new Vector2(33f, 33f);

        CreateText(
            "MenuIcon", "☰",
            menuButtonObject.transform,
            Vector2.zero, new Vector2(32f, 32f),
            19, TextAnchor.MiddleCenter
        );

        button.onClick.AddListener(ToggleMainMenu);
    }

    private void CreateMainMenu()
    {
        mainPanelObject = new GameObject("SkinsMainPanel");
        mainPanelObject.transform.SetParent(mainCanvas.transform, false);

        Image overlay = mainPanelObject.AddComponent<Image>();
        overlay.color = new Color(0f, 0f, 0f, 0.65f);

        RectTransform overlayRect = mainPanelObject.GetComponent<RectTransform>();

        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;

        windowObject = new GameObject("MenuWindow");
        windowObject.transform.SetParent(mainPanelObject.transform, false);

        Image windowImage = windowObject.AddComponent<Image>();
        windowImage.color = new Color(0.035f, 0.035f, 0.045f, 1f);

        RectTransform windowRect = windowObject.GetComponent<RectTransform>();

        windowRect.anchorMin = new Vector2(0.5f, 0.5f);
        windowRect.anchorMax = new Vector2(0.5f, 0.5f);
        windowRect.pivot = new Vector2(0.5f, 0.5f);
        windowRect.anchoredPosition = Vector2.zero;
        windowRect.sizeDelta = menuSize;

        CreateSidebar();
        CreatePages();
        CreateCloseButton();
    }

    private void CreateSidebar()
    {
        GameObject sidebar = new GameObject("MenuSidebar");
        sidebar.transform.SetParent(windowObject.transform, false);

        Image image = sidebar.AddComponent<Image>();
        image.color = new Color(0.055f, 0.055f, 0.07f, 1f);

        RectTransform rect = sidebar.GetComponent<RectTransform>();

        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(15f, 0f);
        rect.sizeDelta = new Vector2(190f, -30f);

        CreateText(
            "MenuLogo", "Меню",
            sidebar.transform,
            new Vector2(0f, 245f),
            new Vector2(170f, 50f),
            25, TextAnchor.MiddleCenter
        );

        GameObject skinsButton = CreateButton(
            "SkinsNavigationButton", "СКИНЫ", sidebar.transform
        );

        SetButtonPosition(
            skinsButton,
            new Vector2(0f, 160f),
            new Vector2(160f, 55f)
        );

        skinsButton.GetComponent<Button>().onClick.AddListener(ShowSkinsPage);

        GameObject settingsButton = CreateButton(
            "SettingsNavigationButton", "НАСТРОЙКИ", sidebar.transform
        );

        SetButtonPosition(
            settingsButton,
            new Vector2(0f, 90f),
            new Vector2(160f, 55f)
        );

        settingsButton.GetComponent<Button>().onClick.AddListener(ShowSettingsPage);
    }

    private void CreatePages()
    {
        skinsPageObject = new GameObject("SkinsPage");
        skinsPageObject.transform.SetParent(windowObject.transform, false);

        RectTransform skinsRect = skinsPageObject.AddComponent<RectTransform>();

        skinsRect.anchorMin = Vector2.zero;
        skinsRect.anchorMax = Vector2.one;
        skinsRect.offsetMin = new Vector2(220f, 15f);
        skinsRect.offsetMax = new Vector2(-15f, -15f);

        CreateCasePanel();
        CreateInventoryPanel();

        settingsPageObject = new GameObject("SettingsPage");
        settingsPageObject.transform.SetParent(windowObject.transform, false);

        RectTransform settingsRect = settingsPageObject.AddComponent<RectTransform>();

        settingsRect.anchorMin = Vector2.zero;
        settingsRect.anchorMax = Vector2.one;
        settingsRect.offsetMin = new Vector2(220f, 20f);
        settingsRect.offsetMax = new Vector2(-20f, -20f);

        CreateText(
            "SettingsTitle", "НАСТРОЙКИ",
            settingsPageObject.transform,
            new Vector2(0f, 180f),
            new Vector2(500f, 60f),
            30, TextAnchor.MiddleCenter
        );

        CreateText(
            "SettingsComingSoon", "Настройки появятся позже.",
            settingsPageObject.transform,
            Vector2.zero,
            new Vector2(500f, 60f),
            20, TextAnchor.MiddleCenter
        );

        settingsPageObject.SetActive(false);
    }

    private void ShowSkinsPage()
    {
        skinsPageObject.SetActive(true);
        settingsPageObject.SetActive(false);
        UpdateBalanceText();
    }

    private void ShowSettingsPage()
    {
        skinsPageObject.SetActive(false);
        settingsPageObject.SetActive(true);
    }

    private void CreateCloseButton()
    {
        GameObject closeButton = CreateButton(
            "CloseMenuButton", "X", windowObject.transform
        );

        RectTransform rect = closeButton.GetComponent<RectTransform>();

        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-12f, -12f);
        rect.sizeDelta = new Vector2(45f, 45f);

        closeButton.GetComponent<Button>().onClick.AddListener(CloseMainMenu);
    }

    private void ToggleMainMenu()
    {
        if (menuOpen)
            CloseMainMenu();
        else
            OpenMainMenu();
    }

    private void OpenMainMenu()
    {
        menuOpen = true;
        mainPanelObject.SetActive(true);
        ShowSkinsPage();
        UpdateBalanceText();
    }

    private void CloseMainMenu()
    {
        menuOpen = false;
        mainPanelObject.SetActive(false);
    }

    private void CreateCasePanel()
    {
        casePanelObject = new GameObject("KnifeCasePanel");
        casePanelObject.transform.SetParent(skinsPageObject.transform, false);

        Image panelImage = casePanelObject.AddComponent<Image>();
        panelImage.color = new Color(0.075f, 0.075f, 0.09f, 1f);

        RectTransform panelRect = casePanelObject.GetComponent<RectTransform>();

        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = new Vector2(0f, 105f);
        panelRect.sizeDelta = new Vector2(680f, 390f);

        CreateText(
            "SkinsTitle", "Кейс с ножами",
            casePanelObject.transform,
            new Vector2(0f, 165f),
            new Vector2(400f, 45f),
            30, TextAnchor.MiddleCenter
        );

        balanceText = CreateText(
            "SkinsBalance", "$0",
            casePanelObject.transform,
            new Vector2(245f, 165f),
            new Vector2(150f, 40f),
            22, TextAnchor.MiddleRight
        ).GetComponent<Text>();

        balanceText.color = new Color(0.45f, 0.85f, 0.45f);

        GameObject iconObject = new GameObject("CaseIcon");
        iconObject.transform.SetParent(casePanelObject.transform, false);

        Image iconImage = iconObject.AddComponent<Image>();
        iconImage.sprite = caseIcon;
        iconImage.preserveAspect = true;

        RectTransform iconRect = iconObject.GetComponent<RectTransform>();

        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.anchoredPosition = new Vector2(0f, 105f);
        iconRect.sizeDelta = new Vector2(95f, 75f);

        CreateText(
            "CaseDescription",
            "Открой кейс и получи случайный скин",
            casePanelObject.transform,
            new Vector2(0f, 50f),
            new Vector2(600f, 45f),
            15, TextAnchor.MiddleCenter
        );

        CreateText(
            "CasePrice", "$" + casePrice,
            casePanelObject.transform,
            new Vector2(0f, 8f),
            new Vector2(300f, 30f),
            20, TextAnchor.MiddleCenter
        );

        CreateRoulette();

        GameObject buyButtonObject = CreateButton(
            "BuyCaseButton", "КУПИТЬ И ОТКРЫТЬ",
            casePanelObject.transform
        );

        SetButtonPosition(
            buyButtonObject,
            new Vector2(0f, -155f),
            new Vector2(320f, 45f)
        );

        buyButton = buyButtonObject.GetComponent<Button>();
        buyButton.onClick.AddListener(BuyAndOpenCase);
    }

    private void CreateRoulette()
    {
        rouletteViewport = new GameObject("RouletteViewport");
        rouletteViewport.transform.SetParent(casePanelObject.transform, false);

        Image viewportImage = rouletteViewport.AddComponent<Image>();
        viewportImage.color = new Color(0.025f, 0.025f, 0.03f, 1f);

        RectTransform viewportRect = rouletteViewport.GetComponent<RectTransform>();

        viewportRect.anchorMin = new Vector2(0.5f, 0.5f);
        viewportRect.anchorMax = new Vector2(0.5f, 0.5f);
        viewportRect.pivot = new Vector2(0.5f, 0.5f);
        viewportRect.anchoredPosition = new Vector2(0f, -65f);
        viewportRect.sizeDelta = new Vector2(620f, 125f);

        rouletteViewport.AddComponent<RectMask2D>();

        rouletteContent = new GameObject("RouletteContent");
        rouletteContent.transform.SetParent(rouletteViewport.transform, false);

        RectTransform contentRect = rouletteContent.AddComponent<RectTransform>();

        contentRect.anchorMin = new Vector2(0f, 0.5f);
        contentRect.anchorMax = new Vector2(0f, 0.5f);
        contentRect.pivot = new Vector2(0f, 0.5f);
        contentRect.anchoredPosition = Vector2.zero;

        GameObject pointer = new GameObject("RoulettePointer");
        pointer.transform.SetParent(rouletteViewport.transform, false);

        Image pointerImage = pointer.AddComponent<Image>();
        pointerImage.color = new Color(1f, 0.75f, 0.2f, 1f);

        RectTransform pointerRect = pointer.GetComponent<RectTransform>();

        pointerRect.anchorMin = new Vector2(0.5f, 1f);
        pointerRect.anchorMax = new Vector2(0.5f, 1f);
        pointerRect.pivot = new Vector2(0.5f, 1f);
        pointerRect.anchoredPosition = Vector2.zero;
        pointerRect.sizeDelta = new Vector2(4f, 18f);

        rouletteViewport.SetActive(false);
    }

    private void BuyAndOpenCase()
    {
        if (isRolling || Time.time < nextBuyTime)
            return;

        nextBuyTime = Time.time + buttonCooldown;

        if (moneyManager == null)
            return;

        if (!moneyManager.SpendMoney(casePrice))
            return;

        PlayPurchaseCaseSound();

        UpdateBalanceText();
        StartRoll();
    }

    private void StartRoll()
    {
        if (isRolling)
            return;

        isRolling = true;
        buyButton.interactable = false;

        rouletteViewport.SetActive(true);

        StartCoroutine(RollAnimation());
    }

    private IEnumerator RollAnimation()
    {
        int winningSkin = GetRandomSkin();

        int cardCount = Mathf.Max(rouletteCardCount, 40);
        int winningCardIndex = cardCount - 5;

        CreateRouletteCards(cardCount, winningCardIndex, winningSkin);

        RectTransform contentRect = rouletteContent.GetComponent<RectTransform>();
        RectTransform viewportRect = rouletteViewport.GetComponent<RectTransform>();

        float cardStep = CardWidth + CardSpacing;

        float targetPosition =
            -(winningCardIndex * cardStep + CardWidth / 2f - viewportRect.rect.width / 2f);

        float elapsed = 0f;
        float duration = Mathf.Max(spinDuration, 1f);

        contentRect.anchoredPosition = Vector2.zero;

        int lastCardUnderPointer = -1;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            float eased = 1f - Mathf.Pow(1f - t, 5f);

            float currentPosition = Mathf.Lerp(0f, targetPosition, eased);

            contentRect.anchoredPosition = new Vector2(currentPosition, 0f);

            float pointerContentX = -currentPosition + viewportRect.rect.width * 0.5f;

            int currentCardUnderPointer = Mathf.FloorToInt(pointerContentX / cardStep);
            currentCardUnderPointer = Mathf.Clamp(currentCardUnderPointer, 0, cardCount - 1);

            if (currentCardUnderPointer != lastCardUnderPointer)
            {
                lastCardUnderPointer = currentCardUnderPointer;
                PlayRouletteCellSound();
            }

            yield return null;
        }

        contentRect.anchoredPosition = new Vector2(targetPosition, 0f);

        AddSkin(winningSkin);

        isRolling = false;
        buyButton.interactable = true;

        UpdateInventory();
    }

    private void PlayRouletteCellSound()
    {
        if (rouletteCellSound == null || caseAudioSource == null)
            return;

        float minPitch = Mathf.Min(roulettePitchRange.x, roulettePitchRange.y);
        float maxPitch = Mathf.Max(roulettePitchRange.x, roulettePitchRange.y);

        caseAudioSource.pitch = Random.Range(minPitch, maxPitch);
        caseAudioSource.PlayOneShot(rouletteCellSound, rouletteSoundVolume);
    }

    private void PlayPurchaseCaseSound()
    {
        if (purchaseCaseSound == null || caseAudioSource == null)
            return;

        caseAudioSource.pitch = 1f;
        caseAudioSource.PlayOneShot(purchaseCaseSound, purchaseSoundVolume);
    }

    private void AddSkin(int skinIndex)
    {
        if (skinIndex < 0 || skinIndex >= SkinCount)
            return;

        if (ownedSkins.ContainsKey(skinIndex))
            ownedSkins[skinIndex]++;
        else
            ownedSkins.Add(skinIndex, 1);
    }

    private void CreateRouletteCards(int cardCount, int winningIndex, int winningSkin)
    {
        foreach (GameObject oldCard in rouletteCards)
        {
            if (oldCard != null)
                Destroy(oldCard);
        }

        rouletteCards.Clear();

        RectTransform contentRect = rouletteContent.GetComponent<RectTransform>();

        float totalWidth = cardCount * (CardWidth + CardSpacing);
        contentRect.sizeDelta = new Vector2(totalWidth, CardHeight);

        for (int i = 0; i < cardCount; i++)
        {
            int skinIndex = i == winningIndex ? winningSkin : GetRandomSkin();

            GameObject card = CreateRouletteCard(skinIndex, i);
            rouletteCards.Add(card);
        }
    }

    private GameObject CreateRouletteCard(int skinIndex, int index)
    {
        GameObject card = new GameObject("RouletteCard_" + index);
        card.transform.SetParent(rouletteContent.transform, false);

        Image cardImage = card.AddComponent<Image>();
        cardImage.color = new Color(0.12f, 0.12f, 0.15f, 1f);

        RectTransform cardRect = card.GetComponent<RectTransform>();

        cardRect.anchorMin = new Vector2(0f, 0.5f);
        cardRect.anchorMax = new Vector2(0f, 0.5f);
        cardRect.pivot = new Vector2(0f, 0.5f);

        cardRect.anchoredPosition = new Vector2(index * (CardWidth + CardSpacing), 0f);
        cardRect.sizeDelta = new Vector2(CardWidth, CardHeight);

        if (knifeIcons[skinIndex] != null)
        {
            GameObject iconObject = new GameObject("KnifeIcon");
            iconObject.transform.SetParent(card.transform, false);

            Image iconImage = iconObject.AddComponent<Image>();
            iconImage.sprite = knifeIcons[skinIndex];
            iconImage.preserveAspect = true;

            RectTransform iconRect = iconObject.GetComponent<RectTransform>();

            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = new Vector2(0f, 15f);
            iconRect.sizeDelta = new Vector2(95f, 85f);
        }

        CreateText(
            "KnifeName",
            knifeNames[skinIndex],
            card.transform,
            new Vector2(0f, -48f),
            new Vector2(110f, 35f),
            11,
            TextAnchor.MiddleCenter
        );

        return card;
    }

    private int GetRandomSkin()
    {
        float totalWeight = 0f;

        for (int i = 0; i < SkinCount; i++)
            totalWeight += Mathf.Max(0f, dropWeights[i]);

        if (totalWeight <= 0f)
            return Random.Range(0, SkinCount);

        float randomValue = Random.Range(0f, totalWeight);
        float currentWeight = 0f;

        for (int i = 0; i < SkinCount; i++)
        {
            currentWeight += Mathf.Max(0f, dropWeights[i]);

            if (randomValue <= currentWeight)
                return i;
        }

        return SkinCount - 1;
    }

    private void CreateInventoryPanel()
    {
        inventoryPanelObject = new GameObject("SkinsInventoryPanel");
        inventoryPanelObject.transform.SetParent(skinsPageObject.transform, false);

        Image panelImage = inventoryPanelObject.AddComponent<Image>();
        panelImage.color = new Color(0.075f, 0.075f, 0.09f, 1f);

        RectTransform panelRect = inventoryPanelObject.GetComponent<RectTransform>();

        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = new Vector2(0f, -205f);
        panelRect.sizeDelta = new Vector2(680f, 210f);

        CreateText(
            "InventoryTitle", "ВАШИ СКИНЫ",
            inventoryPanelObject.transform,
            new Vector2(0f, 80f),
            new Vector2(600f, 30f),
            18, TextAnchor.MiddleCenter
        );

        GameObject gridObject = new GameObject("InventoryGrid");
        gridObject.transform.SetParent(inventoryPanelObject.transform, false);

        RectTransform gridRect = gridObject.AddComponent<RectTransform>();

        gridRect.anchorMin = new Vector2(0.5f, 0.5f);
        gridRect.anchorMax = new Vector2(0.5f, 0.5f);
        gridRect.pivot = new Vector2(0.5f, 0.5f);
        gridRect.anchoredPosition = new Vector2(0f, 5f);
        gridRect.sizeDelta = new Vector2(620f, 85f);

        selectedSkinText = CreateText(
            "SelectedSkinText",
            "Выберите полученный скин",
            inventoryPanelObject.transform,
            new Vector2(0f, -80f),
            new Vector2(620f, 30f),
            15,
            TextAnchor.MiddleCenter
        ).GetComponent<Text>();
    }

    private void UpdateInventory()
    {
        if (inventoryPanelObject == null)
            return;

        Transform grid = inventoryPanelObject.transform.Find("InventoryGrid");

        if (grid == null)
            return;

        foreach (Transform child in grid)
            Destroy(child.gameObject);

        if (ownedSkins.Count == 0)
        {
            if (selectedSkinText != null)
                selectedSkinText.text = "Выберите полученный скин";

            return;
        }

        int columns = Mathf.Max(1, inventoryColumns);
        float spacing = 10f;

        float totalWidth = columns * inventoryCellSize + (columns - 1) * spacing;
        float startX = -totalWidth / 2f + inventoryCellSize / 2f;

        List<int> skinTypes = new List<int>(ownedSkins.Keys);
        skinTypes.Sort();

        int visibleIndex = 0;

        foreach (int skinIndex in skinTypes)
        {
            int column = visibleIndex % columns;
            int row = visibleIndex / columns;

            float x = startX + column * (inventoryCellSize + spacing);
            float y = -row * (inventoryCellSize + spacing);

            GameObject cell = new GameObject("SkinCell_" + skinIndex);
            cell.transform.SetParent(grid, false);

            Image cellImage = cell.AddComponent<Image>();

            cellImage.color = skinIndex == selectedSkinIndex
                ? new Color(0.35f, 0.3f, 0.15f, 1f)
                : new Color(0.14f, 0.14f, 0.17f, 1f);

            RectTransform cellRect = cell.GetComponent<RectTransform>();

            cellRect.anchorMin = new Vector2(0.5f, 0.5f);
            cellRect.anchorMax = new Vector2(0.5f, 0.5f);
            cellRect.pivot = new Vector2(0.5f, 0.5f);
            cellRect.anchoredPosition = new Vector2(x, y);
            cellRect.sizeDelta = new Vector2(inventoryCellSize, inventoryCellSize);

            Button cellButton = cell.AddComponent<Button>();

            int capturedSkinIndex = skinIndex;

            cellButton.onClick.AddListener(() => SelectSkin(capturedSkinIndex));

            if (knifeIcons[skinIndex] != null)
            {
                GameObject iconObject = new GameObject("SkinIcon");
                iconObject.transform.SetParent(cell.transform, false);

                Image iconImage = iconObject.AddComponent<Image>();
                iconImage.sprite = knifeIcons[skinIndex];
                iconImage.preserveAspect = true;
                iconImage.raycastTarget = false;

                RectTransform iconRect = iconObject.GetComponent<RectTransform>();

                iconRect.anchorMin = Vector2.zero;
                iconRect.anchorMax = Vector2.one;
                iconRect.offsetMin = new Vector2(5f, 5f);
                iconRect.offsetMax = new Vector2(-5f, -5f);
            }

            int count = ownedSkins[skinIndex];

            if (count > 1)
            {
                GameObject countTextObject = new GameObject("StackCount");
                countTextObject.transform.SetParent(cell.transform, false);

                Text countText = countTextObject.AddComponent<Text>();

                countText.text = "x" + count;
                countText.font = uiFont;
                countText.fontSize = 15;
                countText.fontStyle = FontStyle.Bold;
                countText.color = Color.black;
                countText.alignment = TextAnchor.MiddleRight;
                countText.raycastTarget = false;

                RectTransform countRect = countTextObject.GetComponent<RectTransform>();

                countRect.anchorMin = new Vector2(0f, 0f);
                countRect.anchorMax = new Vector2(1f, 0f);
                countRect.pivot = new Vector2(1f, 0f);
                countRect.anchoredPosition = new Vector2(-4f, 2f);
                countRect.sizeDelta = new Vector2(35f, 22f);
            }

            visibleIndex++;
        }

        UpdateSelectedSkinDisplay();
    }

    // Выбор скина и обновление ножа в руках.
    private void SelectSkin(int skinIndex)
    {
        if (!ownedSkins.ContainsKey(skinIndex))
            return;

        if (skinIndex < 0 || skinIndex >= SkinCount)
            return;

        if (knifePrefabs[skinIndex] == null)
        {
            Debug.LogWarning(
                "SkinCaseMenu: Не назначена 3D модель для скина " +
                knifeNames[skinIndex]
            );

            return;
        }

        selectedSkinIndex = skinIndex;

        SelectedSkinIndex = skinIndex;
        SelectedSkinPrefab = knifePrefabs[skinIndex];
        SelectedSkinIcon = knifeIcons[skinIndex];
        SelectedSkinName = knifeNames[skinIndex];

        UpdateInventory();

        // Обновляем нож, если он сейчас находится в руках.
        InventorySystem inventory =
            FindAnyObjectByType<InventorySystem>();

        if (inventory != null)
        {
            inventory.RefreshHeldKnifeSkin();
        }

        Debug.Log("Выбран скин: " + SelectedSkinName);
    }

    private void UpdateSelectedSkinDisplay()
    {
        if (selectedSkinText == null)
            return;

        if (selectedSkinIndex < 0 || !ownedSkins.ContainsKey(selectedSkinIndex))
        {
            selectedSkinText.text = "Выберите полученный скин";
            return;
        }

        selectedSkinText.text =
            "Выбран: " + knifeNames[selectedSkinIndex]
            + "  |  Количество: "
            + ownedSkins[selectedSkinIndex];
    }

    private void UpdateBalanceText()
    {
        if (balanceText == null)
            return;

        if (moneyManager == null)
        {
            balanceText.text = "Нет денег";
            return;
        }

        balanceText.text = "$" + moneyManager.CurrentMoney;
    }

    private GameObject CreateButton(
        string objectName,
        string buttonText,
        Transform parent)
    {
        GameObject buttonObject = new GameObject(objectName);
        buttonObject.transform.SetParent(parent, false);

        Image buttonImage = buttonObject.AddComponent<Image>();
        buttonImage.color = new Color(0.12f, 0.12f, 0.15f, 1f);

        Button button = buttonObject.AddComponent<Button>();

        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.12f, 0.12f, 0.15f, 1f);
        colors.highlightedColor = new Color(0.22f, 0.22f, 0.27f, 1f);
        colors.pressedColor = new Color(0.06f, 0.06f, 0.08f, 1f);
        button.colors = colors;

        GameObject textObject = CreateText(
            "ButtonText",
            buttonText,
            buttonObject.transform,
            Vector2.zero,
            Vector2.zero,
            17,
            TextAnchor.MiddleCenter
        );

        RectTransform textRect = textObject.GetComponent<RectTransform>();

        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        return buttonObject;
    }

    private void SetButtonPosition(
        GameObject button,
        Vector2 position,
        Vector2 size)
    {
        RectTransform rect = button.GetComponent<RectTransform>();

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private GameObject CreateText(
        string objectName,
        string textValue,
        Transform parent,
        Vector2 position,
        Vector2 size,
        int fontSize,
        TextAnchor alignment)
    {
        GameObject textObject = new GameObject(objectName);
        textObject.transform.SetParent(parent, false);

        Text text = textObject.AddComponent<Text>();

        text.text = textValue;
        text.font = uiFont;
        text.fontSize = fontSize;
        text.color = Color.white;
        text.alignment = alignment;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;

        RectTransform rect = textObject.GetComponent<RectTransform>();

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        return textObject;
    }

    private Sprite CreateCircleSprite(int size)
    {
        Texture2D texture = new Texture2D(
            size, size, TextureFormat.RGBA32, false
        );

        Vector2 center = new Vector2(size / 2f, size / 2f);
        float radius = size / 2f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(
                    new Vector2(x, y), center
                );

                texture.SetPixel(
                    x, y,
                    distance <= radius ? Color.white : Color.clear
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
