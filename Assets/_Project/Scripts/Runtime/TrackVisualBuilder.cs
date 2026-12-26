// Ray görseli: RailNetwork'teki bağlantılara bakar ve düğümler arasına ray modelleri dizer.
// Rayları elle yerleştirmek yerine kodla dizmek, harita değişince görselin de kendiliğinden değişmesini sağlar.
//
// Dönemeçler: düz raylar düğüme varmadan biraz önce biter, aradaki boşluğu eğri bir ray doldurur.
// Eskiden düz raylar düğümün ortasına kadar gidiyor ve köşelerde birbirinin üstüne biniyordu.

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
        [SerializeField] private float segmentLength = 1f;        // Bir ray modelinin boyu
        [SerializeField] private float trackYOffset = 0.02f;      // Zeminle iç içe girip titremesin
        [SerializeField] private float modelYRotationOffset = 0f;
        [SerializeField] private float cornerLength = 1.8f;       // Dönemeç, düğümden ne kadar önce başlasın

        // Ray modelinin bir parçasının bilgileri. Bir kez okunur, her ray parçasında tekrar kullanılır.
        private Vector3[] _tileVertices;
        private Vector3[] _tileNormals;
        private Vector2[] _tileUVs;
        private int[] _tileTriangles;

        // Bütün rayların noktaları burada birikir, sonunda tek bir mesh olur.
        // Yüz ayrı nesne yerine tek nesne çizmek ekran kartı için çok daha ucuzdur.
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<Vector2> _uvs = new List<Vector2>();
        private readonly List<int> _triangles = new List<int>();

        // Start'ta çalışır: ray ağı Awake'te kurulduğu için artık hazırdır.
        private void Start()
        {
            BuildTracks();
        }

        private void BuildTracks()
        {
            if (railNetwork == null || mapNodesParent == null || trackSegmentPrefab == null) return;

            ReadTile();

            // Her düğümün her komşusuna bak.
            int childCount = mapNodesParent.childCount;
            for (int i = 0; i < childCount; i++)
            {
                Transform nodeA = mapNodesParent.GetChild(i);
                List<Transform> routes = railNetwork.GetAvailableRoutes(nodeA);
                int cornerCount = 0;

                for (int j = 0; j < routes.Count; j++)
                {
                    Transform nodeB = routes[j];

                    // Raylar çift yönlü: A-B ve B-A aynı ray. Sadece kimliği küçük olandan
                    // çizerek aynı rayın iki kez üretilmesini önleriz.
                    if (nodeA.GetInstanceID() < nodeB.GetInstanceID())
                        SpawnTrackLine(nodeA.position, nodeB.position);

                    // Bu komşuyu sonraki komşulara eğriyle bağla: virajda 1, üç yollu makasta 3 eğri çıkar.
                    for (int k = j + 1; k < routes.Count; k++)
                        SpawnCorner(nodeA.position, nodeB.position, routes[k].position, ++cornerCount);
                }
            }

            CreateTrackObject();
        }

        // İki düğüm arasındaki düz ray. Uçlardan dönemeç payı kadar kısadır.
        private void SpawnTrackLine(Vector3 posA, Vector3 posB)
        {
            Vector3 cut = (posB - posA).normalized * cornerLength;
            Vector3 start = posA + cut;
            Vector3 end = posB - cut;
            AddTrack(start, (start + end) * 0.5f, end); // Orta nokta tam ortadaysa eğri, düz çizgi olur
        }

        // Düğümdeki dönemeç: bir raydan gelip diğerine kıvrılır, düğümün kendisi eğriyi çeken noktadır.
        // Makasta üç eğri üst üste gelir. Aynı yükseklikteki yüzeyler titrediği için her eğri
        // bir öncekinden gözle görülmeyecek kadar (4 mm) yukarıda durur.
        private void SpawnCorner(Vector3 node, Vector3 neighborA, Vector3 neighborB, int layer)
        {
            Vector3 start = node + (neighborA - node).normalized * cornerLength;
            Vector3 end = node + (neighborB - node).normalized * cornerLength;
            Vector3 lift = Vector3.up * (0.004f * layer);
            AddTrack(start + lift, node + lift, end + lift);
        }

        // Ray modelini bu yol boyunca arka arkaya dizer ve her noktasını eğriye göre büker.
        private void AddTrack(Vector3 start, Vector3 control, Vector3 end)
        {
            // Eğrinin yaklaşık uzunluğu: kestirme yol ile köşeden giden yolun ortalaması
            float direct = Vector3.Distance(start, end);
            float around = Vector3.Distance(start, control) + Vector3.Distance(control, end);
            int count = Mathf.Max(1, Mathf.RoundToInt((direct + around) * 0.5f / segmentLength));

            for (int tile = 0; tile < count; tile++)
            {
                int firstVertex = _vertices.Count;

                for (int v = 0; v < _tileVertices.Length; v++)
                {
                    Vector3 local = _tileVertices[v];

                    // t: bu noktanın yolun neresinde olduğu (0 = baş, 1 = son)
                    float t = (tile + local.z) / count;
                    Vector3 forward = GetCurveDirection(start, control, end, t);
                    Vector3 right = Vector3.Cross(Vector3.up, forward);

                    // Modelin sağ-sol (x) ve yüksekliği (y) korunur, ileri yönü (z) eğriyi izler.
                    _vertices.Add(GetCurvePoint(start, control, end, t) + right * local.x + Vector3.up * (local.y + trackYOffset));
                    Vector3 normal = _tileNormals[v];
                    _normals.Add(right * normal.x + Vector3.up * normal.y + forward * normal.z);
                    _uvs.Add(_tileUVs[v]);
                }

                // Üçgenler nokta numarasıyla tarif edilir, bu parçanın numaraları firstVertex'ten başlar.
                for (int n = 0; n < _tileTriangles.Length; n++)
                {
                    _triangles.Add(firstVertex + _tileTriangles[n]);
                }
            }
        }

        // Bezier eğrisi: start'tan çıkar, control'e doğru çekilir, end'de biter.
        private static Vector3 GetCurvePoint(Vector3 start, Vector3 control, Vector3 end, float t)
        {
            return Vector3.Lerp(Vector3.Lerp(start, control, t), Vector3.Lerp(control, end, t), t);
        }

        // Eğrinin o noktadaki gidiş yönü.
        private static Vector3 GetCurveDirection(Vector3 start, Vector3 control, Vector3 end, float t)
        {
            return Vector3.Lerp(control - start, end - control, t).normalized;
        }

        // Ray modelini okur ve ileri yönünü (z) 0 ile 1 arasına getirir.
        // Dikkat: bunun için modelin import ayarında "Read/Write" açık olmalı.
        private void ReadTile()
        {
            MeshFilter filter = trackSegmentPrefab.GetComponentInChildren<MeshFilter>();
            Mesh mesh = filter.sharedMesh;
            _tileVertices = mesh.vertices;
            _tileNormals = mesh.normals;
            _tileUVs = mesh.uv;
            _tileTriangles = mesh.triangles;

            // Modelin kendi ölçeği ve dönüşü varsa hesaba kat.
            Matrix4x4 toTile = Matrix4x4.Rotate(Quaternion.Euler(0f, modelYRotationOffset, 0f)) * filter.transform.localToWorldMatrix;
            float minZ = float.MaxValue, maxZ = float.MinValue;
            for (int i = 0; i < _tileVertices.Length; i++)
            {
                _tileVertices[i] = toTile.MultiplyPoint3x4(_tileVertices[i]);
                _tileNormals[i] = toTile.MultiplyVector(_tileNormals[i]).normalized;
                minZ = Mathf.Min(minZ, _tileVertices[i].z);
                maxZ = Mathf.Max(maxZ, _tileVertices[i].z);
            }

            for (int i = 0; i < _tileVertices.Length; i++)
            {
                _tileVertices[i].z = (_tileVertices[i].z - minZ) / (maxZ - minZ);
            }
        }

        // Biriken noktalardan tek bir ray nesnesi oluşturur.
        private void CreateTrackObject()
        {
            Mesh mesh = new Mesh { name = "Generated_Tracks" };
            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.SetUVs(0, _uvs);
            mesh.SetTriangles(_triangles, 0);

            GameObject tracks = new GameObject("Generated_Tracks");
            tracks.AddComponent<MeshFilter>().sharedMesh = mesh;
            tracks.AddComponent<MeshRenderer>().sharedMaterial =
                trackSegmentPrefab.GetComponentInChildren<MeshRenderer>().sharedMaterial;
        }
    }
}
