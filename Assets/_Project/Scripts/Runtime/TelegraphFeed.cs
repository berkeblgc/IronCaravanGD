// Telgraf: oyun mesajlarını bekletir ve ekranda teker teker gösterir.
// Neden MinHeap? Üç mesaj birden gelirse en acil olan ("istasyon taşıyor") önce görünsün.
// Aciliyeti aynı olan mesajlar geliş sırasıyla görünür.

using UnityEngine;
using Game.Collections;

namespace Game.Runtime
{
    public class TelegraphFeed : MonoBehaviour
    {
        [SerializeField] private float secondsPerMessage = 2.2f;
        [SerializeField] private float secondsWhenBusy = 0.9f; // Sırada mesaj varsa daha hızlı geç

        private readonly MinHeap<string> _messages = new MinHeap<string>(8);
        private float _shownFor;

        // HUD'un çizeceği mesaj. Gösterilecek bir şey yoksa null.
        public string Current { get; private set; }

        private void OnEnable() => GameEvents.TelegraphSent += AddMessage;
        private void OnDisable() => GameEvents.TelegraphSent -= AddMessage;

        private void AddMessage(string message, TelegraphPriority priority)
        {
            _messages.Push(message, (int)priority); // Urgent = 0, yani en önce o çıkar
        }

        private void Update()
        {
            if (Current != null)
            {
                _shownFor += Time.deltaTime;
                float limit = _messages.Count > 0 ? secondsWhenBusy : secondsPerMessage;
                if (_shownFor < limit) return; // Mevcut mesajın süresi dolmadı

                Current = null;
            }

            if (_messages.TryPop(out string next))
            {
                Current = next;
                _shownFor = 0f;
            }
        }
    }
}
