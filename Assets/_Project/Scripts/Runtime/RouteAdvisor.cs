// Yol önerisi: trenin gitmesi en faydalı istasyonu seçer, oraya giden en kısa yolu bulur.
// Treni sürmez, sadece önerir. Haritada çizmek GameHUD'un işidir.

using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime
{
    public class RouteAdvisor : MonoBehaviour
    {
        [SerializeField] private RailNetwork network;
        [SerializeField] private LocomotiveController locomotive;
        [SerializeField] private TrainCargo trainCargo;

        private Station[] _stations;
        private readonly List<Transform> _path = new List<Transform>(16);

        // Son aramada kullanılanlar. Hiçbiri değişmediyse yolu yeniden aramaya gerek yok.
        private Transform _lastCurrent;
        private Transform _lastNext;
        private Station _lastTarget;

        // Önerilen istasyon ve oraya giden düğümler. İlk düğüm, trenin şu an gittiği düğümdür.
        public Station Target { get; private set; }
        public List<Transform> Path => _path;

        private void Start()
        {
            _stations = FindObjectsByType<Station>(FindObjectsSortMode.None);
        }

        private void Update()
        {
            if (!GameManager.IsPlaying) return;

            if (locomotive.IsRewinding)
            {
                // Geri sararken öneri gösterme. Sarma bitince yeniden aransın.
                Target = null;
                _path.Clear();
                _lastNext = null;
                return;
            }

            Target = ChooseTarget();
            if (Target == _lastTarget && locomotive.NextNode == _lastNext && locomotive.CurrentNode == _lastCurrent) return;

            _lastTarget = Target;
            _lastNext = locomotive.NextNode;
            _lastCurrent = locomotive.CurrentNode;
            network.TryFindPath(_lastNext, Target.transform, _lastCurrent, _path);
        }

        // Puan = trende oraya gidecek yolcu + orada bekleyen yolcu. Puanı en yüksek istasyon önerilir.
        private Station ChooseTarget()
        {
            Station best = null;
            int bestScore = -1;
            for (int i = 0; i < _stations.Length; i++)
            {
                int score = trainCargo.CountPassengersFor(_stations[i].Color) + _stations[i].CurrentCount;
                if (score <= bestScore) continue;
                bestScore = score;
                best = _stations[i];
            }
            return best;
        }
    }
}
