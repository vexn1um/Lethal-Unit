using UnityEngine;
using UnityEngine.UI;

public class TimeManager : MonoBehaviour
{
    [Header("Настройки времени")]
    [Tooltip("Сколько игровых секунд проходит за 1 реальную секунду. 60 = 1 минута = 1 час.")]
    public float timeScale = 60f; 
    
    [Header("Стартовое время")]
    public int startHour = 6; 
    public int startMinute = 0;

    [Header("=== ЗВУКИ ВРЕМЕНИ ===")]
    [Tooltip("Звук выключения света (в 19:00)")]
    public AudioClip lightsOffSound;
    [Tooltip("Звук включения света (в 00:00)")]
    public AudioClip lightsOnSound;
    
    [Range(0f, 1f)]
    public float volume = 0.8f;

    private float currentGameSeconds; 
    private Text timeText;
    private AudioSource audioSource;

    // Флаги, чтобы звук играл только 1 раз
    private bool playedLightsOff = false;
    private bool playedLightsOn = false;

    void Start()
    {
        // Переводим стартовое время в секунды
        currentGameSeconds = (startHour * 3600) + (startMinute * 60);

        // Создаем AudioSource
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.spatialBlend = 0f; // 2D звук, чтобы было слышно везде
        audioSource.playOnAwake = false;

        CreateTimeUI();
        UpdateTimeText();
    }

    void Update()
    {
        currentGameSeconds += Time.deltaTime * timeScale;

        if (currentGameSeconds >= 86400f)
        {
            currentGameSeconds = 0f;
            // Сбрасываем флаги на новый день
            playedLightsOff = false;
            playedLightsOn = false;
        }

        UpdateTimeText();
        CheckTimeEvents();
    }

    void CheckTimeEvents()
    {
        int hours = Mathf.FloorToInt(currentGameSeconds / 3600f);

        // 19:00 - Выключение света
        if (hours == 19 && !playedLightsOff)
        {
            playedLightsOff = true;
            if (lightsOffSound != null && audioSource != null)
            {
                audioSource.PlayOneShot(lightsOffSound, volume);
                Debug.Log("СВЕТ ВЫКЛЮЧЕН (19:00)");
            }
        }

        // 00:00 - Включение света
        if (hours == 0 && !playedLightsOn)
        {
            playedLightsOn = true;
            if (lightsOnSound != null && audioSource != null)
            {
                audioSource.PlayOneShot(lightsOnSound, volume);
                Debug.Log("СВЕТ ВКЛЮЧЕН (00:00)");
            }
        }
    }

    void CreateTimeUI()
    {
        Canvas mainCanvas = FindFirstObjectByType<Canvas>();
        if (mainCanvas == null) return;

        GameObject textObj = new GameObject("Time_Text");
        textObj.transform.SetParent(mainCanvas.transform, false);

        RectTransform rect = textObj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1);
        rect.anchorMax = new Vector2(0.5f, 1);
        rect.pivot = new Vector2(0.5f, 1);
        rect.anchoredPosition = new Vector2(0, -20); 
        rect.sizeDelta = new Vector2(200, 50);

        timeText = textObj.AddComponent<Text>();
        timeText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        timeText.fontSize = 35;
        timeText.fontStyle = FontStyle.Bold;
        timeText.color = Color.white;
        timeText.alignment = TextAnchor.UpperCenter;
    }

    void UpdateTimeText()
    {
        if (timeText != null)
        {
            int hours = Mathf.FloorToInt(currentGameSeconds / 3600f);
            int minutes = Mathf.FloorToInt((currentGameSeconds % 3600f) / 60f);
            
            timeText.text = hours.ToString("00") + ":" + minutes.ToString("00");
        }
    }
}