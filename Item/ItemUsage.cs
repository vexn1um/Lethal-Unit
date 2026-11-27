using UnityEngine;

public class ItemUsage : MonoBehaviour
{
    [Header("Мгновенные эффекты")]
    public float restoreHealth = 0f;
    public float restoreHunger = 0f;
    public float restoreThirst = 0f;
    public float restoreArmor = 0f;

    [Header("Временные эффекты (Баффы)")]
    public float effectDuration = 10f;
    public float speedMultiplier = 1f; 

    [Header("Звук использования")]
    public AudioClip useSound; 
    [Range(0f, 1f)] public float soundVolume = 1f; 

    // НОВОЕ: Цена предмета для магазина!
    [Header("Экономика")]
    [Tooltip("Сколько денег дадут за этот предмет при продаже")]
    public int sellPrice = 15; 
}