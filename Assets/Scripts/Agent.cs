using UnityEngine;

public class Agent : MonoBehaviour
{
    public float speed = 5f;
    public float detectionRadius = 0.5f;
    public Vector3 heading;

    [SerializeField] private bool lockToStartHeight = true;
    [SerializeField] private float movementPlaneY = 0f;
    [SerializeField] private float wanderSpeedMultiplier = 0.5f;
    [SerializeField] private float minTurnInterval = 0.6f;
    [SerializeField] private float maxTurnInterval = 1.6f;
    [SerializeField] private float maxTurnAngle = 55f;
    [SerializeField] protected LayerMask obstacleMask;
    [SerializeField] private float collisionProbeRadius = 0.35f;
    [SerializeField] private float probeHeight = 0.5f;
    [SerializeField] private float rotationSpeed = 540f;

    private float nextTurnTime;
    private Rigidbody rb;

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody>();
        
        if (lockToStartHeight)
        {
            movementPlaneY = transform.position.y;
        }

        if (heading.sqrMagnitude < 0.001f)
        {
            Vector2 startDirection = Random.insideUnitCircle.normalized;
            heading = new Vector3(startDirection.x, 0f, startDirection.y);
        }

        heading.y = 0f;
        heading.Normalize();
        ScheduleNextTurn();
    }

    protected void EnforceFlatMovement()
    {
        Vector3 position = transform.position;
        position.y = movementPlaneY;
        transform.position = position;
    }

    /// <summary>
    /// Wander with random heading changes. Calls MoveInHeading for collision-aware movement.
    /// </summary>
    protected void MoveWander()
    {
        if (Time.time >= nextTurnTime)
        {
            float turn = Random.Range(-maxTurnAngle, maxTurnAngle);
            heading = Quaternion.Euler(0f, turn, 0f) * heading;
            heading.y = 0f;

            if (heading.sqrMagnitude < 0.001f)
            {
                heading = Vector3.forward;
            }

            heading.Normalize();
            ScheduleNextTurn();
        }

        MoveInHeading(wanderSpeedMultiplier);
    }

    /// <summary>
    /// Move in the current heading direction with collision detection and wall sliding.
    /// </summary>
    protected void MoveInHeading(float speedMultiplier = 1f)
    {
        Vector3 moveDirection = heading;
        moveDirection.y = 0f;

        if (moveDirection.sqrMagnitude < 0.001f)
        {
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
            }
            return;
        }

        moveDirection.Normalize();
        heading = moveDirection;

        float moveDistance = speed * speedMultiplier * Time.deltaTime;
        Vector3 probeOrigin = transform.position + Vector3.up * probeHeight;

        bool blocked = TrySphereCast(probeOrigin, moveDirection, moveDistance, out RaycastHit hit);

        if (blocked && hit.transform != null && !hit.transform.IsChildOf(transform))
        {
            Vector3 slideDirection = Vector3.ProjectOnPlane(moveDirection, hit.normal);
            slideDirection.y = 0f;

            if (slideDirection.sqrMagnitude > 0.001f)
            {
                slideDirection.Normalize();
                bool slideBlocked = TrySphereCast(probeOrigin, slideDirection, moveDistance, out RaycastHit slideHit);

                if (!slideBlocked || slideHit.transform == null || slideHit.transform.IsChildOf(transform))
                {
                    if (rb != null)
                    {
                        rb.linearVelocity = slideDirection * (speed * speedMultiplier);
                    }
                    RotateToHeading();
                    return;
                }
            }

            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
            }
            heading = Quaternion.Euler(0f, 180f, 0f) * moveDirection;
            RotateToHeading();
            ScheduleNextTurn();
            return;
        }

        if (rb != null)
        {
            rb.linearVelocity = moveDirection * (speed * speedMultiplier);
        }
        RotateToHeading();
    }

    /// <summary>
    /// Perform a sphere cast in the given direction. Returns true if blocked.
    /// </summary>
    private bool TrySphereCast(Vector3 origin, Vector3 direction, float distance, out RaycastHit hit)
    {
        return Physics.SphereCast(
            origin,
            collisionProbeRadius,
            direction,
            out hit,
            distance,
            obstacleMask,
            QueryTriggerInteraction.Ignore);
    }

    /// <summary>
    /// Rotate agent to face current heading direction.
    /// </summary>
    protected void RotateToHeading()
    {
        Vector3 flatHeading = heading;
        flatHeading.y = 0f;
        if (flatHeading.sqrMagnitude < 0.001f)
        {
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(flatHeading, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
    }

    private void ScheduleNextTurn()
    {
        float minInterval = Mathf.Max(0.05f, minTurnInterval);
        float maxInterval = Mathf.Max(minInterval, maxTurnInterval);
        nextTurnTime = Time.time + Random.Range(minInterval, maxInterval);
    }
}



