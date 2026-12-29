// Oyunun hakemi: menü, oynanış, duraklatma, kazanma ve kaybetme durumlarını yönetir.
// Süreyi tutar ve hangi vardiyanın oynandığını bilir.

using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Runtime
{
    public enum GameState
    {
        Menu,
        Playing,
        Paused,
        Won,
        Lost
    }

    public class GameManager : MonoBehaviour
    {
        // Singleton: sahnede tek GameManager var, diğer scriptler ona buradan ulaşır.
        public static GameManager Instance { get; private set; }

        // Diğer scriptler Update'in başında bunu sorar: oyun akmıyorsa hiçbir şey yapmazlar.
        public static bool IsPlaying => Instance == null || Instance.State == GameState.Playing;

        // Sahne yeniden yüklenince normal değişkenler sıfırlanır, static olanlar kalır.
        // Bu yüzden "kaçıncı vardiya" ve "menüyü atla" bilgisi static.
        private static int _shiftIndex;
        private static bool _skipMenu;

        [Header("Vardiyalar (Assets/_Project/Data)")]
        [SerializeField] private ShiftDefinition[] shifts;

        [Header("Geri Sarma Bedeli (her düğüm için)")]
        [SerializeField] private int rewindScoreCost = 50;
        [SerializeField] private float rewindTimeCost = 3f;

        public GameState State { get; private set; }
        public float TimeRemaining { get; private set; }
        public string EndReason { get; private set; }
        public int BestScore { get; private set; }

        public ShiftDefinition Shift => shifts[_shiftIndex];
        public ShiftDefinition GetShift(int index) => shifts[index]; // Menüdeki sefer listesi için
        public int ShiftNumber => _shiftIndex + 1;
        public int ShiftCount => shifts.Length;
        public bool IsLastShift => _shiftIndex >= shifts.Length - 1;
        public int TargetDeliveries => Shift.TargetDeliveries;
        public int RewindScoreCost => rewindScoreCost;
        public float RewindTimeCost => rewindTimeCost;

        // 0 = vardiya yeni başladı, 1 = süre bitti. Zorluğun artışı buna bağlı.
        public float ShiftProgress => 1f - TimeRemaining / Shift.DurationSeconds;

        private void Awake()
        {
            Instance = this;
            _shiftIndex = Mathf.Clamp(_shiftIndex, 0, shifts.Length - 1);
            TimeRemaining = Shift.DurationSeconds;
            BestScore = PlayerPrefs.GetInt(BestScoreKey, 0);

            // İlk açılışta menü, "tekrar oyna / sonraki vardiya" sonrasında doğrudan oyun.
            SetState(_skipMenu ? GameState.Playing : GameState.Menu);
            _skipMenu = false;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            HandleStateKeys();

            if (State != GameState.Playing) return;

            TimeRemaining -= Time.deltaTime;
            if (TimeRemaining <= 0f)
            {
                TimeRemaining = 0f;
                TriggerGameOver("Vardiya süresi doldu! Hedef teslimat kotasına ulaşılamadı.");
            }
        }

        // Menü ve bitiş ekranlarının klavye kısayolları.
        private void HandleStateKeys()
        {
            bool enter = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);

            if (State == GameState.Menu && enter)
            {
                StartShift();
            }
            else if (State == GameState.Won && enter)
            {
                GoToNextShift();
            }
            else if (Input.GetKeyDown(KeyCode.Escape))
            {
                TogglePause();
            }
            else if (Input.GetKeyDown(KeyCode.R) && State != GameState.Menu && State != GameState.Playing)
            {
                RestartGame(); // Oynarken R kapalı: yanlışlıkla basınca emek gitmesin.
            }
        }

        // Durumu değiştirmenin tek yolu. Oyun akmıyorsa zamanı da durdurur.
        private void SetState(GameState newState)
        {
            State = newState;
            Time.timeScale = newState == GameState.Playing ? 1f : 0f;
        }

        public void StartShift()
        {
            if (State == GameState.Menu) SetState(GameState.Playing);
        }

        public void TogglePause()
        {
            if (State == GameState.Playing) SetState(GameState.Paused);
            else if (State == GameState.Paused) SetState(GameState.Playing);
        }

        // Geri sarma, puan yetmezse süreden yer. Böylece 0 puanla bedava geri sarılamaz.
        public void SpendTime(float seconds)
        {
            TimeRemaining = Mathf.Max(0f, TimeRemaining - seconds);
        }

        // Her teslimattan sonra tren tarafından çağrılır.
        public void CheckWinCondition(int totalDelivered, int currentScore)
        {
            if (State != GameState.Playing) return;
            if (totalDelivered < TargetDeliveries) return;

            if (currentScore > BestScore)
            {
                BestScore = currentScore;
                PlayerPrefs.SetInt(BestScoreKey, currentScore); // Oyun kapansa da rekor kalır.
                PlayerPrefs.Save();
            }

            EndReason = $"{totalDelivered} yolcu teslim edildi.\nSkor: {currentScore}   |   En iyi: {BestScore}";
            SetState(GameState.Won);
            GameEvents.PlaySound(SoundType.Win);
        }

        public void TriggerGameOver(string reason)
        {
            if (State != GameState.Playing) return;

            EndReason = reason;
            SetState(GameState.Lost);
            GameEvents.PlaySound(SoundType.Lose);
        }

        // Aynı vardiyayı baştan başlatır.
        public void RestartGame()
        {
            ReloadScene(skipMenu: true);
        }

        // Sonraki vardiyaya geçer. Son vardiya bittiyse ilk vardiyaya ve menüye döner.
        public void GoToNextShift()
        {
            if (IsLastShift)
            {
                GoToMenu();
                return;
            }
            _shiftIndex++;
            ReloadScene(skipMenu: true);
        }

        public void GoToMenu()
        {
            _shiftIndex = 0;
            ReloadScene(skipMenu: false);
        }

        // Sahneyi yeniden yüklemek, her şeyi sıfırlamanın en basit ve en güvenli yolu.
        private void ReloadScene(bool skipMenu)
        {
            _skipMenu = skipMenu;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        // Her vardiyanın rekoru ayrı saklanır.
        private static string BestScoreKey => "CanyonExpress_Best_" + _shiftIndex;
    }
}
