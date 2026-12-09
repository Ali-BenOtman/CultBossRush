using System.Collections;
using UnityEngine;

/// The food a boss drops (burger, soda, fries). Walk into it to collect it,
/// which counts the boss as beaten and sends you back to the hub.
[RequireComponent(typeof(Collider))]
public class FoodPickup : MonoBehaviour
{
    public string bossId;
    public float spinSpeed = 90f;
    public float bobHeight = 0.25f;
    public float returnToHubDelay = 2f;
    public AudioSource pickupAudio;
    public GameObject visual;

    Vector3 startPos;
    bool collected;

    void Reset() => GetComponent<Collider>().isTrigger = true;
    void Start() => startPos = transform.position;

    void Update()
    {
        if (collected) return;
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        transform.position = startPos + Vector3.up * Mathf.Sin(Time.time * 2f) * bobHeight;
    }

    void OnTriggerEnter(Collider other)
    {
        if (collected || !other.CompareTag("Player")) return;
        collected = true;
        GameManager.Instance.MarkDefeated(bossId);
        if (pickupAudio) pickupAudio.Play();
        if (visual) visual.SetActive(false);
        StartCoroutine(BackToHub());
    }

    IEnumerator BackToHub()
    {
        yield return new WaitForSeconds(returnToHubDelay);
        GameManager.Instance.ReturnToHub();
    }
}
