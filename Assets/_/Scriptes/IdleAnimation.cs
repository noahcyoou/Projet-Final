using UnityEngine;

public class IdleAnimation : MonoBehaviour
{
    [Header("Flottement")]
    public float amplitude = 0.15f;      // hauteur du mouvement
    public float vitesse = 2f;           // vitesse du mouvement

    [Header("Rotation (optionnel)")]
    public float vitesseRotation = 0f;   // 0 = aucune, ex: 30

    [Header("Pulsation (optionnel)")]
    public float amplitudePulsation = 0f; // 0 = aucune, ex: 0.05
    public float vitessePulsation = 3f;

    Vector3 positionDepart;
    Vector3 echelleDepart;
    float decalage;

    void Start()
    {
        positionDepart = transform.localPosition;
        echelleDepart = transform.localScale;
        decalage = Random.Range(0f, 10f); // chaque objet bouge à son rythme
    }

    void Update()
    {
        float t = Time.time + decalage;

        // Flottement
        float y = Mathf.Sin(t * vitesse) * amplitude;
        transform.localPosition = positionDepart + new Vector3(0f, y, 0f);

        // Rotation
        if (vitesseRotation != 0f)
            transform.Rotate(0f, vitesseRotation * Time.deltaTime, 0f);

        // Pulsation
        if (amplitudePulsation != 0f)
        {
            float s = 1f + Mathf.Sin(t * vitessePulsation) * amplitudePulsation;
            transform.localScale = echelleDepart * s;
        }
    }
}