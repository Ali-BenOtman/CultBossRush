using UnityEngine;

/// Arrow projectile. Sticks into whatever it hits.
/// Fire arrows show the fire visual, and can spawn a light where they land
/// (used in the Wendigo's dark phase to reveal it).
[RequireComponent(typeof(Rigidbody))]
public class Arrow : MonoBehaviour
{
    public int damage = 1;
    public float lifetime = 6f;
    public GameObject fireVisual;
    [Tooltip("Optional: spawned where a fire arrow lands (a small point light that fades).")]
    public GameObject fireImpactPrefab;
    public AudioSource hitAudio;

    Rigidbody rb;
    bool isFire;
    bool stuck;
    GameObject owner;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
    }

    public void Launch(Vector3 velocity, bool fire, GameObject shooter)
    {
        isFire = fire;
        owner = shooter;
        if (fireVisual) fireVisual.SetActive(fire);

        // Don't hit the person who shot it.
        if (owner)
        {
            var myCol = GetComponent<Collider>();
            foreach (var c in owner.GetComponentsInChildren<Collider>())
                if (myCol) Physics.IgnoreCollision(myCol, c);
        }

        SetVelocity(velocity);
        transform.rotation = Quaternion.LookRotation(velocity);
        Destroy(gameObject, lifetime);
    }

    void FixedUpdate()
    {
        if (stuck) return;
        Vector3 v = GetVelocity();
        if (v.sqrMagnitude > 0.1f) transform.rotation = Quaternion.LookRotation(v);
    }

    void OnCollisionEnter(Collision collision)
    {
        if (stuck) return;
        stuck = true;

        Vector3 point = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;

        var target = collision.collider.GetComponentInParent<IDamageable>();
        if (target != null) target.TakeDamage(new DamageInfo(damage, isFire, point, owner));

        if (isFire && fireImpactPrefab) Instantiate(fireImpactPrefab, point, Quaternion.identity);
        if (hitAudio) hitAudio.Play();

        // Stick in place.
        rb.isKinematic = true;
        var col = GetComponent<Collider>();
        if (col) col.enabled = false;
        transform.SetParent(collision.transform, true);
        Destroy(gameObject, 3f);
    }

    // Unity 6 renamed velocity -> linearVelocity.
    void SetVelocity(Vector3 v)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = v;
#else
        rb.velocity = v;
#endif
    }

    Vector3 GetVelocity()
    {
#if UNITY_6000_0_OR_NEWER
        return rb.linearVelocity;
#else
        return rb.velocity;
#endif
    }
}
