using System.Collections;
using UnityEngine;

// When Bigode enters this trigger he stops, lies down, falls asleep (with floating "Z"s)
// and the next scene loads. Used at the end of the Beco, after he squeezes through the fence gap.
// It does not touch Bigode's Animator: it hides his sprite and plays the frames on a separate object.
[RequireComponent(typeof(Collider2D))]
public class SleepCutscene2D : MonoBehaviour
{
    [Header("Frames")]
    [Tooltip("Lie-down animation, from standing to lying.")]
    [SerializeField] Sprite[] lieDownFrames;
    [Tooltip("Sleeping loop (eyes closed). Two frames = slow breathing.")]
    [SerializeField] Sprite[] sleepFrames;
    [SerializeField] Sprite zSprite;
    [SerializeField, Min(0.02f)] float lieDownFrameTime = 0.12f;
    [SerializeField, Min(0.1f)] float breathFrameTime = 0.7f;

    [Header("Timing")]
    [Tooltip("Seconds Bigode stays asleep before the next scene starts.")]
    [SerializeField, Min(0f)] float sleepSeconds = 4f;
    [SerializeField] string nextSceneName = "Sonho";
    [SerializeField, Min(0.1f)] float fadeDuration = 1.5f;

    [Header("Zzz")]
    [SerializeField, Min(0.1f)] float zInterval = 0.8f;
    [SerializeField] Vector2 zOffset = new Vector2(0.9f, 1.1f);

    bool started;

    void Reset() => GetComponent<Collider2D>().isTrigger = true;
    void Awake() => GetComponent<Collider2D>().isTrigger = true;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (started) return;
        var player = other.GetComponentInParent<PlayerController2D>();
        if (player == null) return;
        started = true;
        StartCoroutine(Run(player));
    }

    IEnumerator Run(PlayerController2D player)
    {
        player.SetControlEnabled(false);
        player.SetForcedMove(0f);

        // let him slide to a stop and land
        var body = player.GetComponent<Rigidbody2D>();
        float wait = 0f;
        while (body != null && (Mathf.Abs(body.linearVelocity.x) > 0.05f || Mathf.Abs(body.linearVelocity.y) > 0.05f) && wait < 1.5f)
        {
            wait += Time.deltaTime;
            yield return null;
        }
        if (body != null) { body.linearVelocity = Vector2.zero; body.bodyType = RigidbodyType2D.Kinematic; }

        // hide Bigode (sprite + stamina bar) and show the sleeping copy in the same place
        var renderers = player.GetComponentsInChildren<SpriteRenderer>();
        var main = renderers.Length > 0 ? renderers[0] : null;
        var sleeper = new GameObject("BigodeDormindo").AddComponent<SpriteRenderer>();
        sleeper.transform.position = main != null ? main.transform.position : player.transform.position;
        if (main != null)
        {
            sleeper.flipX = main.flipX;
            sleeper.sortingLayerID = main.sortingLayerID;
            sleeper.sortingOrder = main.sortingOrder;
            sleeper.sharedMaterial = main.sharedMaterial;
            sleeper.color = main.color;
        }
        foreach (var r in renderers) r.enabled = false;

        foreach (var frame in lieDownFrames)
        {
            sleeper.sprite = frame;
            yield return new WaitForSeconds(lieDownFrameTime);
        }

        float t = 0f, nextZ = 0.3f, nextBreath = 0f;
        int breath = 0;
        bool loading = false;
        while (true)
        {
            if (sleepFrames != null && sleepFrames.Length > 0 && t >= nextBreath)
            {
                sleeper.sprite = sleepFrames[breath++ % sleepFrames.Length];
                nextBreath = t + breathFrameTime;
            }
            if (zSprite != null && t >= nextZ)
            {
                StartCoroutine(FloatZ(sleeper));
                nextZ = t + zInterval;
            }
            if (!loading && t >= sleepSeconds)
            {
                loading = true;
                if (!string.IsNullOrEmpty(nextSceneName))
                    SceneTransition.LoadScene(nextSceneName, 0f, fadeDuration);
            }
            t += Time.deltaTime;
            yield return null;
        }
    }

    IEnumerator FloatZ(SpriteRenderer sleeper)
    {
        var z = new GameObject("Z").AddComponent<SpriteRenderer>();
        z.sprite = zSprite;
        z.sortingLayerID = sleeper.sortingLayerID;
        z.sortingOrder = sleeper.sortingOrder + 1;
        float side = sleeper.flipX ? -1f : 1f;
        Vector3 start = sleeper.transform.position + new Vector3(zOffset.x * side, zOffset.y, 0f);
        float life = 1.8f, e = 0f;
        float scale = Random.Range(0.8f, 1.2f);
        while (e < life)
        {
            float k = e / life;
            z.transform.position = start + new Vector3(Mathf.Sin(k * 6f) * 0.15f * side + k * 0.4f * side, k * 1.3f, 0f);
            z.transform.localScale = Vector3.one * scale * Mathf.Lerp(0.6f, 1.3f, k);
            z.color = new Color(1f, 1f, 1f, k < 0.2f ? k / 0.2f : 1f - (k - 0.2f) / 0.8f);
            e += Time.deltaTime;
            yield return null;
        }
        Destroy(z.gameObject);
    }
}
