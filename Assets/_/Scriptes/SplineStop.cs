using UnityEngine;
using UnityEngine.Splines;

public class StopSplineOnDestroy : MonoBehaviour
{
    public GameObject target;            // the object to watch
    public SplineAnimate splineAnimate;  // the spline movement to stop

    bool hadTarget;
    bool stopped;

    void Start()
    {
        if (splineAnimate == null)
            splineAnimate = GetComponent<SplineAnimate>();

        hadTarget = target != null;
    }

    void Update()
    {
        if (stopped || !hadTarget) return;

        // Unity returns true for "== null" once an object has been destroyed
        if (target == null)
        {
            splineAnimate.Pause();
            stopped = true;
        }
    }
}