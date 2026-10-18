using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

[RequireComponent(typeof(NavMeshAgent))]
public class AlienAttack : MonoBehaviour
{
    [Header("Target")]
    public Transform joueur;              // drag PlayerArmature here, or leave empty to find the tag Player

    [Header("Detection")]
    public float rayonDetection = 8f;     // starts chasing inside this distance (0 = never chases)
    public float portee = 2f;             // attacks when closer than this
    public float vitessePoursuite = 3.5f;
    public float vitesseRotation = 360f;  // degrees per second when turning to face the player

    [Header("Attack")]
    public float delaiImpact = 0.4f;      // seconds from the start of the animation to the hit
    public float dureeAttaque = 1f;       // total length of the attack animation
    public float cooldown = 1.5f;         // wait before the next attack
    public float margeImpact = 0.5f;      // extra distance allowed when the hit lands
    public UnityEvent surImpact;          // wire this to the player's Health damage method

    [Header("Animation")]
    public Animator animator;

    NavMeshAgent agent;
    AlienWander errance;
    EnnemiAlien ennemi;
    Coroutine routine;
    float vitesseMarche;
    float prochaineAttaque;
    bool attaqueEnCours;
    bool engage;
    bool aParamAttack;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        errance = GetComponent<AlienWander>();
        ennemi = GetComponent<EnnemiAlien>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (animator != null)
        {
            foreach (AnimatorControllerParameter p in animator.parameters)
            {
                if (p.name == "Attack") aParamAttack = true;
            }
        }

        vitesseMarche = agent.speed;

        if (joueur == null)
            joueur = TrouverJoueur();
    }

    Transform TrouverJoueur()
    {
        try
        {
            GameObject go = GameObject.FindGameObjectWithTag("Player");
            if (go != null) return go.transform;
        }
        catch (UnityException) { }

        Debug.LogWarning("AlienAttack: no player found. Drag the player into the Joueur field.");
        return null;
    }

    void Update()
    {
        if (joueur == null || !agent.enabled || !agent.isOnNavMesh) return;
        if (ennemi != null && (ennemi.EstMort || ennemi.EstEtourdi)) return;

        Vector3 delta = joueur.position - transform.position;
        delta.y = 0f;
        float dist = delta.magnitude;

        if (attaqueEnCours)
        {
            Regarder(delta);
            return;
        }

        if (dist <= portee)
        {
            // close enough: stand still and attack when ready
            SeEngager();
            agent.isStopped = true;
            Regarder(delta);

            if (Time.time >= prochaineAttaque)
                routine = StartCoroutine(Attaquer());
        }
        else if (rayonDetection > 0f && dist <= rayonDetection)
        {
            // the player is detected: run toward him
            SeEngager();
            agent.isStopped = false;
            agent.SetDestination(joueur.position);
        }
        else if (engage)
        {
            SeDesengager();
        }
    }

    IEnumerator Attaquer()
    {
        attaqueEnCours = true;
        prochaineAttaque = Time.time + dureeAttaque + cooldown;

        if (animator != null && aParamAttack)
            animator.SetTrigger("Attack");

        yield return new WaitForSeconds(delaiImpact);

        // the hit only lands if the player is still close
        Vector3 delta = joueur.position - transform.position;
        delta.y = 0f;
        if (delta.magnitude <= portee + margeImpact)
            surImpact.Invoke();

        yield return new WaitForSeconds(Mathf.Max(0f, dureeAttaque - delaiImpact));
        attaqueEnCours = false;
    }

    // called by EnnemiAlien when he is hurt or dead
    public void Interrompre()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
        attaqueEnCours = false;

        if (animator != null && aParamAttack)
            animator.ResetTrigger("Attack");
    }

    void SeEngager()
    {
        if (engage) return;
        engage = true;
        if (errance != null) errance.suspendu = true;
        agent.speed = vitessePoursuite;
    }

    void SeDesengager()
    {
        engage = false;
        agent.speed = vitesseMarche;
        agent.isStopped = false;
        if (errance != null) errance.Reprendre();
    }

    void Regarder(Vector3 delta)
    {
        if (delta.sqrMagnitude < 0.001f) return;
        Quaternion cible = Quaternion.LookRotation(delta);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, cible, vitesseRotation * Time.deltaTime);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, portee);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, rayonDetection);
    }
}