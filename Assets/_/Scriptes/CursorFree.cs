using UnityEngine;

public class CursorFree : MonoBehaviour
{
    CursorLockMode previousLock;
    bool previousVisible;

    void Start()
    {
        // remember how the cursor was before this scene
        previousLock = Cursor.lockState;
        previousVisible = Cursor.visible;
    }

    void LateUpdate()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void OnDestroy()
    {
        // runs when the scene unloads: put the cursor back as it was
        Cursor.lockState = previousLock;
        Cursor.visible = previousVisible;
    }
}