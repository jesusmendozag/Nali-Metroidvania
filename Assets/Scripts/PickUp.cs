using UnityEngine;

public class PickUp : MonoBehaviour
{
    [SerializeField] AudioClip coinPickUpSFX;
    [SerializeField] int pointsForCoinPickup = 5;

    private string PLAYER_PLAYER = "Player";
    bool collected;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || other.tag != PLAYER_PLAYER) { return; }
        collected = true;   // evita contar doble si entran dos colliders en el mismo frame
        FindAnyObjectByType<Gamesession>().CoinCollected(pointsForCoinPickup);
        AudioSource.PlayClipAtPoint(coinPickUpSFX, Camera.main.transform.position);
        GameFX.Sparks(transform.position, UIFactory.Gold, 8);
        Destroy(gameObject);
    }
}
