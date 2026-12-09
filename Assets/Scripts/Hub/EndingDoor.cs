using UnityEngine;

/// The cult leader's office door. Opens once all three foods are collected.
[RequireComponent(typeof(Collider))]
public class EndingDoor : MonoBehaviour
{
    public GameObject lockedVisual;
    public GameObject openVisual;

    void Reset() => GetComponent<Collider>().isTrigger = true;

    void Start()
    {
        bool open = GameManager.Instance.AllDefeated;
        if (lockedVisual) lockedVisual.SetActive(!open);
        if (openVisual) openVisual.SetActive(open);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") || !GameManager.Instance.AllDefeated) return;
        GameManager.Instance.LoadScene(GameManager.EndingScene);
    }
}
