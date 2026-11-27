using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [Header("Ссылки")]
    public InventorySystem inventorySystem;

    [Header("Звуки")]
    public AudioClip armorBreakSound; // Звук ломания брони
    private AudioSource audioSource;

    void Start()
    {
        if (inventorySystem == null) inventorySystem = GetComponent<InventorySystem>();
        if (inventorySystem == null) inventorySystem = FindAnyObjectByType<InventorySystem>();

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
    }

    public void TakeDamage(float damage)
    {
        if (inventorySystem == null) return;

        float currentHealth = inventorySystem.GetHealth();
        float armor = inventorySystem.GetArmor();

        // Поглощаем урон броней
        if (armor > 0)
        {
            float armorAbsorb = Mathf.Min(armor, damage);
            damage -= armorAbsorb;
            
            // Уменьшаем броню
            inventorySystem.RemoveArmor(armorAbsorb);

            // Если броня полностью сломалась (была > 0, стала 0) — играем звук
            if (inventorySystem.GetArmor() <= 0 && armorAbsorb > 0)
            {
                if (armorBreakSound != null && audioSource != null)
                {
                    audioSource.PlayOneShot(armorBreakSound);
                }
                Debug.Log("Броня сломана!");
            }
        }

        // Вычитаем здоровье
        currentHealth -= damage;
        inventorySystem.SetHealth(currentHealth);

        Debug.Log($"Игрок получил {damage} урона. HP: {currentHealth}");

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    void Die()
    {
        Debug.Log("Игрок умер!");
    }
}