// Telgraf: oyun mesajlarını sıraya (RingQueue) alır ve ekranda teker teker gösterir.
// Neden kuyruk? Aynı anda üç mesaj gelirse üst üste binmesin, geliş sırasıyla görünsün.

using UnityEngine;
using Game.Collections;

namespace Game.Runtime
{
    public class TelegraphFeed : MonoBehaviour
    {
        [SerializeField] private float secondsPerMessage = 2.2f;
        [SerializeField] private float secondsWhenBusy = 0.9f; // Sırada mesaj varsa daha hızlı geç

        private readonly RingQueue<string> _messages = new RingQueue<string>(8);
        private float _shownFor;

        // HUD'un çizeceği mesaj. Gösterilecek bir şey yoksa null.
        public string Current { get; private set; }

        private void OnEnable() => GameEvents.TelegraphSent += _messages.Enqueue;
        private void OnDisable() => GameEvents.TelegraphSent -= _messages.Enqueue;

        private void Update()
        {
            if (Current != null)
            {
                _shownFor += Time.deltaTime;
                float limit = _messages.Count > 0 ? secondsWhenBusy : secondsPerMessage;
                if (_shownFor < limit) return; // Mevcut mesajın süresi dolmadı

                Current = null;
            }

            if (_messages.Count > 0)
            {
                Current = _messages.Dequeue();
                _shownFor = 0f;
            }
        }
    }
}
