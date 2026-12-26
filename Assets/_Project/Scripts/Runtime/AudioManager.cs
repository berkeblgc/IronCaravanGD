// Ses: GameEvents'ten gelen istekleri çalar. Sesler Assets/_Project/Audio klasöründe.
// Bir sesi değiştirmek için Inspector'da başka bir AudioClip sürüklemek yeterli.

using UnityEngine;

namespace Game.Runtime
{
    public class AudioManager : MonoBehaviour
    {
        [Header("Efektler (SoundType sırasıyla)")]
        [SerializeField] private AudioClip[] clips;

        [Header("Ray Tıkırtısı (döngü)")]
        [SerializeField] private AudioClip trackLoop;
        [SerializeField, Range(0f, 1f)] private float effectVolume = 0.7f;
        [SerializeField, Range(0f, 1f)] private float loopVolume = 0.25f;

        private AudioSource _effects;
        private AudioSource _interface;
        private AudioSource _loop;

        private void Awake()
        {
            // Üç ayrı kaynak: oyun efektleri, arayüz sesleri ve sürekli çalan ray sesi.
            // Arayüz ayrı, çünkü teslimat sesinin inceliği (pitch) aynı anda çalan tabela sesini bozmasın.
            _effects = gameObject.AddComponent<AudioSource>();
            _effects.playOnAwake = false;

            _interface = gameObject.AddComponent<AudioSource>();
            _interface.playOnAwake = false;

            _loop = gameObject.AddComponent<AudioSource>();
            _loop.playOnAwake = false;
            _loop.clip = trackLoop;
            _loop.loop = true;
            _loop.volume = loopVolume;
        }

        private void OnEnable() => GameEvents.SoundRequested += Play;
        private void OnDisable() => GameEvents.SoundRequested -= Play;

        private void Update()
        {
            // M: sesi aç / kapat
            if (Input.GetKeyDown(KeyCode.M))
                AudioListener.volume = AudioListener.volume > 0f ? 0f : 1f;

            // Ray sesi sadece tren hareket ederken duyulsun.
            if (GameManager.IsPlaying && !_loop.isPlaying) _loop.Play();
            else if (!GameManager.IsPlaying && _loop.isPlaying) _loop.Pause();
        }

        private void Play(SoundType sound, float pitch)
        {
            int index = (int)sound;
            if (index >= clips.Length || clips[index] == null) return; // Ses atanmamışsa sessizce geç

            if (sound == SoundType.Flap || sound == SoundType.Stamp)
            {
                _interface.PlayOneShot(clips[index], effectVolume * 0.6f);
                return;
            }

            _effects.pitch = pitch;
            _effects.PlayOneShot(clips[index], effectVolume);
        }
    }
}
