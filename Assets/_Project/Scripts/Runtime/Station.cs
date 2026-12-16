using UnityEngine;
using Game.Collections;

namespace Game.Runtime
{
    public class Station : MonoBehaviour
    {
        [Header("İstasyon Ayarları")]
        [SerializeField] private string stationName = "İstasyon";
        [SerializeField] private Vector3 hudOffset = new Vector3(0f, 0f, 3f);
        [SerializeField] private StationColor stationColor = StationColor.Red;
        [SerializeField] private int maxCapacity = 5;

        [Header("Otomatik Üretim ve Taşma")]
        [SerializeField] private float spawnInterval = 4f;
        [SerializeField] private float overflowLimitSeconds = 6f;

        [Header("VIP Kargo Ayarları")]
        [SerializeField, Range(0f, 1f)] private float vipSpawnChance = 0.25f;
        [SerializeField] private float vipTimeLimit = 25f;

        private RingQueue<PassengerData> _passengerQueue;
        private readonly int[] _colorCounts = new int[3];
        private int _vipCount;
        private float _spawnTimer;
        private float _overflowTimer;
        private bool _isOverflowed;

        public string StationName => stationName;
        public Vector3 HudOffset => hudOffset;
        public StationColor Color => stationColor;
        public int CurrentCount => _passengerQueue != null ? _passengerQueue.Count : 0;
        public int MaxCapacity => maxCapacity;
        public float OverflowProgress => Mathf.Clamp01(_overflowTimer / overflowLimitSeconds);
        public int WaitingVipCount => _vipCount;

        public int GetWaitingCount(StationColor targetColor) => _colorCounts[(int)targetColor];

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
            _colorCounts[(int)targetColor]++;
            if (isVIP) _vipCount++;
        }

        public bool TryTakePassenger(out PassengerData passenger)
        {
            if (_passengerQueue.Count > 0)
            {
                passenger = _passengerQueue.Dequeue();
                int idx = (int)passenger.TargetColor;
                _colorCounts[idx] = Mathf.Max(0, _colorCounts[idx] - 1);
                if (passenger.IsVIP) _vipCount = Mathf.Max(0, _vipCount - 1);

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