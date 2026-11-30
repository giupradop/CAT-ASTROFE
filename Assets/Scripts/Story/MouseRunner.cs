using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public class MouseRunner : MonoBehaviour
{
    [Header("Arc jumps")]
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

    [Header("Final straight run (optional)")]
    [Tooltip("After the last jump the mouse runs straight to this point. Leave empty to stop at the last jump point.")]
    [SerializeField] Transform finalRunPoint;
    [SerializeField, Min(0.1f)] float runSpeed = 6f;
    [Tooltip("Turn the mouse off when it finishes.")]
    [SerializeField] bool hideAtEnd;

    [Header("Sprite")]
    [SerializeField] bool spriteFacesRight = true;

    [Header("Audio")]
    [SerializeField] AudioSource alertClip;

    static readonly int RunningParam = Animator.StringToHash("Correndo");

    struct Step
    {
        public Vector3 position;
        public bool jump;
    }

    SpriteRenderer spriteRenderer;
    Animator animator;
    Coroutine running;
    Transform visual;
    Quaternion visualBaseRotation;

    void Awake()
    {
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        animator = GetComponentInChildren<Animator>();

        visual = spriteRenderer != null ? spriteRenderer.transform : transform;
        visualBaseRotation = visual.localRotation;
    }

    public void Run()
    {
        StartRun(BuildSteps(), hideAtEnd);
    }

    public void Run(Transform[] path, bool jumpFirstSegment, bool hideAtEndFromTrigger)
    {
        if (path == null || path.Length == 0)
        {
            StartRun(BuildSteps(), hideAtEnd || hideAtEndFromTrigger);
            return;
        }

        var steps = new List<Step>();
        for (int i = 0; i < path.Length; i++)
            steps.Add(new Step { position = path[i].position, jump = i == 0 && jumpFirstSegment });
        StartRun(steps, hideAtEnd || hideAtEndFromTrigger);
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

    void StartRun(List<Step> steps, bool hide)
    {
        if (running != null)
            StopCoroutine(running);
        ResetTilt();
        running = StartCoroutine(FollowSteps(steps, hide));
    }

    IEnumerator FollowSteps(List<Step> steps, bool hide)
    {
        if (alertClip != null)
            alertClip.Play();

        for (int i = 0; i < steps.Count; i++)
        {
            Vector3 target = steps[i].position;
            target.z = transform.position.z;
            Face(target.x - transform.position.x);

            SetRunning(true);
            if (steps[i].jump)
                yield return ArcTo(target);
            else
                yield return RunTo(target);

            if (pauseAtPoints > 0f && i < steps.Count - 1)
            {
                SetRunning(false);
                yield return new WaitForSeconds(pauseAtPoints);
            }
        }

        SetRunning(false);
        running = null;

        if (hide)
            gameObject.SetActive(false);
    }

    IEnumerator RunTo(Vector3 target)
    {
        while ((transform.position - target).sqrMagnitude > 0.0001f)
        {
            transform.position = Vector3.MoveTowards(transform.position, target, runSpeed * Time.deltaTime);
            yield return null;
        }
    }
    IEnumerator ArcTo(Vector3 target)
    {
        Vector3 start = transform.position;
        float distance = Vector2.Distance(start, target);
        float duration = Mathf.Max(minJumpDuration, distance / Mathf.Max(0.1f, jumpSpeed));
        float dx = target.x - start.x;
        float dy = target.y - start.y;

        for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
        {
            Vector3 position = Vector3.Lerp(start, target, t);
            position.y += jumpHeight * 4f * t * (1f - t);
            transform.position = position;

            float slopeY = dy + jumpHeight * 4f * (1f - 2f * t);
            ApplyTilt(dx, slopeY);

            yield return null;
        }

        transform.position = target;
        ResetTilt();
    }

    void ApplyTilt(float dx, float slopeY)
    {
        if (tiltInAir <= 0f || Mathf.Abs(dx) < 0.01f) return;

        float angle = Mathf.Atan2(slopeY, Mathf.Abs(dx)) * Mathf.Rad2Deg;
        angle = Mathf.Clamp(angle, -60f, 60f);
        visual.localRotation = visualBaseRotation * Quaternion.Euler(0f, 0f, Mathf.Sign(dx) * angle * tiltInAir);
    }

    void ResetTilt()
    {
        if (visual != null)
            visual.localRotation = visualBaseRotation;
    }

    void Face(float directionX)
    {
        if (spriteRenderer == null || Mathf.Abs(directionX) < 0.01f) return;
        spriteRenderer.flipX = spriteFacesRight ? directionX < 0f : directionX > 0f;
    }

    void SetRunning(bool value)
    {
        if (animator != null)
            animator.SetBool(RunningParam, value);
    }

    void OnDrawGizmosSelected()
    {
        Vector3 from = transform.position;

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