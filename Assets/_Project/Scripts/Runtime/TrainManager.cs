using UnityEngine;
using Game.Collections;

namespace Game.Runtime
{
    public class TrainManager : MonoBehaviour
    {
        [SerializeField] private float spacing = 2f;
        [SerializeField] private Transform locomotive;
        [SerializeField] private GameObject wagonPrefab;
        [SerializeField] private int startingWagons = 2;

        private DoublyLinkedList<Transform> _trainChain;
        private TrainCargo _trainCargo;

        private void Awake()
        {
            _trainChain = new DoublyLinkedList<Transform>();
            _trainChain.AddLast(locomotive);

            if (locomotive != null)
                _trainCargo = locomotive.GetComponent<TrainCargo>();
        }

        private void Start()
        {
            for (int i = 0; i < startingWagons; i++)
            {
                AddNewWagon();
            }

            SyncWagonCount();
        }

        private void Update()
        {
            if (!GameManager.IsPlaying) return;

            if (Input.GetKeyDown(KeyCode.Space))
            {
                AddNewWagon();
            }

            if (Input.GetKeyDown(KeyCode.Backspace))
            {
                RemoveLastWagon();
            }
        }

        private void AddNewWagon()
        {
            GameObject newWagon = Instantiate(wagonPrefab, locomotive.position, locomotive.rotation);
            _trainChain.AddLast(newWagon.transform);
            SyncWagonCount();
        }

        private void RemoveLastWagon()
        {
            if (_trainChain.Count <= 1) return;

            Transform lastWagonTransform = _trainChain.Tail.Value;
            _trainChain.Remove(_trainChain.Tail);
            Destroy(lastWagonTransform.gameObject);
            SyncWagonCount();
        }
        private void SyncWagonCount()
        {
            if (_trainCargo != null)
            {
                int actualWagonCount = _trainChain.Count - 1;
                _trainCargo.SetWagonCount(actualWagonCount);
            }
        }

        private void LateUpdate()
        {
            for (var n = _trainChain.Head.Next; n != null; n = n.Next)
            {
                Transform currentWagon = n.Value;
                Transform wagonAhead = n.Prev.Value;

                Vector3 targetPosition = wagonAhead.position - (wagonAhead.forward * spacing);

                currentWagon.position = targetPosition;
                currentWagon.rotation = wagonAhead.rotation;
            }
        }
    }
}