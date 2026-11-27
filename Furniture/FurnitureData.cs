
using UnityEngine;

public enum FurnitureCategory
{
    Furniture,
    Storage,
    Lighting,
    Decoration,
    Technology,
    Defense
}

public enum FurnitureAcquisition
{
    Purchase,   // Покупается за деньги
    Craft,      // Создаётся на верстаке
    Free        // Бесплатно
}

[System.Serializable]
public class CraftingIngredient
{
    [Header("Материал")]
    public string itemId;
    public string itemName;

    [Min(1)]
    public int amount = 1;
}

[CreateAssetMenu(
    fileName = "NewFurniture",
    menuName = "Base Building/Furniture"
)]
public class FurnitureData : ScriptableObject
{
    [Header("Основная информация")]
    public string furnitureId;
    public string displayName;

    [TextArea]
    public string description;

    [Header("Категория")]
    public FurnitureCategory category;

    [Header("Внешний вид")]
    public Sprite icon;
    public GameObject prefab;

    [Header("Способ получения")]
    public FurnitureAcquisition acquisition = FurnitureAcquisition.Purchase;

    [Header("Стоимость покупки")]
    [Min(0)]
    public int price = 100;

    [Header("Крафт")]
    public bool requiresWorkbench = true;

    [Min(0)]
    public int craftingTime = 0;

    public CraftingIngredient[] ingredients;

    [Header("Размещение")]
    public bool canRotate = true;
    public float rotationStep = 90f;

    [Header("Инвентарь")]
    public bool goesIntoInventoryAfterCraft = true;
    [Min(1)]
    public int maxStack = 1;
}
