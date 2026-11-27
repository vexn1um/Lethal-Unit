using UnityEngine;
using UnityEngine.UI;

public class DamagePopup : MonoBehaviour
{
    public float lifetime = 1f;
    public float moveSpeed = 50f; // Скорость в пикселях
    
    private Text textComponent;
    private float timer = 0f;
    private Color originalColor;
    private Vector3 startWorldPos;

    void Awake()
    {
        textComponent = GetComponent<Text>();
        if (textComponent == null) textComponent = GetComponentInChildren<Text>();
        if (textComponent != null) originalColor = textComponent.color;
    }

    public void Setup(float damage, Vector3 worldPosition)
    {
        if (textComponent != null)
        {
            textComponent.text = Mathf.RoundToInt(damage).ToString();
            textComponent.color = Color.yellow;
            textComponent.fontSize = 40;
        }
        startWorldPos = worldPosition;
        timer = 0f;
    }

    void Update()
    {
        timer += Time.deltaTime;
        
        // Двигаем вверх в экранных координатах
        if (Camera.main != null && transform.parent != null)
        {
            Vector3 screenPos = Camera.main.WorldToScreenPoint(startWorldPos);
            screenPos.y += timer * moveSpeed; 
            
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                transform.parent.GetComponent<RectTransform>(),
                screenPos,
                Camera.main,
                out Vector2 localPoint
            );
            
            transform.localPosition = localPoint;
        }
        
        // Исчезаем плавно
        if (textComponent != null)
        {
            float alpha = Mathf.Lerp(1f, 0f, timer / lifetime);
            Color c = textComponent.color;
            c.a = alpha;
            textComponent.color = c;
        }

        if (timer >= lifetime)
        {
            Destroy(gameObject);
        }
    }
}