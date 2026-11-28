using TMPro;
using UnityEngine;

// Texto del mundo que aparece suavemente cuando el jugador se acerca.
[RequireComponent(typeof(TMP_Text))]
public class HintText : MonoBehaviour
{
    [SerializeField] float showDistance = 9f;
    [SerializeField] bool proximity = true;   // false = solo se muestra con ShowFor()

    TMP_Text text;
    Transform player;
    float alpha;
    float forcedUntil;
    Vector3 basePos;

    void Awake()
    {
        text = GetComponent<TMP_Text>();
        basePos = transform.localPosition;
        SetAlpha(0f);
    }

    void Start()
    {
        var p = FindAnyObjectByType<PlayerMovement>();
        if (p != null) { player = p.transform; }
    }

    public void ShowFor(float seconds) { forcedUntil = Time.time + seconds; }

    void Update()
    {
        bool show = Time.time < forcedUntil;
        if (proximity && player != null) { show |= Vector2.Distance(player.position, transform.position) < showDistance; }
        alpha = Mathf.MoveTowards(alpha, show ? 1f : 0f, 3f * Time.deltaTime);
        SetAlpha(alpha);
        transform.localPosition = basePos + Vector3.up * Mathf.Sin(Time.time * 2f) * 0.1f;
    }

    void SetAlpha(float a)
    {
        var c = text.color; c.a = a; text.color = c;
    }
}
