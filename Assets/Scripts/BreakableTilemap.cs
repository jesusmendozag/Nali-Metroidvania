using UnityEngine;
using UnityEngine.Tilemaps;

// Muros agrietados: el ataque fuerte del Jaguar los rompe.
[RequireComponent(typeof(Tilemap))]
public class BreakableTilemap : MonoBehaviour
{
    [SerializeField] AudioClip breakSound;
    Tilemap map;

    void Awake() { map = GetComponent<Tilemap>(); }

    // Rompe todos los tiles dentro del radio. Devuelve true si rompió alguno.
    public bool BreakAt(Vector2 center, float radius)
    {
        bool broke = false;
        Vector3Int min = map.WorldToCell(center - Vector2.one * radius);
        Vector3Int max = map.WorldToCell(center + Vector2.one * radius);
        for (int x = min.x; x <= max.x; x++)
            for (int y = min.y; y <= max.y; y++)
            {
                var cell = new Vector3Int(x, y, 0);
                if (!map.HasTile(cell)) continue;
                Vector2 c = map.GetCellCenterWorld(cell);
                if (Vector2.Distance(c, center) > radius + 0.5f) continue;
                map.SetTile(cell, null);
                GameFX.Dust(c, 10);
                broke = true;
            }
        if (broke)
        {
            GameFX.Shake(0.7f);
            if (breakSound != null) AudioSource.PlayClipAtPoint(breakSound, Camera.main.transform.position);
        }
        return broke;
    }
}
