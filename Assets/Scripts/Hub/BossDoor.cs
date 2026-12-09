using UnityEngine;

/// A door in the hub that leads to a boss arena. Put it on a trigger collider in the doorway.
/// Once that boss is beaten the door closes (shows beatenVisual instead).
[RequireComponent(typeof(Collider))]
public class BossDoor : MonoBehaviour
{
    public string bossId = "Wendigo";
    public string arenaScene = "Arena_Wendigo";
    [Tooltip("Where the player stands when they come back to the hub from this boss.")]
    public Transform returnSpawn;
    public GameObject openVisual;
    public GameObject beatenVisual;

    bool beaten;

    void Reset() => GetComponent<Collider>().isTrigger = true;

    void Start()
    {
        beaten = GameManager.Instance.IsDefeated(bossId);
        if (openVisual) openVisual.SetActive(!beaten);
        if (beatenVisual) beatenVisual.SetActive(beaten);

        // Coming back from this boss? Stand in front of this door.
        if (returnSpawn && GameManager.Instance.LastBossVisited == bossId)
        {
            var p = GameObject.FindWithTag("Player");
            var pm = p ? p.GetComponent<PlayerMovement>() : null;
            if (pm) pm.Teleport(returnSpawn.position, returnSpawn.rotation);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (beaten || !other.CompareTag("Player")) return;
        GameManager.Instance.EnterBossArena(bossId, arenaScene);
    }
}
