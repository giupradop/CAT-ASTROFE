using UnityEngine;

// Water lily: bobs on the water. Options:
// - sinks: if Bigode stays on it for 'sinkAfter' seconds it sinks, then comes back up after a while;
// - moveRange > 0: drifts left and right, carrying Bigode with it.
[RequireComponent(typeof(Rigidbody2D))]
public class SinkingPlatform2D : MonoBehaviour
{
    [SerializeField] bool sinks = true;
    [SerializeField, Min(0.1f)] float sinkAfter = 1.2f;
    [SerializeField] float sinkDepth = 2f;
    [SerializeField, Min(0.1f)] float sinkTime = 0.8f;
    [SerializeField, Min(0.1f)] float resurfaceAfter = 2.5f;
    [SerializeField] Sprite floatingSprite;
    [SerializeField] Sprite sinkingSprite;
    [SerializeField] float bobAmplitude = 0.06f;
    [SerializeField] float bobSpeed = 2f;

    [Header("Drift (0 = stays in place)")]
    [SerializeField, Min(0f)] float moveRange = 0f;
    [SerializeField, Min(0f)] float moveSpeed = 1f;

    Rigidbody2D body;
    SpriteRenderer sr;
    Collider2D col;
    Rigidbody2D rider;
    Vector2 home;
    float standTime, sinkProgress, underTimer, phase;
    bool playerOn, sinking;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        sr = GetComponentInChildren<SpriteRenderer>();
        col = GetComponent<Collider2D>();
        home = body.position;
        phase = Random.value * 10f;
    }

    void OnCollisionStay2D(Collision2D c)
    {
        var pc = c.collider.GetComponentInParent<PlayerController2D>();
        if (pc == null) return;
        foreach (var contact in c.contacts)
            if (contact.normal.y < -0.5f)   // player is on top
            {
                playerOn = true;
                rider = pc.GetComponent<Rigidbody2D>();
                return;
            }
    }

    void FixedUpdate()
    {
        if (sinks)
        {
            if (!sinking)
            {
                standTime = playerOn ? standTime + Time.fixedDeltaTime : Mathf.Max(0f, standTime - Time.fixedDeltaTime);
                if (standTime >= sinkAfter) { sinking = true; if (sinkingSprite != null) sr.sprite = sinkingSprite; }
            }
            if (sinking)
            {
                if (sinkProgress < 1f) sinkProgress = Mathf.Min(1f, sinkProgress + Time.fixedDeltaTime / sinkTime);
                else
                {
                    if (col != null) col.enabled = false;
                    underTimer += Time.fixedDeltaTime;
                    if (underTimer >= resurfaceAfter) { sinking = false; underTimer = 0f; standTime = 0f; }
                }
            }
            else if (sinkProgress > 0f)
            {
                sinkProgress = Mathf.Max(0f, sinkProgress - Time.fixedDeltaTime / sinkTime);
                if (col != null) col.enabled = true;
                if (sinkProgress <= 0f && floatingSprite != null) sr.sprite = floatingSprite;
            }
        }

        float t = Time.time + phase;
        float bob = Mathf.Sin(t * bobSpeed) * bobAmplitude * (1f - sinkProgress);
        float drift = moveRange > 0f ? Mathf.Sin(t * moveSpeed) * moveRange : 0f;
        var target = home + new Vector2(drift, bob - sinkProgress * sinkDepth);

        // carry Bigode along horizontally
        if (playerOn && rider != null)
            rider.position += new Vector2(target.x - body.position.x, 0f);

        body.MovePosition(target);
        playerOn = false;
    }
}
