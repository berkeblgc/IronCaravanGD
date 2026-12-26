// Vagon zinciri: vagon takar, söker ve her vagonu lokomotifin geçtiği rayın üstünde tutar.

using UnityEngine;
using Game.Collections;

namespace Game.Runtime
{
    public class TrainManager : MonoBehaviour
    {
        [Header("Referanslar")]
        [SerializeField] private Transform locomotive;
        [SerializeField] private GameObject wagonPrefab;

        [Header("Zincir")]
        [SerializeField] private int startingWagons = 2;
        [SerializeField] private int startingSpareWagons = 1; // Depoda hazır bekleyen vagon
        [SerializeField] private int maxWagons = 6;

        [Header("Aralıklar")]
        [SerializeField] private float firstWagonSpacing = 3.5f; // Lokomotifin ön tekerleğinden ilk vagonun ortasına
        [SerializeField] private float spacing = 2.2f;
        [SerializeField] private float wagonHeight = 0.2f;       // Rayın kalınlığı kadar yukarıda
        [SerializeField] private float axleHalfDistance = 0.85f; // Vagon merkezinden tekerleklere uzaklık

        // Baştaki halka lokomotif, sonrakiler vagonlar.
        private DoublyLinkedList<Transform> _trainChain;

        // Sökülen vagon nesneleri burada bekler (object pool), tekrar takılınca yeniden kullanılır.
        private ArrayStack<Transform> _wagonPool;

        private TrainCargo _trainCargo;
        private LocomotiveController _controller;

        // Oyuncunun takabileceği yedek vagon sayısı.
        public int SpareWagons { get; private set; }

        public int WagonCount => _trainChain.Count - 1; // Lokomotif sayılmaz

        private void Awake()
        {
            _trainChain = new DoublyLinkedList<Transform>();
            _trainChain.AddLast(locomotive);
            _wagonPool = new ArrayStack<Transform>(maxWagons);

            _trainCargo = locomotive.GetComponent<TrainCargo>();
            _controller = locomotive.GetComponent<LocomotiveController>();
        }

        private void OnEnable() => _trainCargo.VipDelivered += HandleVipDelivered;
        private void OnDisable() => _trainCargo.VipDelivered -= HandleVipDelivered;

        private void Start()
        {
            for (int i = 0; i < startingWagons; i++)
            {
                AttachWagon();
            }
            SpareWagons = startingSpareWagons;
        }

        private void Update()
        {
            if (!GameManager.IsPlaying) return;

            if (Input.GetKeyDown(KeyCode.Space)) TryAddWagon();
            if (Input.GetKeyDown(KeyCode.Backspace)) TryRemoveLastWagon();
        }

        // VIP ödülü: depoya bir vagon.
        private void HandleVipDelivered()
        {
            SpareWagons++;
            GameEvents.SendTelegraph("VIP ödülü: depoya +1 vagon! (Space ile tak)");
        }

        private void TryAddWagon()
        {
            if (SpareWagons <= 0)
            {
                GameEvents.SendTelegraph("Depoda vagon yok. VIP teslim ederek kazan!");
                return;
            }
            if (WagonCount >= maxWagons)
            {
                GameEvents.SendTelegraph($"Tren en fazla {maxWagons} vagon çekebilir.");
                return;
            }

            SpareWagons--;
            AttachWagon();
            GameEvents.PlaySound(SoundType.Wagon);
        }

        private void TryRemoveLastWagon()
        {
            if (WagonCount <= 1) return; // En az bir vagon kalmalı

            if (!_trainCargo.CanRemoveWagon)
            {
                GameEvents.SendTelegraph("Vagon dolu, önce yolcuları indir!");
                return;
            }

            // Son vagonu zincirden sök ve havuza koy.
            Transform lastWagon = _trainChain.Tail.Value;
            _trainChain.Remove(_trainChain.Tail);
            lastWagon.gameObject.SetActive(false);
            _wagonPool.Push(lastWagon);

            SpareWagons++;
            SyncWagonCount();
            GameEvents.PlaySound(SoundType.Wagon);
        }

        // Zincirin sonuna vagon ekler. Havuzda varsa onu kullanır, yoksa yenisini üretir.
        private void AttachWagon()
        {
            if (!_wagonPool.TryPop(out Transform wagon))
            {
                wagon = Instantiate(wagonPrefab).transform;
            }
            _trainChain.AddLast(wagon);
            SyncWagonCount();
        }

        // Kapasite ve hız vagon sayısına bağlı olduğu için TrainCargo'ya haber ver.
        private void SyncWagonCount()
        {
            _trainCargo.SetWagonCount(WagonCount);
        }

        // LateUpdate: önce lokomotif Update'te hareket eder, vagonlar ondan sonra yerleşir.
        private void LateUpdate()
        {
            float distance = firstWagonSpacing;

            for (var node = _trainChain.Head.Next; node != null; node = node.Next)
            {
                PlaceWagon(node.Value, distance);
                distance += spacing; // Bir sonraki vagon, bunun bir aralık arkasında
            }
        }

        // Vagonun ön ve arka tekerleğini rayın üstüne koyar, gövdeyi ikisinin ortasına yerleştirir.
        // Böylece vagon virajda savrulmaz, gerçek tren gibi döner.
        private void PlaceWagon(Transform wagon, float distance)
        {
            _controller.GetPointBehind(distance - axleHalfDistance, out Vector3 front);
            bool isOnTrack = _controller.GetPointBehind(distance + axleHalfDistance, out Vector3 back);

            // Oyunun başında arkada henüz yol yok: vagon, tren yeterince ilerleyince ortaya çıkar.
            if (wagon.gameObject.activeSelf != isOnTrack) wagon.gameObject.SetActive(isOnTrack);
            if (!isOnTrack) return;

            wagon.position = (front + back) * 0.5f + Vector3.up * wagonHeight;
            wagon.rotation = Quaternion.LookRotation(front - back, Vector3.up);
        }
    }
}
