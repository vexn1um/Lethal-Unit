
using UnityEngine;
using System.Collections.Generic;

public class MeleeWeapon : MonoBehaviour
{
    [Header("Тайминги атаки")]
    public float windUpTime = 0.2f;
    public float strikeTime = 0.08f;
    public float holdTime = 0.1f;
    public float returnTime = 0.3f;
    public float cooldown = 0.4f;

    [Header("Позиции в руке")]
    public Vector3 idlePos = new Vector3(0f, 0.1f, 0.3f);
    public Vector3 idleRot = Vector3.zero;

    public Vector3 windUpPos = new Vector3(0.1f, 0.7f, -0.3f);
    public Vector3 windUpRot = new Vector3(-90f, 30f, 0f);

    public Vector3 strikePos = new Vector3(-0.2f, -0.4f, 0.6f);
    public Vector3 strikeRot = new Vector3(60f, -45f, 30f);

    [Header("Анимация доставания")]
    public float drawDuration = 0.35f;
    public Vector3 drawStartOffset = new Vector3(0f, -0.5f, -0.4f);
    public Vector3 drawStartRotation = new Vector3(35f, 0f, 0f);

    [Header("Урон и попадание")]
    public float damage = 25f;
    public Transform hitPoint;
    public float hitRadius = 0.35f;
    public LayerMask monsterLayers = ~0;

    [Header("Звуки")]
    public AudioClip swingSound;

    [Range(0f, 1f)]
    public float swingVolume = 1f;

    public AudioClip hitSound;

    [Range(0f, 1f)]
    public float hitVolume = 1f;

    private bool isAttacking;
    private bool isInHand;
    private bool isDrawing;

    private float drawTimer;
    private float timer;
    private float currentCooldown;

    private int phase;

    private Vector3 trueOriginalPos;
    private Quaternion trueOriginalRot;

    private AudioSource audioSource;

    private HashSet<MonsterHealth> hitMonsters =
        new HashSet<MonsterHealth>();

    private void Start()
    {
        audioSource = GetComponent<AudioSource>();

        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.spatialBlend = 1f;
        audioSource.minDistance = 2f;
        audioSource.maxDistance = 15f;
        audioSource.playOnAwake = false;
    }

    public void OnEquip()
    {
        trueOriginalPos = transform.localPosition;
        trueOriginalRot = transform.localRotation;

        isInHand = true;
        isAttacking = false;
        isDrawing = true;

        drawTimer = 0f;
        phase = 0;
        timer = 0f;

        hitMonsters.Clear();

        transform.localPosition = idlePos + drawStartOffset;

        transform.localRotation =
            Quaternion.Euler(idleRot + drawStartRotation);
    }

    public void OnUnequip()
    {
        isInHand = false;
        isAttacking = false;
        isDrawing = false;

        drawTimer = 0f;
        phase = 0;
        timer = 0f;

        hitMonsters.Clear();

        transform.localPosition = trueOriginalPos;
        transform.localRotation = trueOriginalRot;
    }

    private void Update()
    {
        if (!isInHand)
            return;

        if (currentCooldown > 0f)
            currentCooldown -= Time.deltaTime;

        // Доставание обычного ножа.
        if (isDrawing)
        {
            drawTimer += Time.deltaTime;

            float p = drawDuration > 0f
                ? Mathf.Clamp01(drawTimer / drawDuration)
                : 1f;

            float curve = Mathf.SmoothStep(0f, 1f, p);

            transform.localPosition = Vector3.Lerp(
                idlePos + drawStartOffset,
                idlePos,
                curve
            );

            transform.localRotation = Quaternion.Slerp(
                Quaternion.Euler(idleRot + drawStartRotation),
                Quaternion.Euler(idleRot),
                curve
            );

            if (p >= 1f)
            {
                isDrawing = false;

                transform.localPosition = idlePos;
                transform.localRotation =
                    Quaternion.Euler(idleRot);
            }

            return;
        }

        // Ожидание.
        if (!isAttacking)
        {
            transform.localPosition = Vector3.Lerp(
                transform.localPosition,
                idlePos,
                Time.deltaTime * 10f
            );

            transform.localRotation = Quaternion.Slerp(
                transform.localRotation,
                Quaternion.Euler(idleRot),
                Time.deltaTime * 10f
            );

            return;
        }

        timer += Time.deltaTime;

        // ФАЗА 1 — ЗАМАХ.
        if (phase == 1)
        {
            float p = windUpTime > 0f
                ? Mathf.Clamp01(timer / windUpTime)
                : 1f;

            float curve = Mathf.SmoothStep(0f, 1f, p);

            transform.localPosition = Vector3.Lerp(
                idlePos,
                windUpPos,
                curve
            );

            transform.localRotation = Quaternion.Slerp(
                Quaternion.Euler(idleRot),
                Quaternion.Euler(windUpRot),
                curve
            );

            if (p >= 1f)
            {
                phase = 2;
                timer = 0f;
            }
        }

        // ФАЗА 2 — УДАР И ПРОВЕРКА ПОПАДАНИЯ.
        else if (phase == 2)
        {
            float p = strikeTime > 0f
                ? Mathf.Clamp01(timer / strikeTime)
                : 1f;

            CheckForHit();

            float curve = 1f - Mathf.Pow(1f - p, 4f);

            transform.localPosition = Vector3.Lerp(
                windUpPos,
                strikePos,
                curve
            );

            transform.localRotation = Quaternion.Slerp(
                Quaternion.Euler(windUpRot),
                Quaternion.Euler(strikeRot),
                curve
            );

            if (p >= 1f)
            {
                phase = 3;
                timer = 0f;
            }
        }

        // ФАЗА 3 — УДЕРЖАНИЕ.
        else if (phase == 3)
        {
            if (timer >= holdTime)
            {
                phase = 4;
                timer = 0f;
            }
        }

        // ФАЗА 4 — ВОЗВРАЩЕНИЕ.
        else if (phase == 4)
        {
            float p = returnTime > 0f
                ? Mathf.Clamp01(timer / returnTime)
                : 1f;

            float curve = Mathf.SmoothStep(0f, 1f, p);

            transform.localPosition = Vector3.Lerp(
                strikePos,
                idlePos,
                curve
            );

            transform.localRotation = Quaternion.Slerp(
                Quaternion.Euler(strikeRot),
                Quaternion.Euler(idleRot),
                curve
            );

            if (p >= 1f)
            {
                isAttacking = false;
                phase = 0;
                timer = 0f;
            }
        }
    }

    public void Swing()
    {
        if (!isInHand || isDrawing)
            return;

        if (isAttacking || currentCooldown > 0f)
            return;

        isAttacking = true;
        phase = 1;
        timer = 0f;

        currentCooldown = cooldown;

        hitMonsters.Clear();

        if (swingSound != null && audioSource != null)
        {
            audioSource.pitch = Random.Range(0.95f, 1.05f);

            audioSource.PlayOneShot(
                swingSound,
                swingVolume
            );
        }
    }

    private void CheckForHit()
    {
        Vector3 position = hitPoint != null
            ? hitPoint.position
            : transform.position;

        Collider[] hits = Physics.OverlapSphere(
            position,
            hitRadius,
            monsterLayers
        );

        foreach (Collider hit in hits)
        {
            MonsterHealth monster =
                hit.GetComponentInParent<MonsterHealth>();

            if (monster == null)
                continue;

            if (hitMonsters.Contains(monster))
                continue;

            hitMonsters.Add(monster);

            monster.TakeDamage(damage);

            if (hitSound != null && audioSource != null)
            {
                audioSource.pitch = Random.Range(0.9f, 1.1f);

                audioSource.PlayOneShot(
                    hitSound,
                    hitVolume
                );
            }

            Debug.Log("Нож попал по монстру!");
        }
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 position = hitPoint != null
            ? hitPoint.position
            : transform.position;

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(position, hitRadius);
    }
}
