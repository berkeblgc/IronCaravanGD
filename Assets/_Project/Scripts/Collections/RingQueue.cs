// RingQueue<T>: Dairesel dizi ile kuyruk (queue). İlk giren ilk çıkar (FIFO).
// Oyunda nerede? 1) Perondaki yolcu sırası: ilk gelen ilk biner.
//                2) Telgraf mesajları: mesajlar geliş sırasıyla gösterilir.
// Neden dairesel? Normal dizide baştan eleman çıkarınca herkes bir adım kayar: O(n).
// Burada sadece _head ilerler: O(1). Dizinin sonuna gelen indeks % ile başa döner.
// Not: Eskiden buradaki "using UnityEditor" satırı oyunun build alınmasını engelliyordu, kaldırıldı.

namespace Game.Collections
{
    public sealed class RingQueue<T>
    {
        private T[] _buffer;
        private int _head;  // Sıranın başı: ilk çıkacak eleman
        private int _tail;  // Sıranın sonu: yeni elemanın yazılacağı yer
        private int _count; // Sırada kaç eleman var

        public int Count => _count;

        public RingQueue(int capacity)
        {
            _buffer = new T[capacity < 1 ? 1 : capacity];
            _head = 0;
            _tail = 0;
            _count = 0;
        }

        // Sıradaki i. elemana erişim (0 = en öndeki). Big-O: O(1)
        // Bekleyen VIP'lerin süresini azaltmak ve perondaki küpleri boyamak için gerekli.
        public T this[int index]
        {
            get
            {
                CheckIndex(index);
                return _buffer[(_head + index) % _buffer.Length];
            }
            set
            {
                CheckIndex(index);
                _buffer[(_head + index) % _buffer.Length] = value;
            }
        }

        // Sıranın sonuna ekler. Big-O: O(1) (büyüme anı O(n), ortalamada yine O(1)).
        public void Enqueue(T item)
        {
            if (_count == _buffer.Length)
            {
                Grow();
            }
            _buffer[_tail] = item;
            _tail = (_tail + 1) % _buffer.Length; // Sona geldiyse başa sar
            _count++;
        }

        // Sıranın başındakini çıkarır. Sıra boşsa default döner. Big-O: O(1)
        public T Dequeue()
        {
            if (_count == 0) return default;
            T item = _buffer[_head];
            _buffer[_head] = default; // Referansı bırak
            _head = (_head + 1) % _buffer.Length;
            _count--;
            return item;
        }

        // Yanlış indeks, sessizce yanlış yolcuyu okumak yerine hemen hata versin.
        private void CheckIndex(int index)
        {
            if (index < 0 || index >= _count)
            {
                throw new System.ArgumentOutOfRangeException(nameof(index));
            }
        }

        // Diziyi 2 katına çıkarır. Elemanlar baştan (_head) itibaren düzgün sırayla kopyalanır. O(n)
        private void Grow()
        {
            int newCapacity = _buffer.Length * 2;
            T[] newBuffer = new T[newCapacity];
            for (int i = 0; i < _count; i++)
            {
                newBuffer[i] = _buffer[(_head + i) % _buffer.Length];
            }
            _buffer = newBuffer;
            _head = 0;
            _tail = _count;
        }
    }
}
