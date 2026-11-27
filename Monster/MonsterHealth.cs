
using UnityEngine;

public class MonsterHealth : MonoBehaviour
{
    [Header("Здоровье монстра")]
    public float maxHealth = 100f;

    [Header("Награда за убийство")]
    public string shotgunItemName = "Двойной Дробовик";

    public Sprite shotgunIcon;

    [Tooltip("Модель дробовика, которая будет отображаться в руке")]
    public GameObject shotgunHandPrefab;

    [Range(0, 100)]
    public int shotgunDropChance = 100;

    private float currentHealth;
    private bool isDead = false;

    private InventorySystem playerInventory;

    void Awake()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(float damage)
    {
        if (isDead)
            return;

        currentHealth -= damage;

        Debug.Log("Монстр получил " + damage +
                  " урона. Осталось HP: " + currentHealth);

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    void Die()
    {
        if (isDead)
            return;

        isDead = true;

        Debug.Log("Монстр убит!");

        if (Random.Range(0, 100) < shotgunDropChance)
        {
            // Находим инвентарь игрока
            GameObject player = GameObject.FindGameObjectWithTag("Player");

            if (player != null)
            {
                playerInventory = player.GetComponent<InventorySystem>();

                if (playerInventory == null)
                    playerInventory = player.GetComponentInChildren<InventorySystem>();

                if (playerInventory == null)
                    playerInventory = player.GetComponentInParent<InventorySystem>();
            }

            if (playerInventory != null)
            {
                // Сразу добавляем дробовик в инвентарь
                playerInventory.AddItem(
                    shotgunItemName,
                    shotgunIcon,
                    shotgunHandPrefab
                );

                Debug.Log("Дробовик добавлен в инвентарь!");
            }
            else
            {
                Debug.LogWarning("Не удалось найти InventorySystem у игрока!");
            }
        }

        Destroy(gameObject);
    }
}
