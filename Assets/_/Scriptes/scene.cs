using UnityEngine;
using UnityEngine.SceneManagement;

public class ChangeScene : MonoBehaviour
{
    public string sceneName;

    public void Go()
    {
        Debug.Log("Button clicked, loading: '" + sceneName + "'");
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }
}