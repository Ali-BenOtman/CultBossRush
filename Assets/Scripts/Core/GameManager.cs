using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// Remembers which bosses are beaten and handles scene changes.
/// You do NOT need to place this in a scene: it creates itself on Play.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    // Scene names. They must match the scene files and be in Build Settings.
    public const string MainMenuScene = "MainMenu";
    public const string HubScene = "Hub";
    public const string EndingScene = "Ending";

    public static readonly string[] AllBossIds = { "Wendigo", "Chronos", "Cthulhu" };

    readonly HashSet<string> defeated = new HashSet<string>();

    /// The boss door the player last went through. The hub uses it to place you
    /// in front of that door when you come back.
    public string LastBossVisited { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("GameManager");
        Instance = go.AddComponent<GameManager>();
        DontDestroyOnLoad(go);
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public bool IsDefeated(string bossId) => defeated.Contains(bossId);

    public int DefeatedCount => defeated.Count;

    public bool AllDefeated
    {
        get
        {
            foreach (var id in AllBossIds) if (!defeated.Contains(id)) return false;
            return true;
        }
    }

    public void MarkDefeated(string bossId)
    {
        if (!string.IsNullOrEmpty(bossId)) defeated.Add(bossId);
    }

    public void EnterBossArena(string bossId, string sceneName)
    {
        LastBossVisited = bossId;
        LoadScene(sceneName);
    }

    public void ReturnToHub() => LoadScene(HubScene);

    public void LoadScene(string sceneName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    /// Wipes progress, for "New Game" on the main menu.
    public void ResetRun()
    {
        defeated.Clear();
        LastBossVisited = null;
    }
}
