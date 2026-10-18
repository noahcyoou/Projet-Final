using System.Collections;
using UnityEngine;

public class Ennemi : MonoBehaviour
{
    public int vie = 3;
    public Color hitColor = Color.red;
    public float flashDuration = 0.15f;

    Renderer[] renderers;
    Color[] originalColors;
    Coroutine flashRoutine;

    void Start()
{
    var liste = new System.Collections.Generic.List<Renderer>();
    foreach (Renderer r in GetComponentsInChildren<Renderer>())
    {
        if (r.material.HasProperty("_Color") || r.material.HasProperty("_BaseColor"))
            liste.Add(r);
    }
    renderers = liste.ToArray();

    originalColors = new Color[renderers.Length];
    for (int i = 0; i < renderers.Length; i++)
        originalColors[i] = renderers[i].material.color;
}

    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Projectile"))
        {
            Destroy(collision.gameObject);
            vie--;

            if (vie <= 0)
            {
                Destroy(gameObject);
            }
            else
            {
                if (flashRoutine != null) StopCoroutine(flashRoutine);
                flashRoutine = StartCoroutine(Flash());
            }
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