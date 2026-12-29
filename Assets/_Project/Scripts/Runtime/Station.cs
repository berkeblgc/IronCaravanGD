// İstasyon: yolcu üretir, onları sırada (RingQueue) bekletir, sıra dolu kalırsa oyunu kaybettirir.

using System;
using UnityEngine;
using Game.Collections;
using Random = UnityEngine.Random; // System ve UnityEngine'de ikisinde de Random var, bizimki Unity'ninki.

namespace Game.Runtime
{
    public class Station : MonoBehaviour
    {
        [Header("İstasyon Ayarları")]
        [SerializeField] private string stationName = "İstasyon";
        [SerializeField] private Vector3 hudOffset = new Vector3(0f, 0f, 3f);
        [SerializeField] private StationColor stationColor = StationColor.Red;
        [SerializeField] private int maxCapacity = 5;

        [Header("Taşma")]
        [SerializeField] private float overflowLimitSeconds = 6f; // Dolu kalabileceği süre

        // Perondaki sıra: ilk gelen yolcu ilk biner (FIFO).
        private RingQueue<PassengerData> _passengerQueue;

        // Hangi renkten kaç yolcu bekliyor? HUD her karede sırayı saymasın diye ayrıca tutulur.
        private readonly int[] _colorCounts = new int[3];
        private int _vipCount;
        private float _spawnTimer;
        private float _overflowTimer;
        private bool _alarmGiven;

        // Sıra her değiştiğinde haber verir. PassengerLineView küpleri buna göre günceller.
        public event Action QueueChanged;

        public string StationName => stationName;
        public Vector3 HudOffset => hudOffset;
        public StationColor Color => stationColor;
        public int CurrentCount => _passengerQueue != null ? _passengerQueue.Count : 0;
        public int MaxCapacity => maxCapacity;
        public float OverflowProgress => Mathf.Clamp01(_overflowTimer / overflowLimitSeconds);
        public int WaitingVipCount => _vipCount;

        // Bu vardiyada burada inen yolcu sayısı. Bitiş ekranındaki sıralama bunu kullanır.
        public int DeliveredCount { get; private set; }
        public void AddDelivered(int amount) => DeliveredCount += amount;

        public int GetWaitingCount(StationColor targetColor) => _colorCounts[(int)targetColor];
        public PassengerData GetPassengerAt(int index) => _passengerQueue[index];

        private void Awake()
        {
            _passengerQueue = new RingQueue<PassengerData>(maxCapacity);
        }

        private void Start()
        {
            // Üç istasyon aynı anda yolcu üretmesin diye her sayaç rastgele bir yerden başlar.
            _spawnTimer = Random.Range(0f, CurrentSpawnInterval);
        }

        private float CurrentSpawnInterval =>
            GameManager.Instance.Shift.GetSpawnInterval(GameManager.Instance.ShiftProgress);

        private void Update()
        {
            if (!GameManager.IsPlaying) return;

            TickWaitingVips();

            if (_passengerQueue.Count < maxCapacity)
            {
                // Yer var: taşma sayacı sıfır, yeni yolcu gelebilir.
                _overflowTimer = 0f;
                _alarmGiven = false;
                _spawnTimer += Time.deltaTime;

                if (_spawnTimer >= CurrentSpawnInterval)
                {
                    _spawnTimer = 0f;
                    SpawnRandomPassenger();
                }
            }
            else
            {
                TickOverflow();
            }
        }

        // Sıra doluyken geri sayım yapar. Süre biterse oyun kaybedilir.
        private void TickOverflow()
        {
            if (!_alarmGiven)
            {
                _alarmGiven = true; // Alarm her dolmada bir kez çalsın, her karede değil.
                GameEvents.PlaySound(SoundType.Alarm);
                GameEvents.SendTelegraph($"DİKKAT: {stationName} doldu, taşmak üzere!", TelegraphPriority.Urgent);
            }

            _overflowTimer += Time.deltaTime;
            if (_overflowTimer >= overflowLimitSeconds)
            {
                GameManager.Instance.TriggerGameOver($"{stationName} istasyonunun kuyruğu taştı!");
            }
        }

        // VIP'nin süresi peronda beklerken de işler. Süresi dolan VIP normal yolcuya dönüşür.
        private void TickWaitingVips()
        {
            if (_vipCount == 0) return;

            for (int i = 0; i < _passengerQueue.Count; i++)
            {
                PassengerData passenger = _passengerQueue[i];
                if (!passenger.IsVIP) continue;

                passenger.TimeRemaining -= Time.deltaTime;
                if (passenger.TimeRemaining <= 0f)
                {
                    passenger.IsVIP = false;
                    _vipCount--;
                }

                // PassengerData bir struct: yukarıdaki sadece kopyasıydı, sıraya geri yazmak şart.
                _passengerQueue[i] = passenger;
                if (!passenger.IsVIP) QueueChanged?.Invoke();
            }
        }

        private void SpawnRandomPassenger()
        {
            ShiftDefinition shift = GameManager.Instance.Shift;
            StationColor targetColor = GetRandomDifferentColor();
            bool isVIP = Random.value < shift.VipChance;

            int look = Random.Range(0, 100); // Bey mi hanım mı? Buna PassengerLineView karar verir.

            _passengerQueue.Enqueue(new PassengerData(targetColor, isVIP, shift.VipTimeLimit, look));
            _colorCounts[(int)targetColor]++;

            if (isVIP)
            {
                _vipCount++;
                GameEvents.SendTelegraph($"{stationName}: VIP yolcu bekliyor!", TelegraphPriority.Vip);
            }
            QueueChanged?.Invoke();
        }

        // Tren istasyondayken çağırır. Sıranın başındaki yolcuyu verir, sıra boşsa false döner.
        public bool TryTakePassenger(out PassengerData passenger)
        {
            if (_passengerQueue.Count == 0)
            {
                passenger = default;
                return false;
            }

            passenger = _passengerQueue.Dequeue();
            _colorCounts[(int)passenger.TargetColor]--;
            if (passenger.IsVIP) _vipCount--;
            QueueChanged?.Invoke();
            return true;
        }

        // Yolcu bulunduğu istasyona gitmek isteyemez: kendi rengi dışında bir renk seçer.
        // 1 veya 2 adım ileri gidip % 3 ile başa sarmak, kendi rengine denk gelmeyi imkansız kılar.
        private StationColor GetRandomDifferentColor()
        {
            int colorCount = 3;
            int current = (int)stationColor;
            int offset = Random.Range(1, colorCount);
            return (StationColor)((current + offset) % colorCount);
        }

        // Sadece editörde: istasyonun rengini Scene penceresinde küre ile gösterir.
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
