using UnityEngine;
using UnityEngine.UI;

public class MoneyManager : MonoBehaviour
{
    [Header("Настройки денег")]
    public int startMoney = 0;

    private int currentMoney;
    private Text moneyText;

    public int CurrentMoney
    {
        get { return currentMoney; }
    }

    void Start()
    {
        currentMoney = startMoney;
        CreateMoneyUI();
        UpdateMoneyText();
    }

    void CreateMoneyUI()
    {
        Canvas mainCanvas = FindAnyObjectByType<Canvas>();
        if (mainCanvas == null) return;

        GameObject textObj = new GameObject("Money_Text");
        textObj.transform.SetParent(mainCanvas.transform, false);

        RectTransform rect = textObj.AddComponent<RectTransform>();

        rect.anchorMin = new Vector2(1, 0);
        rect.anchorMax = new Vector2(1, 0);
        rect.pivot = new Vector2(1, 0);

        rect.anchoredPosition = new Vector2(-20, 20);
        rect.sizeDelta = new Vector2(200, 40);

        moneyText = textObj.AddComponent<Text>();
        moneyText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        moneyText.fontSize = 24;
        moneyText.fontStyle = FontStyle.Bold;

        moneyText.color = new Color(0.4f, 0.7f, 0.3f);

        moneyText.alignment = TextAnchor.LowerRight;
    }

    public void AddMoney(int amount)
    {
        currentMoney += amount;
        UpdateMoneyText();
    }

    public bool SpendMoney(int amount)
    {
        if (currentMoney >= amount)
        {
            currentMoney -= amount;
            UpdateMoneyText();
            return true;
        }

        return false;
    }

    void UpdateMoneyText()
    {
        if (moneyText != null)
        {
            moneyText.text = "$" + currentMoney;
        }
    }
}