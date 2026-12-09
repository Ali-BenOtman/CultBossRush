using System.Collections;
using UnityEngine;

/// "You died" panel with Restart (back to the hub) and Quit (main menu).
/// Hook the two buttons' OnClick to Restart() and Quit().
public class DeathScreen : MonoBehaviour
{
    public PlayerHealth player;
    public GameObject panel;
    public float delayBeforeShowing = 1.2f;

    void Start()
    {
        if (panel) panel.SetActive(false);
        if (!player)
        {
            var p = GameObject.FindWithTag("Player");
            if (p) player = p.GetComponent<PlayerHealth>();
        }
        if (player) player.OnDied += HandleDied;
    }

    void OnDestroy()
    {
        if (player) player.OnDied -= HandleDied;
    }

    void HandleDied() => StartCoroutine(Show());

    IEnumerator Show()
    {
        yield return new WaitForSeconds(delayBeforeShowing);
        if (panel) panel.SetActive(true);
        Time.timeScale = 0f;
        ThirdPersonCamera.SetCursorLocked(false);
    }

    public void Restart() => GameManager.Instance.ReturnToHub();

    public void Quit() => GameManager.Instance.LoadScene(GameManager.MainMenuScene);
}
