using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Controls the Start Screen, Win/Lose End Screen, cursor lock state, and Play Again reload.
public class RangeGameFlowUI : MonoBehaviour
{
    private const int PASS_SCORE_THRESHOLD = 350;
    private const float DEFAULT_ROUND_DURATION = 40f;

    [Header("Panels")]
    [SerializeField] private GameObject startPanel;
    [SerializeField] private GameObject endPanel;

    [Header("End Screen UI")]
    [SerializeField] private TextMeshProUGUI resultTitleText;
    [SerializeField] private TextMeshProUGUI finalScoreText;

    [Header("Buttons")]
    [SerializeField] private Button startButton;
    [SerializeField] private Button playAgainButton;

    [Header("Gameplay References")]
    [SerializeField] private MonoBehaviour playerShooterScript;
    [SerializeField] private WaveSpawner waveSpawner;
    [SerializeField] private TextMeshProUGUI scoreHudText;
    [SerializeField] private TextMeshProUGUI timerHudText;

    [Header("Round Settings")]
    [SerializeField] private float roundDuration = DEFAULT_ROUND_DURATION;
    [SerializeField] private int passScore = PASS_SCORE_THRESHOLD;

    private float remainingTime;
    private bool isRoundActive;

    private void Start()
    {
        if (startButton != null)
        {
            startButton.onClick.AddListener(StartRangeRound);
        }

        if (playAgainButton != null)
        {
            playAgainButton.onClick.AddListener(RestartRange);
        }

        EnterStartMenuState();
    }

    private void Update()
    {
        if (!isRoundActive)
        {
            return;
        }

        remainingTime -= Time.deltaTime;
        if (remainingTime <= 0f)
        {
            remainingTime = 0f;
            UpdateTimerHud(remainingTime);
            FinishRangeRound();
            return;
        }

        UpdateTimerHud(remainingTime);
    }

    private void EnterStartMenuState()
    {
        isRoundActive = false;
        remainingTime = roundDuration;
        UpdateTimerHud(remainingTime);

        if (startPanel != null) startPanel.SetActive(true);
        if (endPanel != null) endPanel.SetActive(false);

        SetGameplayActive(false);
        UnlockCursorForUI();
    }

    public void StartRangeRound()
    {
        isRoundActive = true;
        remainingTime = roundDuration;

        if (startPanel != null) startPanel.SetActive(false);
        if (endPanel != null) endPanel.SetActive(false);

        SetGameplayActive(true);
        LockCursorForShooting();
    }

    private void FinishRangeRound()
    {
        isRoundActive = false;
        SetGameplayActive(false);

        if (waveSpawner != null)
        {
            waveSpawner.StopAllCoroutines();
        }

        int finalScore = ParseCurrentScore();
        bool didWin = finalScore >= passScore;

        if (resultTitleText != null)
        {
            resultTitleText.text = didWin ? "QUALIFIED - YOU WIN!" : "FAILED - TRY AGAIN";
            resultTitleText.color = didWin ? new Color(0.18f, 0.9f, 0.35f) : new Color(0.92f, 0.22f, 0.2f);
        }

        if (finalScoreText != null)
        {
            finalScoreText.text = $"Final Score: {finalScore} / {passScore}";
        }

        if (endPanel != null)
        {
            endPanel.SetActive(true);
        }

        UnlockCursorForUI();
    }

    public void RestartRange()
    {
        Time.timeScale = 1f;
        Scene currentScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(currentScene.buildIndex);
    }

    private void SetGameplayActive(bool active)
    {
        if (playerShooterScript != null)
        {
            playerShooterScript.enabled = active;
        }

        if (waveSpawner != null)
        {
            waveSpawner.enabled = active;
        }
    }

    private void UpdateTimerHud(float timeSeconds)
    {
        if (timerHudText == null)
        {
            return;
        }

        int totalSeconds = Mathf.CeilToInt(timeSeconds);
        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;
        timerHudText.text = $"Time: {minutes:00}:{seconds:00}";
    }

    private int ParseCurrentScore()
    {
        if (scoreHudText == null)
        {
            return 0;
        }

        // Reads numeric score from "Score: 350"
        string raw = scoreHudText.text.Replace("Score:", "").Trim();
        return int.TryParse(raw, out int parsed) ? parsed : 0;
    }

    private static void UnlockCursorForUI()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private static void LockCursorForShooting()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}