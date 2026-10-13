using UnityEngine;
using UnityEngine.Splines;

public class StopSplineOnDestroy : MonoBehaviour
{
    public GameObject target;             // l'objet à surveiller (Grand ennemis)
    public SplineAnimate splineAnimate;   // le mouvement sur le spline
    public IdleAnimation idle;            // le script d'idle à activer
    public Animator animator;             // optionnel : animation keyframe à jouer

    bool hadTarget;
    bool stopped;

    void Awake()
    {
        // L'idle et l'Animator restent éteints tant que l'ennemi est vivant
        if (idle != null) idle.enabled = false;
        if (animator != null) animator.enabled = false;
    }

    void Start()
    {
        if (splineAnimate == null)
            splineAnimate = GetComponent<SplineAnimate>();

        hadTarget = target != null;
    }

    void Update()
    {
        if (stopped || !hadTarget) return;

        if (target == null)
        {
            stopped = true;

            if (splineAnimate != null)
            {
                splineAnimate.Pause();
                splineAnimate.enabled = false;
            }

            if (idle != null) idle.enabled = true;
            if (animator != null) animator.enabled = true;
        }
    }
}