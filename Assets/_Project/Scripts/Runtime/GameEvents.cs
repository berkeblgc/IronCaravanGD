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

    public static class GameEvents
    {
        // Dinleyenler OnEnable'da += ile abone olur, OnDisable'da -= ile ayrılır.
        public static event Action<SoundType, float> SoundRequested;
        public static event Action<string> TelegraphSent;

        // pitch: sesin inceliği. Kombo arttıkça teslimat sesi incelsin diye var.
        public static void PlaySound(SoundType sound, float pitch = 1f)
        {
            SoundRequested?.Invoke(sound, pitch); // ?. : dinleyen kimse yoksa hata verme
        }

        public static void SendTelegraph(string message)
        {
            TelegraphSent?.Invoke(message);
        }
    }
}
