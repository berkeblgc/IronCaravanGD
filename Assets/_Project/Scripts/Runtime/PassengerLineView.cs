// Perondaki yolcu sırasını 3D insan modelleriyle gösterir. Oyunun kurallarını bilmez, sadece görüntüdür.
// İstasyonla aynı GameObject üzerinde durur.

using UnityEngine;

namespace Game.Runtime
{
    [RequireComponent(typeof(Station))]
    public class PassengerLineView : MonoBehaviour
    {
        [Header("Modeller (Assets/_Project/Art/People)")]
        [SerializeField] private GameObject[] personPrefabs; // Normal yolcular: bey ve hanım
        [SerializeField] private GameObject vipPrefab;       // Altın silindir şapkalı VIP

        [Header("Ceket Renkleri (Kırmızı, Mavi, Sarı sırasıyla)")]
        [SerializeField] private Material[] colorMaterials;

        [Header("Sıranın Yeri (istasyona göre)")]
        [SerializeField] private Vector3 firstPosition = new Vector3(-1.8f, 0.05f, 1.7f);
        [SerializeField] private float gap = 1f;
        [SerializeField] private float personScale = 1.5f; // Kamera uzakta: yolcular biraz iri olursa daha iyi görünür

        private const string CoatMaterialName = "Coat"; // Modellerde renk değiştirecek malzemenin adı

        private Station _station;
        private GameObject[,] _people; // [sıradaki yer, model numarası]. Son model numarası VIP'dir.
        private Transform[] _places;   // Sıradaki her yerin konumu

        private void Awake()
        {
            _station = GetComponent<Station>();

            // Her yer için bütün modeller bir kez üretilir, sonra sadece doğru olan açılır.
            // Her yolcu için Instantiate / Destroy yapmak gereksiz çöp (GC) oluştururdu.
            int modelCount = personPrefabs.Length + 1;
            _people = new GameObject[_station.MaxCapacity, modelCount];
            _places = new Transform[_station.MaxCapacity];

            for (int i = 0; i < _station.MaxCapacity; i++)
            {
                _places[i] = CreatePlace(i);
                for (int model = 0; model < modelCount; model++)
                {
                    GameObject prefab = model < personPrefabs.Length ? personPrefabs[model] : vipPrefab;
                    _people[i, model] = Instantiate(prefab, _places[i]);
                }
            }
            Refresh();
        }

        // Abonelik kuralı: OnEnable'da başla, OnDisable'da bitir.
        private void OnEnable() => _station.QueueChanged += Refresh;
        private void OnDisable() => _station.QueueChanged -= Refresh;

        // Bekleyenler canlı dursun diye hafifçe yaylanırlar. "i" herkesin farklı anda yaylanmasını sağlar.
        private void Update()
        {
            for (int i = 0; i < _places.Length; i++)
            {
                float stretch = 1f + 0.03f * Mathf.Sin(Time.time * 4f + i * 1.7f);
                _places[i].localScale = new Vector3(1f, stretch, 1f) * personScale;
            }
        }

        // Sıra değişince doğru modelleri açar ve ceketlerini boyar. Sadece gerektiğinde çalışır.
        private void Refresh()
        {
            int vipModel = personPrefabs.Length;

            for (int i = 0; i < _places.Length; i++)
            {
                bool occupied = i < _station.CurrentCount;
                PassengerData passenger = occupied ? _station.GetPassengerAt(i) : default;
                int visibleModel = passenger.IsVIP ? vipModel : passenger.Look % personPrefabs.Length;

                for (int model = 0; model <= vipModel; model++)
                {
                    bool visible = occupied && model == visibleModel;
                    _people[i, model].SetActive(visible);
                    if (visible) PaintCoat(_people[i, model], colorMaterials[(int)passenger.TargetColor]);
                }
            }
        }

        // Modelin birkaç malzemesi var (ten, ayakkabı, şapka...). Sadece ceketinkini değiştirir.
        private void PaintCoat(GameObject person, Material color)
        {
            Renderer body = person.GetComponentInChildren<Renderer>();
            Material[] materials = body.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                // İlk boyamada adı "Coat"tur, sonraki boyamalarda bizim renklerimizden biridir.
                if (materials[i].name.StartsWith(CoatMaterialName) || System.Array.IndexOf(colorMaterials, materials[i]) >= 0)
                    materials[i] = color;
            }
            body.sharedMaterials = materials;
        }

        // Sıradaki bir yer: istasyonun yanında, yüzü raya ve kameraya dönük.
        private Transform CreatePlace(int index)
        {
            Transform place = new GameObject("Yolcu_" + index).transform;
            place.SetParent(transform, false);
            place.localPosition = firstPosition + Vector3.right * (gap * index);
            place.localRotation = Quaternion.LookRotation(Vector3.back);
            return place;
        }
    }
}
