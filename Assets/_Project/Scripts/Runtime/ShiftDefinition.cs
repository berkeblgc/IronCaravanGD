// Bir vardiyanın (bölümün) zorluk ayarları. ScriptableObject olduğu için sayılar kodda değil,
// Assets/_Project/Data klasöründeki dosyalarda durur ve Inspector'dan değiştirilir ("Data lives in assets").
// Yeni vardiya eklemek için: sağ tık > Create > Canyon Express > Shift, sonra GameManager'daki listeye sürükle.

using UnityEngine;

namespace Game.Runtime
{
    [CreateAssetMenu(menuName = "Canyon Express/Shift")]
    public sealed class ShiftDefinition : ScriptableObject
    {
        [SerializeField] private string displayName = "Vardiya";

        [Header("Hedef")]
        [SerializeField, Min(1)] private int targetDeliveries = 15;
        [SerializeField, Min(10f)] private float durationSeconds = 120f;

        [Header("Yolcu Akışı (saniyede değil, kaç saniyede bir)")]
        [SerializeField, Min(0.5f)] private float spawnIntervalStart = 5f; // Vardiya başındaki aralık
        [SerializeField, Min(0.5f)] private float spawnIntervalEnd = 4f;   // Vardiya sonundaki aralık

        [Header("VIP")]
        [SerializeField, Range(0f, 1f)] private float vipChance = 0.15f;
        [SerializeField, Min(5f)] private float vipTimeLimit = 30f;

        // Dışarıya sadece okuma izni: oyun çalışırken asset'in değeri yanlışlıkla değişmesin.
        // (Play modunda ScriptableObject'e yazılan değer kalıcı olur!)
        public string DisplayName => displayName;
        public int TargetDeliveries => targetDeliveries;
        public float DurationSeconds => durationSeconds;
        public float VipChance => vipChance;
        public float VipTimeLimit => vipTimeLimit;

        // progress: 0 = vardiya başı, 1 = vardiya sonu. Yolcular giderek sıklaşır.
        public float GetSpawnInterval(float progress)
        {
            return Mathf.Lerp(spawnIntervalStart, spawnIntervalEnd, progress);
        }
    }
}
