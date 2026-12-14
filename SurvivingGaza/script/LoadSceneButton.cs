using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Scene switching for Button On Click lists.
///   LoadScene(name)  -> loads the scene with that name (e.g. "Level 2")
///   ReloadScene()    -> restarts the current scene
/// </summary>
public class SceneLoader : MonoBehaviour
{
    private bool loading;

    /// <summary>Loads the named scene, e.g. "Level 2".</summary>
    public void LoadScene(string sceneName)
    {
        if (loading) return;   // ignore double clicks

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            string list = "";
            for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
            {
                list += System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i)) + ", ";
            }

            Debug.LogError("SceneLoader: scene '" + sceneName + "' is not in Build Settings. Scenes in the build: "
                           + (list.Length > 0 ? list : "none"), this);
            return;
        }

        Begin(sceneName);
    }

    /// <summary>Restarts the current scene (use this on a Restart button).</summary>
    public void ReloadScene()
    {
        LoadScene(SceneManager.GetActiveScene().name);
    }

    private void Begin(string sceneName)
    {
        loading = true;
        Time.timeScale = 1f;   // the win screen freezes time, so unfreeze before loading
        Debug.Log("SceneLoader: loading '" + sceneName + "'.", this);
        SceneManager.LoadScene(sceneName);
    }
}