
using UnityEngine;
using UnityEngine.UI;

public class InsideButton : MonoBehaviour
{
    [Header("Ссылка на дверь")]
    public StorageDoor storageDoor;

    [Header("Настройки")]
    public float interactDistance = 3f;

    [Header("Кулдаун кнопки E")]
    public float buttonCooldown = 1f;

    private float nextPressTime = 0f;

    private Transform playerTransform;
    private Camera mainCamera;
    private GameObject buttonUI;

    private Renderer[] plateRenderers;
    private Collider[] plateColliders;

    private bool plateVisible;
    private bool plateVisibilityInitialized = false;

    private void Start()
    {
        GameObject player =
            GameObject.FindGameObjectWithTag("Player");

        if (player != null)
            playerTransform = player.transform;
        else
            Debug.LogWarning(
                "InsideButton: объект с тегом Player не найден!"
            );

        mainCamera = Camera.main;

        plateRenderers =
            GetComponentsInChildren<Renderer>(true);

        plateColliders =
            GetComponentsInChildren<Collider>(true);

        UpdatePlateVisibility();

        CreateButtonUI();
    }

    private void Update()
    {
        if (storageDoor == null)
        {
            HideButton();
            return;
        }

        UpdatePlateVisibility();

        if (buttonUI == null ||
            playerTransform == null ||
            mainCamera == null)
        {
            HideButton();
            return;
        }

        if (!storageDoor.isOwned ||
            !storageDoor.isPlayerInsideRoom)
        {
            HideButton();
            return;
        }

        float distance = Vector3.Distance(
            transform.position,
            playerTransform.position
        );

        if (distance > interactDistance)
        {
            HideButton();
            return;
        }

        Vector3 worldPosition =
            transform.position + Vector3.up * 0.5f;

        Vector3 screenPosition =
            mainCamera.WorldToScreenPoint(worldPosition);

        if (screenPosition.z <= 0f)
        {
            HideButton();
            return;
        }

        buttonUI.transform.position = screenPosition;

        if (!buttonUI.activeSelf)
            buttonUI.SetActive(true);

        // КУЛДАУН НАЖАТИЯ E — 1 СЕКУНДА
        if (Input.GetKeyDown(KeyCode.E))
        {
            if (Time.time >= nextPressTime)
            {
                nextPressTime = Time.time + buttonCooldown;

                storageDoor.ToggleDoorFromInside();
            }
        }
    }

    // =====================================
    // ВИДИМОСТЬ ПЛИТЫ
    // =====================================

    private void UpdatePlateVisibility()
    {
        if (storageDoor == null)
            return;

        bool shouldBeVisible = storageDoor.isOwned;

        if (plateVisibilityInitialized &&
            plateVisible == shouldBeVisible)
        {
            return;
        }

        plateVisibilityInitialized = true;
        plateVisible = shouldBeVisible;

        foreach (Renderer item in plateRenderers)
        {
            if (item != null)
                item.enabled = shouldBeVisible;
        }

        foreach (Collider item in plateColliders)
        {
            if (item != null)
                item.enabled = shouldBeVisible;
        }

        if (!shouldBeVisible)
            HideButton();
    }

    // =====================================
    // СОЗДАНИЕ ЗНАЧКА E
    // =====================================

    private void CreateButtonUI()
    {
        Canvas mainCanvas = FindFirstObjectByType<Canvas>();

        if (mainCanvas == null)
        {
            Debug.LogError("InsideButton: Canvas не найден!");
            return;
        }

        buttonUI = new GameObject("InsideButton_UI");
        buttonUI.transform.SetParent(mainCanvas.transform, false);

        RectTransform rect = buttonUI.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(80, 80);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);

        GameObject bg = new GameObject("Background");
        bg.transform.SetParent(buttonUI.transform, false);

        Image circleImage = bg.AddComponent<Image>();
        circleImage.sprite = CreateCircleSprite(128);
        circleImage.color = new Color(0f, 0f, 0f, 0.8f);

        RectTransform bgRect = bg.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;

        GameObject textObj = new GameObject("Text_E");
        textObj.transform.SetParent(buttonUI.transform, false);

        Text eText = textObj.AddComponent<Text>();
        eText.text = "E";
        eText.font = Resources.GetBuiltinResource<Font>(
            "LegacyRuntime.ttf"
        );
        eText.fontSize = 40;
        eText.fontStyle = FontStyle.Bold;
        eText.alignment = TextAnchor.MiddleCenter;
        eText.color = Color.white;

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.sizeDelta = Vector2.zero;

        buttonUI.SetActive(false);
    }

    private Sprite CreateCircleSprite(int size)
    {
        Texture2D texture = new Texture2D(
            size,
            size,
            TextureFormat.RGBA32,
            false
        );

        Vector2 center = new Vector2(size / 2f, size / 2f);
        float radius = size / 2f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(
                    new Vector2(x, y),
                    center
                );

                texture.SetPixel(
                    x,
                    y,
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

    private void HideButton()
    {
        if (buttonUI != null && buttonUI.activeSelf)
            buttonUI.SetActive(false);
    }

    private void OnDestroy()
    {
        if (buttonUI != null)
            Destroy(buttonUI);
    }
}
