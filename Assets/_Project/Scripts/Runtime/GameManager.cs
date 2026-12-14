using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Runtime
{
    public enum GameState
    {
        Playing,
        Won,
        Lost
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        public static bool IsPlaying => Instance == null || Instance.State == GameState.Playing;

        [Header("Kazanma & Kaybetme Kuralları")]
        [SerializeField] private int targetDeliveries = 15;
        [SerializeField] private float shiftDurationSeconds = 120f;
        [SerializeField] private int rewindScoreCost = 50;

        public GameState State { get; private set; } = GameState.Playing;
        public int TargetDeliveries => targetDeliveries;
        public float TimeRemaining { get; private set; }
        public int RewindScoreCost => rewindScoreCost;
        public string EndReason { get; private set; }

        private void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            TimeRemaining = shiftDurationSeconds;
            State = GameState.Playing;
        }
        private void Update()
        {
            if (State != GameState.Playing)
            {
                if (Input.GetKeyDown(KeyCode.R))
                {
                    RestartGame();
                }
                return;
            }
            TimeRemaining -= Time.deltaTime;
            if (TimeRemaining <= 0f)
            {
                TimeRemaining = 0f;
                TriggerGameOver("Vardiya süresi doldu! Hedef teslimat kotasına ulaşılamadı.");
            }
        }
        public void CheckWinCondition(int totalDelivered, int currentScore)
        {
            if (State != GameState.Playing) return;

            if (totalDelivered >= targetDeliveries)
            {
                State = GameState.Won;
                EndReason = $"Tebrikler! {totalDelivered} yolcu teslim edildi. Final Skor: {currentScore}";
                Time.timeScale = 0f;
                Debug.Log($"[KAZANDIN!] {EndReason} | Tekrar oynamak için 'R' tuşuna bas.");
            }
        }
        public void TriggerGameOver(string reason)
        {
            if (State != GameState.Playing) return;

            State = GameState.Lost;
            EndReason = reason;
            Time.timeScale = 0f;
            Debug.LogError($"[GAME OVER] {EndReason} | Tekrar oynamak için 'R' tuşuna bas.");
        }
        public void RestartGame()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}