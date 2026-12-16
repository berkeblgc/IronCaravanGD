using UnityEngine;

namespace Game.Runtime
{
    public class TrainCargo : MonoBehaviour
    {
        [Header("Vagon ve Kapasite")]
        [SerializeField] private int wagonCount = 2;
        [SerializeField] private int passengersPerWagon = 2;
        private const int MaxHardCapacity = 24;

        [Header("Ağırlık - Hız Dengesi")]
        [SerializeField] private float speedPenaltyPerWagon = 0.4f;
        [SerializeField] private float minSpeed = 2.5f;

        [Header("Skor Ayarları")]
        [SerializeField] private int pointsPerPassenger = 100;
        [SerializeField] private int comboBonusPerExtra = 50;
        [SerializeField] private int vipBonusPoints = 250;

        private readonly PassengerData[] _passengers = new PassengerData[MaxHardCapacity];
        private int _passengerCount = 0;

        public int Score { get; private set; }
        public int TotalDelivered { get; private set; }
        public int PassengerCount => _passengerCount;
        public int CurrentCapacity => Mathf.Min(wagonCount * passengersPerWagon, MaxHardCapacity);
        public PassengerData GetPassengerAt(int index) => _passengers[index];

        private void Update()
        {
            if (!GameManager.IsPlaying) return;

            for (int i = 0; i < _passengerCount; i++)
            {
                if (_passengers[i].IsVIP)
                {
                    _passengers[i].TimeRemaining -= Time.deltaTime;
                    if (_passengers[i].TimeRemaining <= 0f)
                    {
                        _passengers[i].IsVIP = false;
                        _passengers[i].TimeRemaining = 0f;
                        Debug.LogWarning($"[VIP SÜRESİ DOLDU] {_passengers[i].TargetColor} hedefindeki VIP bonusu kaçtı!");
                    }
                }
            }
        }
        public void SetWagonCount(int newCount)
        {
            wagonCount = Mathf.Max(0, newCount);
            Debug.Log($"[TREN YÜKÜ] Vagon: {wagonCount} | Yeni Kapasite: {CurrentCapacity}");
        }

        public float GetAdjustedSpeed(float baseSpeed)
        {
            return Mathf.Max(minSpeed, baseSpeed - (wagonCount * speedPenaltyPerWagon));
        }
        public void ApplyRewindPenalty(int cost)
        {
            Score = Mathf.Max(0, Score - cost);
            Debug.LogWarning($"[UNDO BEDELİ] -{cost} puan | Güncel Skor: {Score}");
        }

        public void ProcessStation(Station station)
        {
            int deliveredNow = 0;
            int vipDeliveredNow = 0;
            int boardedNow = 0;

            for (int i = _passengerCount - 1; i >= 0; i--)
            {
                if (_passengers[i].TargetColor == station.Color)
                {
                    if (_passengers[i].IsVIP)
                        vipDeliveredNow++;

                    _passengerCount--;
                    _passengers[i] = _passengers[_passengerCount];
                    _passengers[_passengerCount] = default;
                    deliveredNow++;
                }
            }

            if (deliveredNow > 0)
            {
                int earned = (deliveredNow * pointsPerPassenger)
                           + ((deliveredNow - 1) * comboBonusPerExtra)
                           + (vipDeliveredNow * vipBonusPoints);

                Score += earned;
                TotalDelivered += deliveredNow;

                string vipNote = vipDeliveredNow > 0 ? $" ({vipDeliveredNow} VIP Bonus!)" : "";
                Debug.Log($"[TESLİMAT - {station.StationName}] {deliveredNow} yolcu indi{vipNote} (+{earned} puan) | Toplam: {TotalDelivered} | Skor: {Score}");

                GameManager.Instance?.CheckWinCondition(TotalDelivered, Score);
            }
            while (_passengerCount < CurrentCapacity && station.TryTakePassenger(out PassengerData incoming))
            {
                _passengers[_passengerCount] = incoming;
                _passengerCount++;
                boardedNow++;
            }

            if (boardedNow > 0)
            {
                Debug.Log($"[BİNİŞ - {station.StationName}] {boardedNow} yolcu bindi | Trendeki Yük: {_passengerCount}/{CurrentCapacity}");
            }
        }
    }
}