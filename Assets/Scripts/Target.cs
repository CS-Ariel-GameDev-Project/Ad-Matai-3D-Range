using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// Controls a 3D target using an explicit State Machine and NavMeshAgent pathfinding.
[RequireComponent(typeof(NavMeshAgent), typeof(Collider))]
public class Target : MonoBehaviour
{
    public enum TargetState
    {
        Spawning,
        Advancing,
        TakingCover,
        Hit
    }

    private const float DEFAULT_FALL_DURATION = 0.35f;
    private const float DEFAULT_COVER_HOLD_TIME = 2.0f;
    private const float DEFAULT_ROAM_RADIUS = 14f;
    private const float ARRIVAL_THRESHOLD = 0.8f;

    [Header("Target Settings")]
    [Tooltip("Check true for GreenTarget (penalty), false for RedTarget (score).")]
    [SerializeField] private bool isPenaltyTarget = false;
    [SerializeField] private float fallDuration = DEFAULT_FALL_DURATION;

    [Header("Pathfinding & FSM Settings")]
    [SerializeField] private float roamRadius = DEFAULT_ROAM_RADIUS;
    [SerializeField] private float coverHoldTime = DEFAULT_COVER_HOLD_TIME;
    [SerializeField] private LayerMask obstacleMask;

    [Header("Visual Feedback")]
    [SerializeField] private Renderer targetRenderer;
    [SerializeField] private Material hitMaterial;

    private NavMeshAgent agent;
    private Collider targetCollider;
    private TargetState currentState;
    private float stateTimer;

    public bool IsPenaltyTarget => isPenaltyTarget;
    public TargetState CurrentState => currentState;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.updateRotation = false;
        targetCollider = GetComponent<Collider>();
        if (targetRenderer == null)
        {
            targetRenderer = GetComponentInChildren<Renderer>();
        }
    }

    private void LateUpdate()
    {
        if (currentState != TargetState.Hit)
        {
            // Keep the flat face of the target aimed toward the player at +Z.
            transform.rotation = Quaternion.identity;
        }
    }

    private void Start()
    {
        TransitionToState(TargetState.Spawning);
    }

    private void Update()
    {
        switch (currentState)
        {
            case TargetState.Spawning:
                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0f)
                {
                    TransitionToState(TargetState.Advancing);
                }
                break;

            case TargetState.Advancing:
                if (!agent.pathPending && agent.remainingDistance <= ARRIVAL_THRESHOLD)
                {
                    TransitionToState(TargetState.TakingCover);
                }
                break;

            case TargetState.TakingCover:
                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0f)
                {
                    TransitionToState(TargetState.Advancing);
                }
                break;

            case TargetState.Hit:
                // Handled by FallAndDestroyRoutine
                break;
        }
    }

    private void TransitionToState(TargetState newState)
    {
        currentState = newState;

        switch (newState)
        {
            case TargetState.Spawning:
                stateTimer = 0.25f;
                if (agent.isOnNavMesh) agent.isStopped = true;
                break;

            case TargetState.Advancing:
                if (agent.isOnNavMesh)
                {
                    agent.isStopped = false;
                    Vector3 nextDestination = FindNextTacticalPoint();
                    agent.SetDestination(nextDestination);
                }
                break;

            case TargetState.TakingCover:
                stateTimer = coverHoldTime;
                if (agent.isOnNavMesh) agent.isStopped = true;
                break;

            case TargetState.Hit:
                if (agent.isOnNavMesh) agent.isStopped = true;
                StartCoroutine(FallAndDestroyRoutine());
                break;
        }
    }

    // Picks a point behind a randomly generated barricade if one is nearby, or a random NavMesh point.
    private Vector3 FindNextTacticalPoint()
    {
        Collider[] nearbyCover = Physics.OverlapSphere(transform.position, roamRadius, obstacleMask);
        if (nearbyCover.Length > 0)
        {
            Collider chosenCover = nearbyCover[Random.Range(0, nearbyCover.Length)];
            // Position slightly behind the cover relative to the player at Z = 0 (+Z is further downrange)
            Vector3 behindCover = chosenCover.transform.position + Vector3.back * 1.5f;
            if (NavMesh.SamplePosition(behindCover, out NavMeshHit coverHit, 4f, NavMesh.AllAreas))
            {
                return coverHit.position;
            }
        }

        Vector3 randomDirection = Random.insideUnitSphere * roamRadius + transform.position;
        randomDirection.y = transform.position.y;
        if (NavMesh.SamplePosition(randomDirection, out NavMeshHit navHit, roamRadius, NavMesh.AllAreas))
        {
            return navHit.position;
        }

        return transform.position;
    }

    // Called by ShooterController when the 3D raycast strikes this target.
    public void OnShot()
    {
        if (currentState == TargetState.Hit) return;

        if (targetCollider != null)
        {
            targetCollider.enabled = false;
        }

        if (isPenaltyTarget)
        {
            TargetEvents.TriggerPenaltyHit();
        }
        else
        {
            TargetEvents.TriggerScoreHit();
        }

        if (hitMaterial != null && targetRenderer != null)
        {
            targetRenderer.material = hitMaterial;
        }

        TransitionToState(TargetState.Hit);
    }

    // Tips the 3D target backward 90 degrees like a falling range silhouette before destroying it.
    private IEnumerator FallAndDestroyRoutine()
    {
        Quaternion startRot = transform.rotation;
        Quaternion fallenRot = startRot * Quaternion.Euler(90f, 0f, 0f);
        float elapsed = 0f;

        while (elapsed < fallDuration)
        {
            elapsed += Time.deltaTime;
            transform.rotation = Quaternion.Slerp(startRot, fallenRot, elapsed / fallDuration);
            yield return null;
        }

        Destroy(gameObject);
    }
}