using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;
using UnityEngine.AI;
 
public class EnnemiAlien : MonoBehaviour
{
    public int vie = 3;
 
    [Header("Flash")]
    public Color hitColor = Color.red;
    public float flashDuration = 0.15f;
 
    [Header("Animation")]
    public Animator animator;          // the Animator on the model child
    public float hurtPauseTime = 0.4f; // stops moving while hurt (0 = no pause)
 
    [Header("Death fall")]
    public float dureeChute = 0.6f;    // time to fall (accelerating)
    public float angleRebond = 6f;     // small rebound on landing, in degrees (0 = none)
    public float dureeRebond = 0.3f;
    public float margeSol = 0.02f;     // small gap kept above the floor
 
    [Header("Death decomposition")]
    public GameObject poofPrefab;                              // smoke puff
    public Color cendreColor = new Color(0.15f, 0.15f, 0.15f); // ash color at the end
    public float pauseAvantDecomposition = 0.5f;               // time lying still
    public float dureeDecomposition = 1.5f;                    // time to decompose
    public float enfoncement = 0f;                             // how far he sinks into the floor
 
    [Header("Blood")]
    public GameObject bloodPrefab;
    public float bloodLifetime = 2f;
 
    [Header("Sounds")]
    public AudioClip[] sonsDegat;      // played each time he takes damage
    public AudioClip[] sonsMort;       // played when he dies
    [Range(0f, 1f)] public float volumeSons = 1f;
    [Range(0f, 0.3f)] public float variationPitch = 0.1f; // random pitch +/- so it never sounds identical
 
    [Header("Debug")]
    public bool debugLogs = true;      // untick once the loot works
 
    public bool EstMort { get { return mort; } }
    public bool EstEtourdi { get; private set; }
 
    Renderer[] renderers;
    Color[] originalColors;
    Coroutine flashRoutine;
    Coroutine hurtRoutine;
    SplineAnimate splineAnimate;
    NavMeshAgent agent;
    AlienAttack attaque;
    AlienWander errance;
    AlienLoot loot;
    AudioSource source;
    bool aParamHit;
    bool mort;
 
    void Start()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();
 
        splineAnimate = GetComponent<SplineAnimate>();
        agent = GetComponent<NavMeshAgent>();
        attaque = GetComponent<AlienAttack>();
        errance = GetComponent<AlienWander>();
        loot = GetComponent<AlienLoot>();
 
        // audio: uses the AudioSource on the alien (adds one if missing)
        source = GetComponent<AudioSource>();
        if (source == null) source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 1f; // 3D sound: volume depends on distance
 
        if (animator != null)
        {
            foreach (AnimatorControllerParameter p in animator.parameters)
            {
                if (p.name == "Hit") aParamHit = true;
            }
        }
 
        // only renderers that have a color (avoids errors on shader graphs such as Trigger Zone)
        List<Renderer> liste = new List<Renderer>();
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer) continue;
            Material m = r.sharedMaterial;
            if (m != null && (m.HasProperty("_BaseColor") || m.HasProperty("_Color")))
                liste.Add(r);
        }
        renderers = liste.ToArray();
 
        originalColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            originalColors[i] = renderers[i].material.color;
        }
    }
 
    void OnCollisionEnter(Collision collision)
    {
        if (mort) return;
        if (!collision.gameObject.CompareTag("Projectile")) return;
 
        ContactPoint contact = collision.GetContact(0);
        Destroy(collision.gameObject);
        vie--;
 
        SpawnBlood(contact.point, contact.normal);
 
        if (vie <= 0)
        {
            Mourir();
            return;
        }
 
        JouerSonDegat();
 
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(Flash());
 
        // being hurt cancels an attack in progress
        if (attaque != null) attaque.Interrompre();
 
        if (animator != null && aParamHit) animator.SetTrigger("Hit");
 
        if (hurtPauseTime > 0f && (splineAnimate != null || agent != null))
        {
            if (hurtRoutine != null) StopCoroutine(hurtRoutine);
            hurtRoutine = StartCoroutine(PauseMouvement());
        }
    }
 
    void SpawnBlood(Vector3 point, Vector3 normal)
    {
        if (bloodPrefab == null) return;
        GameObject blood = Instantiate(bloodPrefab, point, Quaternion.LookRotation(normal));
        Destroy(blood, bloodLifetime);
    }
 
    // Plays a random "damage" sound. Call it from anywhere: GetComponent<EnnemiAlien>().JouerSonDegat();
    public void JouerSonDegat()
    {
        if (source == null || sonsDegat == null || sonsDegat.Length == 0) return;
 
        AudioClip clip = sonsDegat[Random.Range(0, sonsDegat.Length)];
        if (clip == null) return;
 
        source.pitch = 1f + Random.Range(-variationPitch, variationPitch);
        source.PlayOneShot(clip, volumeSons);
    }
 
    // plays at his position, so the sound keeps going after the alien is destroyed
    void JouerSonMort()
    {
        if (sonsMort == null || sonsMort.Length == 0) return;
 
        AudioClip clip = sonsMort[Random.Range(0, sonsMort.Length)];
        if (clip != null)
            AudioSource.PlayClipAtPoint(clip, transform.position, volumeSons);
    }
 
    void Mourir()
    {
        mort = true;
        JouerSonMort();
 
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        if (hurtRoutine != null) StopCoroutine(hurtRoutine);
 
        for (int i = 0; i < renderers.Length; i++)
            renderers[i].material.color = originalColors[i];
 
        if (attaque != null)
        {
            attaque.Interrompre();
            attaque.enabled = false;
        }
        if (errance != null) errance.enabled = false;
        if (splineAnimate != null) splineAnimate.Pause();
        if (agent != null) agent.enabled = false;
 
        // turns off every collider (including a touch-damage zone on a child)
        foreach (Collider c in GetComponentsInChildren<Collider>())
            c.enabled = false;
 
        StartCoroutine(SequenceMort());
    }
 
    IEnumerator SequenceMort()
    {
        Transform model = animator != null ? animator.transform : transform;
        if (animator != null) animator.speed = 0f; // freezes the pose
 
        Vector3 posOrigine = model.localPosition;
        float correction = CalculerCorrectionSol(model);
 
        // 1. fall backwards, with easing, without sinking into the floor
        yield return StartCoroutine(Tombe(model, posOrigine, correction));
 
        // 2. lie still for a moment
        yield return new WaitForSeconds(pauseAvantDecomposition);
 
        // 3. puff of smoke, then the item drops
        if (poofPrefab != null)
        {
            GameObject poof = Instantiate(poofPrefab, model.position + Vector3.up * 0.5f, Quaternion.identity);
            Destroy(poof, 3f);
        }
 
        if (debugLogs) Debug.Log("[Ennemi] " + name + ": drop moment reached, AlienLoot found = " + (loot != null));
        if (loot != null) loot.Dropper();
 
        // 4. decomposition
        yield return StartCoroutine(Decomposer(model, posOrigine, correction));
 
        Destroy(gameObject);
    }
 
    // How far the body must be lifted so it lies ON the floor instead of in it
    float CalculerCorrectionSol(Transform model)
    {
        float solY = transform.position.y;
        RaycastHit hit;
        if (Physics.Raycast(transform.position + Vector3.up, Vector3.down, out hit, 3f, ~0, QueryTriggerInteraction.Ignore))
            solY = hit.point.y;
 
        Quaternion rotOrigine = model.localRotation;
        model.localRotation = rotOrigine * Quaternion.Euler(-90f, 0f, 0f);
 
        float minY = float.MaxValue;
        Mesh mesh = new Mesh();
        foreach (SkinnedMeshRenderer smr in model.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            smr.BakeMesh(mesh);
            Matrix4x4 m = smr.transform.localToWorldMatrix;
            foreach (Vector3 v in mesh.vertices)
            {
                float y = m.MultiplyPoint3x4(v).y;
                if (y < minY) minY = y;
            }
        }
        Destroy(mesh);
 
        model.localRotation = rotOrigine; // back to standing
 
        if (minY == float.MaxValue) return 0f;
        return Mathf.Max(0f, solY + margeSol - minY);
    }
 
    IEnumerator Tombe(Transform model, Vector3 posOrigine, float correction)
    {
        Quaternion debut = model.localRotation;
        Quaternion fin = debut * Quaternion.Euler(-90f, 0f, 0f); // falls backwards
 
        // accelerating fall (ease in, like gravity)
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / dureeChute;
            float k = Mathf.Clamp01(t);
            k = k * k;
            model.localRotation = Quaternion.Slerp(debut, fin, k);
            model.localPosition = posOrigine + Vector3.up * (correction * k);
            yield return null;
        }
 
        // small rebound on landing
        t = 0f;
        while (t < 1f && angleRebond > 0f)
        {
            t += Time.deltaTime / dureeRebond;
            float k = Mathf.Clamp01(t);
            float r = Mathf.Sin(k * Mathf.PI) * angleRebond * (1f - k);
            model.localRotation = fin * Quaternion.Euler(r, 0f, 0f);
            yield return null;
        }
 
        model.localRotation = fin;
        model.localPosition = posOrigine + Vector3.up * correction;
    }
 
    IEnumerator Decomposer(Transform model, Vector3 posOrigine, float correction)
    {
        Vector3 echelleDepart = model.localScale;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / dureeDecomposition;
            float k = Mathf.Clamp01(t);
            k = k * k * (3f - 2f * k); // smooth in and out
 
            for (int i = 0; i < renderers.Length; i++)
                renderers[i].material.color = Color.Lerp(originalColors[i], cendreColor, k);
 
            float s = Mathf.Lerp(1f, 0.1f, k);
            model.localScale = echelleDepart * s;
            model.localPosition = posOrigine + Vector3.up * (correction * s - enfoncement * k);
 
            yield return null;
        }
    }
 
    IEnumerator PauseMouvement()
    {
        EstEtourdi = true;
        if (splineAnimate != null) splineAnimate.Pause();
        if (agent != null && agent.enabled) agent.isStopped = true;
 
        yield return new WaitForSeconds(hurtPauseTime);
 
        EstEtourdi = false;
        if (!mort)
        {
            if (splineAnimate != null) splineAnimate.Play();
            if (agent != null && agent.enabled) agent.isStopped = false;
        }
    }
 
    IEnumerator Flash()
    {
        foreach (Renderer r in renderers)
            r.material.color = hitColor;
 
        yield return new WaitForSeconds(flashDuration);
 
        for (int i = 0; i < renderers.Length; i++)
            renderers[i].material.color = originalColors[i];
    }
}