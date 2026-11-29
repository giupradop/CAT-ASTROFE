using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Park eagle, boss-style pattern (easy Cuphead feel):
// 1) flies back and forth high in the sky, following the camera;
// 2) every few seconds it comes over Bigode, pulls back a little,
// 3) switches to the dive pose (the warning) and waits a moment,
// 4) dives in a straight line to where Bigode WAS when the dive started.
// If it reaches Bigode, he is caught and the scene restarts. If it hits cover
// (tree canopy, bridge... anything on the cover layers) or misses, it climbs back up.
// No Animator: it swaps sprites itself.
public class EagleDiver2D : MonoBehaviour
{
    enum State { Patrol, Approach, Windup, Telegraph, Dive, Recover, Done }

    [Header("Sprites")]
    [SerializeField] Sprite[] flyFrames;
    [Tooltip("Pose used for the warning and the dive (drawn facing right/down).")]
    [SerializeField] Sprite diveSprite;
    [SerializeField, Min(0.02f)] float flyFrameTime = 0.08f;

    [Header("Target")]
    [SerializeField] Transform player;
    [Tooltip("Empty = Camera.main")]
    [SerializeField] Camera cam;

    [Header("Patrol (relative to the camera centre)")]
    [SerializeField] float patrolHeight = 5.5f;
    [SerializeField, Min(1f)] float patrolHalfWidth = 10f;
    [SerializeField, Min(0.5f)] float patrolSpeed = 6f;
    [SerializeField] float bobAmplitude = 0.35f;
    [SerializeField] float bobSpeed = 3f;

    [Header("Attack")]
    [Tooltip("Random time (seconds) of patrol between two dives.")]
    [SerializeField] Vector2 timeBetweenDives = new Vector2(3.5f, 6f);
    [SerializeField, Min(1f)] float approachSpeed = 10f;
    [Tooltip("How far it pulls back before diving (the 'volta para tras').")]
    [SerializeField] float windupDistance = 1.5f;
    [SerializeField, Min(0.05f)] float windupTime = 0.35f;
    [Tooltip("Time holding the dive pose before it goes: the player's warning.")]
    [SerializeField, Min(0f)] float telegraphTime = 0.5f;
    [SerializeField, Min(1f)] float diveSpeed = 17f;
    [Tooltip("Aims where Bigode will be after this many seconds (0 = where he is).")]
    [SerializeField, Min(0f)] float leadTime = 0f;
    [SerializeField, Min(0.1f)] float catchRadius = 0.7f;
    [Tooltip("Layers that protect Bigode: the dive stops when it hits them (put tree canopies, bridges, etc. here).")]
    [SerializeField] LayerMask coverMask = 1 << 6;
    [SerializeField, Min(1f)] float recoverSpeed = 8f;

    [Header("Audio")]
    public AudioSource screechSound;
    public AudioSource deathSound;

    [Header("Death")]
    [SerializeField] float restartDelay = 0.4f;
    [SerializeField] float fadeDuration = 0.4f;

    SpriteRenderer sr;
    State state = State.Patrol;
    float stateTimer, nextDive, animTimer;
    int frame, patrolDir = 1;
    Vector3 diveTarget, windupStart;

    void Awake()
    {
        sr = GetComponentInChildren<SpriteRenderer>();
        if (cam == null) cam = Camera.main;
        if (player == null)
        {
            var p = FindFirstObjectByType<PlayerController2D>();
            if (p != null) player = p.transform;
        }
        nextDive = Random.Range(timeBetweenDives.x, timeBetweenDives.y);
    }

    Vector3 CamCenter => cam != null ? cam.transform.position : transform.position;
    float SkyY => CamCenter.y + patrolHeight + Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;

    void Update()
    {
        if (player == null || state == State.Done) return;
        stateTimer += Time.deltaTime;

        switch (state)
        {
            case State.Patrol:
            {
                float left = CamCenter.x - patrolHalfWidth, right = CamCenter.x + patrolHalfWidth;
                var pos = transform.position;
                pos.x += patrolDir * patrolSpeed * Time.deltaTime;
                if (pos.x > right) { pos.x = right; patrolDir = -1; }
                if (pos.x < left) { pos.x = left; patrolDir = 1; }
                pos.y = Mathf.MoveTowards(pos.y, SkyY, recoverSpeed * Time.deltaTime);
                Face(patrolDir);
                transform.position = pos;
                Fly();
                if (stateTimer >= nextDive) Go(State.Approach);
                break;
            }
            case State.Approach:   // comes over Bigode, a bit behind him
            {
                var target = new Vector3(player.position.x - patrolDir * 2.5f, SkyY - 0.5f, 0f);
                transform.position = Vector3.MoveTowards(transform.position, target, approachSpeed * Time.deltaTime);
                Face(player.position.x - transform.position.x);
                Fly();
                if ((transform.position - target).sqrMagnitude < 0.05f || stateTimer > 2.5f)
                {
                    windupStart = transform.position;
                    Go(State.Windup);
                }
                break;
            }
            case State.Windup:     // pulls back and up a little
            {
                float side = Mathf.Sign(player.position.x - windupStart.x);
                var back = windupStart + new Vector3(-side * windupDistance, windupDistance * 0.6f, 0f);
                transform.position = Vector3.Lerp(windupStart, back, Mathf.SmoothStep(0f, 1f, stateTimer / windupTime));
                Face(side);
                Fly();
                if (stateTimer >= windupTime)
                {
                    sr.sprite = diveSprite;
                    if (screechSound != null) screechSound.Play();
                    Go(State.Telegraph);
                }
                break;
            }
            case State.Telegraph:  // holds the dive pose: the warning
                Face(player.position.x - transform.position.x);
                if (stateTimer >= telegraphTime)
                {
                    var prb = player.GetComponent<Rigidbody2D>();
                    Vector3 lead = prb != null ? new Vector3(prb.linearVelocity.x * leadTime, 0f, 0f) : Vector3.zero;
                    diveTarget = player.position + lead + Vector3.up * 0.4f;
                    Go(State.Dive);
                }
                break;
            case State.Dive:
            {
                var next = Vector3.MoveTowards(transform.position, diveTarget, diveSpeed * Time.deltaTime);
                var hit = Physics2D.Linecast(transform.position, next, coverMask);
                transform.position = next;
                if (Vector2.Distance(transform.position, player.position + Vector3.up * 0.4f) <= catchRadius)
                {
                    Catch();
                    break;
                }
                if (hit.collider != null || (transform.position - diveTarget).sqrMagnitude < 0.01f)
                    Go(State.Recover);
                break;
            }
            case State.Recover:    // climbs back to the sky
            {
                var pos = transform.position;
                pos.y = Mathf.MoveTowards(pos.y, SkyY, recoverSpeed * Time.deltaTime);
                pos.x += patrolDir * patrolSpeed * 0.5f * Time.deltaTime;
                Face(patrolDir);
                transform.position = pos;
                Fly();
                if (Mathf.Abs(pos.y - SkyY) < 0.1f)
                {
                    nextDive = Random.Range(timeBetweenDives.x, timeBetweenDives.y);
                    Go(State.Patrol);
                }
                break;
            }
        }
    }

    void Go(State s) { state = s; stateTimer = 0f; }

    void Fly()
    {
        if (flyFrames == null || flyFrames.Length == 0) return;
        animTimer += Time.deltaTime;
        if (animTimer >= flyFrameTime)
        {
            animTimer = 0f;
            frame = (frame + 1) % flyFrames.Length;
        }
        sr.sprite = flyFrames[frame];
    }

    void Face(float dir)
    {
        if (Mathf.Abs(dir) > 0.01f) sr.flipX = dir < 0f;
    }

    void Catch()
    {
        state = State.Done;
        if (deathSound != null) deathSound.Play();
        var pc = player.GetComponent<PlayerController2D>();
        if (pc != null) pc.enabled = false;
        var rb = player.GetComponent<Rigidbody2D>();
        if (rb != null) rb.linearVelocity = Vector2.zero;
        StartCoroutine(CarryAway());
        SceneTransition.LoadScene(SceneManager.GetActiveScene().name, restartDelay, fadeDuration);
    }

    // the eagle flies off with Bigode while the screen fades
    IEnumerator CarryAway()
    {
        var rb = player.GetComponent<Rigidbody2D>();
        if (rb != null) rb.bodyType = RigidbodyType2D.Kinematic;
        sr.sprite = flyFrames != null && flyFrames.Length > 0 ? flyFrames[0] : sr.sprite;
        float t = 0f;
        while (t < 2f)
        {
            t += Time.deltaTime;
            transform.position += new Vector3((sr.flipX ? -1f : 1f) * 4f, 5f, 0f) * Time.deltaTime;
            player.position = transform.position + Vector3.down * 0.6f;
            Fly();
            yield return null;
        }
    }
}
