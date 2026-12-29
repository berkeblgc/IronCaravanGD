// ShortestPath<T>: Dijkstra algoritması. Graph üzerinde iki düğüm arasındaki en kısa yolu bulur.
// Oyunda nerede? RouteAdvisor: haritada önerilen istasyona giden en kısa yolu ray işaretleriyle gösterir.
// Fikir: başlangıçtan su dökmek gibi. Su önce yakın düğümlere ulaşır, sonra uzaklara.
//        Hedefe ilk ulaştığı yol, en kısa yoldur.
// "Şu ana kadar en yakın düğüm hangisi?" sorusunu MinHeap cevaplar: küçük mesafe = önce çıkar.

using System;
using System.Collections.Generic;

namespace Game.Collections
{
    public sealed class ShortestPath<T>
    {
        private readonly Graph<T> _graph;
        private readonly Func<T, T, float> _getLength; // İki komşu düğüm arasındaki rayın uzunluğu

        private readonly Dictionary<T, float> _distance = new Dictionary<T, float>(); // Başlangıca olan en kısa mesafe
        private readonly Dictionary<T, T> _cameFrom = new Dictionary<T, T>();         // Bu düğüme nereden gelindi?
        private readonly MinHeap<T> _open = new MinHeap<T>(16);                       // Bakılacak düğümler, yakın olan önce

        public ShortestPath(Graph<T> graph, Func<T, T, float> getLength)
        {
            _graph = graph;
            _getLength = getLength;
        }

        // start'tan target'a en kısa yolu path listesine yazar (ikisi de dahil). Yol yoksa false döner.
        // blocked: tren geldiği yöne dönemez, bu yüzden ilk adımda oraya gidilmez.
        // Big-O: O(E log E). E = ray sayısı.
        public bool TryFind(T start, T target, T blocked, List<T> path)
        {
            // Önceki aramadan kalanları temizle.
            path.Clear();
            _distance.Clear();
            _cameFrom.Clear();
            while (_open.TryPop(out _)) { }

            var same = EqualityComparer<T>.Default; // T her tür olabilir, eşitliği bununla sorarız

            _distance[start] = 0f;
            _open.Push(start, 0f);

            while (_open.TryPop(out T node)) // Her seferinde en yakın düğümü al
            {
                if (same.Equals(node, target))
                {
                    BuildPath(start, target, path);
                    return true;
                }

                List<T> neighbors = _graph.GetNeighbors(node);
                for (int i = 0; i < neighbors.Count; i++)
                {
                    T next = neighbors[i];
                    if (same.Equals(node, start) && same.Equals(next, blocked)) continue;

                    // Bu düğümden geçerek komşuya gitsek toplam ne kadar olur?
                    float newDistance = _distance[node] + _getLength(node, next);

                    // Komşuya daha kısa bir yol zaten biliniyorsa bunu geç.
                    if (_distance.TryGetValue(next, out float known) && known <= newDistance) continue;

                    _distance[next] = newDistance;
                    _cameFrom[next] = node;
                    _open.Push(next, newDistance);
                }
            }
            return false; // Bakılacak düğüm kalmadı, hedefe ulaşılamadı
        }

        // Hedeften geriye doğru "nereden geldim?" diye yürür, sonra listeyi ters çevirir.
        private void BuildPath(T start, T target, List<T> path)
        {
            T node = target;
            path.Add(node);
            while (!EqualityComparer<T>.Default.Equals(node, start))
            {
                node = _cameFrom[node];
                path.Add(node);
            }
            path.Reverse();
        }
    }
}
