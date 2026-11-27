
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public class DraggableItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private Canvas canvas;
    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;
    private Transform originalParent;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        canvas = GetComponentInParent<Canvas>();
        canvasGroup = GetComponent<CanvasGroup>();

        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (canvas == null) return;

        originalParent = transform.parent;

        transform.SetParent(canvas.transform);
        transform.SetAsLastSibling();

        canvasGroup.blocksRaycasts = false;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (canvas == null) return;

        rectTransform.anchoredPosition +=
            eventData.delta / canvas.scaleFactor;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        canvasGroup.blocksRaycasts = true;

        if (EventSystem.current == null)
        {
            ReturnToOriginalParent();
            return;
        }

        PointerEventData pointerData =
            new PointerEventData(EventSystem.current);

        pointerData.position = Input.mousePosition;

        List<RaycastResult> results =
            new List<RaycastResult>();

        EventSystem.current.RaycastAll(pointerData, results);

        foreach (RaycastResult result in results)
        {
            InventorySlot slot =
                result.gameObject.GetComponent<InventorySlot>();

            if (slot == null) continue;

            if (result.gameObject.transform.childCount == 0)
            {
                transform.SetParent(result.gameObject.transform);
                transform.localPosition = Vector3.zero;
                return;
            }

            Transform otherItem =
                result.gameObject.transform.GetChild(0);

            if (otherItem == transform) continue;

            ItemData myData = GetComponent<ItemData>();
            ItemData otherData = otherItem.GetComponent<ItemData>();

            if (myData == null || otherData == null) continue;

            if (myData.itemName == otherData.itemName)
            {
                int maxStack = 50;
                int totalAmount = myData.amount + otherData.amount;

                if (totalAmount <= maxStack)
                {
                    otherData.amount = totalAmount;
                    UpdateText(otherData);
                    Destroy(gameObject);
                    return;
                }

                int space = maxStack - otherData.amount;

                if (space <= 0)
                {
                    ReturnToOriginalParent();
                    return;
                }

                otherData.amount = maxStack;
                myData.amount -= space;

                UpdateText(otherData);
                UpdateText(myData);

                ReturnToOriginalParent();
                return;
            }

            transform.SetParent(result.gameObject.transform);
            transform.localPosition = Vector3.zero;

            otherItem.SetParent(originalParent);
            otherItem.localPosition = Vector3.zero;

            return;
        }

        ReturnToOriginalParent();
    }

    void UpdateText(ItemData data)
    {
        if (data.amountText != null)
        {
            data.amountText.text = "x" + data.amount;
            data.amountText.gameObject.SetActive(data.amount > 1);
        }
    }

    void ReturnToOriginalParent()
    {
        if (originalParent == null) return;

        transform.SetParent(originalParent);
        transform.localPosition = Vector3.zero;
    }
}

public class InventorySlot : MonoBehaviour { }

public class ItemData : MonoBehaviour
{
    public GameObject prefab3D;
    public string itemName;
    public int amount = 1;
    public Text amountText;
    public float sellPrice = -1;
}

public class InventorySystem : MonoBehaviour
{
    [Header("Настройки слотов")]
    public int hotbarSize = 9;
    public int backpackSize = 25;
    public int maxStackSize = 50;

    [Header("UI Ссылки")]
    public GameObject inventoryPanel;
    public Transform hotbarGrid;
    public Transform backpackGrid;
    public Transform handPosition;
    public Transform statsPanel;

    [Header("Система ножа")]
    public Transform visualPivot;

    private AmmoUI_Shotgun ammoShotgunUI;

    [Header("Настройки выживания")]
    public float maxHealth = 100f;
    public float maxHunger = 100f;
    public float maxThirst = 100f;
    public float maxArmor = 100f;

    [Header("Скорость голода/жажды")]
    public float statDecreaseInterval = 5f;
    public float statDecreaseAmount = 1f;

    [Header("Регенерация здоровья")]
    public float regenInterval = 5f;
    public float regenAmount = 5f;

    private float regenTimer;
    public bool CanSprint { get; private set; } = true;

    private float currentHealth;
    private float currentHunger;
    private float currentThirst;
    private float currentArmor;
    private float statTimer;

    private Image healthBarFill;
    private Image hungerBarFill;
    private Image thirstBarFill;
    private Image armorBarFill;

    private Text healthText;
    private Text hungerText;
    private Text thirstText;
    private Text armorText;

    private bool isInventoryOpen;
    private int selectedSlotIndex = -1;

    private GameObject handItem;
    public string currentItemInHandName = "";

    private MeleeWeapon currentWeapon;
    private KarambitAnimation currentKarambit;

    private LMGShoot currentLMG;
    private ShotgunShoot currentShotgun;

    private Color normalColor =
        new Color(0.2f, 0.2f, 0.2f, 0.8f);

    private Color selectedColor = Color.white;

    private AudioSource audioSource;

    public bool IsFirearmInHand
    {
        get
        {
            if (isInventoryOpen ||
                selectedSlotIndex < 0 ||
                handItem == null ||
                !handItem.activeInHierarchy)
                return false;

            bool hasLMG =
                currentLMG != null &&
                currentLMG.gameObject.activeInHierarchy &&
                currentLMG.transform.IsChildOf(handItem.transform);

            bool hasShotgun =
                currentShotgun != null &&
                currentShotgun.gameObject.activeInHierarchy &&
                currentShotgun.transform.IsChildOf(handItem.transform);

            return hasLMG || hasShotgun;
        }
    }

    public bool IsLMGInHand(LMGShoot weapon)
    {
        return IsFirearmInHand &&
               weapon != null &&
               currentLMG == weapon &&
               weapon.transform.IsChildOf(handItem.transform);
    }

    public bool IsShotgunInHand(ShotgunShoot weapon)
    {
        return IsFirearmInHand &&
               weapon != null &&
               currentShotgun == weapon &&
               weapon.transform.IsChildOf(handItem.transform);
    }

    public bool IsWeaponInHand(GameObject weapon)
    {
        if (!IsFirearmInHand ||
            weapon == null ||
            !weapon.activeInHierarchy)
            return false;

        if (currentLMG != null && weapon == currentLMG.gameObject)
            return IsLMGInHand(currentLMG);

        if (currentShotgun != null && weapon == currentShotgun.gameObject)
            return IsShotgunInHand(currentShotgun);

        return weapon == handItem ||
               weapon.transform.IsChildOf(handItem.transform);
    }

    void Start()
    {
        if (inventoryPanel != null)
            inventoryPanel.SetActive(false);

        CreateSlots(hotbarGrid, hotbarSize, "HotbarSlot");
        CreateSlots(backpackGrid, backpackSize, "BackpackSlot");

        currentHealth = maxHealth;
        currentHunger = maxHunger;
        currentThirst = maxThirst;
        currentArmor = 0f;

        CreateHUD();

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.spatialBlend = 0f;
        audioSource.playOnAwake = false;

        ammoShotgunUI = FindAnyObjectByType<AmmoUI_Shotgun>();
    }

    void Update()
    {
        UpdateSurvivalStats();
        UpdateHUD();

        if (Input.GetKeyDown(KeyCode.Tab))
        {
            isInventoryOpen = !isInventoryOpen;

            if (inventoryPanel != null)
                inventoryPanel.SetActive(isInventoryOpen);

            Cursor.lockState = isInventoryOpen
                ? CursorLockMode.None
                : CursorLockMode.Locked;

            Cursor.visible = isInventoryOpen;

            SetHeldWeaponScriptsEnabled(!isInventoryOpen);
        }

        for (int i = 0; i < hotbarSize && i < 9; i++)
        {
            KeyCode key = (KeyCode)((int)KeyCode.Alpha1 + i);

            if (Input.GetKeyDown(key))
                SelectSlot(i);
        }

        if (!isInventoryOpen &&
            selectedSlotIndex != -1 &&
            Input.GetMouseButtonDown(0))
        {
            if (currentWeapon != null)
            {
                currentWeapon.Swing();
            }
            else if (currentKarambit != null)
            {
                currentKarambit.Swing();
            }
            else
            {
                UseItem();
            }
        }

        CheckSelectedSlot();
    }

    void SetHeldWeaponScriptsEnabled(bool state)
    {
        if (handItem == null)
            state = false;

        if (currentLMG != null)
            currentLMG.enabled = state;

        if (currentShotgun != null)
            currentShotgun.enabled = state;
    }

    void UpdateSurvivalStats()
    {
        statTimer -= Time.deltaTime;

        if (statTimer <= 0f)
        {
            if (currentHunger > 0)
                currentHunger -= statDecreaseAmount;

            if (currentThirst > 0)
                currentThirst -= statDecreaseAmount;

            currentHunger = Mathf.Max(0, currentHunger);
            currentThirst = Mathf.Max(0, currentThirst);

            statTimer = statDecreaseInterval;
        }

        CanSprint = currentThirst > 0;

        if (currentHunger > 0 &&
            currentThirst > 0 &&
            currentHealth < maxHealth)
        {
            regenTimer += Time.deltaTime;

            if (regenTimer >= regenInterval)
            {
                regenTimer = 0f;

                currentHealth = Mathf.Min(
                    currentHealth + regenAmount,
                    maxHealth
                );
            }
        }
        else
        {
            regenTimer = 0f;
        }
    }

    void UseItem()
    {
        if (selectedSlotIndex == -1 || hotbarGrid == null)
            return;

        if (selectedSlotIndex >= hotbarGrid.childCount)
            return;

        Transform slot = hotbarGrid.GetChild(selectedSlotIndex);

        if (slot.childCount == 0)
            return;

        GameObject itemObj = slot.GetChild(0).gameObject;

        if (!itemObj.activeSelf)
            return;

        ItemData data = itemObj.GetComponent<ItemData>();

        if (data == null)
            return;

        GameObject prefab = data.prefab3D;

        if (prefab == null)
        {
            Debug.LogWarning(
                "У предмета '" + data.itemName +
                "' не назначен Prefab 3D!"
            );
            return;
        }

        AmmoBox ammoBox =
            prefab.GetComponentInChildren<AmmoBox>(true);

        if (ammoBox != null)
        {
            GameObject tempBox = Instantiate(prefab);

            AmmoBox tempScript =
                tempBox.GetComponentInChildren<AmmoBox>(true);

            if (tempScript != null)
            {
                if (ammoBox.openSound != null && audioSource != null)
                {
                    audioSource.PlayOneShot(
                        ammoBox.openSound,
                        ammoBox.volume
                    );
                }

                tempScript.TryOpenBox(gameObject);

                Destroy(tempBox);
                ConsumeItem(data, itemObj);
            }
            else
            {
                Destroy(tempBox);
            }

            return;
        }

        ItemUsage usage =
            prefab.GetComponentInChildren<ItemUsage>(true);

        if (usage == null)
        {
            Debug.LogWarning(
                "На префабе '" + prefab.name +
                "' не найден ItemUsage!"
            );
            return;
        }

        if (usage.useSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(
                usage.useSound,
                usage.soundVolume
            );
        }

        currentHealth += usage.restoreHealth;
        currentHunger += usage.restoreHunger;
        currentThirst += usage.restoreThirst;
        currentArmor += usage.restoreArmor;

        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);
        currentHunger = Mathf.Clamp(currentHunger, 0, maxHunger);
        currentThirst = Mathf.Clamp(currentThirst, 0, maxThirst);
        currentArmor = Mathf.Clamp(currentArmor, 0, maxArmor);

        if (usage.speedMultiplier > 1f)
        {
            PlayerMovement playerScript =
                GetComponent<PlayerMovement>();

            if (playerScript != null)
            {
                playerScript.ApplySpeedBoost(
                    usage.speedMultiplier,
                    usage.effectDuration
                );
            }
        }

        UpdateHUD();
        ConsumeItem(data, itemObj);
    }

    void ConsumeItem(ItemData data, GameObject itemObj)
    {
        if (data == null || itemObj == null)
            return;

        bool wasSelected =
            selectedSlotIndex >= 0 &&
            hotbarGrid != null &&
            selectedSlotIndex < hotbarGrid.childCount &&
            itemObj.transform.parent == hotbarGrid.GetChild(selectedSlotIndex);

        data.amount--;

        if (data.amount <= 0)
        {
            Destroy(itemObj);

            if (wasSelected)
            {
                selectedSlotIndex = -1;
                currentItemInHandName = "";

                ClearHandItem();
                UpdateSlotColors();
            }
        }
        else
        {
            UpdateAmountText(data);
        }
    }

    void CheckSelectedSlot()
    {
        if (selectedSlotIndex == -1)
            return;

        if (hotbarGrid == null ||
            selectedSlotIndex >= hotbarGrid.childCount)
        {
            selectedSlotIndex = -1;
            currentItemInHandName = "";

            ClearHandItem();
            UpdateSlotColors();

            return;
        }

        Transform slot = hotbarGrid.GetChild(selectedSlotIndex);

        if (slot.childCount == 0)
        {
            selectedSlotIndex = -1;
            currentItemInHandName = "";

            ClearHandItem();
            UpdateSlotColors();

            return;
        }

        GameObject item = slot.GetChild(0).gameObject;

        if (!item.activeSelf)
        {
            selectedSlotIndex = -1;
            currentItemInHandName = "";

            ClearHandItem();
            UpdateSlotColors();

            return;
        }

        CheckHandItemUpdate();
    }

    void CreateHUD()
    {
        if (statsPanel == null)
            return;

        foreach (Transform child in statsPanel)
            Destroy(child.gameObject);

        healthBarFill = CreateStatBar(
            statsPanel,
            "Health",
            new Color(0.5f, 0.1f, 0.1f),
            new Vector2(0, 0),
            out healthText
        );

        hungerBarFill = CreateStatBar(
            statsPanel,
            "Hunger",
            new Color(0.6f, 0.35f, 0.05f),
            new Vector2(120, 0),
            out hungerText
        );

        thirstBarFill = CreateStatBar(
            statsPanel,
            "Thirst",
            new Color(0.15f, 0.3f, 0.5f),
            new Vector2(240, 0),
            out thirstText
        );

        armorBarFill = CreateStatBar(
            statsPanel,
            "Armor",
            new Color(0.35f, 0.35f, 0.35f),
            new Vector2(360, 0),
            out armorText
        );
    }

    Image CreateStatBar(
        Transform parent,
        string name,
        Color barColor,
        Vector2 position,
        out Text percentageText)
    {
        GameObject container = new GameObject(name + "_Container");

        container.transform.SetParent(parent, false);

        RectTransform containerRect =
            container.AddComponent<RectTransform>();

        containerRect.anchoredPosition = position;
        containerRect.sizeDelta = new Vector2(110, 20);
        containerRect.anchorMin = new Vector2(0, 0);
        containerRect.anchorMax = new Vector2(0, 0);
        containerRect.pivot = new Vector2(0, 0);

        Image containerBg = container.AddComponent<Image>();
        containerBg.color = Color.black;

        GameObject bg = new GameObject("Background");

        bg.transform.SetParent(container.transform, false);

        Image bgImg = bg.AddComponent<Image>();
        bgImg.color = new Color(0.15f, 0.15f, 0.15f, 0.9f);

        RectTransform bgRect = bg.GetComponent<RectTransform>();

        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = new Vector2(-2, -2);

        GameObject fill = new GameObject("Fill");

        fill.transform.SetParent(bg.transform, false);

        Image fillImg = fill.AddComponent<Image>();

        fillImg.color = barColor;
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
        fillImg.fillAmount = 1f;

        RectTransform fillRect = fill.GetComponent<RectTransform>();

        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.sizeDelta = Vector2.zero;

        GameObject textObj = new GameObject("PercentageText");

        textObj.transform.SetParent(container.transform, false);

        Text txt = textObj.AddComponent<Text>();

        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.fontSize = 12;
        txt.color = Color.white;
        txt.alignment = TextAnchor.MiddleLeft;

        RectTransform txtRect = txt.GetComponent<RectTransform>();

        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.anchoredPosition = new Vector2(5, 0);
        txtRect.sizeDelta = Vector2.zero;

        percentageText = txt;

        return fillImg;
    }

    void UpdateHUD()
    {
        if (healthBarFill != null)
        {
            healthBarFill.fillAmount =
                maxHealth > 0 ? currentHealth / maxHealth : 0;

            healthText.text =
                "HP " + Mathf.RoundToInt(
                    (maxHealth > 0 ? currentHealth / maxHealth : 0) * 100
                ) + "%";
        }

        if (hungerBarFill != null)
        {
            hungerBarFill.fillAmount =
                maxHunger > 0 ? currentHunger / maxHunger : 0;

            hungerText.text =
                "Food " + Mathf.RoundToInt(
                    (maxHunger > 0 ? currentHunger / maxHunger : 0) * 100
                ) + "%";
        }

        if (thirstBarFill != null)
        {
            thirstBarFill.fillAmount =
                maxThirst > 0 ? currentThirst / maxThirst : 0;

            thirstText.text =
                "Water " + Mathf.RoundToInt(
                    (maxThirst > 0 ? currentThirst / maxThirst : 0) * 100
                ) + "%";
        }

        if (armorBarFill != null)
        {
            armorBarFill.fillAmount =
                maxArmor > 0 ? currentArmor / maxArmor : 0;

            armorText.text =
                "Armor " + Mathf.RoundToInt(
                    (maxArmor > 0 ? currentArmor / maxArmor : 0) * 100
                ) + "%";
        }
    }

    void CreateSlots(Transform parent, int count, string prefix)
    {
        if (parent == null || parent.childCount > 0)
            return;

        for (int i = 0; i < count; i++)
        {
            GameObject newSlot = new GameObject(prefix + "_" + i);

            newSlot.transform.SetParent(parent, false);

            Image slotImg = newSlot.AddComponent<Image>();
            slotImg.color = normalColor;

            newSlot.AddComponent<InventorySlot>();

            RectTransform rt = newSlot.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(60, 60);
        }
    }

    void CheckHandItemUpdate()
    {
        if (hotbarGrid == null ||
            selectedSlotIndex >= hotbarGrid.childCount)
            return;

        Transform slot = hotbarGrid.GetChild(selectedSlotIndex);

        string newItemName = "";

        if (slot.childCount > 0)
        {
            ItemData data =
                slot.GetChild(0).GetComponent<ItemData>();

            if (data != null)
                newItemName = data.itemName;
        }

        if (newItemName != currentItemInHandName)
        {
            currentItemInHandName = newItemName;

            ClearHandItem();

            if (slot.childCount > 0)
            {
                ItemData data =
                    slot.GetChild(0).GetComponent<ItemData>();

                if (data != null && data.prefab3D != null)
                    TakeItemInHand(data.prefab3D);
                else
                    TakeItemInHand(null);
            }
        }
    }

    void SelectSlot(int index)
    {
        if (hotbarGrid == null ||
            index < 0 ||
            index >= hotbarGrid.childCount)
            return;

        if (selectedSlotIndex == index)
        {
            selectedSlotIndex = -1;
            currentItemInHandName = "";

            ClearHandItem();
            UpdateSlotColors();

            return;
        }

        Transform slot = hotbarGrid.GetChild(index);

        if (slot.childCount == 0)
            return;

        selectedSlotIndex = index;

        UpdateSlotColors();

        ItemData data =
            slot.GetChild(0).GetComponent<ItemData>();

        currentItemInHandName =
            data != null ? data.itemName : "";

        if (data != null && data.prefab3D != null)
            TakeItemInHand(data.prefab3D);
        else
            TakeItemInHand(null);
    }

    void UpdateSlotColors()
    {
        if (hotbarGrid == null)
            return;

        for (int i = 0; i < hotbarGrid.childCount; i++)
        {
            Image img =
                hotbarGrid.GetChild(i).GetComponent<Image>();

            if (img != null)
            {
                img.color =
                    i == selectedSlotIndex ? selectedColor : normalColor;
            }
        }
    }

    void TakeItemInHand(GameObject prefab3D)
    {
        ClearHandItem();

        if (handPosition == null)
        {
            Debug.LogWarning(
                "InventorySystem: не назначен Hand Position!"
            );
            return;
        }

        if (prefab3D == null)
        {
            handItem = null;
            currentWeapon = null;
            currentKarambit = null;
            currentLMG = null;
            currentShotgun = null;
            return;
        }

        // Определяем обычный нож по компоненту MeleeWeapon.
        bool isBaseKnife =
            prefab3D.GetComponentInChildren<MeleeWeapon>(true) != null;

        // Подменяем обычный нож выбранным скином.
        GameObject actualPrefab = prefab3D;

        if (isBaseKnife &&
            SkinCaseMenu.SelectedSkinIndex >= 0 &&
            SkinCaseMenu.SelectedSkinPrefab != null)
        {
            actualPrefab = SkinCaseMenu.SelectedSkinPrefab;

            Debug.Log(
                "InventorySystem: экипирован керамбит " +
                SkinCaseMenu.SelectedSkinName
            );
        }

        handItem = Instantiate(actualPrefab, handPosition);

        handItem.SetActive(true);
        handItem.tag = "Untagged";

        Collider[] colliders =
            handItem.GetComponentsInChildren<Collider>(true);

        foreach (Collider col in colliders)
            Destroy(col);

        LootItem loot = handItem.GetComponent<LootItem>();

        if (loot != null)
            Destroy(loot);

        AmmoBox ammo = handItem.GetComponent<AmmoBox>();

        if (ammo != null)
            Destroy(ammo);

        ItemUsage usage = handItem.GetComponent<ItemUsage>();

        if (usage != null)
            Destroy(usage);

        currentWeapon =
            handItem.GetComponentInChildren<MeleeWeapon>(true);

        currentKarambit =
            handItem.GetComponentInChildren<KarambitAnimation>(true);

        currentLMG =
            handItem.GetComponentInChildren<LMGShoot>(true);

        currentShotgun =
            handItem.GetComponentInChildren<ShotgunShoot>(true);

        bool isKnife =
            currentWeapon != null || currentKarambit != null;

        // Переносим нож в VisualPivot.
        if (isKnife)
        {
            if (visualPivot != null)
            {
                handItem.transform.SetParent(visualPivot, false);
            }
            else
            {
                Debug.LogWarning(
                    "InventorySystem: Visual Pivot не назначен!"
                );
            }
        }

        // Обычному оружию оставляем прежнее поведение.
        // Керамбиту сохраняем исходный Rotation из prefab.
        handItem.transform.localPosition = Vector3.zero;

        if (currentKarambit == null)
        {
            handItem.transform.localRotation = Quaternion.identity;
        }

        bool weaponShouldBeEnabled = !isInventoryOpen;

        if (currentLMG != null)
            currentLMG.enabled = weaponShouldBeEnabled;

        if (currentShotgun != null)
            currentShotgun.enabled = weaponShouldBeEnabled;

        foreach (Transform child in handItem.transform)
            child.gameObject.SetActive(true);

        // Запускаем анимацию.
        if (currentWeapon != null)
            currentWeapon.OnEquip();

        if (currentKarambit != null)
            currentKarambit.OnEquip();

        if (ammoShotgunUI != null &&
            prefab3D.name.Contains("Дробовик"))
        {
            ammoShotgunUI.ShowUI();
        }
    }

    void ClearHandItem()
    {
        if (currentLMG != null)
            currentLMG.enabled = false;

        if (currentShotgun != null)
            currentShotgun.enabled = false;

        if (handItem != null)
        {
            if (currentWeapon != null)
                currentWeapon.OnUnequip();

            if (currentKarambit != null)
                currentKarambit.OnUnequip();

            Destroy(handItem);
        }

        handItem = null;

        currentWeapon = null;
        currentKarambit = null;

        currentLMG = null;
        currentShotgun = null;

        if (ammoShotgunUI != null)
            ammoShotgunUI.HideUI();
    }

    // Вызывается SkinCaseMenu после выбора скина.
    public void RefreshHeldKnifeSkin()
    {
        if (selectedSlotIndex < 0 ||
            hotbarGrid == null ||
            selectedSlotIndex >= hotbarGrid.childCount)
            return;

        Transform slot = hotbarGrid.GetChild(selectedSlotIndex);

        if (slot.childCount == 0)
            return;

        ItemData data =
            slot.GetChild(0).GetComponent<ItemData>();

        if (data == null || data.prefab3D == null)
            return;

        // Обновляем только обычный нож.
        if (data.prefab3D.GetComponentInChildren<MeleeWeapon>(true) == null)
            return;

        TakeItemInHand(data.prefab3D);
    }

    public bool AddItem(
        string itemName,
        Sprite icon = null,
        GameObject prefab3D = null)
    {
        Transform targetSlot =
            FindStackableSlot(hotbarGrid, itemName);

        if (targetSlot == null)
            targetSlot = FindStackableSlot(backpackGrid, itemName);

        if (targetSlot == null)
            targetSlot = FindEmptySlot(hotbarGrid);

        if (targetSlot == null)
            targetSlot = FindEmptySlot(backpackGrid);

        if (targetSlot == null)
            return false;

        if (targetSlot.childCount > 0)
        {
            ItemData existing =
                targetSlot.GetChild(0).GetComponent<ItemData>();

            if (existing != null &&
                existing.itemName == itemName &&
                existing.amount < maxStackSize &&
                targetSlot.GetChild(0).gameObject.activeSelf)
            {
                existing.amount++;

                if (existing.prefab3D == null)
                    existing.prefab3D = prefab3D;

                UpdateAmountText(existing);

                return true;
            }
        }

        CreateItemObject(itemName, icon, prefab3D, targetSlot);

        return true;
    }

    Transform FindStackableSlot(Transform grid, string itemName)
    {
        if (grid == null)
            return null;

        foreach (Transform slot in grid)
        {
            if (slot.childCount == 0)
                continue;

            ItemData data =
                slot.GetChild(0).GetComponent<ItemData>();

            if (data != null &&
                data.itemName == itemName &&
                data.amount < maxStackSize &&
                slot.GetChild(0).gameObject.activeSelf)
            {
                return slot;
            }
        }

        return null;
    }

    Transform FindEmptySlot(Transform grid)
    {
        if (grid == null)
            return null;

        foreach (Transform slot in grid)
        {
            if (slot.childCount == 0)
                return slot;
        }

        return null;
    }

    void UpdateAmountText(ItemData data)
    {
        if (data.amountText != null)
        {
            data.amountText.text = "x" + data.amount;
            data.amountText.gameObject.SetActive(data.amount > 1);
        }
    }

    void CreateItemObject(
        string name,
        Sprite icon,
        GameObject prefab3D,
        Transform slot)
    {
        GameObject itemObj = new GameObject(name + "_Item");

        itemObj.transform.SetParent(slot, false);

        Image img = itemObj.AddComponent<Image>();

        if (icon != null)
        {
            img.sprite = icon;
            img.color = Color.white;
        }
        else
        {
            img.color = new Color(0, 1, 0, 0.5f);
        }

        RectTransform rt = itemObj.GetComponent<RectTransform>();

        rt.sizeDelta = new Vector2(50, 50);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;

        img.preserveAspect = true;

        GameObject textObj = new GameObject("AmountText");

        textObj.transform.SetParent(itemObj.transform, false);

        Text amountText = textObj.AddComponent<Text>();

        amountText.font =
            Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        amountText.fontSize = 20;
        amountText.color = Color.black;
        amountText.alignment = TextAnchor.LowerRight;

        RectTransform textRect =
            amountText.GetComponent<RectTransform>();

        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.sizeDelta = new Vector2(-5, -5);

        ItemData data = itemObj.AddComponent<ItemData>();

        data.prefab3D = prefab3D;
        data.itemName = name;
        data.amount = 1;
        data.amountText = amountText;

        UpdateAmountText(data);

        itemObj.AddComponent<DraggableItem>();
    }

    public List<Transform> GetAllSlots()
    {
        List<Transform> allSlots = new List<Transform>();

        AddGridSlots(hotbarGrid, allSlots);
        AddGridSlots(backpackGrid, allSlots);

        return allSlots;
    }

    void AddGridSlots(Transform grid, List<Transform> list)
    {
        if (grid == null)
            return;

        foreach (Transform slot in grid)
        {
            if (slot.childCount > 0 &&
                slot.GetChild(0).gameObject.activeSelf)
            {
                list.Add(slot);
            }
        }
    }

    public bool RemoveItem(string itemName, int amount)
    {
        if (amount <= 0)
            return true;

        int removed = 0;

        List<Transform> allSlots = GetAllSlots();

        foreach (Transform slot in allSlots)
        {
            if (slot.childCount == 0)
                continue;

            ItemData data =
                slot.GetChild(0).GetComponent<ItemData>();

            if (data == null || data.itemName != itemName)
                continue;

            int toRemove = Mathf.Min(
                data.amount,
                amount - removed
            );

            data.amount -= toRemove;
            removed += toRemove;

            if (data.amount <= 0)
            {
                if (slot.parent == hotbarGrid &&
                    slot.GetSiblingIndex() == selectedSlotIndex)
                {
                    selectedSlotIndex = -1;
                    currentItemInHandName = "";

                    ClearHandItem();
                    UpdateSlotColors();
                }

                Destroy(slot.GetChild(0).gameObject);
            }
            else
            {
                UpdateAmountText(data);
            }

            if (removed >= amount)
                break;
        }

        return removed >= amount;
    }

    public int GetItemCount(string itemName)
    {
        int count = 0;

        List<Transform> allSlots = GetAllSlots();

        foreach (Transform slot in allSlots)
        {
            if (slot.childCount == 0)
                continue;

            ItemData data =
                slot.GetChild(0).GetComponent<ItemData>();

            if (data != null && data.itemName == itemName)
                count += data.amount;
        }

        return count;
    }

    public float GetHealth()
    {
        return currentHealth;
    }

    public void SetHealth(float value)
    {
        currentHealth = Mathf.Clamp(value, 0, maxHealth);
        UpdateHUD();
    }

    public float GetArmor()
    {
        return currentArmor;
    }

    public void RemoveArmor(float amount)
    {
        currentArmor = Mathf.Max(0, currentArmor - amount);
        UpdateHUD();
    }
}
