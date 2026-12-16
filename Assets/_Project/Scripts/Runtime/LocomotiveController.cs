using System.Collections.Generic;
using UnityEngine;
using Game.Collections;

namespace Game.Runtime
{
    public class LocomotiveController : MonoBehaviour
    {
        [SerializeField] private float speed = 5f;
        [SerializeField] private RailNetwork network;
        [SerializeField] private Transform startingStation;
        [SerializeField] private TrainCargo trainCargo;

        private Transform _previousStation;
        private Transform _currentStation;
        private Transform _targetStation;

        private int _preferredDirection = 0;

        private ArrayStack<Transform> _routeHistory;
        private bool _isRewinding = false;
        public int PreferredDirection => _preferredDirection;
        public bool IsRewinding => _isRewinding;

        private void Start()
        {
            if (trainCargo == null)
                trainCargo = GetComponent<TrainCargo>();

            _routeHistory = new ArrayStack<Transform>(64);
            _currentStation = startingStation;
            transform.position = _currentStation.position;
            FindNextStation();
        }

        private void Update()
        {
            if (!GameManager.IsPlaying) return;
            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
                _preferredDirection = -1;
            else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
                _preferredDirection = 1;

            if (Input.GetKeyDown(KeyCode.Z))
                ToggleRewind();

            if (_targetStation == null) return;

            float currentSpeed = trainCargo != null ? trainCargo.GetAdjustedSpeed(speed) : speed;

            transform.position = Vector3.MoveTowards(transform.position, _targetStation.position, currentSpeed * Time.deltaTime);

            Vector3 direction = (_targetStation.position - transform.position).normalized;
            if (direction != Vector3.zero) transform.forward = direction;

            if (Vector3.Distance(transform.position, _targetStation.position) < 0.1f)
            {
                if (_isRewinding)
                {
                    HandleRewindArrival();
                }
                else
                {
                    if (_currentStation != _targetStation)
                        _previousStation = _currentStation;

                    _currentStation = _targetStation;

                    if (trainCargo != null && _currentStation.TryGetComponent(out Station station))
                    {
                        trainCargo.ProcessStation(station);
                    }

                    FindNextStation();
                }
            }
        }

        private void ToggleRewind()
        {
            if (!_isRewinding)
            {
                if (_routeHistory.TryPop(out Transform previousNode))
                {
                    _isRewinding = true;
                    _previousStation = _targetStation;
                    _targetStation = previousNode;
                    int cost = GameManager.Instance != null ? GameManager.Instance.RewindScoreCost : 50;
                    trainCargo?.ApplyRewindPenalty(cost);
                    Debug.Log($"[STACK - UNDO] Geri sarma başladı -> Hedef: {_targetStation.name} | Kalan geçmiş: {_routeHistory.Count}");
                }
                else
                {
                    Debug.LogWarning("[STACK - UNDO] Geri alınacak rota geçmişi yok!");
                }
            }
            else
            {
                _isRewinding = false;
                Debug.Log("[STACK - UNDO] Geri sarma kapatıldı, makasta normal sürüşe dönülecek.");
            }
        }

        private void HandleRewindArrival()
        {
            _currentStation = _targetStation;

            if (_routeHistory.TryPop(out Transform previousNode))
            {
                _targetStation = previousNode;
                Debug.Log($"[STACK - UNDO] Önceki durağa sarılıyor -> {_targetStation.name} | Kalan: {_routeHistory.Count}");
            }
            else
            {
                _isRewinding = false;
                _previousStation = null;
                Debug.Log("[STACK - UNDO] Başlangıç noktasına dönüldü, normal sürüş devam ediyor.");
                FindNextStation();
            }
        }

        private void FindNextStation()
        {
            List<Transform> allRoutes = network.GetAvailableRoutes(_currentStation);
            List<Transform> validRoutes = new List<Transform>();

            foreach (var route in allRoutes)
            {
                if (route != _previousStation) validRoutes.Add(route);
            }

            if (validRoutes.Count == 0)
            {
                if (allRoutes.Count > 0)
                {
                    _routeHistory.Push(_currentStation);
                    _targetStation = allRoutes[0];
                }
                else
                {
                    _targetStation = null;
                }
                return;
            }

            _routeHistory.Push(_currentStation);

            if (validRoutes.Count == 1)
            {
                _targetStation = validRoutes[0];
                _preferredDirection = 0;
                return;
            }

            Transform chosenRoute = validRoutes[0];
            float bestAngle = 0f;

            foreach (var route in validRoutes)
            {
                Vector3 dirToRoute = (route.position - _currentStation.position).normalized;
                float angle = Vector3.SignedAngle(transform.forward, dirToRoute, Vector3.up);

                if (_preferredDirection == -1 && angle < bestAngle)
                {
                    bestAngle = angle;
                    chosenRoute = route;
                }
                else if (_preferredDirection == 1 && angle > bestAngle)
                {
                    bestAngle = angle;
                    chosenRoute = route;
                }
            }

            _targetStation = chosenRoute;
            _preferredDirection = 0;
        }
    }
}