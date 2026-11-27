using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor; 
#endif

public class LootItem : MonoBehaviour
{
    [Header("Настройки лута")]
    [Tooltip("Шанс выпадения от 0 до 100. 0 = предмет никогда не появится.")]
    [Range(0, 100)]
    public int dropChance = 50; 

    [Header("Данные для инвентаря")]
    [Tooltip("Название должно совпадать с картинкой в папке ICONS_PROPS")]
    public string itemName = "Новый предмет"; 
    public Sprite itemIcon; 
    public GameObject itemPrefab3D; 

    private Transform playerTransform;
    private GameObject uiCanvas;
    private bool isPlayerNearby = false;

    void Start()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null) playerTransform = player.transform;

        if (!string.IsNullOrEmpty(itemName))
        {
            #if UNITY_EDITOR
            string[] guids = AssetDatabase.FindAssets(itemName + " t:Sprite", new[] { "Assets/ICONS_PROPS" });
            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                Sprite foundIcon = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (foundIcon != null) itemIcon = foundIcon;
            }
            #endif
        }

        CreateUI();
    }

    void CreateUI()
    {
        uiCanvas = new GameObject("Loot_Canvas_Auto");
        Canvas canvasComponent = uiCanvas.AddComponent<Canvas>();
        canvasComponent.renderMode = RenderMode.WorldSpace;
        
        RectTransform canvasRect = uiCanvas.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(300, 100);
        
        // Привязываем к предмету
        uiCanvas.transform.SetParent(transform); 
        
        // ФИКС ВЫСОТЫ: Плашка всегда на фиксированной высоте над предметом (1.5 метра)
        Vector3 worldPos = transform.position;
        worldPos.y += 0.5f; 
        uiCanvas.transform.position = worldPos;
        
        // Компенсируем масштаб родителя, чтобы плашка была одного размера всегда
        Vector3 parentScale = transform.lossyScale;
        float scaleX = 0.0022f / (parentScale.x == 0 ? 1 : parentScale.x);
        float scaleY = 0.0022f / (parentScale.y == 0 ? 1 : parentScale.y);
        float scaleZ = 0.0022f / (parentScale.z == 0 ? 1 : parentScale.z);
        uiCanvas.transform.localScale = new Vector3(scaleX, scaleY, scaleZ); 

        GameObject bg = new GameObject("Background");
        bg.transform.SetParent(uiCanvas.transform, false);
        Image bgImage = bg.AddComponent<Image>();
        bgImage.color = new Color(0, 0, 0, 0.8f); 
        RectTransform bgRect = bg.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;

        GameObject textE = new GameObject("TextE");
        textE.transform.SetParent(uiCanvas.transform, false);
        Text eText = textE.AddComponent<Text>();
        eText.text = "E";
        eText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        eText.fontSize = 40; 
        eText.alignment = TextAnchor.MiddleCenter;
        eText.color = Color.white;
        RectTransform eRect = textE.GetComponent<RectTransform>();
        eRect.anchoredPosition = new Vector2(-70, 0); 

        GameObject textTake = new GameObject("TextTake");
        textTake.transform.SetParent(uiCanvas.transform, false);
        Text takeText = textTake.AddComponent<Text>();
        takeText.text = "Взять"; 
        takeText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        takeText.fontSize = 30; 
        takeText.alignment = TextAnchor.MiddleCenter;
        takeText.color = Color.white;
        RectTransform takeRect = takeText.GetComponent<RectTransform>();
        takeRect.anchoredPosition = new Vector2(60, 0); 

        uiCanvas.SetActive(false);
    }

    void Update()
    {
        if (playerTransform != null && uiCanvas != null)
        {
            float distance = Vector3.Distance(transform.position, playerTransform.position);
            
            if (distance <= 3f)
            {
                isPlayerNearby = true;
                if (!uiCanvas.activeSelf) uiCanvas.SetActive(true);
                
                // Поворачиваем плашку к игроку
                uiCanvas.transform.LookAt(playerTransform);
                uiCanvas.transform.Rotate(0, 180f, 0); 
            }
            else
            {
                isPlayerNearby = false;
                if (uiCanvas.activeSelf) uiCanvas.SetActive(false);
            }
        }

        if (isPlayerNearby && Input.GetKeyDown(KeyCode.E))
        {
            InventorySystem inv = playerTransform.GetComponent<InventorySystem>();
            if (inv != null)
            {
                if (inv.AddItem(itemName, itemIcon, itemPrefab3D)) 
                {
                    Collider col = GetComponent<Collider>();
                    if (col != null) col.enabled = false;
                    
                    if (uiCanvas != null) uiCanvas.SetActive(false); 
                    
                    enabled = false; 
                    Destroy(gameObject); 
                }
            }
        }
    }
}