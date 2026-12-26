// FlapText: eski gar tabelalarındaki dönen yaprakların mantığı. Bir yazıyı harf harf saklar,
// değişen harfleri "eski kapanır, yeni açılır" şeklinde çevirir. Çizimi yapmaz, onu GameHUD yapar.
// Neden ayrı sınıf? Süre, teslimat, skor ve başlıklar aynı davranışı kullanıyor, kod tekrar etmesin.

namespace Game.Runtime
{
    public sealed class FlapText
    {
        private const float FlipSeconds = 0.2f; // Bir yaprağın dönme süresi

        private readonly char[] _old;        // Kapanan harf
        private readonly char[] _new;        // Açılan harf
        private readonly float[] _flipStart; // Her yaprağın dönmeye başladığı an
        private string _current;

        public int Length => _new.Length;

        public FlapText(int length)
        {
            _old = new char[length];
            _new = new char[length];
            _flipStart = new float[length];
            for (int i = 0; i < length; i++)
            {
                _old[i] = ' ';
                _new[i] = ' ';
                _flipStart[i] = -10f; // Çoktan bitmiş say: oyun açılınca boş yere dönmesin
            }
        }

        // Yazıyı sağa dayalı yerleştirir ve değişen harfleri döndürür. Bir şey değiştiyse true döner.
        // stagger: harfler arası gecikme. Başlıkta 0'dan büyük verilir, harfler soldan sağa sırayla açılır.
        public bool Set(string text, float now, float stagger = 0f)
        {
            if (text == _current) return false; // Aynı yazı: hiçbir iş yapma
            _current = text;

            bool changed = false;
            int emptyCount = _new.Length - text.Length;
            for (int i = 0; i < _new.Length; i++)
            {
                int source = i - emptyCount;
                char letter = source >= 0 && source < text.Length ? text[source] : ' ';
                if (letter == _new[i]) continue;

                _old[i] = _new[i];
                _new[i] = letter;
                _flipStart[i] = now + i * stagger;
                changed = true;
            }
            return changed;
        }

        // O an görünen harfi ve yaprağın açıklığını (1 = tam açık, 0 = tam kapalı) verir.
        public char GetLetter(int index, float now, out float openness)
        {
            float t = (now - _flipStart[index]) / FlipSeconds;
            if (t <= 0f) { openness = 1f; return _old[index]; }          // Sırası gelmedi
            if (t < 0.5f) { openness = 1f - t * 2f; return _old[index]; } // Eski harf kapanıyor
            if (t < 1f) { openness = t * 2f - 1f; return _new[index]; }   // Yeni harf açılıyor
            openness = 1f;
            return _new[index];
        }
    }
}
