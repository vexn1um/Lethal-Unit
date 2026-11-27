using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class AmmoUI : MonoBehaviour
{
    [Header("Настройки патронов")]
    public int maxAmmo = 50;
    public Vector2 bulletSize = new Vector2(20, 45); 
    public float spacing = 0f;

    [Header("Ссылки")]
    public Sprite fullBulletSprite; 
    public Sprite emptyBulletSprite; 
    public Transform bulletsContainer; 

    private List<Image> bulletIcons = new List<Image>();
    private int currentAmmo;
    private InventorySystem playerInventory;

    public int CurrentAmmo => currentAmmo;
    public bool IsEmpty => currentAmmo <= 0;

    void Start()
    {
        currentAmmo = maxAmmo;
        SetupLayout();
        CreateBullets();
        UpdateAmmoUI();

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null) playerInventory = player.GetComponent<InventorySystem>();

        if (bulletsContainer != null) bulletsContainer.gameObject.SetActive(false);
    }

    public void ShowUI() { if (bulletsContainer != null) bulletsContainer.gameObject.SetActive(true); }
    public void HideUI() { if (bulletsContainer != null) bulletsContainer.gameObject.SetActive(false); }

    void SetupLayout()
    {
        if (bulletsContainer != null)
        {
            HorizontalLayoutGroup layout = bulletsContainer.GetComponent<HorizontalLayoutGroup>();
            if (layout == null) layout = bulletsContainer.gameObject.AddComponent<HorizontalLayoutGroup>();
            
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            ContentSizeFitter fitter = bulletsContainer.GetComponent<ContentSizeFitter>();
            if (fitter == null) fitter = bulletsContainer.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }
    }

    void CreateBullets()
    {
        foreach (Transform child in bulletsContainer) Destroy(child.gameObject);
        bulletIcons.Clear();

        for (int i = 0; i < maxAmmo; i++)
        {
            GameObject bulletObj = new GameObject("Bullet_" + i);
            bulletObj.transform.SetParent(bulletsContainer, false);

            Image img = bulletObj.AddComponent<Image>();
            img.sprite = fullBulletSprite;
            img.preserveAspect = false; 
            
            RectTransform rt = bulletObj.GetComponent<RectTransform>();
            rt.sizeDelta = bulletSize; 

            bulletIcons.Add(img);
        }
    }

    public void SpendAmmo(int amount = 1)
    {
        currentAmmo -= amount;
        if (currentAmmo < 0) currentAmmo = 0;
        UpdateAmmoUI();
    }

    public void SetAmmo(int amount)
    {
        currentAmmo = Mathf.Clamp(amount, 0, maxAmmo);
        UpdateAmmoUI();
    }

    void UpdateAmmoUI()
    {
        for (int i = 0; i < bulletIcons.Count; i++)
        {
            bulletIcons[i].sprite = (i < currentAmmo) ? fullBulletSprite : emptyBulletSprite;
        }
    }
}