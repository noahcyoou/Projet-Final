using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
 
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(AudioSource))]
public class AlienAttack : MonoBehaviour
{
    [Header("Target")]
    public Transform joueur;              // drag PlayerArmature here, or leave empty to find the tag Player
 
    [Header("Detection")]
    public float rayonDetection = 0f;     // chases inside this distance (0 = never chases, only wanders)
    public float portee = 3.5f;           // attacks when closer than this
    public float vitessePoursuite = 3.5f;
    public float vitesseRotation = 360f;  // degrees per second when turning to face the player
 
    [Header("Attack")]
    public float delaiImpact = 0.6f;      // seconds from the start of the animation to the hit
    public float dureeAttaque = 1.7f;     // total length of the attack animation
    public float cooldown = 1.5f;         // wait before the next attack
    public float margeImpact = 0.5f;      // extra distance allowed when the hit lands
    public UnityEvent surImpact;          // wired to the player's Health.Remove
 
    [Header("Animation")]
    public Animator animator;
 
    [Header("Sounds")]
    public AudioClip[] sonsAttaque;       // played when the attack starts (growl, swing...)
    public AudioClip[] sonsImpact;        // played when the hit lands on the player
    [Range(0f, 1f)] public float volumeSons = 1f;
    [Range(0f, 0.3f)] public float variationPitch = 0.1f; // random pitch +/- so it never sounds identical
 
    [Header("Debug")]
    public bool debugLogs = false;        // tick to see messages in the Console
 
    NavMeshAgent agent;
    AudioSource source;
    AlienWander errance;
    EnnemiAlien ennemi;
    Coroutine routine;
    float vitesseMarche;
    float prochaineAttaque;
    float prochainCalcul;
    float prochainLog;
    bool attaqueEnCours;
    bool engage;
    bool aParamAttack;
 
    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        source = GetComponent<AudioSource>();
        errance = GetComponent<AlienWander>();
        ennemi = GetComponent<EnnemiAlien>();
 
        // audio setup: no sound on start, 3D sound so volume depends on distance
        source.playOnAwake = false;
        source.spatialBlend = 1f;
 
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
 
        Debug.LogWarning("AlienAttack: no player found. Drag PlayerArmature into the Joueur field.");
        return null;
    }
 
    void Log(string msg)
    {
        if (!debugLogs || Time.time < prochainLog) return;
        prochainLog = Time.time + 1f;
        Debug.Log("[AlienAttack] " + msg);
    }
 
    // ---------- SOUNDS ----------
 
    // plays one random clip from the array, with a slight random pitch
    void JouerSon(AudioClip[] clips)
    {
        if (source == null || clips == null || clips.Length == 0) return;
 
        AudioClip clip = clips[Random.Range(0, clips.Length)];
        if (clip == null) return;
 
        source.pitch = 1f + Random.Range(-variationPitch, variationPitch);
        source.PlayOneShot(clip, volumeSons);
    }
 
    // ---------- LOGIC ----------
 
    void Update()
    {
        if (joueur == null) { Log("Joueur is empty."); return; }
        if (!agent.enabled) { Log("Nav Mesh Agent is disabled."); return; }
        if (!agent.isOnNavMesh) { Log("Alien is not on the NavMesh."); return; }
        if (ennemi != null && (ennemi.EstMort || ennemi.EstEtourdi)) return;
 
        Vector3 delta = joueur.position - transform.position;
        delta.y = 0f;
        float dist = delta.magnitude;
 
        Log("distance to player = " + dist.ToString("F1") + " (portee = " + portee + ")");
 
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
            // the player is detected: walk toward him (path updated 4 times a second)
            SeEngager();
            agent.isStopped = false;
 
            if (Time.time >= prochainCalcul)
            {
                agent.SetDestination(joueur.position);
                prochainCalcul = Time.time + 0.25f;
            }
        }
        else if (engage)
        {
            SeDesengager();
        }
    }
 
    IEnumerator Attaquer()
    {
        if (debugLogs) Debug.Log("[AlienAttack] attack started");
 
        attaqueEnCours = true;
        prochaineAttaque = Time.time + dureeAttaque + cooldown;
 
        JouerSon(sonsAttaque);
 
        if (animator != null && aParamAttack)
            animator.SetTrigger("Attack");
 
        yield return new WaitForSeconds(delaiImpact);
 
        // the hit only lands if the player is still close
        Vector3 delta = joueur.position - transform.position;
        delta.y = 0f;
        if (delta.magnitude <= portee + margeImpact)
        {
            if (debugLogs) Debug.Log("[AlienAttack] hit applied");
            JouerSon(sonsImpact);
            surImpact.Invoke();
        }
        else if (debugLogs)
        {
            Debug.Log("[AlienAttack] player moved away, no hit");
        }
 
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