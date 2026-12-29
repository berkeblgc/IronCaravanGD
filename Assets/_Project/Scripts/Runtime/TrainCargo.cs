// Trenin yükü: hangi yolcular içeride, kapasite kaç, puan ne kadar?
// İstasyona varınca önce indirir, sonra bindirir.

using System;
using UnityEngine;

namespace Game.Runtime
{
    public class TrainCargo : MonoBehaviour
    {
        [Header("Vagon ve Kapasite")]
        [SerializeField] private int wagonCount = 2;
        [SerializeField] private int passengersPerWagon = 2;
        private const int MaxHardCapacity = 24; // Dizinin boyutu: tren ne kadar uzarsa uzasın üst sınır

        [Header("Ağırlık - Hız Dengesi")]
        [SerializeField] private float speedPenaltyPerWagon = 0.4f;
        [SerializeField] private float minSpeed = 2.5f;

        [Header("Skor Ayarları")]
        [SerializeField] private int pointsPerPassenger = 100;
        [SerializeField] private int comboBonusPerExtra = 50;
        [SerializeField] private int vipBonusPoints = 250;
        [SerializeField] private int maxStreakMultiplier = 4;

        // Sabit boyutlu dizi: oyun sırasında yeni bellek ayrılmaz.
        private readonly PassengerData[] _passengers = new PassengerData[MaxHardCapacity];
        private int _passengerCount = 0;

        // VIP zamanında teslim edilince haber verir. TrainManager dinler ve depoya vagon ekler.
        public event Action VipDelivered;

        public int Score { get; private set; }
        public int TotalDelivered { get; private set; }

        // Seri: üst üste teslimat yapılan istasyon sayısı. Puanı çarpan olarak büyütür.
        public int Streak { get; private set; }
        public int StreakMultiplier => Mathf.Clamp(Streak, 1, maxStreakMultiplier);

        public int PassengerCount => _passengerCount;
        public int CurrentCapacity => Mathf.Min(wagonCount * passengersPerWagon, MaxHardCapacity);
        public PassengerData GetPassengerAt(int index) => _passengers[index];

        // Trende bu renge gidecek kaç yolcu var? Yol önerisi bunu kullanır.
        public int CountPassengersFor(StationColor color)
        {
            int count = 0;
            for (int i = 0; i < _passengerCount; i++)
            {
                if (_passengers[i].TargetColor == color) count++;
            }
            return count;
        }

        // Dolu vagon sökülemez. Yoksa oyuncu yolcuyu alıp vagonu atarak bedava hızlanırdı.
        public bool CanRemoveWagon => _passengerCount <= (wagonCount - 1) * passengersPerWagon;

        private void Update()
        {
            if (!GameManager.IsPlaying) return;

            // Trendeki VIP'lerin süresini azalt.
            for (int i = 0; i < _passengerCount; i++)
            {
                if (!_passengers[i].IsVIP) continue;

                _passengers[i].TimeRemaining -= Time.deltaTime;
                if (_passengers[i].TimeRemaining <= 0f)
                {
                    // Süresi dolan VIP kaybolmaz, normal yolcu olur. Sadece ödülü kaçar.
                    _passengers[i].IsVIP = false;
                    _passengers[i].TimeRemaining = 0f;
                    GameEvents.SendTelegraph("VIP süresi doldu, ödül kaçtı!");
                }
            }
        }

        // TrainManager vagon takıp söktükçe çağırır.
        public void SetWagonCount(int newCount)
        {
            wagonCount = Mathf.Max(0, newCount);
        }

        // Her vagon treni biraz yavaşlatır: çok kapasite mi, çok hız mı kararı buradan doğar.
        public float GetAdjustedSpeed(float baseSpeed)
        {
            return Mathf.Max(minSpeed, baseSpeed - (wagonCount * speedPenaltyPerWagon));
        }

        // Geri sarmanın bedeli: puan yeterliyse puandan, değilse süreden düşer. Seri de bozulur.
        public void ApplyRewindPenalty(int scoreCost, float timeCost)
        {
            Streak = 0;
            if (Score >= scoreCost)
            {
                Score -= scoreCost;
                GameEvents.SendTelegraph($"Geri sarma: -{scoreCost} puan");
            }
            else if (GameManager.Instance != null)
            {
                GameManager.Instance.SpendTime(timeCost);
                GameEvents.SendTelegraph($"Geri sarma: puan yetmedi, -{timeCost:0} saniye");
            }
        }

        // Lokomotif bir istasyona varınca çağırır.
        public void ProcessStation(Station station)
        {
            UnloadPassengers(station);

            // Son teslimat vardiyayı kazandırdıysa artık yolcu almaya gerek yok.
            if (GameManager.IsPlaying) BoardPassengers(station);
        }

        private void UnloadPassengers(Station station)
        {
            int delivered = 0;
            int vipDelivered = 0;

            // Sondan başa gidiyoruz, çünkü inen yolcunun yerine son yolcuyu taşıyoruz.
            // Baştan gitseydik taşınan yolcu kontrol edilmeden atlanabilirdi.
            for (int i = _passengerCount - 1; i >= 0; i--)
            {
                if (_passengers[i].TargetColor != station.Color) continue;

                if (_passengers[i].IsVIP) vipDelivered++;

                // "Swap-remove": sırayı kaydırmadan O(1)'de silme.
                _passengerCount--;
                _passengers[i] = _passengers[_passengerCount];
                _passengers[_passengerCount] = default;
                delivered++;
            }

            if (delivered == 0)
            {
                // Yolcu varken kimseyi indiremediysek seri bozulur. Boş tren cezalandırılmaz.
                if (_passengerCount > 0) Streak = 0;
                return;
            }

            Streak++;
            int earned = (delivered * pointsPerPassenger)
                       + ((delivered - 1) * comboBonusPerExtra);
            earned = earned * StreakMultiplier + vipDelivered * vipBonusPoints;

            Score += earned;
            TotalDelivered += delivered;
            station.AddDelivered(delivered); // Bitişteki istasyon sıralaması için

            // Seri büyüdükçe teslimat sesi incelir.
            GameEvents.PlaySound(SoundType.Deliver, 1f + 0.12f * (StreakMultiplier - 1));
            GameEvents.SendTelegraph($"{station.StationName}: {delivered} yolcu indi, +{earned} puan");

            for (int i = 0; i < vipDelivered; i++)
            {
                GameEvents.PlaySound(SoundType.Vip);
                VipDelivered?.Invoke();
            }

            GameManager.Instance?.CheckWinCondition(TotalDelivered, Score);
        }

        private void BoardPassengers(Station station)
        {
            int boarded = 0;

            // Yer olduğu sürece sıranın başındaki yolcuyu al.
            while (_passengerCount < CurrentCapacity && station.TryTakePassenger(out PassengerData incoming))
            {
                _passengers[_passengerCount] = incoming;
                _passengerCount++;
                boarded++;
            }

            if (boarded > 0) GameEvents.PlaySound(SoundType.Board);
        }
    }
}
