using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

/// <summary>
/// Enemy AI - Base AI controller for all enemy types
/// </summary>
public class EnemyAI : MonoBehaviour
{
    [Header("AI Settings")]
    public float detectionRange = 20f;
    public float attackRange = 2.5f;
    public float chaseSpeed = 5f;
    public float patrolSpeed = 2f;
    public float attackCooldown = 2f;

    [Header("Combat Settings")]
    public int damage = 20;
    public LayerMask playerLayer;

    [Header("Patrol Settings")]
    public Transform[] patrolPoints;
    public int currentPatrolIndex;

    [Header("References")]
    public Health health;
    public BainoviaCharacterController player;
    public Animator animator;
    [Tooltip("When true, the enemy plays its Cast clip instead of Attack on attack.")]
    public bool isCaster = false;

    private NavMeshAgent navAgent;
    private enum AIState { Idle, Patrol, Chase, Attack, Stunned, Flee }
    private AIState currentState;
    private float attackTimer;
    private float stunTimer;
    private bool isDead;
    private bool aggroVoiced;

    void Start()
    {
        navAgent = GetComponent<NavMeshAgent>();
        if (health == null) health = GetComponent<Health>();
        if (animator == null) animator = GetComponent<Animator>();
        if (player == null)
            player = FindObjectOfType<BainoviaCharacterController>();

        currentState = AIState.Patrol;
        if (navAgent != null) navAgent.speed = patrolSpeed;
        SyncAnimator();
    }

    void Update()
    {
        if (isDead) return;

        // Attack cooldown runs on its own timer so it keeps refreshing while
        // chasing, stunned or fleeing (it used to tick only inside Attack state).
        if (attackTimer > 0f)
            attackTimer = Mathf.Max(0f, attackTimer - Time.deltaTime);

        if (health != null && health.IsDead())
        {
            Die();
            return;
        }
        // Do not chase/attack a dead player (it would otherwise be a forever-loop).
        if (player != null && player.IsDead())
        {
            if (navAgent != null && navAgent.hasPath)
                navAgent.ResetPath();
            currentState = AIState.Idle;
            SyncAnimator();
            return;
        }

        HandleStun();
        UpdateAIState();
        SyncAnimator();
    }

    /// <summary>
    /// Drops aggro after a save load so the hero is not hit the moment play resumes.
    /// </summary>
    public void ResetAggro()
    {
        if (isDead) return;
        currentState = AIState.Patrol;
        attackTimer = 0f;
        stunTimer = 0f;
        aggroVoiced = false;
        if (navAgent != null)
        {
            if (navAgent.enabled && navAgent.isOnNavMesh) navAgent.ResetPath();
            navAgent.speed = patrolSpeed;
        }
        SyncAnimator();
    }

    /// <summary>
    /// Central animator sync. The flags are mutually exclusive so the state
    /// machine always picks the right clip: Walk/Run for locomotion, a one-shot
    /// Attack/Cast trigger while attacking, Stun while stunned, Death on death.
    /// Driving every bool from the authoritative AI state here prevents stale
    /// flags (e.g. IsWalking staying true while chasing, or IsRunning staying
    /// true while attacking) that used to freeze enemies in the wrong clip.
    /// </summary>
    void SyncAnimator()
    {
        if (animator == null) return;

        bool moving = navAgent != null && navAgent.enabled &&
                      navAgent.velocity.sqrMagnitude > 0.04f;
        bool walking = currentState == AIState.Patrol && moving;
        bool running = (currentState == AIState.Chase || currentState == AIState.Flee) && moving;
        bool attacking = currentState == AIState.Attack;
        bool stunned = currentState == AIState.Stunned;

        // Highest-priority states suppress the lower-priority flags, otherwise
        // the Idle -> Walk/Run transitions are evaluated before Stun/Death and
        // would win the race.
        if (isDead)
        {
            walking = running = attacking = stunned = false;
        }
        else if (stunned)
        {
            walking = running = attacking = false;
        }
        else if (attacking)
        {
            walking = running = false;
        }

        animator.SetBool("IsWalking", walking);
        animator.SetBool("IsRunning", running);
        animator.SetBool("IsAttacking", attacking);
        animator.SetBool("IsStunned", stunned);
        animator.SetBool("IsDead", isDead);
    }

    void HandleStun()
    {
        if (stunTimer > 0)
        {
            stunTimer -= Time.deltaTime;
            if (stunTimer <= 0)
            {
                currentState = AIState.Chase;
            }
        }
    }

    void UpdateAIState()
    {
        switch (currentState)
        {
            case AIState.Idle:
                HandleIdle();
                break;
            case AIState.Patrol:
                HandlePatrol();
                break;
            case AIState.Chase:
                HandleChase();
                break;
            case AIState.Attack:
                HandleAttack();
                break;
            case AIState.Stunned:
                HandleStunned();
                break;
            case AIState.Flee:
                HandleFlee();
                break;
        }
    }

    void HandleIdle()
    {
        // Check for player
        if (DetectPlayer())
        {
            currentState = AIState.Chase;
            return;
        }

        // Transition to patrol after delay
        if (Random.value < 0.01f)
        {
            currentState = AIState.Patrol;
        }
    }

    void HandlePatrol()
    {
        if (patrolPoints.Length == 0)
        {
            currentState = AIState.Idle;
            return;
        }

        // Check for player
        if (DetectPlayer())
        {
            currentState = AIState.Chase;
            navAgent.speed = chaseSpeed;
            return;
        }

        // Move to patrol point
        Transform targetPoint = patrolPoints[currentPatrolIndex];
        navAgent.SetDestination(targetPoint.position);

        if (navAgent.remainingDistance < 1f)
        {
            currentPatrolIndex = (currentPatrolIndex + 1) % patrolPoints.Length;
        }
    }

    void HandleChase()
    {
        if (player == null)
        {
            currentState = AIState.Patrol;
            navAgent.speed = patrolSpeed;
            return;
        }

        float distanceToPlayer = Vector3.Distance(transform.position, player.transform.position);

        // Check if player is too far
        if (distanceToPlayer > detectionRange * 1.5f)
        {
            currentState = AIState.Patrol;
            navAgent.speed = patrolSpeed;
            return;
        }

        // Check if in attack range
        if (distanceToPlayer <= attackRange)
        {
            currentState = AIState.Attack;
            return;
        }

        // First chase frame: play the enemy voice line once per aggro.
        if (!aggroVoiced)
        {
            aggroVoiced = true;
            string lowerName = gameObject.name.ToLowerInvariant();
            if (lowerName.Contains("rune stalker")) AudioManager.Play("rune_stalker_voice");
            else if (lowerName.Contains("frost brute")) AudioManager.Play("frost_brute_voice");
        }

        // Chase player
        navAgent.SetDestination(player.transform.position);
        navAgent.speed = chaseSpeed;
    }

    void HandleAttack()
    {
        if (player == null)
        {
            currentState = AIState.Patrol;
            return;
        }

        float distanceToPlayer = Vector3.Distance(transform.position, player.transform.position);

        // Check if player is out of range
        if (distanceToPlayer > attackRange * 1.2f)
        {
            currentState = AIState.Chase;
            return;
        }

        // Face player
        Vector3 lookDirection = (player.transform.position - transform.position).normalized;
        lookDirection.y = 0;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookDirection), Time.deltaTime * 10f);

        // Attack
        if (attackTimer <= 0)
        {
            PerformAttack();
            attackTimer = attackCooldown;
        }
    }

    void HandleStunned()
    {
        // Wait for stun to end
        if (stunTimer <= 0)
        {
            currentState = AIState.Chase;
        }
    }

    void HandleFlee()
    {
        if (player == null)
        {
            currentState = AIState.Patrol;
            return;
        }

        // Run away from player
        Vector3 fleeDirection = (transform.position - player.transform.position).normalized;
        Vector3 fleePosition = transform.position + fleeDirection * 10f;
        navAgent.SetDestination(fleePosition);
        navAgent.speed = chaseSpeed * 1.2f;

        // Check if far enough
        if (Vector3.Distance(transform.position, player.transform.position) > detectionRange)
        {
            currentState = AIState.Patrol;
            navAgent.speed = patrolSpeed;
        }
    }

    void PerformAttack()
    {
        if (player == null) return;

        // Trigger attack/cast animation
        if (animator != null)
        {
            if (isCaster)
            {
                animator.SetTrigger("Cast");
            }
            else
                animator.SetTrigger("Attack");
        }

        // Per-enemy attack sound (falls back to no extra sound; hero_hurt covers the hit).
        string lower = gameObject.name.ToLowerInvariant();
        if (lower.Contains("rune stalker")) AudioManager.Play("rune_stalker_attack");
        else if (lower.Contains("frost brute")) AudioManager.Play("frost_brute_attack");

        // Deal damage
        player.TakeDamage(damage);

        Debug.Log($"{gameObject.name} attacked player for {damage} damage");
    }

    bool DetectPlayer()
    {
        if (player == null || player.IsDead()) return false;

        float distanceToPlayer = Vector3.Distance(transform.position, player.transform.position);
        return distanceToPlayer <= detectionRange;
    }

    public void Stun(float duration)
    {
        stunTimer = duration;
        currentState = AIState.Stunned;

        if (navAgent != null)
            navAgent.ResetPath();

        SyncAnimator();
    }

    public void Flee()
    {
        currentState = AIState.Flee;
    }

    /// <summary>Hook for external callers to trigger the cast animation (caster enemies).</summary>
    public void Cast()
    {
        if (animator != null) animator.SetTrigger("Cast");
    }

    void Die()
    {
        isDead = true;
        if (navAgent != null)
        {
            if (navAgent.hasPath) navAgent.ResetPath();
            navAgent.enabled = false;
        }

        SyncAnimator();

        // Disable this script
        this.enabled = false;

        AudioManager.Play("enemy_death");
        Debug.Log($"{gameObject.name} has died");
    }

    void OnDrawGizmosSelected()
    {
        // Detection range
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        // Attack range
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
