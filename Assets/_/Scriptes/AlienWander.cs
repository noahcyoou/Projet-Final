using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class AlienWander : MonoBehaviour
{
    [Header("Movement")]
    public float wanderRadius = 6f;   // how far from his start point he can wander
    public float waitTime = 2f;       // pause at each destination

    [Header("Animation")]
    public Animator animator;

    [HideInInspector] public bool suspendu; // set by AlienAttack while it takes over

    NavMeshAgent agent;
    Vector3 startPosition;
    float waitTimer;
    bool hasSpeedParam;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (animator != null)
        {
            foreach (AnimatorControllerParameter p in animator.parameters)
            {
                if (p.name == "Speed" && p.type == AnimatorControllerParameterType.Float)
                    hasSpeedParam = true;
            }
        }

        startPosition = transform.position;

        if (!agent.isOnNavMesh)
            Debug.LogWarning(name + " is NOT on the NavMesh. Tick NavMesh Surface, bake it, and move him onto the blue area.");

        ChooseDestination();
    }

    void Update()
    {
        if (!agent.enabled || !agent.isOnNavMesh) return;

        if (hasSpeedParam)
            animator.SetFloat("Speed", agent.velocity.magnitude, 0.1f, Time.deltaTime);

        if (suspendu || agent.isStopped) return;

        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.1f)
        {
            waitTimer += Time.deltaTime;
            if (waitTimer >= waitTime)
            {
                waitTimer = 0f;
                ChooseDestination();
            }
        }
    }

    // called by AlienAttack when the player is gone
    public void Reprendre()
    {
        suspendu = false;
        waitTimer = 0f;
        ChooseDestination();
    }

    void ChooseDestination()
    {
        if (!agent.enabled || !agent.isOnNavMesh) return;

        for (int i = 0; i < 10; i++)
        {
            Vector2 circle = Random.insideUnitCircle * wanderRadius;
            Vector3 point = startPosition + new Vector3(circle.x, 0f, circle.y);

            if (NavMesh.SamplePosition(point, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            {
                NavMeshPath path = new NavMeshPath();
                if (agent.CalculatePath(hit.position, path) &&
                    path.status == NavMeshPathStatus.PathComplete)
                {
                    agent.SetPath(path);
                    return;
                }
            }
        }

        Debug.LogWarning(name + ": no reachable destination found within the wander radius.");
    }
}