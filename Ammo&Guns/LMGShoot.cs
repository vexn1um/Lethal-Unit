
using UnityEngine;
using System.Collections;

public class LMGShoot : MonoBehaviour
{
    [Header("Настройки стрельбы")]
    public float fireRate = 0.166f;
    public float weaponRange = 100f;
    public int damage = 13;

    [Header("Разброс")]
    public float spreadAngle = 2.5f;
    public float aimSpreadAngle = 0.5f;

    [Header("Прицеливание (ADS)")]
    public Vector3 aimPosition = new Vector3(0f, 0f, 0f);
    public float aimSpeed = 10f;

    [Header("Игнорирование препятствий для пуль")]
    public LayerMask bulletIgnoreLayers;

    [Header("Ссылки")]
    public Transform muzzlePoint;
    public LineRenderer lineRenderer;
    public AmmoUI ammoUI;
    public SpriteRenderer flashSprite;

    [Header("Звуки")]
    public AudioClip shootSound;
    public AudioClip reloadSound;
    public AudioClip emptyClickSound;
    [Range(0f, 1f)] public float volume = 1f;

    [Header("Перезарядка")]
    public float reloadTime = 2f;
    public string ammoItemName = "Ammo_762";
    public int maxMagazine = 50;

    [Header("Вспышка")]
    public Color flashColor = new Color(1f, 0.8f, 0.2f, 1f);
    public float flashIntensity = 5f;
    public float flashDuration = 0.05f;

    private bool isReloading = false;
    private bool isAiming = false;

    private Camera fpsCam;
    private float nextFireTime = 0f;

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
            lineRenderer.startWidth = 0.05f;
            lineRenderer.endWidth = 0.02f;
        }

        weaponAudioSource = GetComponent<AudioSource>();

        if (weaponAudioSource == null)
            weaponAudioSource = gameObject.AddComponent<AudioSource>();

        weaponAudioSource.playOnAwake = false;
        weaponAudioSource.spatialBlend = 0f;

        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (player != null)
        {
            playerInventory = player.GetComponent<InventorySystem>();

            playerAudioSource = player.GetComponent<AudioSource>();

            if (playerAudioSource == null)
            {
                playerAudioSource = player.AddComponent<AudioSource>();
                playerAudioSource.playOnAwake = false;
                playerAudioSource.spatialBlend = 0f;
            }
        }

        if (muzzlePoint != null)
        {
            GameObject lightObj = new GameObject("MuzzleFlashLight");

            lightObj.transform.SetParent(muzzlePoint);
            lightObj.transform.localPosition = Vector3.zero;

            muzzleFlashLight = lightObj.AddComponent<Light>();

            muzzleFlashLight.type = LightType.Point;
            muzzleFlashLight.range = 3f;
            muzzleFlashLight.color = flashColor;
            muzzleFlashLight.intensity = 0f;
        }

        if (ammoUI == null)
            ammoUI = FindAnyObjectByType<AmmoUI>();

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

        if (ammoUI != null)
            ammoUI.HideUI();

        if (lineRenderer != null)
            lineRenderer.enabled = false;

        StopAllCoroutines();

        if (muzzleFlashLight != null)
            muzzleFlashLight.intensity = 0f;

        if (flashSprite != null)
            flashSprite.enabled = false;
    }

    void UpdateAmmoUI()
    {
        if (ammoUI == null)
            return;

        if (playerInventory != null &&
            playerInventory.IsLMGInHand(this))
        {
            ammoUI.ShowUI();
        }
        else
        {
            ammoUI.HideUI();
        }
    }

    bool CanUseWeapon()
    {
        return playerInventory != null &&
               playerInventory.IsLMGInHand(this);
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

            if (ammoUI != null)
                ammoUI.HideUI();

            return;
        }

        if (ammoUI != null)
            ammoUI.ShowUI();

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
            int availableAmmo =
                playerInventory.GetItemCount(ammoItemName);

            int currentMag =
                ammoUI != null ? ammoUI.CurrentAmmo : 0;

            int needed = maxMagazine - currentMag;

            if (needed <= 0)
                return;

            if (availableAmmo <= 0)
            {
                Debug.Log("Нет патронов в инвентаре!");
                return;
            }

            StartCoroutine(ReloadRoutine());
        }

        // СТРЕЛЬБА

        if (Input.GetMouseButton(0) &&
            Time.time >= nextFireTime &&
            !isReloading)
        {
            if (ammoUI != null && ammoUI.IsEmpty)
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

            nextFireTime = Time.time + fireRate;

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

        Debug.Log("Перезарядка...");

        yield return new WaitForSeconds(reloadTime);

        if (CanUseWeapon() &&
            playerInventory != null &&
            ammoUI != null)
        {
            int currentMagazine = ammoUI.CurrentAmmo;
            int needed = maxMagazine - currentMagazine;

            if (needed > 0)
            {
                int availableAmmo =
                    playerInventory.GetItemCount(ammoItemName);

                if (availableAmmo > 0)
                {
                    int toLoad = Mathf.Min(
                        needed,
                        availableAmmo
                    );

                    playerInventory.RemoveItem(
                        ammoItemName,
                        toLoad
                    );

                    ammoUI.SetAmmo(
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

        if (ammoUI != null)
            ammoUI.SpendAmmo(1);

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

        Ray cameraRay = fpsCam.ViewportPointToRay(
            new Vector3(0.5f, 0.5f, 0)
        );

        Vector3 aimPoint =
            cameraRay.origin +
            cameraRay.direction * weaponRange;

        Vector3 baseDirection =
            (aimPoint - muzzlePoint.position).normalized;

        float currentSpread =
            isAiming ? aimSpreadAngle : spreadAngle;

        Vector3 spreadDirection = baseDirection;

        if (currentSpread > 0)
        {
            float randomX = Random.Range(
                -currentSpread,
                currentSpread
            );

            float randomY = Random.Range(
                -currentSpread,
                currentSpread
            );

            Quaternion spreadRotation =
                Quaternion.Euler(randomX, randomY, 0);

            spreadDirection = spreadRotation * baseDirection;
        }

        Ray shootRay = new Ray(
            muzzlePoint.position,
            spreadDirection
        );

        RaycastHit hit;

        Vector3 hitPoint;

        if (TryGetBulletHit(shootRay, out hit))
        {
            hitPoint = hit.point;

            // НАНЕСЕНИЕ УРОНА БЕЗ EnemyHealth

            hit.collider.SendMessageUpwards(
                "TakeDamage",
                (float)damage,
                SendMessageOptions.DontRequireReceiver
            );
        }
        else
        {
            hitPoint =
                shootRay.origin +
                shootRay.direction * weaponRange;
        }

        if (lineRenderer != null)
        {
            lineRenderer.enabled = true;

            lineRenderer.SetPosition(
                0,
                muzzlePoint.position
            );

            lineRenderer.SetPosition(
                1,
                hitPoint
            );

            yield return new WaitForSeconds(0.05f);

            lineRenderer.enabled = false;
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

            flashSprite.transform.localScale =
                Vector3.one * Random.Range(0.8f, 1.2f);
        }

        yield return new WaitForSeconds(flashDuration);

        if (muzzleFlashLight != null)
            muzzleFlashLight.intensity = 0f;

        if (flashSprite != null)
            flashSprite.enabled = false;
    }
}
