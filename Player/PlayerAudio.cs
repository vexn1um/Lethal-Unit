using UnityEngine;

[RequireComponent(typeof(AudioSource))]
[RequireComponent(typeof(CharacterController))]
public class PlayerAudio : MonoBehaviour
{
    [Header("=== ЗВУКИ ШАГОВ (Бетон) ===")]
    public AudioClip[] concreteFootsteps;
    [Range(0f, 1f)] public float concreteVolume = 0.8f;

    [Header("=== ЗВУКИ ШАГОВ (Металл) ===")]
    public AudioClip[] metalFootsteps;
    [Range(0f, 1f)] public float metalVolume = 1.0f;

    [Header("=== ЗВУКИ ДЕЙСТВИЙ ===")]
    public AudioClip slideSound;
    public AudioClip landSound;

    [Header("=== НАСТРОЙКИ ИНТЕРВАЛОВ ===")]
    public float walkStepInterval = 0.5f;
    public float runStepInterval = 0.3f;
    public float crouchStepInterval = 0.8f;

    [Header("=== НАСТРОЙКИ ЗВУКА ===")]
    public float minPitch = 0.9f;
    public float maxPitch = 1.1f;
    public float crouchVolumeMultiplier = 0.5f;

    [Header("=== ПРОВЕРКА ПОВЕРХНОСТИ ===")]
    public float groundCheckDistance = 1.2f;
    public LayerMask metalLayer;

    private AudioSource audioSource;
    private CharacterController controller;
    private PlayerMovement playerMovement; 
    
    private float stepTimer = 0f;
    private bool wasGrounded = true;
    private float landSoundCooldown = 0f;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        controller = GetComponent<CharacterController>();
        playerMovement = GetComponent<PlayerMovement>(); 

        audioSource.spatialBlend = 1f; 
        audioSource.minDistance = 1f;
        audioSource.maxDistance = 20f;
        audioSource.playOnAwake = false;
    }

    void Update()
    {
        if (controller == null) return;
        if (landSoundCooldown > 0) landSoundCooldown -= Time.deltaTime;

        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");
        bool isMoving = (Mathf.Abs(x) > 0.1f || Mathf.Abs(z) > 0.1f);
        
        bool isSlidingNow = playerMovement != null ? playerMovement.isSliding : Input.GetKey(KeyCode.Q);
        bool isCrouching = Input.GetKey(KeyCode.C);

        if (controller.isGrounded && isMoving && !isSlidingNow)
        {
            stepTimer -= Time.deltaTime;
            
            if (stepTimer <= 0f)
            {
                PlayFootstep(isCrouching);
                
                if (isCrouching) 
                    stepTimer = crouchStepInterval;
                else if (Input.GetKey(KeyCode.LeftShift)) 
                    stepTimer = runStepInterval;
                else 
                    stepTimer = walkStepInterval;
            }
        }
        else
        {
            stepTimer = 0f; 
        }

        if (!wasGrounded && controller.isGrounded)
        {
            if (landSoundCooldown <= 0f)
            {
                PlayLandSound();
                landSoundCooldown = 0.2f;
            }
        }
        wasGrounded = controller.isGrounded;
    }

    void PlayFootstep(bool isCrouching)
    {
        RaycastHit hit;
        // Луч пускается из центра капсулы вниз
        Vector3 rayStart = transform.position + controller.center;
        
        float volumeMultiplier = isCrouching ? crouchVolumeMultiplier : 1f;

        // Проверяем, попали ли мы в слой Metal
        if (Physics.Raycast(rayStart, Vector3.down, out hit, groundCheckDistance, metalLayer))
        {
            Debug.Log("=== ЛУЧ ПОПАЛ В МЕТАЛЛ: " + hit.collider.gameObject.name + " ==="); // ОТЛАДКА
            
            if (metalFootsteps.Length > 0)
            {
                int index = Random.Range(0, metalFootsteps.Length);
                audioSource.pitch = Random.Range(minPitch, maxPitch);
                audioSource.PlayOneShot(metalFootsteps[index], metalVolume * volumeMultiplier);
            }
        }
        else
        {
            // Если в металл не попали, проверяем, во что мы вообще попали (для отладки)
            if (Physics.Raycast(rayStart, Vector3.down, out hit, groundCheckDistance))
            {
                Debug.Log("=== ЛУЧ ПОПАЛ В БЕТОН/ДРУГОЕ: " + hit.collider.gameObject.name + " (Слой: " + LayerMask.LayerToName(hit.collider.gameObject.layer) + ") ===");
            }
            else
            {
                Debug.Log("=== ЛУЧ ВООБЩЕ НИ ВО ЧТО НЕ ПОПАЛ (Пустота) ===");
            }

            if (concreteFootsteps.Length > 0)
            {
                int index = Random.Range(0, concreteFootsteps.Length);
                audioSource.pitch = Random.Range(minPitch, maxPitch);
                audioSource.PlayOneShot(concreteFootsteps[index], concreteVolume * volumeMultiplier);
            }
        }
    }

    public void PlaySlideSound()
    {
        if (slideSound != null)
        {
            audioSource.pitch = 1f;
            audioSource.PlayOneShot(slideSound);
        }
    }

    public void PlayLandSound()
    {
        if (landSound != null)
        {
            audioSource.pitch = Random.Range(minPitch, maxPitch);
            audioSource.PlayOneShot(landSound);
        }
    }
}