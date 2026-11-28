using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Meta del nivel: muestra la pantalla de "Nivel completado" con estadísticas y vuelve al menú.
public class ZonaSalida : MonoBehaviour
{
    public string nombreEscenaMenu = "Menu";
    [SerializeField] AudioClip victoryJingle;
    static bool completed;

    void Awake() { completed = false; }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (completed || !collision.CompareTag("Player")) { return; }
        completed = true;

        var player = collision.GetComponent<PlayerMovement>();
        if (player != null) { player.Freeze(); }
        Checkpoint.Clear();
        PauseMenu.Blocked = true;
        MusicManager.Jingle(victoryJingle);
        GameFX.Sparks(collision.transform.position + Vector3.up, UIFactory.Gold, 30);
        ShowResults();
    }

    void ShowResults()
    {
        var session = FindAnyObjectByType<Gamesession>();
        int coins = session != null ? session.CoinsCollected : 0;
        int totalCoins = session != null ? session.TotalCoins : 0;
        int enemies = session != null ? session.EnemiesDefeated : 0;
        int score = session != null ? session.Score : 0;
        float time = Time.timeSinceLevelLoad;

        var root = UIFactory.Canvas("LevelComplete", transform, 120);
        var dim = UIFactory.Dim(root.transform, 0f);
        var panel = UIFactory.Panel("Panel", root.transform, new Vector2(900, 700));
        UIFactory.Text("NIVEL COMPLETADO", panel, new Vector2(0, 250), 90, UIFactory.Gold);
        UIFactory.Text("EL CENOTE", panel, new Vector2(0, 170), 50, UIFactory.Jade);
        string stats =
            "<align=left><line-height=140%>" +
            "MONEDAS<pos=60%>" + coins + " / " + totalCoins + "\n" +
            "ENEMIGOS<pos=60%>" + enemies + "\n" +
            "TIEMPO<pos=60%>" + Mathf.FloorToInt(time / 60f) + ":" + Mathf.FloorToInt(time % 60f).ToString("00") + "\n" +
            "<color=#F5C95A>PUNTOS<pos=60%>" + score + "</color>";
        var body = UIFactory.Text(stats, panel, new Vector2(0, -20), 58, UIFactory.Cream, 640);
        body.rectTransform.sizeDelta = new Vector2(640, 300);
        var cont = UIFactory.Button("CONTINUAR", panel, new Vector2(0, -260), () => SceneManager.LoadScene(nombreEscenaMenu));

        // Entrada animada
        panel.localScale = Vector3.one * 0.6f;
        LeanTween.scale(panel.gameObject, Vector3.one, 0.45f).setEaseOutBack();
        LeanTween.value(gameObject, 0f, 0.7f, 0.4f).setOnUpdate(a => dim.color = new Color(dim.color.r, dim.color.g, dim.color.b, a));
        UIFactory.Select(cont);
    }
}
