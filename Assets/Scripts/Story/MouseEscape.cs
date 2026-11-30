using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Everything about the mouse's escape in ONE script. It replaces both MouseRunner and MouseRunTrigger.
//
// Put it on an empty object with a Collider2D (box): that collider is the TRIGGER ZONE.
// When Bigode enters the zone (once):
//   1. the alert sound plays and the exclamation mark shows above Bigode (and the leaves fall, if set),
//   2. the mouse hops in arcs through the Jump Points, in order,
//   3. then, optionally, it runs straight to the Final Run Point.
[RequireComponent(typeof(Collider2D))]
public class MouseEscape : MonoBehaviour
{
    [Header("Mouse")]
    [Tooltip("The mouse object that will move (the one with the sprite and the Animator).")]
    [SerializeField] Transform mouse;
    [SerializeField] bool spriteFacesRight = true;
    [Tooltip("Turn the mouse off when it finishes.")]
    [SerializeField] bool hideMouseAtEnd;

    [Header("Path: arc jumps")]
    [Tooltip("The mouse jumps in an arc to each of these points, in order. Empty objects placed in the scene.")]
    [SerializeField] Transform[] jumpPoints;
    [Tooltip("How high the arc rises above the straight line between two points.")]
    [SerializeField, Min(0f)] float jumpHeight = 1.5f;
    [Tooltip("Travel speed in the air (units per second). Longer jumps take longer.")]
    [SerializeField, Min(0.1f)] float jumpSpeed = 6f;
    [Tooltip("A jump never lasts less than this, so short hops do not look instant.")]
    [SerializeField, Min(0.05f)] float minJumpDuration = 0.35f;
    [Tooltip("How much the mouse leans along the arc: nose up when rising, nose down when falling. 0 = no lean.")]
    [SerializeField, Range(0f, 1f)] float tiltInAir = 0.5f;
    [Tooltip("Seconds the mouse stays still after landing, before the next jump or the final run.")]
    [SerializeField, Min(0f)] float pauseAtPoints = 0.1f;

    [Header("Path: final straight run (optional)")]
    [Tooltip("After the last jump the mouse runs straight to this point. Leave empty to stop at the last jump point.")]
    [SerializeField] Transform finalRunPoint;
    [SerializeField, Min(0.1f)] float runSpeed = 6f;

    [Header("Alert")]
    [Tooltip("AudioSource with the alert sound, played the moment Bigode enters the zone.")]
    [SerializeField] AudioSource alertSound;
    [Tooltip("The exclamation mark object (a child of Bigode). It is shown for the time below.")]
    [SerializeField] GameObject exclamation;
    [SerializeField, Min(0f)] float exclamationDuration = 1.5f;
    [Tooltip("Seconds between the alert and the mouse starting to move. 0 = it moves at once.")]
    [SerializeField, Min(0f)] float runDelay = 0f;

    [Header("Leaves (optional)")]
    [SerializeField] ParticleSystem leaves;
    [SerializeField] int leafCount = 8;

    static readonly int RunningParam = Animator.StringToHash("Correndo");

    struct Step
    {
        public Vector3 position;
        public bool jump;
    }

    SpriteRenderer mouseSprite;
    Animator mouseAnimator;
    Transform visual;
    Quaternion visualBaseRotation;
    bool triggered;

    void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true; // a solid zone would block Bigode instead of detecting him

        if (alertSound != null)
        {
            alertSound.playOnAwake = false;
            alertSound.loop = false;
        }

        if (exclamation != null)
            exclamation.SetActive(false);

        if (mouse != null)
        {
            mouseSprite = mouse.GetComponentInChildren<SpriteRenderer>();
            mouseAnimator = mouse.GetComponentInChildren<Animator>();
            visual = mouseSprite != null ? mouseSprite.transform : mouse;
            visualBaseRotation = visual.localRotation;
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (triggered) return;
        if (other.GetComponentInParent<PlayerController2D>() == null) return;

        triggered = true;
        StartCoroutine(Escape());
    }

    IEnumerator Escape()
    {
        // The alert: sound, exclamation and leaves, all at once.
        if (alertSound != null)
            alertSound.Play();
        if (leaves != null)
            leaves.Emit(leafCount);
        if (exclamation != null)
            StartCoroutine(ShowExclamation());

        if (mouse == null)
        {
            Debug.LogWarning("MouseEscape: the Mouse field is empty, nothing will run away.", this);
            yield break;
        }

        if (runDelay > 0f)
            yield return new WaitForSeconds(runDelay);

        List<Step> steps = BuildSteps();
        for (int i = 0; i < steps.Count; i++)
        {
            Vector3 target = steps[i].position;
            target.z = mouse.position.z;
            Face(target.x - mouse.position.x);

            SetRunning(true);
            if (steps[i].jump)
                yield return ArcTo(target);
            else
                yield return RunTo(target);

            // Landed: a short rest before the next move (not after the very last one).
            if (pauseAtPoints > 0f && i < steps.Count - 1)
            {
                SetRunning(false);
                yield return new WaitForSeconds(pauseAtPoints);
            }
        }

        SetRunning(false);

        if (hideMouseAtEnd)
            mouse.gameObject.SetActive(false);
    }

    IEnumerator ShowExclamation()
    {
        exclamation.SetActive(true);
        yield return new WaitForSeconds(exclamationDuration);
        exclamation.SetActive(false);
    }

    List<Step> BuildSteps()
    {
        var steps = new List<Step>();

        if (jumpPoints != null)
            foreach (var point in jumpPoints)
                if (point != null)
                    steps.Add(new Step { position = point.position, jump = true });

        if (finalRunPoint != null)
            steps.Add(new Step { position = finalRunPoint.position, jump = false });

        return steps;
    }

    IEnumerator RunTo(Vector3 target)
    {
        while ((mouse.position - target).sqrMagnitude > 0.0001f)
        {
            mouse.position = Vector3.MoveTowards(mouse.position, target, runSpeed * Time.deltaTime);
            yield return null;
        }
    }

    // A parabola from the current position to the target: the straight line plus a rise that is 0 at both ends
    // and jumpHeight in the middle.
    IEnumerator ArcTo(Vector3 target)
    {
        Vector3 start = mouse.position;
        float distance = Vector2.Distance(start, target);
        float duration = Mathf.Max(minJumpDuration, distance / Mathf.Max(0.1f, jumpSpeed));
        float dx = target.x - start.x;
        float dy = target.y - start.y;

        for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
        {
            Vector3 position = Vector3.Lerp(start, target, t);
            position.y += jumpHeight * 4f * t * (1f - t);
            mouse.position = position;

            // Slope of the arc at this moment: nose up while rising, nose down while falling.
            float slopeY = dy + jumpHeight * 4f * (1f - 2f * t);
            ApplyTilt(dx, slopeY);

            yield return null;
        }

        mouse.position = target;
        ResetTilt();
    }

    void ApplyTilt(float dx, float slopeY)
    {
        if (tiltInAir <= 0f || Mathf.Abs(dx) < 0.01f || visual == null) return;

        float angle = Mathf.Atan2(slopeY, Mathf.Abs(dx)) * Mathf.Rad2Deg;
        angle = Mathf.Clamp(angle, -60f, 60f);
        // Moving right: a positive angle leans counterclockwise. Moving left the sprite is mirrored, so it is the opposite.
        visual.localRotation = visualBaseRotation * Quaternion.Euler(0f, 0f, Mathf.Sign(dx) * angle * tiltInAir);
    }

    void ResetTilt()
    {
        if (visual != null)
            visual.localRotation = visualBaseRotation;
    }

    void Face(float directionX)
    {
        if (mouseSprite == null || Mathf.Abs(directionX) < 0.01f) return;
        mouseSprite.flipX = spriteFacesRight ? directionX < 0f : directionX > 0f;
    }

    void SetRunning(bool value)
    {
        if (mouseAnimator != null)
            mouseAnimator.SetBool(RunningParam, value);
    }

    // Yellow arcs = the jumps, cyan line = the final straight run. They start from where the mouse is.
    void OnDrawGizmosSelected()
    {
        Vector3 from = mouse != null ? mouse.position : transform.position;

        if (jumpPoints != null)
        {
            Gizmos.color = Color.yellow;
            foreach (var point in jumpPoints)
            {
                if (point == null) continue;
                DrawArc(from, point.position);
                Gizmos.DrawWireSphere(point.position, 0.2f);
                from = point.position;
            }
        }

        if (finalRunPoint != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(from, finalRunPoint.position);
            Gizmos.DrawWireSphere(finalRunPoint.position, 0.2f);
        }
    }

    void DrawArc(Vector3 start, Vector3 end)
    {
        const int segments = 16;
        Vector3 previous = start;
        for (int i = 1; i <= segments; i++)
        {
            float t = i / (float)segments;
            Vector3 point = Vector3.Lerp(start, end, t);
            point.y += jumpHeight * 4f * t * (1f - t);
            Gizmos.DrawLine(previous, point);
            previous = point;
        }
    }
}
