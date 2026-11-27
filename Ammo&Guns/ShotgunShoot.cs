using UnityEngine;
using System.Collections;

public class ShotgunShoot : MonoBehaviour
{
    [Header("Настройки стрельбы")]
    public float fireRate = 0.8f;
    public float weaponRange = 50f;
    public int damage = 10;

    [Header("Дробь (Pellet)")]
    public int pelletCount = 6;
    public float spreadAngle = 8f;

    [Header("Прицеливание (ADS)")]
    public Vector3 aimPosition = new Vector3(0f, 0f, 0f);
    public float aimSpeed = 10f;
    public float aimSpreadAngle = 3f;

    [Header("Игнорирование препятствий для пуль")]
    public LayerMask bulletIgnoreLayers;

    [Header("Ссылки")]
    public Transform muzzlePoint;
    public LineRenderer lineRenderer;
    public SpriteRenderer flashSprite;
    public AmmoUI_Shotgun ammoUI_Shotgun;

    [Header("Звуки")]
    public AudioClip shootSound;
    public AudioClip reloadSound;
    public AudioClip emptyClickSound;
    [Range(0f, 1f)] public float volume = 1f;

    [Header("Перезарядка")]
    public float reloadTime = 2.5f;
    public string ammoItemName = "Ammo_12";
    public int maxMagazine = 2;

    [Header("Вспышка")]
    public Color flashColor = new Color(1f, 0.8f, 0.2f, 1f);
    public float flashIntensity = 5f;
    public float flashDuration = 0.08f;
    public float flashScaleMultiplier = 3f;

    private bool isReloading = false;
    private bool isAiming = false;

    private Camera fpsCam;

    // Общий таймер: не сбрасывается при переключении оружия.
    private static float nextFireTime = 0f;
    private const float FireCooldown = 0.4f;

    private AudioSource weaponAudioSource;
    private AudioSource playerAudioSource;

    private Light muzzleFlashLight;
    private InventorySystem playerInventory;

    private Vector3 defaultLocalPos;
    private Quaternion defaultLocalRot;

    void Start()
    {
        fpsCam = Camera.main;

        if (lineRenderer != null)
        {
            lineRenderer.enabled = false;
            lineRenderer.useWorldSpace = true;
            lineRenderer.startWidth = 0.02f;
            lineRenderer.endWidth = 0.01f;
        }

        weaponAudioSource = GetComponent<AudioSource>();

        if (weaponAudioSource == null)
            weaponAudioSource = gameObject.AddComponent<AudioSource>();

        weaponAudioSource.playOnAwake = false;
        weaponAudioSource.spatialBlend = 0f;

        GameObject player =
            GameObject.FindGameObjectWithTag("Player");

        if (player != null)
        {
            playerInventory =
                player.GetComponent<InventorySystem>();

            playerAudioSource =
                player.GetComponent<AudioSource>();

            if (playerAudioSource == null)
            {
                playerAudioSource =
                    player.AddComponent<AudioSource>();

                playerAudioSource.playOnAwake = false;
                playerAudioSource.spatialBlend = 0f;
            }
        }

        if (muzzlePoint != null)
        {
            GameObject lightObj =
                new GameObject("MuzzleFlashLight");

            lightObj.transform.SetParent(muzzlePoint);
            lightObj.transform.localPosition = Vector3.zero;

            muzzleFlashLight =
                lightObj.AddComponent<Light>();

            muzzleFlashLight.type = LightType.Point;
            muzzleFlashLight.range = 4f;
            muzzleFlashLight.color = flashColor;
            muzzleFlashLight.intensity = 0f;
        }

        if (ammoUI_Shotgun == null)
            ammoUI_Shotgun =
                FindAnyObjectByType<AmmoUI_Shotgun>();

        if (ammoUI_Shotgun == null)
        {
            GameObject ammoObj =
                GameObject.Find("AmmoUI_Shotgun");

            if (ammoObj != null)
            {
                ammoUI_Shotgun =
                    ammoObj.GetComponent<AmmoUI_Shotgun>();
            }
        }

        defaultLocalPos = transform.localPosition;
        defaultLocalRot = transform.localRotation;

        UpdateAmmoUI();
    }

    void OnEnable()
    {
        isAiming = false;
        UpdateAmmoUI();
    }

    void OnDisable()
    {
        isAiming = false;

        if (ammoUI_Shotgun != null)
            ammoUI_Shotgun.HideUI();

        if (lineRenderer != null)
        {
            lineRenderer.enabled = false;
            lineRenderer.positionCount = 0;
        }

        StopAllCoroutines();

        if (muzzleFlashLight != null)
            muzzleFlashLight.intensity = 0f;

        if (flashSprite != null)
            flashSprite.enabled = false;
    }

    void UpdateAmmoUI()
    {
        if (ammoUI_Shotgun == null)
            return;

        if (playerInventory != null &&
            playerInventory.IsShotgunInHand(this))
        {
            ammoUI_Shotgun.ShowUI();
        }
        else
        {
            ammoUI_Shotgun.HideUI();
        }
    }

    bool CanUseWeapon()
    {
        return playerInventory != null &&
               playerInventory.IsShotgunInHand(this);
    }

    void ResetAim()
    {
        isAiming = false;

        transform.localPosition = Vector3.Lerp(
            transform.localPosition,
            defaultLocalPos,
            Time.deltaTime * aimSpeed
        );

        transform.localRotation = Quaternion.Slerp(
            transform.localRotation,
            defaultLocalRot,
            Time.deltaTime * aimSpeed
        );
    }

    void Update()
    {
        if (!CanUseWeapon())
        {
            ResetAim();

            if (ammoUI_Shotgun != null)
                ammoUI_Shotgun.HideUI();

            return;
        }

        if (ammoUI_Shotgun != null)
            ammoUI_Shotgun.ShowUI();

        // ПРИЦЕЛИВАНИЕ

        isAiming = Input.GetMouseButton(1);

        if (isAiming)
        {
            transform.localPosition = Vector3.Lerp(
                transform.localPosition,
                aimPosition,
                Time.deltaTime * aimSpeed
            );

            transform.localRotation = Quaternion.Slerp(
                transform.localRotation,
                Quaternion.Euler(0, 0, 0),
                Time.deltaTime * aimSpeed
            );
        }
        else
        {
            transform.localPosition = Vector3.Lerp(
                transform.localPosition,
                defaultLocalPos,
                Time.deltaTime * aimSpeed
            );

            transform.localRotation = Quaternion.Slerp(
                transform.localRotation,
                defaultLocalRot,
                Time.deltaTime * aimSpeed
            );
        }

        // ПЕРЕЗАРЯДКА

        if (Input.GetKeyDown(KeyCode.R) && !isReloading)
        {
            if (ammoUI_Shotgun != null &&
                ammoUI_Shotgun.CurrentAmmo >=
                ammoUI_Shotgun.maxAmmo)
            {
                Debug.Log("Обойма уже полная!");
                return;
            }

            int availableAmmo =
                playerInventory.GetItemCount(ammoItemName);

            if (availableAmmo <= 0)
            {
                Debug.Log("Нет патронов в инвентаре!");
                return;
            }

            StartCoroutine(ReloadRoutine());
        }

        // СТРЕЛЬБА

        if (Input.GetMouseButtonDown(0) &&
            Time.time >= nextFireTime &&
            !isReloading)
        {
            if (ammoUI_Shotgun != null &&
                ammoUI_Shotgun.IsEmpty)
            {
                if (emptyClickSound != null &&
                    playerAudioSource != null)
                {
                    playerAudioSource.PlayOneShot(
                        emptyClickSound,
                        volume
                    );
                }

                nextFireTime = Time.time + 0.2f;
                return;
            }

            // Фиксированный КД 0.4 секунды.
            nextFireTime = Time.time + FireCooldown;

            StartCoroutine(Shoot());
        }
    }

    private bool TryGetBulletHit(
        Ray ray,
        out RaycastHit nearestHit)
    {
        nearestHit = default;

        RaycastHit[] hits = Physics.RaycastAll(
            ray,
            weaponRange,
            Physics.AllLayers,
            QueryTriggerInteraction.Ignore
        );

        float nearestDistance = Mathf.Infinity;
        bool found = false;

        foreach (RaycastHit hit in hits)
        {
            int layer = hit.collider.gameObject.layer;

            if (layer == 2)
                continue;

            if ((bulletIgnoreLayers.value & (1 << layer)) != 0)
                continue;

            if (playerInventory != null &&
                hit.collider.transform.IsChildOf(
                    playerInventory.transform))
            {
                continue;
            }

            if (hit.distance < nearestDistance)
            {
                nearestDistance = hit.distance;
                nearestHit = hit;
                found = true;
            }
        }

        return found;
    }

    IEnumerator ReloadRoutine()
    {
        isReloading = true;

        if (reloadSound != null &&
            weaponAudioSource != null)
        {
            weaponAudioSource.PlayOneShot(
                reloadSound,
                volume
            );
        }

        yield return new WaitForSeconds(reloadTime);

        if (CanUseWeapon() &&
            playerInventory != null &&
            ammoUI_Shotgun != null)
        {
            int currentMagazine =
                ammoUI_Shotgun.CurrentAmmo;

            int needed =
                ammoUI_Shotgun.maxAmmo - currentMagazine;

            if (needed > 0)
            {
                int availableAmmo =
                    playerInventory.GetItemCount(ammoItemName);

                if (availableAmmo > 0)
                {
                    int toLoad =
                        Mathf.Min(needed, availableAmmo);

                    playerInventory.RemoveItem(
                        ammoItemName,
                        toLoad
                    );

                    ammoUI_Shotgun.SetAmmo(
                        currentMagazine + toLoad
                    );

                    Debug.Log(
                        "Заряжено патронов: " + toLoad
                    );
                }
            }
        }

        isReloading = false;
    }

    IEnumerator Shoot()
    {
        if (!CanUseWeapon())
            yield break;

        if (fpsCam == null || muzzlePoint == null)
            yield break;

        if (ammoUI_Shotgun != null)
            ammoUI_Shotgun.SpendAmmo(1);

        if (shootSound != null &&
            playerAudioSource != null)
        {
            playerAudioSource.PlayOneShot(
                shootSound,
                volume
            );
        }

        if (muzzleFlashLight != null || flashSprite != null)
            StartCoroutine(FlashEffect());

        if (lineRenderer != null)
        {
            lineRenderer.enabled = true;
            lineRenderer.positionCount = pelletCount * 2;
        }

        Vector3 cameraAimPoint =
            fpsCam.transform.position +
            fpsCam.transform.forward * weaponRange;

        float currentSpread =
            isAiming ? aimSpreadAngle : spreadAngle;

        int index = 0;

        for (int i = 0; i < pelletCount; i++)
        {
            float randomX = Random.Range(
                -currentSpread,
                currentSpread
            );

            float randomY = Random.Range(
                -currentSpread,
                currentSpread
            );

            Vector3 baseDir =
                (cameraAimPoint - muzzlePoint.position).normalized;

            Quaternion spreadRot =
                Quaternion.Euler(randomX, randomY, 0);

            Vector3 pelletDir =
                spreadRot * baseDir;

            Ray pelletRay =
                new Ray(muzzlePoint.position, pelletDir);

            RaycastHit hit;

            Vector3 endPoint;

            if (TryGetBulletHit(pelletRay, out hit))
            {
                endPoint = hit.point;

                hit.collider.SendMessageUpwards(
                    "TakeDamage",
                    (float)damage,
                    SendMessageOptions.DontRequireReceiver
                );
            }
            else
            {
                endPoint =
                    pelletRay.origin +
                    pelletDir * weaponRange;
            }

            if (lineRenderer != null)
            {
                lineRenderer.SetPosition(
                    index,
                    muzzlePoint.position
                );

                lineRenderer.SetPosition(
                    index + 1,
                    endPoint
                );

                index += 2;
            }
        }

        yield return new WaitForSeconds(0.1f);

        if (lineRenderer != null)
        {
            lineRenderer.enabled = false;
            lineRenderer.positionCount = 0;
        }
    }

    IEnumerator FlashEffect()
    {
        if (muzzleFlashLight != null)
            muzzleFlashLight.intensity = flashIntensity;

        if (flashSprite != null)
        {
            flashSprite.enabled = true;

            flashSprite.transform.localRotation =
                Quaternion.Euler(
                    0,
                    0,
                    Random.Range(0f, 360f)
                );

            float scaleMultiplier =
                Random.Range(0.8f, 1.2f) *
                flashScaleMultiplier;

            flashSprite.transform.localScale =
                Vector3.one * scaleMultiplier;
        }

        yield return new WaitForSeconds(flashDuration);

        if (muzzleFlashLight != null)
            muzzleFlashLight.intensity = 0f;

        if (flashSprite != null)
            flashSprite.enabled = false;
    }
}