using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class BotController : MonoBehaviour
{
    [Header("Bot Settings")]
    public float moveSpeed = 1.2f;
    public float attackRange = 1.5f;
    public float attackInterval = 2f;
    public int damagePerAttack = 10;
    public float rotateSpeed = 3f;

    [Header("Effects")]
    public GameObject hitEffectPrefab;
    public GameObject deathEffectPrefab;
    public AudioClip deathSound;
    public AudioClip attackSound;

    // Body part health
    private int headHealth = 1;      // 1 hit = instant kill
    private int chestHealth = 2;     // 2 hits
    private int leftArmHealth = 3;   // 3 hits
    private int rightArmHealth = 3;
    private int leftLegHealth = 3;
    private int rightLegHealth = 3;

    private Transform playerCamera;
    private bool isDead = false;
    private float lastAttackTime;
    private Animator animator;
    private NavMeshAgent navAgent;

    public void Initialize(Transform cameraTransform)
    {
        playerCamera = cameraTransform;
        animator = GetComponent<Animator>();
        navAgent = GetComponent<NavMeshAgent>();

        if (navAgent != null)
        {
            navAgent.speed = moveSpeed;
        }

        StartCoroutine(BotBehaviourLoop());
    }

    IEnumerator BotBehaviourLoop()
    {
        while (!isDead)
        {
            if (playerCamera == null) yield break;

            float distToPlayer = Vector3.Distance(transform.position, playerCamera.position);

            if (distToPlayer > attackRange)
            {
                MoveTowardsPlayer();
            }
            else
            {
                AttackPlayer();
            }

            yield return new WaitForSeconds(0.2f);
        }
    }

    void MoveTowardsPlayer()
    {
        if (navAgent != null && navAgent.isOnNavMesh)
        {
            navAgent.SetDestination(playerCamera.position);
        }
        else
        {
            // Simple move without NavMesh
            Vector3 dir = (playerCamera.position - transform.position);
            dir.y = 0;
            dir.Normalize();
            transform.position += dir * moveSpeed * Time.deltaTime * 5f;
        }

        // Rotate to face player
        Vector3 lookDir = playerCamera.position - transform.position;
        lookDir.y = 0;
        if (lookDir != Vector3.zero)
        {
            Quaternion targetRot = Quaternion.LookRotation(lookDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotateSpeed * Time.deltaTime);
        }

        if (animator) animator.SetBool("IsWalking", true);
    }

    void AttackPlayer()
    {
        // Face player
        Vector3 lookDir = playerCamera.position - transform.position;
        lookDir.y = 0;
        if (lookDir != Vector3.zero)
            transform.rotation = Quaternion.LookRotation(lookDir);

        if (animator)
        {
            animator.SetBool("IsWalking", false);
            animator.SetTrigger("Attack");
        }

        if (Time.time - lastAttackTime > attackInterval)
        {
            lastAttackTime = Time.time;
            GameManager.Instance?.TakeDamage(damagePerAttack);

            if (attackSound)
            {
                AudioSource.PlayClipAtPoint(attackSound, transform.position);
            }
        }
    }

    // Called by HitZone when a body part is hit
    public void OnBodyPartHit(BodyPart part)
    {
        if (isDead) return;

        bool killed = false;

        switch (part)
        {
            case BodyPart.Head:
                headHealth = 0;
                killed = true;
                GameManager.Instance?.AddScore(100);
                break;

            case BodyPart.Chest:
                chestHealth--;
                GameManager.Instance?.AddScore(20);
                if (chestHealth <= 0) killed = true;
                break;

            case BodyPart.LeftArm:
                leftArmHealth--;
                GameManager.Instance?.AddScore(10);
                if (leftArmHealth <= 0)
                {
                    DisableLimb("LeftArm");
                    GameManager.Instance?.AddScore(15); // bonus for destroying limb
                }
                break;

            case BodyPart.RightArm:
                rightArmHealth--;
                GameManager.Instance?.AddScore(10);
                if (rightArmHealth <= 0)
                {
                    DisableLimb("RightArm");
                    GameManager.Instance?.AddScore(15);
                }
                break;

            case BodyPart.LeftLeg:
                leftLegHealth--;
                GameManager.Instance?.AddScore(10);
                if (leftLegHealth <= 0)
                {
                    DisableLimb("LeftLeg");
                    moveSpeed *= 0.5f; // Slow down when leg destroyed
                }
                break;

            case BodyPart.RightLeg:
                rightLegHealth--;
                GameManager.Instance?.AddScore(10);
                if (rightLegHealth <= 0)
                {
                    DisableLimb("RightLeg");
                    moveSpeed *= 0.5f;
                }
                break;
        }

        // Show hit effect
        ShowHitEffect();

        // Check if all vital parts destroyed
        if (killed || IsDeadFromDamage())
        {
            Die();
        }
    }

    bool IsDeadFromDamage()
    {
        return chestHealth <= 0 || headHealth <= 0;
    }

    void DisableLimb(string limbName)
    {
        // Find child transforms matching limb name and disable renderer
        Transform[] children = GetComponentsInChildren<Transform>();
        foreach (Transform child in children)
        {
            if (child.name.Contains(limbName))
            {
                Renderer r = child.GetComponent<Renderer>();
                if (r) r.enabled = false;
                Collider c = child.GetComponent<Collider>();
                if (c) c.enabled = false;
            }
        }
    }

    void ShowHitEffect()
    {
        if (hitEffectPrefab)
        {
            GameObject fx = Instantiate(hitEffectPrefab, transform.position + Vector3.up * 1f, Quaternion.identity);
            Destroy(fx, 1f);
        }
    }

    void Die()
    {
        if (isDead) return;
        isDead = true;

        if (deathSound)
            AudioSource.PlayClipAtPoint(deathSound, transform.position);

        if (deathEffectPrefab)
        {
            GameObject fx = Instantiate(deathEffectPrefab, transform.position, Quaternion.identity);
            Destroy(fx, 2f);
        }

        if (animator)
            animator.SetTrigger("Die");

        GameManager.Instance?.BotKilled(gameObject);

        // Disable colliders immediately
        Collider[] cols = GetComponentsInChildren<Collider>();
        foreach (var c in cols) c.enabled = false;

        Destroy(gameObject, 2f);
    }
}

public enum BodyPart
{
    Head,
    Chest,
    LeftArm,
    RightArm,
    LeftLeg,
    RightLeg
}
