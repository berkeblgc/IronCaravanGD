// MinHeap<T>: Öncelik sırası (priority queue). İlk gelen değil, EN ACİL olan önce çıkar.
// Oyunda nerede? Telgraf: "istasyon taşıyor" uyarısı, sıradan mesajların önüne geçer.
// Örnek: hastane acili. Durumu en ağır hasta, sonra gelse bile önce alınır.
// Kural: priority (öncelik) sayısı ne kadar KÜÇÜKSE, eleman o kadar acildir.
//
// Elemanlar dizide bir ağaç gibi durur. En acil olan her zaman 0. sıradadır.
//   i'nin ebeveyni (üstü):   (i - 1) / 2
//   i'nin çocukları (altı):  2 * i + 1  ve  2 * i + 2
// Tek şart: ebeveyn, çocuklarından daha acil olmalı.

namespace Game.Collections
{
    public sealed class MinHeap<T>
    {
        // Heap'teki tek bir kayıt.
        private struct Entry
        {
            public T Item;
            public float Priority; // Küçük = acil
            public int Order;      // Kaçıncı geldi? Öncelikler eşitse önce gelen önce çıksın diye var.
        }

        private Entry[] _entries;
        private int _count;
        private int _nextOrder;

        public int Count => _count;

        public MinHeap(int capacity)
        {
            _entries = new Entry[capacity < 1 ? 1 : capacity];
        }

        // Ekler: en sona koyar, sonra yerini bulana kadar yukarı çıkarır. Big-O: O(log n)
        public void Push(T item, float priority)
        {
            if (_count == _entries.Length) Grow();

            _entries[_count] = new Entry { Item = item, Priority = priority, Order = _nextOrder };
            _nextOrder++;
            _count++;
            MoveUp(_count - 1);
        }

        // En acil olanı çıkarır. Heap boşsa false döner. Big-O: O(log n)
        public bool TryPop(out T item)
        {
            if (_count == 0)
            {
                item = default;
                return false;
            }

            item = _entries[0].Item; // En acil olan hep tepede
            _count--;
            _entries[0] = _entries[_count]; // Boşalan tepeye en sondakini koy
            _entries[_count] = default;     // Eski yerindeki referansı bırak
            MoveDown(0);                    // Sonra yerini bulana kadar aşağı indir
            return true;
        }

        // Ebeveyninden daha acil olduğu sürece onunla yer değiştirir.
        private void MoveUp(int index)
        {
            while (index > 0)
            {
                int parent = (index - 1) / 2;
                if (!IsMoreUrgent(index, parent)) return; // Doğru yerde
                Swap(index, parent);
                index = parent;
            }
        }

        // Daha acil bir çocuğu olduğu sürece onunla yer değiştirir.
        private void MoveDown(int index)
        {
            while (true)
            {
                int left = 2 * index + 1;
                int right = left + 1;
                int best = index; // Üçünün en acili

                if (left < _count && IsMoreUrgent(left, best)) best = left;
                if (right < _count && IsMoreUrgent(right, best)) best = right;

                if (best == index) return; // Doğru yerde
                Swap(index, best);
                index = best;
            }
        }

        private bool IsMoreUrgent(int a, int b)
        {
            if (_entries[a].Priority != _entries[b].Priority)
                return _entries[a].Priority < _entries[b].Priority;
            return _entries[a].Order < _entries[b].Order; // Eşitlik: önce gelen
        }

        private void Swap(int a, int b)
        {
            Entry temp = _entries[a];
            _entries[a] = _entries[b];
            _entries[b] = temp;
        }

        // Diziyi 2 katına çıkarır (ArrayStack'teki Grow ile aynı fikir). Big-O: O(n)
        private void Grow()
        {
            Entry[] bigger = new Entry[_entries.Length * 2];
            for (int i = 0; i < _count; i++)
            {
                bigger[i] = _entries[i];
            }
            _entries = bigger;
        }
    }
}
