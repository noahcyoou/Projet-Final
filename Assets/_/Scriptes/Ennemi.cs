using System.Collections;
using System.Collections.Generic;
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
        // only renderers that have a color (avoids errors on shader graphs such as Trigger Zone)
        List<Renderer> liste = new List<Renderer>();
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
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