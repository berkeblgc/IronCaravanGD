// Graph<T>: Komşuluk listesi ile çizge (graph).
// Oyunda nerede? Ray ağı: düğümler makas, istasyon ve virajlar; kenarlar aralarındaki raylar.
// Neden komşuluk listesi? "Bu makastan nerelere gidilir?" sorusunu O(1)'de cevaplar.
// Not: Projede yasaklı olanlar Stack, Queue, LinkedList, PriorityQueue, List.Sort ve OrderBy.
// Dictionary ve List yasak değil, bu yüzden burada kullanılıyor.

using System.Collections.Generic;

namespace Game.Collections
{
    public sealed class Graph<T>
    {
        // Anahtar: düğüm. Değer: o düğüme rayla bağlı komşular.
        private readonly Dictionary<T, List<T>> _adjacencyList;

        public Graph()
        {
            _adjacencyList = new Dictionary<T, List<T>>();
        }

        // Düğüm ekler, zaten varsa bir şey yapmaz. Big-O: O(1)
        public void AddNode(T node)
        {
            if (!_adjacencyList.ContainsKey(node))
            {
                _adjacencyList[node] = new List<T>();
            }
        }

        // İki düğümü rayla bağlar. isDirected = false ise ray çift yönlüdür. Big-O: O(1)
        public void AddEdge(T fromNode, T toNode, bool isDirected = false)
        {
            AddNode(fromNode);
            AddNode(toNode);
            _adjacencyList[fromNode].Add(toNode);
            if (!isDirected)
            {
                _adjacencyList[toNode].Add(fromNode);
            }
        }

        // Düğümün komşularını verir. Düğüm ağda yoksa boş liste döner. Big-O: O(1)
        public List<T> GetNeighbors(T node)
        {
            if (_adjacencyList.TryGetValue(node, out List<T> neighbors))
            {
                return neighbors;
            }
            return new List<T>();
        }
    }
}
