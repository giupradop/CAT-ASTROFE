using System.Collections;
using UnityEngine;

// Scene intro: Bigode starts asleep where he is, then gets up (frames), then the player gets control.
// It hides Bigode's own sprite meanwhile, so his Animator is not touched.
public class WakeUpIntro2D : MonoBehaviour
{
    [SerializeField] PlayerController2D player;
    [SerializeField] Sprite sleepFrame;
    [Tooltip("Getting up, from lying to standing.")]
    [SerializeField] Sprite[] standUpFrames;
    [SerializeField, Min(0f)] float sleepSeconds = 1.5f;
    [SerializeField, Min(0.02f)] float frameTime = 0.11f;

    IEnumerator Start()
    {
        if (player == null) player = FindFirstObjectByType<PlayerController2D>();
        if (player == null) yield break;

        player.SetControlEnabled(false);
        player.SetForcedMove(0f);
        var renderers = player.GetComponentsInChildren<SpriteRenderer>();
        var main = renderers.Length > 0 ? renderers[0] : null;

        // wait one frame so the player controller finished its own setup (stamina bar etc.)
        yield return null;
        renderers = player.GetComponentsInChildren<SpriteRenderer>();
        foreach (var r in renderers) r.enabled = false;

        var copy = new GameObject("BigodeAcordando").AddComponent<SpriteRenderer>();
        copy.transform.position = main != null ? main.transform.position : player.transform.position;
        if (main != null)
        {
            copy.sortingLayerID = main.sortingLayerID;
            copy.sortingOrder = main.sortingOrder;
            copy.sharedMaterial = main.sharedMaterial;
        }

        copy.sprite = sleepFrame;
        yield return new WaitForSeconds(sleepSeconds);
        foreach (var f in standUpFrames)
        {
            copy.sprite = f;
            yield return new WaitForSeconds(frameTime);
        }

        Destroy(copy.gameObject);
        foreach (var r in renderers) if (r != null) r.enabled = true;
        player.SetControlEnabled(true);
    }
}
