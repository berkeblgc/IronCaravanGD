// Ray ağı. Inspector'da girilen bağlantılardan bir Graph (çizge) kurar.
// Lokomotif "buradan nerelere gidebilirim?" sorusunu buraya sorar.

using System.Collections.Generic;
using UnityEngine;
using Game.Collections;

namespace Game.Runtime
{
    // Tek bir ray parçası: A düğümünü B düğümüne bağlar.
    [System.Serializable]
    public struct RailConnection
    {
        public Transform nodeA;
        public Transform nodeB;
    }

    public class RailNetwork : MonoBehaviour
    {
        [SerializeField] private Transform[] stations;         // Tüm düğümler (istasyon, makas, viraj)
        [SerializeField] private RailConnection[] connections; // Aralarındaki raylar

        private Graph<Transform> _trackGraph;
        private ShortestPath<Transform> _pathFinder;

        // Awake'te kurulur, çünkü lokomotif Start'ta hemen rota soracak.
        private void Awake()
        {
            _trackGraph = new Graph<Transform>();

            foreach (var station in stations)
            {
                if (station != null)
                    _trackGraph.AddNode(station);
            }

            foreach (var connection in connections)
            {
                if (connection.nodeA != null && connection.nodeB != null)
                {
                    _trackGraph.AddEdge(connection.nodeA, connection.nodeB);
                }
            }

            _pathFinder = new ShortestPath<Transform>(_trackGraph, GetRailLength);
        }

        // Verilen düğüme rayla bağlı komşular.
        public List<Transform> GetAvailableRoutes(Transform currentStation)
        {
            return _trackGraph.GetNeighbors(currentStation);
        }

        // İki düğüm arasındaki en kısa yol. cameFrom: tren geldiği yöne dönemez, o taraf kapalı sayılır.
        public bool TryFindPath(Transform start, Transform target, Transform cameFrom, List<Transform> path)
        {
            return _pathFinder.TryFind(start, target, cameFrom, path);
        }

        private static float GetRailLength(Transform a, Transform b)
        {
            return Vector3.Distance(a.position, b.position);
        }

        // Sadece editörde görünür: ray ağını Scene penceresinde mavi çizgiyle gösterir.
        private void OnDrawGizmos()
        {
            if (connections == null) return;
            Gizmos.color = Color.cyan;
            foreach (var connection in connections)
            {
                if (connection.nodeA != null && connection.nodeB != null)
                {
                    Gizmos.DrawLine(connection.nodeA.position, connection.nodeB.position);
                    Gizmos.DrawSphere(connection.nodeA.position, 0.3f);
                    Gizmos.DrawSphere(connection.nodeB.position, 0.3f);
                }
            }
        }
    }
}
