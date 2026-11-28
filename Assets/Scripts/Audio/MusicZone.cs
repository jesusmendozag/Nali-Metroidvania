using UnityEngine;

// Zona que cambia la música (y el ambiente) cuando el jugador entra.
[RequireComponent(typeof(BoxCollider2D))]
public class MusicZone : MonoBehaviour
{
    [SerializeField] AudioClip music;
    [SerializeField] bool changeAmbient = true;
    [SerializeField] AudioClip ambient;   // vacío = apagar ambiente

    void Awake() { GetComponent<BoxCollider2D>().isTrigger = true; }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) { return; }
        if (music != null) { MusicManager.Play(music); }
        if (changeAmbient) { MusicManager.Ambient(ambient); }
    }

    void OnDrawGizmos()
    {
        var box = GetComponent<BoxCollider2D>();
        if (box == null) { return; }
        Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.15f);
        Gizmos.DrawCube(transform.position + (Vector3)box.offset, box.size);
    }
}
