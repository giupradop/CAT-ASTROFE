using UnityEngine;

// Automatic level exit: when Bigode enters, the player loses control, he keeps walking
// in 'walkDirection' while the screen fades, and the next scene loads. No key press needed.
[RequireComponent(typeof(Collider2D))]
public class SceneExitTrigger2D : MonoBehaviour
{
    [SerializeField] string nextSceneName;
    [Tooltip("1 = keeps walking right, -1 = left, 0 = stops.")]
    [SerializeField, Range(-1f, 1f)] float walkDirection = 1f;
    [SerializeField, Min(0f)] float delay = 0.2f;
    [SerializeField, Min(0.1f)] float fadeDuration = 1f;

    bool used;

    void Reset() => GetComponent<Collider2D>().isTrigger = true;
    void Awake() => GetComponent<Collider2D>().isTrigger = true;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (used) return;
        var player = other.GetComponentInParent<PlayerController2D>();
        if (player == null) return;
        used = true;

        player.SetControlEnabled(false);
        player.SetForcedMove(walkDirection);
        if (!string.IsNullOrEmpty(nextSceneName))
            SceneTransition.LoadScene(nextSceneName, delay, fadeDuration);
    }
}
