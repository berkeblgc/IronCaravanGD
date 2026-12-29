// Oyunun ortak "duyuru panosu". Bir script ses veya mesaj isteyince buraya haber verir,
// ilgilenen scriptler (AudioManager, TelegraphFeed) dinler.
// Neden böyle? İstasyonun, sesin nasıl çalındığını bilmesine gerek kalmaz; scriptler birbirine bağlanmaz.

using System;

namespace Game.Runtime
{
    // Oyundaki ses çeşitleri.
    public enum SoundType
    {
        Switch,   // Makas yönü seçildi
        Board,    // Yolcu bindi
        Deliver,  // Yolcu indi
        Vip,      // VIP ödülü kazanıldı
        Wagon,    // Vagon takıldı / söküldü
        Rewind,   // Geri sarma başladı
        Alarm,    // İstasyon taşmak üzere
        Win,
        Lose,
        Flap,     // Gar tabelası döndü
        Stamp     // Bitiş biletine mühür basıldı
    }

    // Telgraf mesajının aciliyeti. Sayısı küçük olan önce gösterilir (MinHeap böyle çalışır).
    public enum TelegraphPriority
    {
        Urgent = 0, // İstasyon taşmak üzere
        Vip = 1,    // VIP yolcu bekliyor
        Normal = 2  // Teslimat, geri sarma...
    }

    public static class GameEvents
    {
        // Dinleyenler OnEnable'da += ile abone olur, OnDisable'da -= ile ayrılır.
        public static event Action<SoundType, float> SoundRequested;
        public static event Action<string, TelegraphPriority> TelegraphSent;

        // pitch: sesin inceliği. Kombo arttıkça teslimat sesi incelsin diye var.
        public static void PlaySound(SoundType sound, float pitch = 1f)
        {
            SoundRequested?.Invoke(sound, pitch); // ?. : dinleyen kimse yoksa hata verme
        }

        // priority verilmezse mesaj normal sayılır.
        public static void SendTelegraph(string message, TelegraphPriority priority = TelegraphPriority.Normal)
        {
            TelegraphSent?.Invoke(message, priority);
        }
    }
}
