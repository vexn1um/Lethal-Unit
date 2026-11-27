
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class KarambitAnimation : MonoBehaviour
{
    [Header("Положение в руке")]

    public Vector3 idlePosition = new Vector3(
        0.02031825f, -0.01785829f, -0.02833138f
    );

    public Vector3 idleRotation = new Vector3(
        91.35101f, -147.949f, 106.982f
    );

    [Header("Анимация доставания")]

    public float drawDuration = 0.85f;
    public float drawSpinTurns = -1f;

    public Vector3 drawStartOffset =
        new Vector3(0f, -0.5f, -0.3f);

    public Vector3 drawStartRotation =
        new Vector3(70f, 0f, 70f);

    [Range(0.1f, 0.95f)]
    public float spinEndPoint = 0.72f;

    public float horizontalTransitionDuration = 0.12f;

    [Header("ПКМ - Удар керамбитом")]

    public float attackDuration = 0.42f;

    public Vector3 attackPosition = new Vector3(
        0.02611431f, 0.1907311f, -0.1942503f
    );

    public Vector3 attackRotation = new Vector3(
        -11.624f, 180f, -90f
    );

    [Header("Подготовка удара")]

    public float windupDuration = 0.08f;

    public Vector3 windupOffset =
        new Vector3(0f, -0.025f, 0.04f);

    public Vector3 windupRotation =
        new Vector3(8f, 0f, 8f);

    [Header("Основной выпад")]

    public float thrustDuration = 0.13f;

    public Vector3 thrustPosition =
        new Vector3(0f, 0.025f, 0.24f);

    [Tooltip("Дополнительный разворот ножа во время выпада")]
    public Vector3 thrustRotation =
        new Vector3(-18f, 65f, 95f);

    [Header("Возвращение")]

    public float attackReturnDuration = 0.18f;
    public float cooldown = 0.4f;

    [Header("Звук")]

    public AudioClip drawSound;
    public AudioClip swingSound;
    public AudioClip hitSound;

    [Range(0f, 1f)]
    public float soundVolume = 1f;

    [Header("Урон")]

    public float damage = 25f;
    public Transform hitPoint;
    public float hitRadius = 0.35f;
    public LayerMask monsterLayers = ~0;

    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private Quaternion idleBaseRotation;

    private bool isEquipped;
    private bool isDrawing;
    private bool isAttacking;

    private float nextAttackTime;

    private AudioSource audioSource;

    private Coroutine drawCoroutine;
    private Coroutine attackCoroutine;

    private HashSet<MonsterHealth> hitMonsters =
        new HashSet<MonsterHealth>();

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();

        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 1f;
        audioSource.minDistance = 2f;
        audioSource.maxDistance = 15f;

        originalPosition = transform.localPosition;
        originalRotation = transform.localRotation;
    }

    private void Update()
    {
        if (Input.GetMouseButtonDown(1))
            Swing();
    }

    public void OnEquip()
    {
        if (isEquipped)
            return;

        isEquipped = true;

        originalPosition = transform.localPosition;
        originalRotation = transform.localRotation;

        idleBaseRotation = Quaternion.Euler(idleRotation);

        if (drawCoroutine != null)
            StopCoroutine(drawCoroutine);

        drawCoroutine = StartCoroutine(DrawAnimation());
    }

    public void OnUnequip()
    {
        isEquipped = false;
        isDrawing = false;
        isAttacking = false;

        if (drawCoroutine != null)
            StopCoroutine(drawCoroutine);

        if (attackCoroutine != null)
            StopCoroutine(attackCoroutine);

        drawCoroutine = null;
        attackCoroutine = null;

        transform.localPosition = originalPosition;
        transform.localRotation = originalRotation;

        hitMonsters.Clear();
    }

    private IEnumerator DrawAnimation()
    {
        isDrawing = true;

        if (drawSound != null)
            PlaySound(drawSound);

        float duration = Mathf.Max(0.01f, drawDuration);
        float elapsed = 0f;

        Vector3 startPosition =
            idlePosition + drawStartOffset;

        Quaternion startTilt =
            Quaternion.Euler(drawStartRotation);

        transform.localPosition = startPosition;
        transform.localRotation = startTilt * originalRotation;

        float spinFinishedTime = duration * spinEndPoint;

        float transitionDuration = Mathf.Max(
            0.01f, horizontalTransitionDuration
        );

        while (elapsed < duration)
        {
            if (!isEquipped)
                yield break;

            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            float spinProgress = Mathf.Clamp01(
                t / Mathf.Max(0.01f, spinEndPoint)
            );

            float spinAngle = drawSpinTurns * 360f *
                Mathf.SmoothStep(0f, 1f, spinProgress);

            Quaternion tiltRotation = Quaternion.Slerp(
                startTilt,
                Quaternion.identity,
                smoothT
            );

            Quaternion spinRotation = Quaternion.AngleAxis(
                spinAngle,
                Vector3.forward
            );

            Quaternion animatedRotation =
                spinRotation * tiltRotation * originalRotation;

            float transitionElapsed = Mathf.Max(
                0f, elapsed - spinFinishedTime
            );

            float settleT = Mathf.Clamp01(
                transitionElapsed / transitionDuration
            );

            settleT = Mathf.SmoothStep(0f, 1f, settleT);

            transform.localRotation = Quaternion.Slerp(
                animatedRotation,
                idleBaseRotation,
                settleT
            );

            transform.localPosition = Vector3.Lerp(
                startPosition,
                idlePosition,
                smoothT
            );

            yield return null;
        }

        transform.localPosition = idlePosition;
        transform.localRotation = idleBaseRotation;

        isDrawing = false;
        drawCoroutine = null;
    }

    public void Swing()
    {
        if (!isEquipped ||
            isDrawing ||
            isAttacking ||
            Time.time < nextAttackTime)
            return;

        attackCoroutine = StartCoroutine(AttackAnimation());
    }

    private IEnumerator AttackAnimation()
    {
        isAttacking = true;
        hitMonsters.Clear();
        nextAttackTime = Time.time + cooldown;

        if (swingSound != null)
            PlaySound(swingSound);

        Vector3 startPosition = idlePosition;
        Quaternion startRotation = idleBaseRotation;

        Vector3 preparePosition =
            startPosition + windupOffset;

        Quaternion prepareRotation =
            startRotation * Quaternion.Euler(windupRotation);

        float elapsed = 0f;

        // Подготовка
        while (elapsed < windupDuration)
        {
            if (!isEquipped)
                yield break;

            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / Mathf.Max(0.01f, windupDuration)
            );

            t = Mathf.SmoothStep(0f, 1f, t);

            transform.localPosition = Vector3.Lerp(
                startPosition, preparePosition, t
            );

            transform.localRotation = Quaternion.Slerp(
                startRotation, prepareRotation, t
            );

            yield return null;
        }

        // Выпад и усиленный разворот
        Vector3 peakPosition =
            preparePosition + thrustPosition;

        Quaternion peakRotation =
            prepareRotation * Quaternion.Euler(thrustRotation);

        elapsed = 0f;

        while (elapsed < thrustDuration)
        {
            if (!isEquipped)
                yield break;

            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / Mathf.Max(0.01f, thrustDuration)
            );

            float curve = 1f - Mathf.Pow(1f - t, 3f);

            transform.localPosition = Vector3.Lerp(
                preparePosition, peakPosition, curve
            );

            transform.localRotation = Quaternion.Slerp(
                prepareRotation, peakRotation, curve
            );

            CheckForHit();

            yield return null;
        }

        transform.localPosition = peakPosition;
        transform.localRotation = peakRotation;

        // Возвращение
        elapsed = 0f;

        while (elapsed < attackReturnDuration)
        {
            if (!isEquipped)
                yield break;

            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / Mathf.Max(0.01f, attackReturnDuration)
            );

            t = Mathf.SmoothStep(0f, 1f, t);

            transform.localPosition = Vector3.Lerp(
                peakPosition, idlePosition, t
            );

            transform.localRotation = Quaternion.Slerp(
                peakRotation, idleBaseRotation, t
            );

            yield return null;
        }

        transform.localPosition = idlePosition;
        transform.localRotation = idleBaseRotation;

        isAttacking = false;
        attackCoroutine = null;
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

            if (monster == null ||
                hitMonsters.Contains(monster))
                continue;

            hitMonsters.Add(monster);
            monster.TakeDamage(damage);

            if (hitSound != null)
                PlaySound(hitSound);

            Debug.Log("Керамбит попал по монстру!");
        }
    }

    private void PlaySound(AudioClip clip)
    {
        if (audioSource == null || clip == null)
            return;

        audioSource.pitch = Random.Range(0.95f, 1.05f);
        audioSource.PlayOneShot(clip, soundVolume);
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
