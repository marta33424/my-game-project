using UnityEngine;

[RequireComponent(typeof(Health))]
public class Unit : MonoBehaviour
{
    public UnitData data;

    [Header("Маршрут")]
    public Transform bridge;
    public Transform tower;
    public Transform mainCastle;

    [Header("Головні фортеці (для зупинки після знищення)")]
    public Health playerMainCastle;
    public Health enemyMainCastle;

    [Header("Дистанційна атака")]
    public Arrow arrowPrefab;
    public Transform firePoint;

    [Header("Синхронізація анімації атаки")]
    [Tooltip("Тривалість одного циклу кліпу атаки у секундах (наприклад, для 6 кадрів при 10 samples це ~0.6s). Якщо 0 — швидкість кліпу не масштабується.")]
    public float attackClipBaseDuration = 0.6f;
    [Tooltip("Назва стану атаки в Animator Controller (якщо співпадає, підлаштує швидкість під attackCooldown).")]
    public string attackStateName = "";

    private Health myHealth;
    private Animator animator;
    private Health currentTarget;
    private bool passedBridge = false;

    void Start()
    {
        myHealth = GetComponent<Health>();
        animator = GetComponent<Animator>();

        AutoFindMainCastlesIfNeeded();

        bool initialIsPlayer = myHealth != null ? myHealth.isPlayer : true;
        ApplyData(initialIsPlayer);
        SyncAttackAnimationSpeed();
        SetAnimationState(false, false);
    }

    private void AutoFindMainCastlesIfNeeded()
    {
        if (playerMainCastle != null && enemyMainCastle != null) return;

        foreach (Health h in Object.FindObjectsByType<Health>(FindObjectsSortMode.None))
        {
            if (h == null || h.category != EntityCategory.Building) continue;

            if (h.isPlayer && (playerMainCastle == null || h.hp > playerMainCastle.hp))
            {
                playerMainCastle = h;
            }
            else if (!h.isPlayer && (enemyMainCastle == null || h.hp > enemyMainCastle.hp))
            {
                enemyMainCastle = h;
            }
        }
    }

    public bool IsMatchEnded()
    {
        if (GameManager.IsMatchEnded)
        {
            return true;
        }

        if (myHealth != null && myHealth.hp <= 0)
        {
            return true;
        }

        if (IsCastleDestroyed(playerMainCastle) || IsCastleDestroyed(enemyMainCastle))
        {
            return true;
        }

        return false;
    }

    private bool IsCastleDestroyed(Health castle)
    {
        if (castle == null) return false;
        return !castle.gameObject.activeInHierarchy || castle.hp <= 0;
    }

    public void ApplyData(bool isPlayerOwner = true)
    {
        if (myHealth == null)
        {
            myHealth = GetComponent<Health>();
        }

        if (data != null && myHealth != null)
        {
            myHealth.hp = data.maxHp;
            myHealth.category = data.movementType == UnitMovementType.Air
                ? EntityCategory.AirUnit
                : EntityCategory.GroundUnit;
            myHealth.isPlayer = isPlayerOwner;
        }

        SyncAttackAnimationSpeed();
    }

    private void SyncAttackAnimationSpeed()
    {
        if (animator == null || data == null) return;
        if (attackClipBaseDuration <= 0.001f || data.attackCooldown <= 0.001f) return;

        float desiredSpeed = attackClipBaseDuration / data.attackCooldown;
        animator.speed = Mathf.Clamp(desiredSpeed, 0.25f, 4f);
    }

    void Update()
    {
        if (data == null || IsMatchEnded())
        {
            currentTarget = null;
            SetAnimationState(false, false);
            return;
        }

        Health target = FindNearestValidTarget();

        if (target != null)
        {
            if (!target.gameObject.activeInHierarchy || target.hp <= 0)
            {
                currentTarget = null;
                SetAnimationState(false, false);
                return;
            }

            currentTarget = target;

            float distToTarget = Vector2.Distance(transform.position, target.transform.position);
            float effectiveAttackRange = data.attackRange + target.extraStopDistance;

            if (distToTarget <= effectiveAttackRange)
            {
                SetAnimationState(false, true);
                return;
            }
            else
            {
                Vector3 beforePos = transform.position;
                transform.position = Vector2.MoveTowards(
                    transform.position,
                    target.transform.position,
                    data.moveSpeed * Time.deltaTime
                );
                bool movedToTarget = Vector2.Distance(beforePos, transform.position) > 0.0001f;
                SetAnimationState(movedToTarget, false);
                return;
            }
        }

        currentTarget = null;
        MoveAlongLane();
    }

    public void OnShootAnimationComplete()
    {
        if (data == null || IsMatchEnded()) return;

        Health targetToHit = (currentTarget != null && currentTarget.gameObject.activeInHierarchy && currentTarget.hp > 0)
            ? currentTarget
            : FindNearestValidTarget();

        if (targetToHit == null) return;

        float distToTarget = Vector2.Distance(transform.position, targetToHit.transform.position);
        float effectiveAttackRange = data.attackRange + targetToHit.extraStopDistance;

        if (distToTarget > effectiveAttackRange) return;

        PerformAttack(targetToHit);
    }

    private void PerformAttack(Health target)
    {
        if (IsMatchEnded() || target == null || !target.gameObject.activeInHierarchy || target.hp <= 0)
        {
            return;
        }

        bool isBuildingOnlyUnit = data != null
            && data.canAttackBuildings
            && !data.canAttackGround
            && !data.canAttackAir;

        bool hasArrow = arrowPrefab != null;
        AudioManager.Instance?.PlayUnitAttack(data, hasArrow, isBuildingOnlyUnit);

        if (hasArrow)
        {
            Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position;
            Arrow arrow = Instantiate(arrowPrefab, spawnPos, Quaternion.identity);
            arrow.Initialize(target, data.damage);
        }
        else
        {
            target.TakeDamage(data.damage);
        }
    }

    private void SetAnimationState(bool isMoving, bool isAttacking)
    {
        if (animator == null) return;

        animator.SetBool("IsMoving", isMoving);
        animator.SetBool("IsAttacking", isAttacking);
    }

    private Health FindNearestValidTarget()
    {
        if (IsMatchEnded()) return null;

        Health nearest = null;
        float minDist = data.detectionRange;
        bool hasLaneBuildingsAssigned = tower != null || mainCastle != null;

        foreach (Health h in Object.FindObjectsByType<Health>(FindObjectsSortMode.None))
        {
            if (h == null || h == myHealth) continue;
            if (!h.gameObject.activeInHierarchy || h.hp <= 0) continue;
            if (h.isPlayer == myHealth.isPlayer) continue;
            if (!CanAttackCategory(h.category)) continue;

            if (h.category == EntityCategory.Building && hasLaneBuildingsAssigned)
            {
                bool isAssignedTower = tower != null && h.transform == tower;
                bool isAssignedCastle = mainCastle != null && h.transform == mainCastle;
                if (!isAssignedTower && !isAssignedCastle) continue;
            }

            float d = Vector2.Distance(transform.position, h.transform.position);
            if (d <= minDist)
            {
                minDist = d;
                nearest = h;
            }
        }

        return nearest;
    }

    private bool CanAttackCategory(EntityCategory targetCategory)
    {
        switch (targetCategory)
        {
            case EntityCategory.GroundUnit:
                return data.canAttackGround;
            case EntityCategory.AirUnit:
                return data.canAttackAir;
            case EntityCategory.Building:
                return data.canAttackBuildings;
            default:
                return false;
        }
    }

    private bool HasPassedBridge()
    {
        if (bridge == null) return true;
        if (Vector2.Distance(transform.position, bridge.position) <= 0.6f) return true;

        bool isPlayerUnit = myHealth != null ? myHealth.isPlayer : true;
        return isPlayerUnit
            ? transform.position.y >= bridge.position.y
            : transform.position.y <= bridge.position.y;
    }

    private void MoveAlongLane()
    {
        Vector3 destination = transform.position;

        if (!passedBridge && IsTransformAlive(bridge))
        {
            destination = bridge.position;
            if (HasPassedBridge())
            {
                passedBridge = true;
            }
        }
        else if (IsTransformAlive(tower))
        {
            destination = tower.position;
        }
        else if (IsTransformAlive(mainCastle))
        {
            destination = mainCastle.position;
        }

        Vector3 beforePos = transform.position;
        transform.position = Vector2.MoveTowards(
            transform.position,
            destination,
            data.moveSpeed * Time.deltaTime
        );

        bool movedAlongLane = Vector2.Distance(beforePos, transform.position) > 0.0001f;
        SetAnimationState(movedAlongLane, false);
    }

    private bool IsTransformAlive(Transform targetTransform)
    {
        if (targetTransform == null || !targetTransform.gameObject.activeInHierarchy)
        {
            return false;
        }

        if (targetTransform.TryGetComponent<Health>(out Health targetHealth))
        {
            return targetHealth.hp > 0;
        }

        return true;
    }
}