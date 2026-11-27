using System;
using UnityEngine;

public class FurniturePlacement : MonoBehaviour
{
    [Header("Build Zone")]
    [SerializeField] private BoxCollider buildZone;

    [Header("Камера игрока")]
    [SerializeField] private Camera playerCamera;

    [Header("Деньги")]
    [SerializeField] private MoneyManager moneyManager;

    [Header("Настройки размещения")]
    [SerializeField] private float rotationStep = 90f;
    [SerializeField] private float floorOffset = 0.02f;
    [SerializeField] private float collisionPadding = 0.015f;

    [Header("Слои препятствий")]
    [SerializeField] private LayerMask blockingLayers = ~0;

    [Header("Цвет превью")]
    [SerializeField] private Color validColor =
        new Color(0.2f, 1f, 0.2f, 0.45f);

    [SerializeField] private Color invalidColor =
        new Color(1f, 0.2f, 0.2f, 0.45f);

    [Header("Точка установки")]
    [SerializeField] private string placementPointName =
        "PlacementPoint";

    [SerializeField] private bool usePlacementPoint = true;

    [Header("Звук установки")]
    [SerializeField] private AudioClip placementSound;

    [SerializeField] private float soundVolume = 1f;

    private AudioSource audioSource;

    public event Action OnPlacementEnded;

    private FurnitureData selectedFurniture;

    private GameObject previewObject;

    private Transform placementPoint;

    private Renderer[] previewRenderers;

    private Collider[] previewColliders;

    private Material[][] previewMaterials;

    private bool placing;

    private bool currentPositionValid;

    private float currentRotation;

    private float floorY;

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

        // AudioSource для звука установки
        audioSource = GetComponent<AudioSource>();

        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;

        if (buildZone == null)
        {
            Debug.LogError(
                "FurniturePlacement: BuildZone BoxCollider не назначен!"
            );
        }
    }

    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        if (!placing || previewObject == null)
            return;

        UpdatePreviewPosition();

        if (Input.GetKeyDown(KeyCode.R))
            RotateFurniture();

        if (Input.GetMouseButtonDown(0))
            PlaceFurniture();

        if (Input.GetMouseButtonDown(1))
            CancelPlacement();

        if (Input.GetKeyDown(KeyCode.Escape))
            CancelPlacement();
    }

    // =========================================================
    // START PLACEMENT
    // =========================================================

    public void StartPlacement(FurnitureData furniture)
    {
        if (furniture == null)
            return;

        if (furniture.prefab == null)
        {
            Debug.LogError(
                "У " + furniture.displayName +
                " не назначен Prefab!"
            );

            return;
        }

        if (buildZone == null)
        {
            Debug.LogError(
                "FurniturePlacement: BuildZone не назначен!"
            );

            return;
        }

        CancelPlacement();

        selectedFurniture = furniture;

        currentRotation = 0f;

        placing = true;

        floorY = buildZone.bounds.min.y + floorOffset;

        previewObject = Instantiate(furniture.prefab);

        previewObject.name =
            furniture.displayName + "_Preview";

        FindPlacementPoint();

        previewRenderers =
            previewObject.GetComponentsInChildren<Renderer>();

        previewColliders =
            previewObject.GetComponentsInChildren<Collider>();

        previewMaterials =
            new Material[previewRenderers.Length][];

        // Прозрачные материалы превью
        for (int i = 0; i < previewRenderers.Length; i++)
        {
            Material[] original =
                previewRenderers[i].materials;

            previewMaterials[i] =
                new Material[original.Length];

            for (int j = 0; j < original.Length; j++)
            {
                Material material =
                    new Material(original[j]);

                MakeMaterialTransparent(material);

                previewMaterials[i][j] = material;
            }

            previewRenderers[i].materials =
                previewMaterials[i];
        }

        // Trigger-коллайдеры превью
        foreach (Collider col in previewColliders)
        {
            if (col != null)
                col.isTrigger = true;
        }

        // Отключаем скрипты на превью
        MonoBehaviour[] scripts =
            previewObject.GetComponentsInChildren<MonoBehaviour>();

        foreach (MonoBehaviour script in scripts)
        {
            script.enabled = false;
        }

        // Rigidbody
        Rigidbody[] rigidbodies =
            previewObject.GetComponentsInChildren<Rigidbody>();

        foreach (Rigidbody rb in rigidbodies)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        UpdatePreviewPosition();

        Debug.Log(
            "Начато размещение: " +
            furniture.displayName
        );
    }

    // =========================================================
    // FIND PLACEMENT POINT
    // =========================================================

    private void FindPlacementPoint()
    {
        placementPoint = null;

        if (previewObject == null ||
            !usePlacementPoint)
            return;

        Transform[] transforms =
            previewObject.GetComponentsInChildren<Transform>(true);

        foreach (Transform child in transforms)
        {
            if (child.name == placementPointName)
            {
                placementPoint = child;

                Debug.Log(
                    "PlacementPoint найден: " +
                    selectedFurniture.displayName
                );

                return;
            }
        }

        Debug.LogWarning(
            "У " + selectedFurniture.displayName +
            " нет PlacementPoint. " +
            "Используется Bounds."
        );
    }

    // =========================================================
    // UPDATE PREVIEW POSITION
    // =========================================================

    private void UpdatePreviewPosition()
    {
        if (playerCamera == null ||
            buildZone == null ||
            previewObject == null)
            return;

        Ray ray =
            playerCamera.ScreenPointToRay(Input.mousePosition);

        Plane floorPlane = new Plane(
            Vector3.up,
            new Vector3(0f, floorY, 0f)
        );

        if (!floorPlane.Raycast(ray, out float distance))
        {
            currentPositionValid = false;
            SetPreviewColor(invalidColor);
            return;
        }

        Vector3 targetPosition =
            ray.GetPoint(distance);

        targetPosition.y = floorY;

        previewObject.transform.position =
            targetPosition;

        previewObject.transform.rotation =
            Quaternion.Euler(0f, currentRotation, 0f);

        AlignFurnitureToFloor();

        currentPositionValid =
            CheckPlacement();

        SetPreviewColor(
            currentPositionValid
                ? validColor
                : invalidColor
        );
    }

    // =========================================================
    // ALIGN TO FLOOR
    // =========================================================

    private void AlignFurnitureToFloor()
    {
        if (previewObject == null)
            return;

        if (placementPoint != null)
        {
            float difference =
                floorY - placementPoint.position.y;

            previewObject.transform.position +=
                Vector3.up * difference;

            return;
        }

        AlignByBounds();
    }

    private void AlignByBounds()
    {
        Bounds bounds = GetPreviewBounds();

        float difference =
            floorY - bounds.min.y;

        previewObject.transform.position +=
            Vector3.up * difference;
    }

    // =========================================================
    // GET BOUNDS
    // =========================================================

    private Bounds GetPreviewBounds()
    {
        Bounds bounds = new Bounds(
            previewObject.transform.position,
            Vector3.zero
        );

        bool found = false;

        foreach (Collider col in previewColliders)
        {
            if (col == null)
                continue;

            if (!found)
            {
                bounds = col.bounds;
                found = true;
            }
            else
            {
                bounds.Encapsulate(col.bounds);
            }
        }

        if (!found)
        {
            foreach (Renderer renderer in previewRenderers)
            {
                if (renderer == null)
                    continue;

                if (!found)
                {
                    bounds = renderer.bounds;
                    found = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }
        }

        return bounds;
    }

    // =========================================================
    // BUILD ZONE CHECK
    // =========================================================

    private bool CheckInsideBuildZone(Bounds furnitureBounds)
    {
        Vector3 center = furnitureBounds.center;

        Vector3 extents = furnitureBounds.extents;

        Vector3[] corners =
        {
            center + new Vector3(-extents.x, -extents.y, -extents.z),
            center + new Vector3(-extents.x, -extents.y,  extents.z),
            center + new Vector3(-extents.x,  extents.y, -extents.z),
            center + new Vector3(-extents.x,  extents.y,  extents.z),

            center + new Vector3( extents.x, -extents.y, -extents.z),
            center + new Vector3( extents.x, -extents.y,  extents.z),
            center + new Vector3( extents.x,  extents.y, -extents.z),
            center + new Vector3( extents.x,  extents.y,  extents.z)
        };

        Vector3 zoneCenter = buildZone.center;

        Vector3 halfSize = buildZone.size * 0.5f;

        foreach (Vector3 corner in corners)
        {
            Vector3 localPoint =
                buildZone.transform.InverseTransformPoint(corner);

            localPoint -= zoneCenter;

            if (localPoint.x < -halfSize.x ||
                localPoint.x > halfSize.x)
                return false;

            if (localPoint.y < -halfSize.y ||
                localPoint.y > halfSize.y)
                return false;

            if (localPoint.z < -halfSize.z ||
                localPoint.z > halfSize.z)
                return false;
        }

        return true;
    }

    // =========================================================
    // COLLISION CHECK
    // =========================================================

    private bool CheckCollisions()
    {
        foreach (Collider furnitureCollider in previewColliders)
        {
            if (furnitureCollider == null)
                continue;

            Bounds bounds = furnitureCollider.bounds;

            Vector3 halfExtents =
                bounds.extents -
                Vector3.one * collisionPadding;

            halfExtents = Vector3.Max(
                halfExtents,
                Vector3.one * 0.01f
            );

            Collider[] hits = Physics.OverlapBox(
                bounds.center,
                halfExtents,
                Quaternion.identity,
                blockingLayers,
                QueryTriggerInteraction.Ignore
            );

            foreach (Collider hit in hits)
            {
                if (hit == null)
                    continue;

                if (hit == buildZone)
                    continue;

                if (hit.CompareTag("Player") ||
                    hit.transform.root.CompareTag("Player"))
                    continue;

                string objectName =
                    hit.gameObject.name.ToLower();

                if (objectName.Contains("floor") ||
                    objectName.Contains("ground"))
                    continue;

                if (previewObject != null &&
                    hit.transform.IsChildOf(previewObject.transform))
                    continue;

                if (hit.isTrigger)
                    continue;

                return true;
            }
        }

        return false;
    }

    // =========================================================
    // CHECK PLACEMENT
    // =========================================================

    private bool CheckPlacement()
    {
        if (previewObject == null)
            return false;

        Bounds bounds = GetPreviewBounds();

        if (!CheckInsideBuildZone(bounds))
            return false;

        if (CheckCollisions())
            return false;

        return true;
    }

    // =========================================================
    // PLACE FURNITURE
    // =========================================================

    private void PlaceFurniture()
    {
        if (!currentPositionValid)
        {
            Debug.Log(
                "Нельзя поставить мебель здесь!"
            );

            return;
        }

        if (selectedFurniture == null)
            return;

        int price = selectedFurniture.price;

        if (price > 0)
        {
            if (moneyManager == null)
            {
                Debug.LogError(
                    "MoneyManager не найден!"
                );

                return;
            }

            if (!moneyManager.SpendMoney(price))
            {
                Debug.Log(
                    "Недостаточно денег!"
                );

                return;
            }
        }

        Vector3 position =
            previewObject.transform.position;

        Quaternion rotation =
            previewObject.transform.rotation;

        GameObject placedFurniture = Instantiate(
            selectedFurniture.prefab,
            position,
            rotation
        );

        placedFurniture.name =
            selectedFurniture.displayName;

        // Добавляем информацию о мебели,
        // чтобы её можно было удалить и вернуть деньги.
        FurniturePlacedInfo placedInfo =
            placedFurniture.GetComponent<FurniturePlacedInfo>();

        if (placedInfo == null)
        {
            placedInfo =
                placedFurniture.AddComponent<FurniturePlacedInfo>();
        }

        placedInfo.Initialize(selectedFurniture);

        // =====================================================
        // ЗВУК УСТАНОВКИ
        // =====================================================

        PlayPlacementSound();

        Debug.Log(
            "Установлена мебель: " +
            selectedFurniture.displayName +
            " | Стоимость: $" + price
        );

        CancelPlacement();
    }

    // =========================================================
    // PLAY PLACEMENT SOUND
    // =========================================================

    private void PlayPlacementSound()
    {
        if (placementSound == null)
            return;

        if (audioSource == null)
            return;

        audioSource.PlayOneShot(
            placementSound,
            soundVolume
        );
    }

    // =========================================================
    // ROTATION
    // =========================================================

    private void RotateFurniture()
    {
        currentRotation += rotationStep;

        currentRotation %= 360f;

        UpdatePreviewPosition();
    }

    // =========================================================
    // CANCEL
    // =========================================================

    public void CancelPlacement()
    {
        bool wasPlacing = placing;

        placing = false;

        selectedFurniture = null;

        placementPoint = null;

        currentPositionValid = false;

        if (previewObject != null)
        {
            Destroy(previewObject);
            previewObject = null;
        }

        DestroyPreviewMaterials();

        previewRenderers = null;
        previewColliders = null;
        previewMaterials = null;

        if (wasPlacing)
        {
            OnPlacementEnded?.Invoke();
        }
    }

    // =========================================================
    // DESTROY PREVIEW MATERIALS
    // =========================================================

    private void DestroyPreviewMaterials()
    {
        if (previewMaterials == null)
            return;

        foreach (Material[] materials in previewMaterials)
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
    // PREVIEW COLOR
    // =========================================================

    private void SetPreviewColor(Color color)
    {
        if (previewMaterials == null)
            return;

        foreach (Material[] materials in previewMaterials)
        {
            if (materials == null)
                continue;

            foreach (Material material in materials)
            {
                if (material == null)
                    continue;

                if (material.HasProperty("_BaseColor"))
                    material.SetColor("_BaseColor", color);

                if (material.HasProperty("_Color"))
                    material.SetColor("_Color", color);
            }
        }
    }

    // =========================================================
    // TRANSPARENT MATERIAL
    // =========================================================

    private void MakeMaterialTransparent(Material material)
    {
        if (material == null)
            return;

        if (material.HasProperty("_Surface"))
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_ZWrite", 0f);

            material.EnableKeyword(
                "_SURFACE_TYPE_TRANSPARENT"
            );

            material.renderQueue = 3000;
        }

        if (material.HasProperty("_Mode"))
        {
            material.SetFloat("_Mode", 3f);

            material.SetInt(
                "_SrcBlend",
                (int)UnityEngine.Rendering.BlendMode.SrcAlpha
            );

            material.SetInt(
                "_DstBlend",
                (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha
            );

            material.SetInt("_ZWrite", 0);

            material.DisableKeyword("_ALPHATEST_ON");
            material.EnableKeyword("_ALPHABLEND_ON");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");

            material.renderQueue = 3000;
        }
    }

    // =========================================================
    // DISABLE
    // =========================================================

    private void OnDisable()
    {
        CancelPlacement();
    }
}