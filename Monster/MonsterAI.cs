
using UnityEngine;
using UnityEngine.AI;

public class MonsterAI : MonoBehaviour
{
    [Header("Настройки погони")]
    public float chaseDistance = 20f;
    public float attackDistance = 2f;
    public float attackCooldown = 1.5f;
    public float damage = 15f;

    [Header("Задержка перед началом")]
    public float startDelay = 1f;

    [Header("Задержка перед стрельбой")]
    public float shootingDelay = 1f;

    [Header("Скрипт стрельбы из дробовика")]
    public Behaviour shotgunShootingScript;

    [Header("Ссылки")]
    public Transform player;

    [Header("Исчезновение после закрытия склада")]
    public float despawnDelay = 120f;

    private NavMeshAgent agent;
    private float lastAttackTime = 0f;

    private bool despawnStarted = false;
    private float despawnTimer = 0f;

    private bool canAct = false;
    private bool canShoot = false;

    private float startTimer = 0f;
    private float shootingTimer = 0f;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
    }

    void OnEnable()
    {
        canAct = false;
        canShoot = false;

        startTimer = 0f;
        shootingTimer = 0f;

        if (shotgunShootingScript != null)
            shotgunShootingScript.enabled = false;

        if (agent != null)
        {
            agent.isStopped = true;
        }
    }

    void Start()
    {
        if (player == null)
        {
            GameObject playerObj =
                GameObject.FindGameObjectWithTag("Player");

            if (playerObj != null)
                player = playerObj.transform;
        }
    }

    void Update()
    {
        // Таймер исчезновения
        if (despawnStarted)
        {
            despawnTimer += Time.deltaTime;

            if (despawnTimer >= despawnDelay)
            {
                Destroy(gameObject);
                return;
            }
        }

        if (player == null || agent == null)
            return;

        if (!agent.isOnNavMesh)
            return;

        // Первая задержка: монстр стоит на месте
        if (!canAct)
        {
            startTimer += Time.deltaTime;
            agent.isStopped = true;

            if (startTimer >= startDelay)
            {
                canAct = true;
                agent.isStopped = false;

                Debug.Log("Монстр начал преследование!");
            }
            else
            {
                return;
            }
        }

        // Вторая задержка: разрешаем стрельбу
        if (!canShoot)
        {
            shootingTimer += Time.deltaTime;

            if (shootingTimer >= shootingDelay)
            {
                canShoot = true;

                if (shotgunShootingScript != null)
                    shotgunShootingScript.enabled = true;

                Debug.Log("Монстр получил разрешение стрелять!");
            }
        }

        float distance =
            Vector3.Distance(transform.position, player.position);

        // Преследование игрока
        if (distance <= chaseDistance)
        {
            agent.isStopped = false;
            agent.SetDestination(player.position);

            // Атака игрока
            if (distance <= attackDistance)
            {
                if (Time.time - lastAttackTime >= attackCooldown)
                {
                    lastAttackTime = Time.time;
                    AttackPlayer();
                }
            }
        }
        else
        {
            agent.SetDestination(transform.position);
        }
    }

    public void StartDespawnTimer()
    {
        if (despawnStarted)
            return;

        despawnStarted = true;
        despawnTimer = 0f;

        Debug.Log("Монстр исчезнет через " + despawnDelay + " секунд!");
    }

    public void CancelDespawnTimer()
    {
        despawnStarted = false;
        despawnTimer = 0f;
    }

    void AttackPlayer()
    {
        Debug.Log("Монстр атакует!");

        PlayerHealth playerHealth =
            player.GetComponent<PlayerHealth>();

        if (playerHealth != null)
        {
            playerHealth.TakeDamage(damage);
        }
    }
}
