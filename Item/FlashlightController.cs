
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class FlashlightController : MonoBehaviour
{
    [Header("Настройки света")]
    public float lightIntensity = 5f;
    public float lightRange = 20f;
    [Range(1f, 179f)]
    public float spotAngle = 45f;
    public Color lightColor = Color.white;

    [Header("Настройки управления")]
    public KeyCode toggleKey = KeyCode.Mouse0;
    public bool startEnabled = false;

    [Header("Звуки")]
    public AudioClip turnOnSound;
    public AudioClip turnOffSound;
    [Range(0f, 1f)]
    public float volume = 1f;

    private Light flashlight;
    private AudioSource audioSource;
    private bool isOn;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;

        // Создаём источник света.
        GameObject lightObject = new GameObject("FlashlightLight");

        lightObject.transform.SetParent(transform);
        lightObject.transform.localPosition = Vector3.zero;
        lightObject.transform.localRotation = Quaternion.identity;

        flashlight = lightObject.AddComponent<Light>();

        flashlight.type = LightType.Spot;
        flashlight.color = lightColor;
        flashlight.intensity = lightIntensity;
        flashlight.range = lightRange;
        flashlight.spotAngle = spotAngle;
        flashlight.enabled = false;

        isOn = startEnabled;
        flashlight.enabled = isOn;
    }

    void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            ToggleFlashlight();
        }
    }

    void ToggleFlashlight()
    {
        isOn = !isOn;

        flashlight.enabled = isOn;

        if (isOn)
        {
            if (turnOnSound != null)
            {
                audioSource.PlayOneShot(turnOnSound, volume);
            }
        }
        else
        {
            if (turnOffSound != null)
            {
                audioSource.PlayOneShot(turnOffSound, volume);
            }
        }
    }

    void OnValidate()
    {
        if (flashlight == null)
            return;

        flashlight.intensity = lightIntensity;
        flashlight.range = lightRange;
        flashlight.spotAngle = spotAngle;
        flashlight.color = lightColor;
    }
}
