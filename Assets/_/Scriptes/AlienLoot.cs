using UnityEngine;

public class AlienLoot : MonoBehaviour
{
    [Header("Item to drop (use ONE of the two)")]
    public GameObject prefabObjet;      // a prefab from the Project panel (cle1...), spawned on death
    public GameObject objetDeLaScene;   // OR an object already in the scene (hidden), revealed on death

    [Header("Chance")]
    [Range(0f, 1f)]
    public float chance = 1f;           // 1 = always, 0.5 = half of the time

    [Header("Placement")]
    public Vector3 decalage = new Vector3(0f, 0.5f, 0f); // offset from the alien's feet
    public bool poserSurLeSol = true;   // places the item just above the floor
    public float hauteurSurSol = 0.3f;  // height above the floor
    public float forceSaut = 0f;        // little pop if the item has a Rigidbody (0 = none)

    [Header("Debug")]
    public bool debugLogs = true;       // untick once the loot works

    bool dejaDrop;

    public void Dropper()
    {
        if (debugLogs) Debug.Log("[AlienLoot] Dropper() called on " + name);

        if (dejaDrop) return;
        dejaDrop = true;

        if (Random.value > chance)
        {
            if (debugLogs) Debug.Log("[AlienLoot] no drop this time (chance)");
            return;
        }

        Vector3 position = transform.position + decalage;
        if (poserSurLeSol)
        {
            RaycastHit hit;
            if (Physics.Raycast(transform.position + Vector3.up, Vector3.down, out hit, 5f, ~0, QueryTriggerInteraction.Ignore))
                position = hit.point + Vector3.up * hauteurSurSol;
        }

        GameObject objet = null;

        if (prefabObjet != null)
        {
            objet = Instantiate(prefabObjet, position, Quaternion.identity);
        }
        else if (objetDeLaScene != null)
        {
            objet = objetDeLaScene;
            objet.transform.position = position; // moved before being shown
        }
        else
        {
            Debug.LogWarning("[AlienLoot] " + name + ": no item assigned (Prefab Objet is empty).");
            return;
        }

        if (!objet.activeSelf) objet.SetActive(true);

        if (debugLogs) Debug.Log("[AlienLoot] item placed: " + objet.name + " at " + position);

        Rigidbody rb = objet.GetComponent<Rigidbody>();
        if (rb != null && !rb.isKinematic && forceSaut > 0f)
            rb.AddForce(Vector3.up * forceSaut, ForceMode.VelocityChange);
    }
}