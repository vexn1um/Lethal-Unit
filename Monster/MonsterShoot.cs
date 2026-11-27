using UnityEngine;
using System.Collections;

public class MonsterShoot : MonoBehaviour
{
    [Header("Оружие")]
    public GameObject weaponPrefab; 
    public Transform weaponPoint;   

    [Header("Настройки стрельбы")]
    public float fireRate = 1.5f;   
    public float damagePerPellet = 10f; // Урон за один луч (6 лучей = 60 урона)
    public float shootRange = 30f;  

    [Header("Дробь (Pellet)")]
    public int pelletCount = 6; 
    public float spreadAngle = 8f; 

    [Header("Перезарядка")]
    public int maxMagazine = 2; 
    public float reloadTime = 2.5f;
    private int currentAmmo;
    private bool isReloading = false;

    [Header("Звуки")]
    public AudioClip shootSound; 
    public AudioClip reloadSound; 
    [Range(0f, 1f)] public float volume = 1f;

    [Header("Поворотливость монстра")]
    public float turnSpeed = 720f; 

    private Transform player;
    private float nextFireTime = 0f;
    private GameObject currentWeapon;
    private LineRenderer weaponLineRenderer;
    private Light muzzleFlashLight;
    private AudioSource audioSource;
    private Transform muzzlePoint; 

    void Start()
    {
        currentAmmo = maxMagazine;

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) player = playerObj.transform;

        UnityEngine.AI.NavMeshAgent agent = GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (agent != null) agent.angularSpeed = turnSpeed;

        if (weaponPrefab != null && weaponPoint != null)
        {
            currentWeapon = Instantiate(weaponPrefab, weaponPoint);
            currentWeapon.transform.localPosition = Vector3.zero;
            currentWeapon.transform.localRotation = Quaternion.identity;

            Destroy(currentWeapon.GetComponent<ShotgunShoot>());
            Destroy(currentWeapon.GetComponent<LootItem>());
            Destroy(currentWeapon.GetComponent<AmmoBox>());

            foreach (Transform child in currentWeapon.GetComponentsInChildren<Transform>())
            {
                if (child.name.Contains("Loot_Canvas")) Destroy(child.gameObject);
            }

            muzzlePoint = currentWeapon.transform.Find("MuzzlePoint");
            if (muzzlePoint == null)
            {
                GameObject newMuzzle = new GameObject("MuzzlePoint");
                newMuzzle.transform.SetParent(currentWeapon.transform);
                newMuzzle.transform.localPosition = new Vector3(0, 0, 0.5f); 
                muzzlePoint = newMuzzle.transform;
            }

            audioSource = currentWeapon.GetComponent<AudioSource>();
            if (audioSource == null) audioSource = currentWeapon.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f;
            audioSource.minDistance = 3f;
            audioSource.maxDistance = 30f;

            weaponLineRenderer = currentWeapon.GetComponent<LineRenderer>();
            if (weaponLineRenderer == null)
                weaponLineRenderer = currentWeapon.AddComponent<LineRenderer>();

            weaponLineRenderer.startWidth = 0.05f;
            weaponLineRenderer.endWidth = 0.02f;
            weaponLineRenderer.material = new Material(Shader.Find("Unlit/Color"));
            weaponLineRenderer.material.color = new Color(1f, 0.5f, 0f); 
            weaponLineRenderer.enabled = false;

            GameObject flashObj = new GameObject("MonsterMuzzleFlash");
            flashObj.transform.SetParent(muzzlePoint);
            flashObj.transform.localPosition = Vector3.zero;
            muzzleFlashLight = flashObj.AddComponent<Light>();
            muzzleFlashLight.type = LightType.Point;
            muzzleFlashLight.range = 4f;
            muzzleFlashLight.color = new Color(1f, 0.5f, 0f);
            muzzleFlashLight.intensity = 0f;
        }
    }

    void Update()
    {
        if (player == null || currentWeapon == null || isReloading) return;

        float distance = Vector3.Distance(transform.position, player.position);

        if (distance <= shootRange && Time.time >= nextFireTime)
        {
            if (currentAmmo <= 0)
            {
                StartCoroutine(ReloadRoutine());
                return;
            }

            nextFireTime = Time.time + fireRate;
            StartCoroutine(Shoot());
        }
    }

    IEnumerator Shoot()
    {
        currentAmmo--;

        if (shootSound != null && audioSource != null)
            audioSource.PlayOneShot(shootSound, volume);

        if (muzzleFlashLight != null)
            StartCoroutine(FlashEffect());

        if (weaponLineRenderer != null && muzzlePoint != null)
        {
            weaponLineRenderer.enabled = true;
            weaponLineRenderer.positionCount = pelletCount * 2;

            Vector3 targetPoint = player.position + Vector3.up * 1.0f; 
            int index = 0;

            int hitCount = 0; // Считаем попадания

            for (int i = 0; i < pelletCount; i++)
            {
                float randomX = Random.Range(-spreadAngle, spreadAngle);
                float randomY = Random.Range(-spreadAngle, spreadAngle);
                
                Vector3 baseDir = (targetPoint - muzzlePoint.position).normalized;
                Quaternion spreadRot = Quaternion.Euler(randomX, randomY, 0);
                Vector3 pelletDir = spreadRot * baseDir;

                Ray pelletRay = new Ray(muzzlePoint.position, pelletDir);
                RaycastHit hit;
                Vector3 endPoint;

                if (Physics.Raycast(pelletRay, out hit, shootRange))
                {
                    endPoint = hit.point;

                    // Проверяем, попали ли в игрока
                    if (hit.collider.CompareTag("Player"))
                    {
                        hitCount++;
                    }
                }
                else
                {
                    endPoint = pelletRay.origin + pelletDir * shootRange;
                }

                weaponLineRenderer.SetPosition(index, muzzlePoint.position);
                weaponLineRenderer.SetPosition(index + 1, endPoint);
                index += 2;
            }

            // Наносим урон за каждое попадание
            if (hitCount > 0)
            {
                PlayerHealth playerHealth = player.GetComponent<PlayerHealth>();
                if (playerHealth != null)
                {
                    float totalDamage = hitCount * damagePerPellet;
                    playerHealth.TakeDamage(totalDamage);
                    Debug.Log($"Монстр попал {hitCount} раз(а). Урон: {totalDamage}");
                }
            }
        }

        yield return new WaitForSeconds(0.1f);

        if (weaponLineRenderer != null) weaponLineRenderer.enabled = false;
    }

    IEnumerator ReloadRoutine()
    {
        isReloading = true;
        
        if (reloadSound != null && audioSource != null)
            audioSource.PlayOneShot(reloadSound, volume);

        Debug.Log("Монстр перезаряжается...");
        yield return new WaitForSeconds(reloadTime);

        currentAmmo = maxMagazine;
        Debug.Log("Монстр перезарядился! Патронов: " + currentAmmo);
        
        isReloading = false;
    }

    IEnumerator FlashEffect()
    {
        if (muzzleFlashLight != null)
            muzzleFlashLight.intensity = 5f;

        yield return new WaitForSeconds(0.08f);

        if (muzzleFlashLight != null)
            muzzleFlashLight.intensity = 0f;
    }
}