using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;

// The goddess' gift: standing at the trash can, press E to eat. Golden sparkles (same as the dream)
// appear and Bigode's jump becomes higher for the rest of the scene.
// (Later scenes keep the high jump by setting Jump Force on their Bigode.)
[RequireComponent(typeof(Collider2D))]
public class FoodPowerUp2D : MonoBehaviour
{
    [SerializeField, TextArea] string promptMessage = "Pressione E para comer";
    [SerializeField] Sprite promptImage;
    [Tooltip("Jump Force of Bigode after eating (normal is 8).")]
    [SerializeField] float boostedJumpForce = 10f;
    [Tooltip("Particles played when he eats (optional).")]
    [SerializeField] ParticleSystem sparkles;
    [Tooltip("Object activated after eating, e.g. a narrator trigger (optional).")]
    [SerializeField] GameObject activateAfterEating;
    public AudioSource eatSound;

    PlayerController2D inside;
    bool eaten;

    void Reset() => GetComponent<Collider2D>().isTrigger = true;
    void Awake() => GetComponent<Collider2D>().isTrigger = true;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (eaten) return;
        var p = other.GetComponentInParent<PlayerController2D>();
        if (p == null) return;
        inside = p;
        if (TutorialUI.Instance != null) TutorialUI.Instance.Show(this, promptMessage, promptImage);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (eaten || other.GetComponentInParent<PlayerController2D>() == null) return;
        inside = null;
        if (TutorialUI.Instance != null) TutorialUI.Instance.Hide(this);
    }

    void Update()
    {
        if (eaten || inside == null) return;
        var kb = Keyboard.current;
        if (kb != null && kb.eKey.wasPressedThisFrame) Eat();
    }

    void Eat()
    {
        eaten = true;
        if (TutorialUI.Instance != null) TutorialUI.Instance.Hide(this);
        if (eatSound != null) eatSound.Play();

        var field = typeof(PlayerController2D).GetField("jumpForce", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        if (field != null) field.SetValue(inside, boostedJumpForce);
        else Debug.LogWarning("FoodPowerUp2D: PlayerController2D has no 'jumpForce' field anymore.");

        if (sparkles != null)
        {
            sparkles.transform.position = inside.transform.position + Vector3.up * 0.5f;
            sparkles.Play();
        }
        if (activateAfterEating != null)
        {
            activateAfterEating.transform.position = inside.transform.position;
            activateAfterEating.SetActive(true);
        }
        StartCoroutine(GoldFlash(inside.GetComponentInChildren<SpriteRenderer>()));
    }

    IEnumerator GoldFlash(SpriteRenderer sr)
    {
        if (sr == null) yield break;
        var original = sr.color;
        var gold = new Color(1f, 0.85f, 0.4f);
        for (int i = 0; i < 4; i++)
        {
            sr.color = gold; yield return new WaitForSeconds(0.12f);
            sr.color = original; yield return new WaitForSeconds(0.12f);
        }
    }
}
