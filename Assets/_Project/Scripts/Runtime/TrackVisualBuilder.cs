using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime
{
    public class TrackVisualBuilder : MonoBehaviour
    {
        [Header("Referanslar")]
        [SerializeField] private RailNetwork railNetwork;
        [SerializeField] private Transform mapNodesParent;

        [Header("Ray Modeli Ayarları")]
        [SerializeField] private GameObject trackSegmentPrefab;
        [SerializeField] private float segmentLength = 1f;
        [SerializeField] private float trackYOffset = 0.02f;
        [SerializeField] private float modelYRotationOffset = 0f;

        private Transform _tracksContainer;

        private void Start()
        {
            BuildTracks();
        }

        private void BuildTracks()
        {
            if (railNetwork == null || mapNodesParent == null) return;

            GameObject containerObj = new GameObject("Generated_Tracks");
            _tracksContainer = containerObj.transform;

            int childCount = mapNodesParent.childCount;
            for (int i = 0; i < childCount; i++)
            {
                Transform nodeA = mapNodesParent.GetChild(i);
                List<Transform> routes = railNetwork.GetAvailableRoutes(nodeA);
                if (routes == null) continue;

                for (int j = 0; j < routes.Count; j++)
                {
                    Transform nodeB = routes[j];
                    if (nodeB == null) continue;

                    if (nodeA.GetInstanceID() >= nodeB.GetInstanceID()) continue;

                    SpawnTrackLine(nodeA.position, nodeB.position);
                }
            }
        }

        private void SpawnTrackLine(Vector3 posA, Vector3 posB)
        {
            float distance = Vector3.Distance(posA, posB);
            if (distance < 0.01f) return;

            Vector3 direction = (posB - posA).normalized;
            Quaternion baseRot = Quaternion.LookRotation(direction, Vector3.up);

            if (trackSegmentPrefab == null)
            {
                GameObject fallback = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(fallback.GetComponent<Collider>());
                fallback.transform.SetParent(_tracksContainer);
                fallback.transform.position = ((posA + posB) * 0.5f) + Vector3.up * trackYOffset;
                fallback.transform.rotation = baseRot;
                fallback.transform.localScale = new Vector3(0.8f, 0.08f, distance);
                fallback.GetComponent<Renderer>().material.color = new Color(0.28f, 0.22f, 0.18f);
                return;
            }

            Quaternion finalRot = baseRot * Quaternion.Euler(0f, modelYRotationOffset, 0f);
            int count = Mathf.Max(1, Mathf.RoundToInt(distance / segmentLength));
            float step = distance / count;

            for (int k = 0; k < count; k++)
            {
                float distAlong = (k + 0.5f) * step;
                Vector3 spawnPos = posA + (direction * distAlong);
                spawnPos.y = trackYOffset;
                Instantiate(trackSegmentPrefab, spawnPos, finalRot, _tracksContainer);
            }
        }
    }
}