
using UnityEngine;
using UnityEngine.AI;

public class AlienWander : MonoBehaviour
{
    [Header("Movement")]
    public float wanderRadius = 8f;
    public float waitTime = 2f;

    [Header("Animation")]
    public Animator animator;

    private NavMeshAgent agent;
    private float waitTimer;

    void Start()
    {
        // Get the NavMeshAgent on the alien.
        agent = GetComponent<NavMeshAgent>();

        // Find the Animator on the alien or one of its children.
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        // Check that the alien has a NavMeshAgent.
        if (agent == null)
        {
            Debug.LogError("No NavMeshAgent found on the alien!");
            enabled = false;
            return;
        }

        // Check that an Animator was found.
        if (animator == null)
        {
            Debug.LogError("No Animator found on the alien or its children!");
        }

        // Choose the first destination.
        ChooseDestination();
    }

    void Update()
    {
        // Stop if the agent cannot move.
        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
            return;

        // Update the walking animation using movement speed.
        if (animator != null)
        {
            float speed = agent.velocity.magnitude;
            animator.SetFloat("Speed", speed);
        }

        // Wait until the alien reaches its destination.
        if (!agent.pathPending &&
            agent.remainingDistance <= agent.stoppingDistance)
        {
            waitTimer += Time.deltaTime;

            // Choose another destination after waiting.
            if (waitTimer >= waitTime)
            {
                ChooseDestination();
                waitTimer = 0f;
            }
        }
    }

    void ChooseDestination()
    {
        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
            return;

        // Pick a random point near the alien.
        Vector3 randomDirection =
            Random.insideUnitSphere * wanderRadius;

        randomDirection += transform.position;

        // Find a walkable point on the NavMesh.
        if (NavMesh.SamplePosition(
            randomDirection,
            out NavMeshHit hit,
            wanderRadius,
            NavMesh.AllAreas))
        {
            agent.SetDestination(hit.position);
        }
    }
}
