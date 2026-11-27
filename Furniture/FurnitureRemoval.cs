using UnityEngine;

public class FurnitureRemoval : MonoBehaviour
{
    [Header("Build Zone")]
    [SerializeField] private BoxCollider buildZone;

    [Header("Камера")]
    [SerializeField] private Camera playerCamera;

    [Header("Деньги")]
    [SerializeField] private MoneyManager moneyManager;

    [Header("Управление")]
    [SerializeField] private KeyCode removalKey = KeyCode.X;
    [SerializeField] private KeyCode cancelKey = KeyCode.Escape;

    [Header("Подсветка")]
    [SerializeField] private Color highlightColor =
        new Color(1f, 0.15f, 0.15f, 1f);

    [Header("Raycast")]
    [SerializeField] private float rayDistance = 100f;

    [Header("Звук удаления")]
    [SerializeField] private AudioClip removalSound;

    [SerializeField] private float soundVolume = 1f;

    private AudioSource audioSource;

    private bool playerInside;
    private bool removalMode;

    private FurniturePlacedInfo hoveredFurniture;

    private Renderer[] hoveredRenderers;

    private Material[][] originalMaterials;
    private Material[][] highlightMaterials;

    // =========================================================
    // INITIALIZATION
    // =========================================================

    private void Awake()
    {
        if (buildZone == null)
            buildZone = GetComponent<BoxCollider>();

        if (playerCamera == null)
            playerCamera = Camera.main;

        if (moneyManager == null)
            moneyManager = FindAnyObjectByType<MoneyManager>();

        // Создаём AudioSource, если его нет
        audioSource = GetComponent<AudioSource>();

        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
    }

    // =========================================================
    // PLAYER ENTER / EXIT
    // =========================================================

    private void OnTriggerEnter(Collider other)
    {
        if (!IsPlayer(other))
            return;

        playerInside = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (!IsPlayer(other))
            return;

        playerInside = false;

        ExitRemovalMode();
    }

    private bool IsPlayer(Collider other)
    {
        return other.CompareTag("Player") ||
               other.transform.root.CompareTag("Player");
    }

    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        if (!playerInside)
            return;

        // X - включить / выключить режим удаления
        if (Input.GetKeyDown(removalKey))
        {
            if (removalMode)
                ExitRemovalMode();
            else
                EnterRemovalMode();
        }

        if (!removalMode)
            return;

        // ESC - выйти
        if (Input.GetKeyDown(cancelKey))
        {
            ExitRemovalMode();
            return;
        }

        UpdateHoveredFurniture();

        // ЛКМ - удалить
        if (Input.GetMouseButtonDown(0))
        {
            RemoveHoveredFurniture();
        }
    }

    // =========================================================
    // ENTER REMOVAL MODE
    // =========================================================

    private void EnterRemovalMode()
    {
        removalMode = true;

        Debug.Log("Режим удаления мебели включён.");
    }

    // =========================================================
    // EXIT REMOVAL MODE
    // =========================================================

    private void ExitRemovalMode()
    {
        removalMode = false;

        ClearHighlight();

        Debug.Log("Режим удаления мебели выключён.");
    }

    // =========================================================
    // FIND FURNITURE UNDER MOUSE
    // =========================================================

    private void UpdateHoveredFurniture()
    {
        FurniturePlacedInfo foundFurniture = null;

        if (playerCamera == null)
            return;

        Ray ray = playerCamera.ScreenPointToRay(
            Input.mousePosition
        );

        if (Physics.Raycast(
            ray,
            out RaycastHit hit,
            rayDistance,
            ~0,
            QueryTriggerInteraction.Ignore))
        {
            foundFurniture =
                hit.collider.GetComponentInParent<FurniturePlacedInfo>();

            if (foundFurniture != null)
            {
                if (!IsInsideBuildZone(foundFurniture.transform))
                {
                    foundFurniture = null;
                }
            }
        }

        if (foundFurniture != hoveredFurniture)
        {
            ClearHighlight();

            if (foundFurniture != null)
            {
                SetHighlight(foundFurniture);
            }
        }
    }

    // =========================================================
    // CHECK BUILD ZONE
    // =========================================================

    private bool IsInsideBuildZone(Transform target)
    {
        if (buildZone == null || target == null)
            return false;

        Vector3 localPosition =
            buildZone.transform.InverseTransformPoint(
                target.position
            );

        Vector3 center = buildZone.center;

        Vector3 halfSize = buildZone.size * 0.5f;

        localPosition -= center;

        return
            Mathf.Abs(localPosition.x) <= halfSize.x &&
            Mathf.Abs(localPosition.y) <= halfSize.y &&
            Mathf.Abs(localPosition.z) <= halfSize.z;
    }

    // =========================================================
    // RED HIGHLIGHT
    // =========================================================

    private void SetHighlight(FurniturePlacedInfo furniture)
    {
        hoveredFurniture = furniture;

        hoveredRenderers =
            furniture.GetComponentsInChildren<Renderer>();

        originalMaterials =
            new Material[hoveredRenderers.Length][];

        highlightMaterials =
            new Material[hoveredRenderers.Length][];

        for (int i = 0; i < hoveredRenderers.Length; i++)
        {
            originalMaterials[i] =
                hoveredRenderers[i].materials;

            highlightMaterials[i] =
                new Material[originalMaterials[i].Length];

            for (int j = 0; j < originalMaterials[i].Length; j++)
            {
                Material mat =
                    new Material(originalMaterials[i][j]);

                MakeHighlightMaterial(mat);

                highlightMaterials[i][j] = mat;
            }

            hoveredRenderers[i].materials =
                highlightMaterials[i];
        }
    }

    // =========================================================
    // MAKE RED MATERIAL
    // =========================================================

    private void MakeHighlightMaterial(Material mat)
    {
        if (mat == null)
            return;

        if (mat.HasProperty("_BaseColor"))
        {
            mat.SetColor("_BaseColor", highlightColor);
        }

        if (mat.HasProperty("_Color"))
        {
            mat.SetColor("_Color", highlightColor);
        }

        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");

            mat.SetColor(
                "_EmissionColor",
                highlightColor * 0.5f
            );
        }
    }

    // =========================================================
    // REMOVE HIGHLIGHT
    // =========================================================

    private void ClearHighlight()
    {
        if (hoveredRenderers != null &&
            originalMaterials != null)
        {
            for (int i = 0; i < hoveredRenderers.Length; i++)
            {
                if (hoveredRenderers[i] == null)
                    continue;

                hoveredRenderers[i].materials =
                    originalMaterials[i];
            }
        }

        DestroyHighlightMaterials();

        hoveredFurniture = null;

        hoveredRenderers = null;

        originalMaterials = null;

        highlightMaterials = null;
    }

    // =========================================================
    // DESTROY HIGHLIGHT MATERIALS
    // =========================================================

    private void DestroyHighlightMaterials()
    {
        if (highlightMaterials == null)
            return;

        foreach (Material[] materials in highlightMaterials)
        {
            if (materials == null)
                continue;

            foreach (Material material in materials)
            {
                if (material != null)
                    Destroy(material);
            }
        }
    }

    // =========================================================
    // REMOVE FURNITURE
    // =========================================================

    private void RemoveHoveredFurniture()
    {
        if (hoveredFurniture == null)
            return;

        FurniturePlacedInfo furniture =
            hoveredFurniture;

        int refund = furniture.purchasePrice;

        // Выключаем режим после одного удаления
        ExitRemovalMode();

        // Возвращаем деньги
        if (refund > 0)
        {
            if (moneyManager != null)
            {
                moneyManager.AddMoney(refund);

                Debug.Log(
                    "Возвращено денег: $" + refund
                );
            }
            else
            {
                Debug.LogError(
                    "MoneyManager не найден! " +
                    "Деньги не возвращены."
                );
            }
        }

        // =====================================================
        // ЗВУК УДАЛЕНИЯ
        // =====================================================

        PlayRemovalSound();

        Debug.Log(
            "Удалена мебель: " +
            furniture.gameObject.name
        );

        Destroy(furniture.gameObject);
    }

    // =========================================================
    // PLAY REMOVAL SOUND
    // =========================================================

    private void PlayRemovalSound()
    {
        if (removalSound == null)
            return;

        if (audioSource == null)
            return;

        audioSource.PlayOneShot(
            removalSound,
            soundVolume
        );
    }

    // =========================================================
    // DISABLE
    // =========================================================

    private void OnDisable()
    {
        ExitRemovalMode();
    }
}