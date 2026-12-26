// ArrayStack<T>: Dizi tabanlı yığın (stack). Son giren ilk çıkar (LIFO).
// Oyunda nerede? 1) Z ile geri sarma: trenin geçtiği düğümler burada birikir.
//                2) Vagon deposu: sökülen vagonlar yok edilmez, burada bekler (object pool).
// Neden hazır Stack<T> değil? Proje kuralı: "Write your own collections".
// Bu dosyada "using UnityEngine" yok, çünkü koleksiyonlar saf C# olmalı ("Pure C# core").

namespace Game.Collections
{
    public sealed class ArrayStack<T>
    {
        // Elemanların durduğu dizi. Dolunca daha büyüğüyle değiştiği için readonly değil.
        private T[] _items;

        // Bir sonraki elemanın yazılacağı yer. Aynı zamanda eleman sayısına eşittir.
        private int _top;

        public int Count => _top;

        public ArrayStack(int capacity)
        {
            // Kapasite 0 gelirse büyütme (0 x 2 = 0) işe yaramaz, bu yüzden en az 1.
            _items = new T[capacity < 1 ? 1 : capacity];
            _top = 0;
        }

        // En üste eleman koyar. Big-O: O(1) (büyüme anı O(n), ortalamada yine O(1)).
        public void Push(T item)
        {
            // Eskiden dizi dolunca eleman sessizce atılıyordu. Rota geçmişi eksik kaldığı için
            // 64 düğümden sonra geri sarma treni raydan çıkarıyordu. Artık dizi büyüyor.
            if (_top == _items.Length)
            {
                Grow();
            }
            _items[_top] = item;
            _top++;
        }

        // En üstteki elemanı çıkarır. Yığın boşsa hata fırlatmaz, false döner. Big-O: O(1)
        public bool TryPop(out T item)
        {
            if (_top == 0)
            {
                item = default;
                return false;
            }
            _top--;
            item = _items[_top];
            _items[_top] = default; // Referansı bırak ki çöp toplayıcı nesneyi temizleyebilsin.
            return true;
        }

        // Elemanı ÇIKARMADAN bakar. depth = 0 en üst, 1 onun altı... Big-O: O(1)
        // Vagonlar, lokomotifin geçtiği yolu buradan okuyarak rayın üstünde kalır.
        public bool TryPeek(int depth, out T item)
        {
            if (depth < 0 || depth >= _top)
            {
                item = default;
                return false;
            }
            item = _items[_top - 1 - depth];
            return true;
        }

        // Tüm yığını boşaltır. Big-O: O(n), çünkü referanslar tek tek bırakılır.
        public void Clear()
        {
            for (int i = 0; i < _top; i++)
            {
                _items[i] = default;
            }
            _top = 0;
        }

        // Diziyi 2 katına çıkarır ve eski elemanları aynı sırayla taşır. Big-O: O(n)
        private void Grow()
        {
            T[] bigger = new T[_items.Length * 2];
            for (int i = 0; i < _top; i++)
            {
                bigger[i] = _items[i];
            }
            _items = bigger;
        }
    }
}
