using UnityEngine;
using UnityEngine.UI;

public class AmmoBox : MonoBehaviour
{
    [Header("Настройки разорхивации")]
    public int ammoAmount = 35;
    public string ammoItemName = "Ammo_762"; 
    public Sprite ammoIcon;
    public GameObject ammoPrefab3D;

    [Header("Звук")]
    public AudioClip openSound;
    [Range(0f, 1f)] public float volume = 1f;

    [Header("Настройки взаимодействия")]
    public float interactDistance = 3f;

    private InventorySystem playerInventory;
    private Transform playerTransform;
    private Camera mainCamera;
    private bool isInHand = false;

    void Start()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null) 
        {
            playerInventory = player.GetComponent<InventorySystem>();
            playerTransform = player.transform;
        }

        mainCamera = Camera.main;

        if (transform.parent != null && transform.parent.name == "HandPosition")
        {
            isInHand = true;
        }
    }

    void Update()
    {
        if (isInHand) return; // Если в руке — не обрабатываем

        if (playerTransform == null || mainCamera == null) return;

        // Проверяем расстояние
        float distance = Vector3.Distance(transform.position, playerTransform.position);
        if (distance > interactDistance) return;

        // Проверяем, что игрок смотрит на эту пачку (Raycast)
        Ray ray = mainCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
        RaycastHit hit;
        
        if (Physics.Raycast(ray, out hit, interactDistance + 1f))
        {
            // Если луч попал в этот же объект (или его дочерний) — открываем
            if (hit.transform == transform || hit.transform.IsChildOf(transform))
            {
                if (Input.GetMouseButtonDown(0))
                {
                    if (openSound != null)
                    {
                        AudioSource.PlayClipAtPoint(openSound, transform.position, volume);
                    }
                    OpenBox();
                }
            }
        }
    }

    public void TryOpenBox(GameObject playerObj)
    {
        if (playerObj != null)
        {
            playerInventory = playerObj.GetComponent<InventorySystem>();
        }
        OpenBox();
    }

    void OpenBox()
    {
        if (playerInventory == null) return;

        int addedCount = 0;
        for (int i = 0; i < ammoAmount; i++)
        {
            if (!playerInventory.AddItem(ammoItemName, ammoIcon, ammoPrefab3D))
                break;
            addedCount++;
        }

        Debug.Log($"AmmoBox: Добавлено {addedCount} патронов.");
        
        if (!isInHand) Destroy(gameObject);
    }
}