using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Pathfinding;

public class EnemyAI : MonoBehaviour
{
    public enum EnemyState { Patrol, Chase }

    [Header("References")]
    public Transform player;

    [Header("Speed Settings")]
    public float patrolSpeed = 2f;
    public float chaseSpeed = 3f;

    [Header("Detection")]
    public float chaseRange = 8f;
    public float loseRange = 12f;
    public float patrolChangeTime = 4f;
    public float waypointReachedDistance = 0.3f;

    [Header("Rotation")]
    public float rotationSpeed = 250f;

    private Seeker seeker;
    private Pathfinding.Path currentPath;
    private int currentWaypoint = 0;
    private bool reachedEndOfPath = false;

    private Rigidbody2D rb;
    private Vector2 moveDirection;
    private float patrolTimer;
    private EnemyState currentState;
    private Vector2 patrolTarget;
    private Vector2 startPosition;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        seeker = GetComponent<Seeker>();

        if (seeker == null)
            Debug.LogError("Seeker component missing!");

        startPosition = transform.position;
        currentState = EnemyState.Patrol;
        ChooseRandomPatrolTarget();

        InvokeRepeating(nameof(UpdatePath), 0f, 0.25f);
    }

    void UpdatePath()
    {
        if (seeker == null || !seeker.IsDone()) return;

        if (currentState == EnemyState.Chase)
            seeker.StartPath(transform.position, player.position, OnPathComplete);
        else
            seeker.StartPath(transform.position, patrolTarget, OnPathComplete);
    }

    void OnPathComplete(Pathfinding.Path p)
    {
        if (!p.error)
        {
            currentPath = p;
            currentWaypoint = 0;
            reachedEndOfPath = false;
        }
    }

    void Update()
    {
        if (player == null) return;

        float distance = Vector2.Distance(
            new Vector2(transform.position.x, transform.position.y),
            new Vector2(player.position.x, player.position.y)
        );

        switch (currentState)
        {
            case EnemyState.Patrol:
                PatrolState(distance);
                break;
            case EnemyState.Chase:
                ChaseState(distance);
                break;
        }

        FollowPath();
        RotateToMovement();
    }

    void FollowPath()
    {
        if (currentPath == null) return;

        if (currentWaypoint >= currentPath.vectorPath.Count)
        {
            reachedEndOfPath = true;
            moveDirection = Vector2.zero;
            return;
        }

        reachedEndOfPath = false;

        Vector2 dirToWaypoint = ((Vector2)currentPath.vectorPath[currentWaypoint] - rb.position).normalized;
        moveDirection = dirToWaypoint;

        float distToWaypoint = Vector2.Distance(rb.position, currentPath.vectorPath[currentWaypoint]);
        if (distToWaypoint < waypointReachedDistance)
            currentWaypoint++;
    }

    void ChooseRandomPatrolTarget()
    {
        float randomX = startPosition.x + Random.Range(-4f, 4f);
        float randomY = startPosition.y + Random.Range(-4f, 4f);
        patrolTarget = new Vector2(randomX, randomY);
    }

    void FixedUpdate()
    {
        float currentSpeed = currentState == EnemyState.Patrol ? patrolSpeed : chaseSpeed;

        if (moveDirection != Vector2.zero)
            rb.velocity = moveDirection * currentSpeed;
        else
            rb.velocity = Vector2.Lerp(rb.velocity, Vector2.zero, 0.3f);
    }

    void PatrolState(float distance)
    {
        patrolTimer += Time.deltaTime;

        float distToTarget = Vector2.Distance(
            new Vector2(transform.position.x, transform.position.y),
            patrolTarget
        );

        if (patrolTimer >= patrolChangeTime || distToTarget < 0.5f || reachedEndOfPath)
        {
            ChooseRandomPatrolTarget();
            patrolTimer = 0f;
        }

        if (distance <= chaseRange)
        {
            currentState = EnemyState.Chase;
            patrolTimer = 0f;
            if (seeker.IsDone())
                seeker.StartPath(transform.position, player.position, OnPathComplete);
        }
    }

    void ChaseState(float distance)
    {
        if (distance > loseRange)
        {
            currentState = EnemyState.Patrol;
            ChooseRandomPatrolTarget();
        }
    }

    void RotateToMovement()
    {
        if (moveDirection != Vector2.zero)
        {
            float targetAngle = Mathf.Atan2(moveDirection.y, moveDirection.x) * Mathf.Rad2Deg;
            targetAngle -= 90f;
            Quaternion targetRotation = Quaternion.Euler(0f, 0f, targetAngle);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime);
        }
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (currentState == EnemyState.Patrol)
        {
            ChooseRandomPatrolTarget();
            patrolTimer = 0f;
        }
    }
}