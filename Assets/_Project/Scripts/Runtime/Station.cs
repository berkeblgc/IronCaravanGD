using UnityEngine;
using Game.Collections;

namespace Game.Runtime
{
    public class Station : MonoBehaviour
    {
        [Header("İstasyon Ayarları")]
        [SerializeField] private string stationName = "İstasyon";
        [SerializeField] private StationColor stationColor = StationColor.Red;
        [SerializeField] private int maxCapacity = 5;

        [Header("Otomatik Üretim ve Taşma")]
        [SerializeField] private float spawnInterval = 4f;
        [SerializeField] private float overflowLimitSeconds = 6f;

        [Header("VIP Kargo Ayarları")]
        [SerializeField, Range(0f, 1f)] private float vipSpawnChance = 0.25f;
        [SerializeField] private float vipTimeLimit = 25f;

        private RingQueue<PassengerData> _passengerQueue;
        private float _spawnTimer;
        private float _overflowTimer;
        private bool _isOverflowed;

        public string StationName => stationName;
        public StationColor Color => stationColor;
        public int CurrentCount => _passengerQueue != null ? _passengerQueue.Count : 0;
        public int MaxCapacity => maxCapacity;
        public float OverflowProgress => Mathf.Clamp01(_overflowTimer / overflowLimitSeconds);

        private void Awake()
        {
            _passengerQueue = new RingQueue<PassengerData>(maxCapacity);
        }

        private void Update()
        {
            if (!GameManager.IsPlaying || _isOverflowed) return;

            if (_passengerQueue.Count < maxCapacity)
            {
                _overflowTimer = 0f;
                _spawnTimer += Time.deltaTime;

                if (_spawnTimer >= spawnInterval)
                {
                    _spawnTimer = 0f;
                    SpawnRandomPassenger();
                }
            }
            else
            {
                _overflowTimer += Time.deltaTime;

                if (_overflowTimer >= overflowLimitSeconds)
                {
                    _isOverflowed = true;
                    GameManager.Instance?.TriggerGameOver($"{stationName} ({stationColor}) istasyon kuyruğu taştı!");
                }
            }
        }
        private void SpawnRandomPassenger()
        {
            StationColor targetColor = GetRandomDifferentColor();
            bool isVIP = Random.value < vipSpawnChance;
            PassengerData newPassenger = new PassengerData(targetColor, isVIP, vipTimeLimit);

            _passengerQueue.Enqueue(newPassenger);

            string tag = isVIP ? "[VIP KARGO]" : "[YOLCU]";
            Debug.Log($"[İSTASYON - {stationName}] {tag} geldi -> Hedef: {targetColor} | Kuyruk: {_passengerQueue.Count}/{maxCapacity}");
        }
        public bool TryTakePassenger(out PassengerData passenger)
        {
            if (_passengerQueue.Count > 0)
            {
                passenger = _passengerQueue.Dequeue();
                _overflowTimer = 0f;
                return true;
            }

            passenger = default;
            return false;
        }
        private StationColor GetRandomDifferentColor()
        {
            int colorCount = 3;
            int current = (int)stationColor;
            int offset = Random.Range(1, colorCount);
            return (StationColor)((current + offset) % colorCount);
        }
        private void OnDrawGizmos()
        {
            Gizmos.color = stationColor switch
            {
                StationColor.Red => UnityEngine.Color.red,
                StationColor.Blue => UnityEngine.Color.blue,
                StationColor.Yellow => UnityEngine.Color.yellow,
                _ => UnityEngine.Color.white
            };
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 1.5f, 0.6f);
        }
    }
}