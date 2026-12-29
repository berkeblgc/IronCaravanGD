// Lokomotif: düğümden düğüme ilerler, makasta yön seçer, Z ile geçtiği yolu geri sarar.
// Vagonlar da yolunu buradan öğrenir (GetPointBehind).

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
        [SerializeField] private float axleDistance = 1.7f; // Ön ve arka tekerlek arası
        [SerializeField] private float rewindHoldDelay = 0.4f; // Z bundan uzun basılırsa "basılı tutma" sayılır

        private Transform _currentStation; // En son uğranan düğüm
        private Transform _targetStation;  // Şu an gidilen düğüm
        private Transform _undoneRoute;    // Geri sarılarak vazgeçilen yol: hemen tekrar seçilmesin

        // Seçim yapılmazsa tren bundan daha keskin bir dönüşe kendiliğinden girmez.
        // Kızıl Gar - Mavi Depo rayı eklenince gerekti: yoksa tren kendi kendine karşıya geçiyordu.
        private const float MaxAutoTurnAngle = 130f;

        // Rayın üstündeki gerçek konum. Model biraz yukarıda durduğu için transform'dan ayrı tutulur.
        private Vector3 _railPosition;
        private float _rideHeight;

        // -1 = sol, 0 = seçim yok, 1 = sağ
        private int _preferredDirection = 0;

        // Geçilen düğümler. En üstte, en son ayrıldığımız düğüm durur (LIFO).
        private ArrayStack<Transform> _routeHistory;
        private bool _isRewinding = false;
        private float _rewindPressedAt; // Z'ye basıldığı an

        public int PreferredDirection => _preferredDirection;
        public bool IsRewinding => _isRewinding;
        public Transform CurrentNode => _currentStation; // Son geçilen düğüm
        public Transform NextNode => _targetStation;     // Gidilen düğüm

        private void Awake()
        {
            // Referanslar bir kez burada alınır, Update içinde GetComponent çağrılmaz.
            if (trainCargo == null)
                trainCargo = GetComponent<TrainCargo>();

            _routeHistory = new ArrayStack<Transform>(64);

            // Sahnede verilen yüksekliği koru. Eskiden yükseklik 0'a düşüyor, model yere gömülüyordu.
            _rideHeight = transform.position.y;
        }

        private void Start()
        {
            _currentStation = startingStation;
            _railPosition = _currentStation.position;
            DepartFromCurrentStation();
            UpdateTransform();
        }

        private void Update()
        {
            if (!GameManager.IsPlaying) return;

            ReadInput();
            if (_targetStation == null) return;

            // Hedefe doğru ilerle. MoveTowards hedefi asla aşmaz.
            float currentSpeed = trainCargo != null ? trainCargo.GetAdjustedSpeed(speed) : speed;
            _railPosition = Vector3.MoveTowards(_railPosition, _targetStation.position, currentSpeed * Time.deltaTime);

            if (Vector3.Distance(_railPosition, _targetStation.position) < 0.01f)
            {
                if (_isRewinding) HandleRewindArrival();
                else HandleArrival();
            }

            UpdateTransform();
        }

        private void ReadInput()
        {
            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
                SetPreferredDirection(-1);
            else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
                SetPreferredDirection(1);

            // Geri sarma sürerken Z'ye tekrar basmak yeni bir sarma başlatmaz.
            // Eskiden üst üste basınca düğüm atlanıyor ve tren raydan çıkıyordu.
            if (Input.GetKeyDown(KeyCode.Z) && !_isRewinding)
            {
                _rewindPressedAt = Time.time;
                TryStartRewindStep();
            }
        }

        private void SetPreferredDirection(int direction)
        {
            _preferredDirection = direction;
            GameEvents.PlaySound(SoundType.Switch);
        }

        // ---------- NORMAL SÜRÜŞ ----------

        private void HandleArrival()
        {
            _currentStation = _targetStation;

            // Düğüm bir istasyonsa yolcu indir / bindir. Makas ve virajlarda Station yoktur.
            if (trainCargo != null && _currentStation.TryGetComponent(out Station station))
            {
                trainCargo.ProcessStation(station);
            }

            DepartFromCurrentStation();
        }

        // Bulunduğu düğümden sıradaki rotayı seçip yola çıkar.
        private void DepartFromCurrentStation()
        {
            // Yığının tepesi, buraya gelmeden önceki düğümdür: tren oraya geri dönemez.
            _routeHistory.TryPeek(0, out Transform cameFrom);

            _targetStation = ChooseRoute(_currentStation, cameFrom, out bool isJunction);
            _routeHistory.Push(_currentStation);
            _undoneRoute = null;

            // Seçim sadece gerçek bir makasta harcanır. Eskiden istasyonlardan geçerken de
            // siliniyordu, bu yüzden erken basılan A / D işe yaramıyordu.
            if (isJunction) _preferredDirection = 0;
        }

        // Düğümden çıkan yollardan birini seçer. isJunction: birden fazla seçenek var mıydı?
        private Transform ChooseRoute(Transform node, Transform cameFrom, out bool isJunction)
        {
            List<Transform> routes = network.GetAvailableRoutes(node);

            // Geliş yönü. Sol / sağ buna göre hesaplanır.
            Vector3 incoming = cameFrom != null ? node.position - cameFrom.position : transform.forward;

            Transform leftmost = null, rightmost = null, sharpest = null;
            float minAngle = float.MaxValue, maxAngle = float.MinValue, maxTurn = -1f;
            int optionCount = 0;

            for (int i = 0; i < routes.Count; i++)
            {
                Transform route = routes[i];
                if (route == cameFrom || route == _undoneRoute) continue;
                optionCount++;

                // SignedAngle: eksi = sola, artı = sağa dönüş (yukarıdan bakınca).
                float angle = Vector3.SignedAngle(incoming, route.position - node.position, Vector3.up);
                if (angle < minAngle) { minAngle = angle; leftmost = route; }
                if (angle > maxAngle) { maxAngle = angle; rightmost = route; }

                float turn = Mathf.Abs(angle);
                bool tooSharp = cameFrom != null && turn > MaxAutoTurnAngle; // İlk kalkışta geliş yönü yok, sınır da yok
                if (turn > maxTurn && !tooSharp) { maxTurn = turn; sharpest = route; }
            }

            isJunction = optionCount > 1;

            if (optionCount == 0)
            {
                // Başka yol yok: önce vazgeçilen yola izin ver, o da yoksa geldiği yöne dön.
                return _undoneRoute != null ? _undoneRoute : cameFrom;
            }

            if (_preferredDirection < 0) return leftmost;
            if (_preferredDirection > 0) return rightmost;

            // Seçim yoksa en keskin dönüş: tren aynı halkada dönmeye devam eder.
            // Böylece karşı tarafa geçmek oyuncunun kararı olur, oyun kendi kendine kazanılmaz.
            return sharpest != null ? sharpest : leftmost;
        }

        // HUD için: yaklaşan düğümde makas varsa, trenin hangi yola gireceğini önceden söyler.
        public bool TryGetNextRoute(out Transform junction, out Transform route)
        {
            junction = _targetStation;
            route = null;
            if (_isRewinding || _targetStation == null) return false;

            route = ChooseRoute(_targetStation, _currentStation, out bool isJunction);
            return isJunction;
        }

        // ---------- GERİ SARMA (UNDO) ----------

        // Yığından bir düğüm çeker ve treni geri geri oraya götürür.
        private bool TryStartRewindStep()
        {
            if (!_routeHistory.TryPop(out Transform previousNode)) return false;

            _undoneRoute = _targetStation; // Vazgeçtiğimiz yol
            _targetStation = previousNode;
            _isRewinding = true;

            if (GameManager.Instance != null && trainCargo != null)
                trainCargo.ApplyRewindPenalty(GameManager.Instance.RewindScoreCost, GameManager.Instance.RewindTimeCost);

            GameEvents.PlaySound(SoundType.Rewind);
            return true;
        }

        private void HandleRewindArrival()
        {
            _currentStation = _targetStation;

            // Z hâlâ basılıysa bir düğüm daha geri sar (her düğümün bedeli ayrı).
            // Süre kontrolü olmasa, makasın hemen dibinde kısa bir basış iki düğüm sarardı.
            bool isHolding = Input.GetKey(KeyCode.Z) && Time.time - _rewindPressedAt > rewindHoldDelay;
            if (isHolding && TryStartRewindStep()) return;

            // Bırakıldıysa buradan yeni bir yolla devam et.
            _isRewinding = false;
            DepartFromCurrentStation();
        }

        // ---------- KONUM ----------

        // Trenin önünden "distance" kadar gerideki ray noktası. Rota geçmişini geriye doğru yürür.
        // Yol yetmezse (tren daha yeni çıktıysa) false döner.
        public bool GetPointBehind(float distance, out Vector3 point)
        {
            Vector3 from = _railPosition;
            int depth = 0;

            // Geri sararken trenin arkasındaki ilk düğüm hedefin kendisidir, çünkü yığından çekildi.
            Transform node = _targetStation;
            bool hasNode = _isRewinding || _routeHistory.TryPeek(depth++, out node);

            while (hasNode)
            {
                float length = Vector3.Distance(from, node.position);
                if (distance <= length)
                {
                    point = Vector3.MoveTowards(from, node.position, distance);
                    return true;
                }

                // Nokta bu ray parçasında değil: bir önceki parçaya geç.
                distance -= length;
                from = node.position;
                hasNode = _routeHistory.TryPeek(depth++, out node);
            }

            point = from;
            return false;
        }

        // Hesaplanan ray konumunu modele uygular. Vagonlarla aynı yöntem: ön ve arka tekerlek
        // rayın üstünde, gövde ikisinin ortasında. Böylece virajda eğri rayı izler,
        // geri sararken de arkasını dönmeden geri geri gider.
        private void UpdateTransform()
        {
            GetPointBehind(axleDistance, out Vector3 back);
            transform.position = (_railPosition + back) * 0.5f + Vector3.up * _rideHeight;

            Vector3 direction = _railPosition - back;
            if (direction.sqrMagnitude < 0.0001f && _targetStation != null)
                direction = _targetStation.position - _railPosition;

            if (direction.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
        }
    }
}
