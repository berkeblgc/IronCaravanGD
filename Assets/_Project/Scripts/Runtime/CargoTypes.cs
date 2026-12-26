// Yolcuyla ilgili ortak veri tipleri. Hem istasyon hem tren kullandığı için ayrı dosyada.

namespace Game.Runtime
{
    // İstasyon renkleri. Yolcu, kendi rengindeki istasyonda iner.
    public enum StationColor
    {
        Red,
        Blue,
        Yellow
    }

    // Neden class değil struct? Struct'lar dizinin içinde yan yana durur,
    // her yolcu için bellekte ayrı nesne (çöp) oluşmaz. "Zero-GC target" kuralına yardımcı olur.
    public struct PassengerData
    {
        public StationColor TargetColor; // İnmek istediği istasyonun rengi
        public bool IsVIP;               // Altın şapkalı, süreli yolcu mu?
        public float TimeRemaining;      // VIP ödülü için kalan saniye
        public int Look;                 // Görünüş numarası: sırada ilerlerken aynı kişi kalsın diye saklanır

        public PassengerData(StationColor targetColor, bool isVIP = false, float timeLimit = 20f, int look = 0)
        {
            TargetColor = targetColor;
            IsVIP = isVIP;
            TimeRemaining = timeLimit;
            Look = look;
        }
    }
}
