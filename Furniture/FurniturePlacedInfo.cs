using UnityEngine;

public class FurniturePlacedInfo : MonoBehaviour
{
    public FurnitureData furnitureData;

    public int purchasePrice;

    public void Initialize(FurnitureData data)
    {
        furnitureData = data;

        if (data != null)
            purchasePrice = data.price;
    }
}