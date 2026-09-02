using UnityEngine;
using UnityEngine.SceneManagement;

public class GameSpeedController : MonoBehaviour
{
    [Header("Set game speed (1 = normal, 2 = double, etc.)")]
    public float gameSpeed = 1.5f;

    // Example: Set different speeds for different levels
    [System.Serializable]
    public struct LevelSpeed
    {
        public string sceneName;
        public float speed;
    }
    public LevelSpeed[] levelSpeeds;

    void Start()
    {
        SetGameSpeedForCurrentLevel();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    public void SetGameSpeed()
    {
        Time.timeScale = gameSpeed;
    }

    void SetGameSpeedForCurrentLevel()
    {
        string currentScene = SceneManager.GetActiveScene().name;
        foreach (var ls in levelSpeeds)
        {
            if (ls.sceneName == currentScene)
            {
                Time.timeScale = ls.speed;
                return;
            }
        }
        // Default speed if not found
        Time.timeScale = gameSpeed;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SetGameSpeedForCurrentLevel();
    }

    public void ResetGameSpeed()
    {
        Time.timeScale = 1f;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }
}
