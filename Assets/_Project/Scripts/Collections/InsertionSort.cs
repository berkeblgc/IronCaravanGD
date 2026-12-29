// InsertionSort: Araya sokarak sıralama.
// Oyunda nerede? Vardiya bitince istasyonlar, inen yolcu sayısına göre çoktan aza dizilir.
// Örnek: eldeki iskambil kartları. Yeni kartı alır, küçük kartları sağa kaydırıp boşluğa sokarsın.
// Neden bu yöntem? Sadece 3 istasyon var. Kısa listede en basit ve yeterince hızlı olan bu.
// Hazır List.Sort ve OrderBy projede yasak, bu yüzden kendimiz yazdık.

namespace Game.Collections
{
    public static class InsertionSort
    {
        // items dizisini puanına göre büyükten küçüğe dizer. points[i], items[i]'nin puanıdır.
        // Big-O: O(n^2). Liste zaten sıralıysa O(n). Puanı eşit olanların sırası bozulmaz.
        public static void SortDescending<T>(T[] items, int[] points)
        {
            // 0. eleman tek başına zaten sıralıdır, bu yüzden 1'den başlıyoruz.
            for (int i = 1; i < items.Length; i++)
            {
                T item = items[i];     // Elimize aldığımız kart
                int point = points[i]; // Kartın puanı
                int j = i - 1;         // Solundaki kart

                // Soldaki kart daha küçükse onu bir sağa kaydır.
                while (j >= 0 && points[j] < point)
                {
                    items[j + 1] = items[j];
                    points[j + 1] = points[j];
                    j--;
                }

                // Açılan boşluğa elimizdeki kartı koy.
                items[j + 1] = item;
                points[j + 1] = point;
            }
        }
    }
}
