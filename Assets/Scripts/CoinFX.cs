using UnityEngine;

// Monedas con flotación y giro falso (escala en X) para que llamen la atención.
public class CoinFX : MonoBehaviour
{
    [SerializeField] float bobHeight = 0.15f;
    [SerializeField] float spinSpeed = 3f;

    Vector3 basePos;
    float offset;

    void Start()
    {
        basePos = transform.position;
        offset = basePos.x * 0.7f;   // desfase para que no se muevan todas igual
    }

    void Update()
    {
        float t = Time.time + offset;
        transform.position = basePos + Vector3.up * Mathf.Sin(t * 2.5f) * bobHeight;
        Vector3 s = transform.localScale;
        transform.localScale = new Vector3(Mathf.Abs(s.y) * Mathf.Cos(t * spinSpeed), s.y, s.z);
    }
}
