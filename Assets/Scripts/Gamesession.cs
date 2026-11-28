using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class Gamesession : MonoBehaviour
{

    [SerializeField] int totalScore = 0;
    [SerializeField] int playerHealth = 0;

    [SerializeField] TMP_Text scoreText;
    [SerializeField] TMP_Text healthText;
    [SerializeField] Slider healthSlider;
    [SerializeField] Image healthBar;

    bool isAlive = true;

    public int Score => totalScore;
    public Slider HealthSlider => healthSlider;
    public TMP_Text HealthText => healthText;
    public TMP_Text ScoreText => scoreText;
    public int CoinsCollected { get; private set; }
    public int TotalCoins { get; private set; }
    public int EnemiesDefeated { get; private set; }

    void Start()
    {
        TotalCoins = FindObjectsByType<PickUp>(FindObjectsSortMode.None).Length;
        healthSlider.maxValue = playerHealth;
        healthSlider.value = playerHealth;
        scoreText.text = totalScore.ToString();
        healthText.text = playerHealth.ToString() + "/" + healthSlider.maxValue.ToString();
    }

    void Update()
    {
        if (!isAlive) { return; }
        DieProcess();
    }

    public void AddToScore(int pointsToAdd)
    {
        totalScore += pointsToAdd;
        scoreText.text = totalScore.ToString();
        LeanTween.cancel(scoreText.gameObject);
        scoreText.transform.localScale = Vector3.one * 1.3f;
        LeanTween.scale(scoreText.gameObject, Vector3.one, 0.25f).setEaseOutBack();
    }

    public void CoinCollected(int points)
    {
        CoinsCollected++;
        AddToScore(points);
    }

    public void EnemyKilled(int points)
    {
        EnemiesDefeated++;
        AddToScore(points);
    }

    public void AddToHealth(int totalHealth)
    {
        playerHealth = Mathf.Min(playerHealth + totalHealth, (int)healthSlider.maxValue);
        UpdateHealthUI();
    }

    public void RemoveHealth(int damage)
    {
        playerHealth = Mathf.Max(0, playerHealth - damage);
        UpdateHealthUI();
    }

    void UpdateHealthUI()
    {
        healthText.text = playerHealth.ToString() + "/" + healthSlider.maxValue.ToString();
        healthSlider.value = playerHealth;
    }

    void DieProcess()
    {
        if (playerHealth <= 0)
        {
            isAlive = false;
            FindAnyObjectByType<PlayerMovement>().Die();
        }
    }

}
