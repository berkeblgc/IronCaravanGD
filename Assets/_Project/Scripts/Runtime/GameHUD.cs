// HUD: ekrandaki tüm yazılar, göstergeler ve menüler (OnGUI ile çizilir).
// Oyunun kurallarını değiştirmez, sadece diğer scriptlerdeki bilgiyi okuyup gösterir.
//
// Tasarım fikri: 1880'lerin tren garı. Bilgiler yaprak çeviren gar tabelasında,
// yolcular kağıt bilet olarak, istasyon isimleri emaye levhalarda görünür.

using UnityEngine;
using Game.Collections;

namespace Game.Runtime
{
    public class GameHUD : MonoBehaviour
    {
        // ---------- RENKLER ----------
        // Hepsi burada: oyunun havasını değiştirmek için tek yer.
        private static readonly Color IronGreen = new Color(0.07f, 0.2f, 0.17f);     // Tabelanın döküm gövdesi
        private static readonly Color Brass = new Color(0.86f, 0.66f, 0.34f);        // Pirinç çerçeve ve etiketler
        private static readonly Color FlapDark = new Color(0.15f, 0.15f, 0.14f);     // Dönen yaprak
        private static readonly Color Bone = new Color(0.96f, 0.92f, 0.81f);         // Yaprak üstündeki yazı
        private static readonly Color Paper = new Color(0.94f, 0.88f, 0.74f);        // Bilet ve telgraf kağıdı
        private static readonly Color Ink = new Color(0.13f, 0.12f, 0.11f);          // Kağıt üstündeki yazı
        private static readonly Color SignalGreen = new Color(0.12f, 0.45f, 0.29f);
        private static readonly Color SignalRed = new Color(0.72f, 0.16f, 0.11f);
        private static readonly Color Gold = new Color(1f, 0.79f, 0.22f);            // Sadece VIP için

        [SerializeField] private TrainCargo trainCargo;
        [SerializeField] private LocomotiveController locomotive;

        [Header("Görünüm (Assets/_Project/Art/UI)")]
        [SerializeField] private Font font;
        [SerializeField] private Texture2D panelTexture;   // Yuvarlak köşeli dolu kutu
        [SerializeField] private Texture2D outlineTexture; // Aynı kutunun sadece çerçevesi
        [SerializeField] private Texture2D flapTexture;    // Ortasında menteşe olan yaprak
        [SerializeField] private Texture2D ticketTexture;  // İki ucu tırtıklı bilet
        [SerializeField] private Texture2D keyTexture;     // Klavye tuşu
        [SerializeField] private Texture2D arrowTexture;   // Yukarı bakan ok
        [SerializeField] private Texture2D chevronTexture; // Önerilen yolun ray işareti (beyaz, rengi kodda verilir)
        [SerializeField] private Texture2D starTexture;    // VIP yıldızı
        [SerializeField] private Texture2D locoTexture;    // Lokomotif silueti
        [SerializeField] private Texture2D stampTexture;   // Mühür çerçevesi

        private Station[] _stations;
        private TrainManager _train;
        private TelegraphFeed _telegraph;
        private RouteAdvisor _advisor;
        private Camera _mainCam;

        // Arayüzün büyütme oranı. Küçük pencerede ve 4K ekranda da okunabilsin diye var.
        private float _scale = 1f;
        private float _width;  // Ölçeklenmiş ekran genişliği
        private float _height; // Ölçeklenmiş ekran yüksekliği
        private Matrix4x4 _baseMatrix; // Döndürme ve esnetmeden sonra dönülecek normal çizim ayarı

        // Yazılar her karede yeniden üretilmesin (çöp oluşur), saniyede 10 kez yenilenip saklansın.
        private const float TextRefreshInterval = 0.1f;
        private float _nextTextRefresh;
        private string _shiftText, _streakText, _loadText, _spareText, _rewindText;
        private string[] _stationCountTexts;
        private string[] _rankingTexts; // Bitişte istasyon sıralaması. Bitene kadar boş (null).

        // Tabeladaki dönen rakamlar.
        private readonly FlapText _timeFlaps = new FlapText(5);
        private readonly FlapText _deliveryFlaps = new FlapText(5);
        private readonly FlapText _scoreFlaps = new FlapText(6);
        private readonly FlapText _titleFlaps = new FlapText(14); // En uzun başlık: "CANYON EXPRESS" (14 karakter)

        // Kısa animasyonların başlangıç anları.
        private int _lastScore;
        private string _gainText;
        private float _gainStart = -10f;
        private string _lastTelegraph;
        private float _telegraphStart;
        private float _stampStart = -1f;
        private bool _stampSounded; // Mühür sesi sadece bir kez çalsın

        // Tek harfli yazılar her karede yeniden üretilmesin diye saklanır (çöp oluşmaz).
        private static readonly string[] LetterTexts = new string[400];
        private static readonly string[] NumberTexts = new string[100];

        private GUIStyle _labelStyle;   // Ortalanmış normal yazı
        private GUIStyle _leftStyle;    // Sola dayalı, gerekirse alt satıra geçen yazı
        private GUIStyle _panelStyle;
        private GUIStyle _outlineStyle;
        private GUIStyle _ticketStyle;
        private GUIStyle _keyStyle;
        private bool _stylesReady;

        // Start'ta arama yapılır, çünkü bu noktada sahnedeki tüm nesneler hazırdır.
        // Find pahalı bir işlemdir: bir kez yapılıp sonucu saklanır.
        private void Start()
        {
            _mainCam = Camera.main;

            if (trainCargo == null)
                trainCargo = FindFirstObjectByType<TrainCargo>();

            if (locomotive == null)
                locomotive = FindFirstObjectByType<LocomotiveController>();

            _stations = FindObjectsByType<Station>(FindObjectsSortMode.None);
            _stationCountTexts = new string[_stations.Length];
            _train = FindFirstObjectByType<TrainManager>();
            _telegraph = FindFirstObjectByType<TelegraphFeed>();
            _advisor = FindFirstObjectByType<RouteAdvisor>();
        }

        // Yazı ve kutu stilleri. İlk çizimde bir kez kurulur.
        private void InitStyles()
        {
            if (_stylesReady) return;

            _labelStyle = new GUIStyle { font = font, alignment = TextAnchor.MiddleCenter };
            _labelStyle.normal.textColor = Color.white; // Asıl renk çizerken GUI.color ile verilir

            _leftStyle = new GUIStyle { font = font, alignment = TextAnchor.UpperLeft, wordWrap = true };
            _leftStyle.normal.textColor = Color.white;

            // border: köşeler esnemesin, sadece orta kısım uzasın (9 parçalı kutu).
            _panelStyle = new GUIStyle { border = new RectOffset(14, 14, 14, 14) };
            _panelStyle.normal.background = panelTexture;
            _outlineStyle = new GUIStyle { border = new RectOffset(14, 14, 14, 14) };
            _outlineStyle.normal.background = outlineTexture;
            _ticketStyle = new GUIStyle { border = new RectOffset(16, 16, 0, 0) };
            _ticketStyle.normal.background = ticketTexture;

            _keyStyle = new GUIStyle { border = new RectOffset(8, 8, 8, 10) };
            _keyStyle.normal.background = keyTexture;

            _stylesReady = true;
        }

        // Unity bu metodu karede birkaç kez çağırır. Çizim sırası önemli: sonra çizilen üstte kalır.
        private void OnGUI()
        {
            GameManager game = GameManager.Instance;
            if (game == null) return;

            InitStyles();
            UpdateScale();
            RefreshTexts(game);

            if (game.State == GameState.Menu)
            {
                DrawMenu(game);
                return; // Menüde oyun göstergelerine gerek yok
            }

            DrawSuggestedPath(); // Levhalardan önce: işaretler yazıların üstüne binmesin
            DrawStationBadges();
            DrawNextRouteMarker();
            DrawLocomotiveDirection();
            DrawTelegraph(); // Tabeladan önce: kağıt, tabelanın altından çıkıyormuş gibi görünür
            DrawTopBar();
            DrawTrainCargoSlots();
            DrawControlHints();

            if (game.State == GameState.Paused) DrawPauseScreen(game);
            else if (game.State != GameState.Playing) DrawEndScreen(game);
        }

        private void UpdateScale()
        {
            // Küçük pencerede sığacak kadar küçült, 1080p'den büyük ekranda büyüt, arada 1'de bırak.
            float fit = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            _scale = fit < 1f ? fit : Mathf.Max(1f, Screen.height / 1080f);
            _width = Screen.width / _scale;
            _height = Screen.height / _scale;
            _baseMatrix = Matrix4x4.Scale(new Vector3(_scale, _scale, 1f));
            GUI.matrix = _baseMatrix;
        }

        // Ekrana yazılacak metinleri belli aralıklarla hazırlar.
        private void RefreshTexts(GameManager game)
        {
            // unscaledTime: oyun duraklasa da (timeScale = 0) yazılar yenilenebilsin.
            float now = Time.unscaledTime;
            if (now < _nextTextRefresh) return;
            _nextTextRefresh = now + TextRefreshInterval;

            int mins = Mathf.FloorToInt(game.TimeRemaining / 60f);
            int secs = Mathf.FloorToInt(game.TimeRemaining % 60f);
            _timeFlaps.Set($"{mins:00}:{secs:00}", now);

            // Teslimat değişince tabela "tak tak" sesiyle döner. Süre her saniye döndüğü için sessizdir.
            bool deliveryFlipped = _deliveryFlaps.Set($"{trainCargo.TotalDelivered:00}/{game.TargetDeliveries:00}", now);
            _scoreFlaps.Set(trainCargo.Score.ToString(), now);
            if (deliveryFlipped && trainCargo.TotalDelivered > 0) GameEvents.PlaySound(SoundType.Flap);

            // Puan arttıysa ne kadar kazanıldığını kısa süre göster.
            if (trainCargo.Score > _lastScore)
            {
                _gainText = $"+{trainCargo.Score - _lastScore}";
                _gainStart = now;
            }
            _lastScore = trainCargo.Score;

            _shiftText = game.Shift.DisplayName;
            _streakText = trainCargo.StreakMultiplier > 1 ? $"Seri x{trainCargo.StreakMultiplier}" : null;
            _loadText = $"Yük {trainCargo.PassengerCount}/{trainCargo.CurrentCapacity}";
            _spareText = _train.SpareWagons > 0 ? $"Depoda {_train.SpareWagons}" : "Depo boş";
            _rewindText = $"Geri sar (-{game.RewindScoreCost})";

            for (int i = 0; i < _stations.Length; i++)
            {
                _stationCountTexts[i] = $"{_stations[i].CurrentCount}/{_stations[i].MaxCapacity}";
            }
        }

        // 3D dünyadaki bir noktayı ekran konumuna çevirir. Kameranın arkasındaysa false döner.
        private bool TryWorldToGui(Vector3 worldPos, out Vector2 guiPos)
        {
            Vector3 screenPos = _mainCam.WorldToScreenPoint(worldPos);
            // Unity ekranında y aşağıdan, GUI'de yukarıdan başlar. Bu yüzden y ters çevrilir.
            guiPos = new Vector2(screenPos.x / _scale, (Screen.height - screenPos.y) / _scale);
            return screenPos.z > 0f;
        }

        // ---------- OYUN İÇİ GÖSTERGELER ----------

        // Üstteki gar tabelası: süre, teslimat ve skor.
        private void DrawTopBar()
        {
            const float w = 640f;
            float x = Mathf.Round((_width - w) * 0.5f);

            // Tabelayı tavana bağlayan iki demir çubuk
            DrawSolidRect(new Rect(x + 60f, 0f, 6f, 12f), Ink);
            DrawSolidRect(new Rect(x + w - 66f, 0f, 6f, 12f), Ink);
            DrawBoard(new Rect(x, 8f, w, 88f));

            // Son 15 saniyede süre kırmızı yaprakta görünür: acele etme zamanı.
            bool hurry = GameManager.Instance.TimeRemaining <= 15f;
            DrawText(new Rect(x + 24f, 12f, 132f, 26f), _shiftText, 20, Brass);
            DrawFlaps(_timeFlaps, x + 24f, 38f, 28f, 46f, hurry ? SignalRed : FlapDark);

            DrawText(new Rect(x + 212f, 12f, 160f, 26f), "Teslimat", 20, Brass);
            DrawFlaps(_deliveryFlaps, x + 222f, 38f, 28f, 46f, FlapDark);

            DrawText(new Rect(x + 424f, 12f, 192f, 26f), "Skor", 20, Brass);
            DrawFlaps(_scoreFlaps, x + 424f, 38f, 30f, 46f, FlapDark);

            DrawScoreFeedback(x + w);
        }

        // Tabelanın sağında kazanılan puan ve seri çarpanı.
        private void DrawScoreFeedback(float left)
        {
            if (_streakText != null)
            {
                Rect ticket = new Rect(left + 10f, 14f, 104f, 34f);
                DrawSliced(ticket, _ticketStyle, Paper);
                DrawText(ticket, _streakText, 22, Ink);
            }

            // Kazanılan puan 1 saniye boyunca yukarı süzülüp kaybolur.
            float t = (Time.unscaledTime - _gainStart) / 1f;
            if (t < 0f || t > 1f) return;
            Color color = Bone;
            color.a = 1f - t * t;
            Rect rect = new Rect(left + 10f, 62f - 12f * t, 104f, 32f);
            DrawText(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), _gainText, 30, new Color(0f, 0f, 0f, color.a * 0.7f));
            DrawText(rect, _gainText, 30, color);
        }

        // Trenin küçük bir resmi: lokomotif, arkasında vagonlar. Her vagonda koltuk kadar bilet yeri var.
        // Böylece "kapasite 6" yazısını okumadan, kaç boş yer olduğu bir bakışta görülür.
        private void DrawTrainCargoSlots()
        {
            if (trainCargo == null || _train == null || _train.WagonCount <= 0) return;

            int wagons = _train.WagonCount;
            int seatsPerWagon = trainCargo.CurrentCapacity / wagons;
            const float seatW = 46f, wagonGap = 8f, locoW = 104f, depotW = 118f;
            float wagonW = seatsPerWagon * seatW + 10f;
            float totalW = locoW + wagons * (wagonW + wagonGap) + depotW;

            float x = Mathf.Round((_width - totalW) * 0.5f);
            float y = _height - 98f;

            DrawSliced(new Rect(x - 14f, y - 6f, totalW + 28f, 62f), _panelStyle, WithAlpha(IronGreen, 0.94f));
            DrawTexture(new Rect(x, y - 1f, 96f, 48f), locoTexture, Brass);

            float wagonX = x + locoW;
            for (int i = 0; i < wagons; i++)
            {
                DrawSliced(new Rect(wagonX, y + 2f, wagonW, 40f), _panelStyle, FlapDark);
                DrawSolidRect(new Rect(wagonX - wagonGap, y + 34f, wagonGap, 4f), Brass); // Vagonlar arası bağlantı
                DrawSolidRect(new Rect(wagonX + 12f, y + 42f, 12f, 6f), Brass);           // Tekerlekler
                DrawSolidRect(new Rect(wagonX + wagonW - 24f, y + 42f, 12f, 6f), Brass);

                for (int seat = 0; seat < seatsPerWagon; seat++)
                {
                    Rect rect = new Rect(wagonX + 7f + seat * seatW, y + 7f, seatW - 4f, 30f);
                    int index = i * seatsPerWagon + seat;

                    if (index < trainCargo.PassengerCount) DrawTicket(rect, trainCargo.GetPassengerAt(index), true);
                    else DrawTexture(rect, ticketTexture, new Color(1f, 1f, 1f, 0.1f)); // Boş koltuk
                }
                wagonX += wagonW + wagonGap;
            }

            // Yedek vagon varsa hangi tuşla takılacağı burada hatırlatılır.
            Rect depot = new Rect(wagonX, y + 2f, depotW - 8f, 40f);
            DrawSliced(depot, _outlineStyle, _train.SpareWagons > 0 ? Brass : new Color(1f, 1f, 1f, 0.35f));
            DrawText(depot, _spareText, 20, _train.SpareWagons > 0 ? Bone : new Color(1f, 1f, 1f, 0.6f));
        }

        // Tek bir yolcu bileti. Renk ve harf gideceği istasyonu, altın çerçeve ve yıldız VIP'yi anlatır.
        private void DrawTicket(Rect rect, PassengerData passenger, bool showSeconds)
        {
            if (passenger.IsVIP)
            {
                DrawSliced(new Rect(rect.x - 3f, rect.y - 3f, rect.width + 6f, rect.height + 6f), _panelStyle, Gold);
            }

            DrawTexture(rect, ticketTexture, GetStationUnityColor(passenger.TargetColor));
            Color textColor = GetTextColorOn(passenger.TargetColor);

            if (passenger.IsVIP && showSeconds)
            {
                // Trendeki VIP'nin kalan saniyesi
                DrawTexture(new Rect(rect.x + 5f, rect.y + 8f, 14f, 14f), starTexture, textColor);
                DrawText(new Rect(rect.x + 15f, rect.y, rect.width - 15f, rect.height), GetNumberText(Mathf.CeilToInt(passenger.TimeRemaining)), 22, textColor);
            }
            else
            {
                DrawText(rect, GetColorShortLabel(passenger.TargetColor), 22, textColor);
            }
        }

        // Trenin üstünde seçilen yönü veya geri sarmayı yazar.
        private void DrawLocomotiveDirection()
        {
            if (_mainCam == null || locomotive == null) return;
            if (!locomotive.IsRewinding && locomotive.PreferredDirection == 0) return;

            Vector3 worldPos = locomotive.transform.position + Vector3.up * 2.5f;
            if (!TryWorldToGui(worldPos, out Vector2 guiPos)) return;

            bool rewinding = locomotive.IsRewinding;
            bool left = rewinding || locomotive.PreferredDirection == -1; // Geri sarma oku da sola bakar
            string text = rewinding ? "Geri sarılıyor" : left ? "Sol makas" : "Sağ makas";

            float w = rewinding ? 168f : 136f;
            Rect rect = new Rect(Mathf.Round(guiPos.x - w * 0.5f), Mathf.Round(guiPos.y - 40f), w, 34f);
            DrawSliced(rect, _panelStyle, rewinding ? SignalRed : SignalGreen);
            DrawSliced(rect, _outlineStyle, Bone);

            // Ok, yönüne göre yazının solunda veya sağında durur.
            Vector2 arrowCenter = new Vector2(left ? rect.x + 20f : rect.x + w - 20f, rect.y + 17f);
            DrawRotated(arrowCenter, 22f, arrowTexture, Color.white, left ? -90f : 90f);
            DrawText(new Rect(rect.x + (left ? 28f : 4f), rect.y, w - 32f, rect.height), text, 22, Bone);
        }

        // Yaklaşan makasta trenin gireceği yolu yeşil bir okla işaretler. Ok, rayın yönüne döner.
        // Oyuncu yanlış yola girmeden önce A / D ile düzeltebilsin diye var.
        private void DrawNextRouteMarker()
        {
            if (_mainCam == null || locomotive == null) return;
            if (!locomotive.TryGetNextRoute(out Transform junction, out Transform route)) return;

            Vector3 direction = (route.position - junction.position).normalized;
            if (!TryWorldToGui(junction.position + direction * 2.6f, out Vector2 center)) return;
            if (!TryWorldToGui(junction.position + direction * 3.6f, out Vector2 ahead)) return;

            // Ekrandaki iki noktadan okun açısını bul (0 = yukarı, saat yönünde artar).
            float angle = Mathf.Atan2(ahead.x - center.x, center.y - ahead.y) * Mathf.Rad2Deg;
            float pulse = 46f + 5f * Mathf.Sin(Time.unscaledTime * 6f); // Dikkat çekecek kadar hafif nefes alma
            DrawRotated(center, pulse, arrowTexture, Color.white, angle);
        }

        // Önerilen istasyona giden en kısa yol: rayın üstünde, istasyona doğru akan pirinç işaretler.
        // Yeşil ok "tren nereye gidecek", pirinç işaretler "nereye gitmesi iyi olur" demektir.
        private void DrawSuggestedPath()
        {
            if (_mainCam == null || _advisor == null) return;

            // Yeşil ok zaten önerilen yolu gösteriyorsa altında kalan işaretleri çizme, üst üste binmesinler.
            bool followsPath = _advisor.Path.Count > 1
                && locomotive.TryGetNextRoute(out _, out Transform route) && route == _advisor.Path[1];

            int number = 0; // Yolun başından kaçıncı işaret? Işık dalgası buna göre sırayla geçer.
            for (int i = 0; i < _advisor.Path.Count - 1; i++)
            {
                Vector3 from = _advisor.Path[i].position;
                Vector3 to = _advisor.Path[i + 1].position;
                float length = Vector3.Distance(from, to);
                int marks = Mathf.RoundToInt(length / 1.5f); // Uzun rayda daha çok işaret

                for (int k = 0; k < marks; k++, number++)
                {
                    float t = (k + 0.5f) / marks;
                    if (i == 0 && followsPath && t * length < 4.6f) continue;
                    if (!TryWorldToGui(Vector3.Lerp(from, to, t), out Vector2 center)) continue;
                    if (!TryWorldToGui(Vector3.Lerp(from, to, t + 0.05f), out Vector2 ahead)) continue;

                    // 0 = sönük, 1 = parlak. Dalga her 5 işarette bir tekrarlanır ve hedefe doğru yürür.
                    float wave = Mathf.Repeat(Time.unscaledTime * 1.4f - number * 0.2f, 1f);
                    float glow = 1f - Mathf.Min(1f, wave * 2f);

                    float angle = Mathf.Atan2(ahead.x - center.x, center.y - ahead.y) * Mathf.Rad2Deg;
                    Color color = new Color(
                        Mathf.Lerp(Brass.r, 1f, glow), Mathf.Lerp(Brass.g, 0.93f, glow), Mathf.Lerp(Brass.b, 0.66f, glow),
                        Mathf.Lerp(0.8f, 1f, glow));
                    DrawRotated(center, 25f + 6f * glow, chevronTexture, color, angle);
                }
            }
        }

        // Önerilen istasyonun levhasına iki çubukla asılı küçük gar tabelası.
        private void DrawSuggestedSign(float centerX, float bottomY)
        {
            const float w = 132f, h = 34f;
            Rect sign = new Rect(Mathf.Round(centerX - w * 0.5f), bottomY - h - 8f, w, h);

            DrawSolidRect(new Rect(sign.x + 20f, sign.y + h - 4f, 4f, 14f), Ink);
            DrawSolidRect(new Rect(sign.x + w - 24f, sign.y + h - 4f, 4f, 14f), Ink);
            DrawSliced(new Rect(sign.x - 2f, sign.y - 2f, w + 4f, h + 4f), _panelStyle, Ink);
            DrawSliced(sign, _panelStyle, IronGreen);
            DrawSliced(new Rect(sign.x + 2f, sign.y + 2f, w - 4f, h - 4f), _outlineStyle, Brass);

            // Aşağıdaki levhayı gösteren, hafifçe inip çıkan işaret
            float bob = 1.5f * Mathf.Sin(Time.unscaledTime * 5f);
            DrawRotated(new Vector2(sign.x + 23f, sign.y + h * 0.5f + bob), 20f, chevronTexture, Brass, 180f);
            DrawText(new Rect(sign.x + 34f, sign.y, w - 42f, h), "Önerilen", 22, Bone);
        }

        // İstasyonların emaye levhaları: isim, bekleyen yolcular ve taşma çubuğu.
        private void DrawStationBadges()
        {
            if (_mainCam == null || _stations == null) return;

            for (int i = 0; i < _stations.Length; i++)
            {
                Station st = _stations[i];
                if (st == null) continue;

                Vector3 worldPos = st.transform.position + st.HudOffset;
                if (!TryWorldToGui(worldPos, out Vector2 guiPos)) continue;

                float w = 190f;
                float h = 78f;

                float x = Mathf.Round(Mathf.Clamp(guiPos.x - w * 0.5f, 8f, _width - w - 8f));
                float y = Mathf.Round(Mathf.Clamp(guiPos.y - h * 0.5f, 104f, _height - 120f - h));

                // İstasyon doluysa levha saniyede 2 kez kırmızıya döner. Daha hızlısı gözü rahatsız eder.
                bool overflowing = st.OverflowProgress > 0f;
                bool alarmOn = overflowing && Mathf.Repeat(Time.unscaledTime * 2f, 1f) < 0.5f;

                DrawSliced(new Rect(x - 3f, y - 3f, w + 6f, h + 6f), _panelStyle, alarmOn ? SignalRed : Ink);
                DrawSliced(new Rect(x, y, w, h), _panelStyle, alarmOn ? new Color(1f, 0.8f, 0.74f) : Paper);
                DrawSliced(new Rect(x, y, w, 34f), _panelStyle, GetStationUnityColor(st.Color));

                Color nameColor = GetTextColorOn(st.Color);
                DrawText(new Rect(x + 10f, y, w - 56f, 34f), st.StationName, 24, nameColor, TextAnchor.MiddleLeft);
                DrawText(new Rect(x + w - 50f, y, 42f, 34f), _stationCountTexts[i], 22, nameColor, TextAnchor.MiddleRight);

                DrawWaitingSlots(st, x + 9f, y + 41f);

                // En kısa yolun gittiği istasyon
                if (_advisor != null && _advisor.Target == st) DrawSuggestedSign(x + w * 0.5f, y - 3f);

                if (overflowing)
                {
                    DrawSolidRect(new Rect(x, y + h + 6f, w, 10f), Ink);
                    DrawSolidRect(new Rect(x + 2f, y + h + 8f, (w - 4f) * st.OverflowProgress, 6f), new Color(1f, 0.32f, 0.2f));
                }
            }
        }

        // Bekleyen yolcuları peron sırasıyla gösterir: en soldaki ilk binecek kişidir (FIFO).
        private void DrawWaitingSlots(Station st, float startX, float startY)
        {
            float slotW = 31f;
            float gap = 4f;

            for (int i = 0; i < st.MaxCapacity; i++)
            {
                Rect slot = new Rect(startX + i * (slotW + gap), startY, slotW, 29f);
                if (i < st.CurrentCount) DrawTicket(slot, st.GetPassengerAt(i), false);
                else DrawTexture(slot, ticketTexture, new Color(0f, 0f, 0f, 0.13f)); // Boş yer
            }
        }

        // Telgraf mesajı: tabelanın altından çıkan kağıt şerit.
        private void DrawTelegraph()
        {
            if (_telegraph == null || _telegraph.Current == null)
            {
                _lastTelegraph = null;
                return;
            }

            // Yeni mesaj gelince şerit baştan kayarak çıksın.
            if (_telegraph.Current != _lastTelegraph)
            {
                _lastTelegraph = _telegraph.Current;
                _telegraphStart = Time.unscaledTime;
            }

            float slide = EaseOut((Time.unscaledTime - _telegraphStart) / 0.18f);
            float w = 560f;
            Rect rect = new Rect(Mathf.Round((_width - w) * 0.5f), 62f + 34f * slide, w, 36f);
            DrawSolidRect(rect, Paper);

            // Telgraf kağıdının iki kenarındaki delikler
            for (float holeY = rect.y + 5f; holeY < rect.y + 32f; holeY += 10f)
            {
                DrawSolidRect(new Rect(rect.x + 7f, holeY, 6f, 6f), Ink);
                DrawSolidRect(new Rect(rect.x + w - 13f, holeY, 6f, 6f), Ink);
            }
            DrawText(rect, _telegraph.Current, 22, Ink);
        }

        // En alttaki tuş hatırlatması.
        private void DrawControlHints()
        {
            float h = 36f;
            float y = _height - h;
            DrawSolidRect(new Rect(0f, y, _width, h), WithAlpha(IronGreen, 0.94f));

            // Önce toplam genişliği bilmek gerekir ki satır ortalansın. Sayılar aşağıdaki parçaların toplamı.
            const float total = 1010f;
            float x = Mathf.Round((_width - total) * 0.5f);
            float keyY = y + 5f;

            DrawKey(x, keyY, 28f, "A");
            DrawKey(x + 32f, keyY, 28f, "D");
            DrawText(new Rect(x + 68f, y, 80f, h), "Makas", 20, Bone, TextAnchor.MiddleLeft);

            DrawKey(x + 148f, keyY, 28f, "Z");
            DrawText(new Rect(x + 184f, y, 130f, h), _rewindText, 20, Bone, TextAnchor.MiddleLeft);

            DrawKey(x + 326f, keyY, 64f, "Space");
            DrawText(new Rect(x + 398f, y, 90f, h), "Vagon tak", 20, Bone, TextAnchor.MiddleLeft);

            DrawKey(x + 498f, keyY, 92f, "Backspace");
            DrawText(new Rect(x + 598f, y, 90f, h), "Vagon sök", 20, Bone, TextAnchor.MiddleLeft);

            DrawKey(x + 702f, keyY, 42f, "Esc");
            DrawText(new Rect(x + 752f, y, 80f, h), "Duraklat", 20, Bone, TextAnchor.MiddleLeft);

            DrawKey(x + 846f, keyY, 28f, "M");
            DrawText(new Rect(x + 882f, y, 40f, h), "Ses", 20, Bone, TextAnchor.MiddleLeft);

            DrawText(new Rect(x + 932f, y, 78f, h), _loadText, 20, Brass, TextAnchor.MiddleRight);
        }

        // ---------- MENÜ EKRANLARI ----------

        // Karartılmış arka plan + başlığı dönen yapraklarla yazılmış tabela. Menü ve duraklatma kullanır.
        private Rect DrawPanel(float w, float h, string title)
        {
            DrawSolidRect(new Rect(0, 0, _width, _height), new Color(0.03f, 0.06f, 0.05f, 0.55f));

            Rect panel = new Rect(Mathf.Round((_width - w) * 0.5f), Mathf.Round((_height - h) * 0.5f), w, h);

            // Askı çubukları: menüde tavandan, duraklatmada skor tabelasının altından iner (rakamları kesmesin).
            float rodTop = GameManager.Instance.State == GameState.Menu ? 0f : 96f;
            DrawSolidRect(new Rect(panel.x + 90f, rodTop, 8f, panel.y - rodTop + 6f), Ink);
            DrawSolidRect(new Rect(panel.x + w - 98f, rodTop, 8f, panel.y - rodTop + 6f), Ink);
            DrawBoard(panel);

            // Başlık ilk çizildiğinde harfler soldan sağa sırayla açılır.
            if (_titleFlaps.Set(title, Time.unscaledTime, 0.05f)) GameEvents.PlaySound(SoundType.Flap);
            float cell = Mathf.Min(50f, (w - 60f) / _titleFlaps.Length);
            DrawFlaps(_titleFlaps, panel.x + (w - cell * _titleFlaps.Length) * 0.5f, panel.y + 24f, cell, cell * 1.4f, FlapDark);
            return panel;
        }

        // Bilet şeklinde düğme. Fare üstüne gelince hafifçe yukarı kalkar. Tıklandıysa true döner.
        private bool DrawButton(Rect rect, string text, string key, bool isPrimary)
        {
            bool hover = rect.Contains(Event.current.mousePosition);
            Rect ticket = hover ? new Rect(rect.x, rect.y - 3f, rect.width, rect.height) : rect;

            DrawSliced(new Rect(rect.x, rect.y + 4f, rect.width, rect.height), _ticketStyle, new Color(0f, 0f, 0f, 0.45f));
            DrawSliced(ticket, _ticketStyle, isPrimary ? Brass : hover ? Color.white : Paper);

            float textRight = 0f;
            if (key != null)
            {
                // Koparma çizgisinin sağında klavye kısayolu
                float stub = 78f;
                textRight = stub;
                for (float dashY = ticket.y + 6f; dashY < ticket.y + ticket.height - 6f; dashY += 8f)
                    DrawSolidRect(new Rect(ticket.x + ticket.width - stub, dashY, 2f, 4f), WithAlpha(Ink, 0.55f));
                DrawText(new Rect(ticket.x + ticket.width - stub, ticket.y, stub - 6f, ticket.height), key, 20, Ink);
            }
            DrawText(new Rect(ticket.x + 14f, ticket.y, ticket.width - textRight - 20f, ticket.height), text, isPrimary ? 30 : 24, Ink);

            // Görüntüyü biz çizdik, tıklamayı görünmez bir Unity düğmesi yakalar.
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        // Ana menü: kalkış tablosu. Vardiyalar, gardaki seferler gibi listelenir.
        private void DrawMenu(GameManager game)
        {
            Rect panel = DrawPanel(900f, 574f, "CANYON EXPRESS");
            float x = panel.x + 40f;
            float w = panel.width - 80f;

            DrawText(new Rect(x, panel.y + 104f, w, 32f),
                "Yolcuları kendi renklerindeki istasyona indir, istasyonlar taşmadan hedefe ulaş.", 24, Bone);

            // Sefer listesi
            float rowY = panel.y + 146f;
            DrawText(new Rect(x + 16f, rowY, 200f, 26f), "Sefer", 20, Brass, TextAnchor.MiddleLeft);
            DrawText(new Rect(x + 300f, rowY, 120f, 26f), "Yolcu", 20, Brass, TextAnchor.MiddleLeft);
            DrawText(new Rect(x + 450f, rowY, 120f, 26f), "Süre", 20, Brass, TextAnchor.MiddleLeft);
            DrawText(new Rect(x + 600f, rowY, 200f, 26f), "Durum", 20, Brass, TextAnchor.MiddleLeft);
            rowY += 28f;

            for (int i = 0; i < game.ShiftCount; i++)
            {
                ShiftDefinition shift = game.GetShift(i);
                bool isNext = i == game.ShiftNumber - 1;
                Color color = isNext ? Bone : WithAlpha(Bone, 0.62f);

                DrawSliced(new Rect(x, rowY, w, 40f), _panelStyle, FlapDark);
                DrawText(new Rect(x + 16f, rowY, 260f, 40f), shift.DisplayName, 26, color, TextAnchor.MiddleLeft);
                DrawText(new Rect(x + 300f, rowY, 120f, 40f), GetNumberText(shift.TargetDeliveries), 26, color, TextAnchor.MiddleLeft);
                DrawText(new Rect(x + 450f, rowY, 140f, 40f), GetDurationText(shift.DurationSeconds), 26, color, TextAnchor.MiddleLeft);
                DrawText(new Rect(x + 600f, rowY, 210f, 40f), isNext ? "Kalkışa hazır" : "Sırada", 26, isNext ? Gold : color, TextAnchor.MiddleLeft);
                rowY += 46f;
            }

            // Nasıl oynanır: dört kısa ipucu
            float helpY = rowY + 14f;
            DrawKey(x, helpY, 32f, "A");
            DrawKey(x + 36f, helpY, 32f, "D");
            DrawHelp(x, helpY, "Makası çevir. Çevirmezsen tren aynı halkada döner.");
            DrawKey(x + 208f, helpY, 32f, "Z");
            DrawHelp(x + 208f, helpY, "Yanlış yola girersen geri sar. Basılı tutarsan sürer.");
            DrawKey(x + 416f, helpY, 72f, "Space");
            DrawHelp(x + 416f, helpY, "Yedek vagonu tak: daha çok yolcu, daha yavaş tren.");
            DrawTicket(new Rect(x + 627f, helpY, 48f, 30f), VipSample, false);
            DrawHelp(x + 624f, helpY, "Altın çerçeveli VIP'yi süresinde indir, vagon kazan.");

            float buttonY = panel.y + panel.height - 84f;
            if (DrawButton(new Rect(panel.x + panel.width * 0.5f - 230f, buttonY, 300f, 58f), "Kalkış", "Enter", true)) game.StartShift();
            if (DrawButton(new Rect(panel.x + panel.width * 0.5f + 90f, buttonY + 5f, 140f, 48f), "Çıkış", null, false)) Application.Quit(); // Editörde çalışmaz, build'de çalışır
        }

        private static readonly PassengerData VipSample = new PassengerData(StationColor.Blue, true);

        private void DrawHelp(float x, float y, string text)
        {
            DrawText(new Rect(x, y + 38f, 192f, 78f), text, 20, Bone, TextAnchor.UpperLeft);
        }

        private void DrawPauseScreen(GameManager game)
        {
            Rect panel = DrawPanel(560f, 300f, "DURAKLATILDI "); // Sondaki boşluk: 12 harf, 14 yaprağın ortasında dursun
            float x = panel.x + 110f;
            if (DrawButton(new Rect(x, panel.y + 104f, 340f, 54f), "Devam et", "Esc", true)) game.TogglePause();
            if (DrawButton(new Rect(x, panel.y + 168f, 340f, 48f), "Baştan başla", "R", false)) game.RestartGame();
            if (DrawButton(new Rect(x, panel.y + 226f, 340f, 48f), "Ana menü", null, false)) game.GoToMenu();
        }

        // İstasyonları inen yolcu sayısına göre çoktan aza dizer. Bitişte bir kez çalışır.
        private void BuildRanking()
        {
            // Asıl _stations dizisinin sırası bozulmasın diye kopyasını sıralıyoruz.
            Station[] ranked = new Station[_stations.Length];
            int[] points = new int[_stations.Length];
            for (int i = 0; i < _stations.Length; i++)
            {
                ranked[i] = _stations[i];
                points[i] = _stations[i].DeliveredCount;
            }

            InsertionSort.SortDescending(ranked, points);

            _rankingTexts = new string[ranked.Length];
            for (int i = 0; i < ranked.Length; i++)
            {
                _rankingTexts[i] = $"{i + 1}. {ranked[i].StationName}: {points[i]}";
            }
        }

        // Bitiş ekranı: seferin büyük bileti. Sonuç, biletin üstüne mühür olarak basılır.
        private void DrawEndScreen(GameManager game)
        {
            bool isWin = game.State == GameState.Won;
            if (_rankingTexts == null) BuildRanking();
            DrawSolidRect(new Rect(0, 0, _width, _height), new Color(0.03f, 0.06f, 0.05f, 0.6f));

            float w = 660f, h = 350f;
            Rect ticket = new Rect(Mathf.Round((_width - w) * 0.5f), Mathf.Round(_height * 0.5f - 235f), w, h);
            DrawSliced(new Rect(ticket.x + 6f, ticket.y + 8f, w, h), _panelStyle, new Color(0f, 0f, 0f, 0.4f));
            DrawSliced(ticket, _panelStyle, Paper);

            // Biletin sol koçanı
            DrawSliced(new Rect(ticket.x, ticket.y, 136f, h), _panelStyle, IronGreen);
            DrawTexture(new Rect(ticket.x + 16f, ticket.y + 40f, 104f, 52f), locoTexture, Brass);
            DrawText(new Rect(ticket.x, ticket.y + 104f, 136f, 34f), _shiftText, 24, Bone);
            for (float dashY = ticket.y + 10f; dashY < ticket.y + h - 10f; dashY += 14f)
                DrawSolidRect(new Rect(ticket.x + 146f, dashY, 3f, 7f), WithAlpha(Ink, 0.4f));

            float textX = ticket.x + 172f;
            string title = !isWin ? "Sefer yarıda kaldı" : game.IsLastShift ? "Tüm hatlar bağlandı!" : "Hedefe varıldı!";
            DrawText(new Rect(textX, ticket.y + 18f, w - 190f, 48f), title, 40, Ink, TextAnchor.MiddleLeft);
            DrawText(new Rect(textX, ticket.y + 74f, w - 196f, 64f), game.EndReason, 24, Ink, TextAnchor.UpperLeft);
            DrawText(new Rect(textX, ticket.y + 142f, w - 196f, 56f), GetEndTip(game, isWin), 22, WithAlpha(Ink, 0.8f), TextAnchor.UpperLeft);

            // İstasyon sıralaması: en çok yolcu inen en üstte
            DrawText(new Rect(textX, ticket.y + 206f, 220f, 26f), "İnen yolcu sıralaması", 20, WithAlpha(Ink, 0.7f), TextAnchor.MiddleLeft);
            for (int i = 0; i < _rankingTexts.Length; i++)
                DrawText(new Rect(textX, ticket.y + 234f + i * 30f, 220f, 30f), _rankingTexts[i], 24, Ink, TextAnchor.MiddleLeft);

            DrawStamp(new Vector2(ticket.x + w - 170f, ticket.y + h - 66f), isWin ? "VARILDI" : "İPTAL", isWin ? SignalGreen : SignalRed);

            // Kazanınca asıl düğme "sonraki vardiya", kaybedince "tekrar dene" olur.
            float buttonY = ticket.y + h + 26f;
            if (isWin)
            {
                string next = game.IsLastShift ? "Ana menü" : "Sonraki vardiya";
                if (DrawButton(new Rect(ticket.x, buttonY, 380f, 58f), next, "Enter", true)) game.GoToNextShift();
                if (DrawButton(new Rect(ticket.x + 400f, buttonY + 5f, 260f, 48f), "Tekrar oyna", "R", false)) game.RestartGame();
            }
            else
            {
                if (DrawButton(new Rect(ticket.x, buttonY, 380f, 58f), "Tekrar dene", "R", true)) game.RestartGame();
                if (DrawButton(new Rect(ticket.x + 400f, buttonY + 5f, 260f, 48f), "Ana menü", null, false)) game.GoToMenu();
            }
        }

        // Kaybeden oyuncuya bir dahaki sefere ne yapabileceğini söyler.
        private string GetEndTip(GameManager game, bool isWin)
        {
            if (isWin) return trainCargo.Score >= game.BestScore ? "Yeni rekor!" : "";
            return game.TimeRemaining <= 0f
                ? "İpucu: yedek vagonları takarsan her turda daha çok yolcu taşırsın."
                : "İpucu: levhası dolmaya yaklaşan istasyona önce uğra.";
        }

        // Mühür büyük başlar, hızla küçülüp kağıda "vurur".
        private void DrawStamp(Vector2 center, string text, Color color)
        {
            const float delay = 0.35f, fall = 0.14f;
            float now = Time.unscaledTime;
            if (_stampStart < 0f) _stampStart = now;

            float t = (now - _stampStart - delay) / fall;
            if (t < 0f) return; // Oyuncu önce bileti görsün

            if (!_stampSounded && t >= 1f)
            {
                _stampSounded = true;
                GameEvents.PlaySound(SoundType.Stamp);
            }

            float size = Mathf.Lerp(1.9f, 1f, t);
            SetPivotMatrix(center, -9f, size, size);
            Rect rect = new Rect(center.x - 130f, center.y - 33f, 260f, 66f);
            DrawTexture(rect, stampTexture, WithAlpha(color, Mathf.Clamp01(t) * 0.9f));
            DrawText(rect, text, 42, WithAlpha(color, Mathf.Clamp01(t) * 0.9f));
            GUI.matrix = _baseMatrix;
        }

        // ---------- ÇİZİM YARDIMCILARI ----------

        // Renk körü oyuncular için: rengin baş harfi (Kırmızı, Mavi, Sarı).
        private string GetColorShortLabel(StationColor color)
        {
            return color switch
            {
                StationColor.Red => "K",
                StationColor.Blue => "M",
                StationColor.Yellow => "S",
                _ => ""
            };
        }

        private Color GetStationUnityColor(StationColor color)
        {
            return color switch
            {
                StationColor.Red => new Color(0.76f, 0.2f, 0.15f),
                StationColor.Blue => new Color(0.13f, 0.38f, 0.66f),
                StationColor.Yellow => new Color(0.95f, 0.72f, 0.16f),
                _ => Color.white
            };
        }

        // Sarı üstünde beyaz yazı okunmaz, bu yüzden sarıda koyu yazı kullanılır.
        private Color GetTextColorOn(StationColor color)
        {
            return color == StationColor.Yellow ? Ink : Color.white;
        }

        // Pirinç çerçeveli döküm tabela gövdesi.
        private void DrawBoard(Rect rect)
        {
            DrawSliced(new Rect(rect.x + 3f, rect.y + 5f, rect.width, rect.height), _panelStyle, new Color(0f, 0f, 0f, 0.35f));
            DrawSliced(rect, _panelStyle, IronGreen);
            DrawSliced(new Rect(rect.x + 4f, rect.y + 4f, rect.width - 8f, rect.height - 8f), _outlineStyle, WithAlpha(Brass, 0.75f));
        }

        // Dönen yaprakları yan yana çizer. Dönen harf, menteşeye doğru ezilip yeniden açılır.
        private void DrawFlaps(FlapText flaps, float x, float y, float cellW, float cellH, Color cellColor)
        {
            float now = Time.unscaledTime;
            int fontSize = Mathf.RoundToInt(cellH * 0.86f);

            for (int i = 0; i < flaps.Length; i++)
            {
                Rect cell = new Rect(x + i * cellW + 1f, y, cellW - 2f, cellH);
                char letter = flaps.GetLetter(i, now, out float openness);

                DrawTexture(cell, flapTexture, cellColor);
                if (letter == ' ') continue;

                if (openness < 1f)
                    SetPivotMatrix(new Vector2(cell.x + cell.width * 0.5f, cell.y + cellH * 0.5f), 0f, 1f, Mathf.Max(0.02f, openness));

                DrawText(cell, GetLetterText(letter), fontSize, Bone);
                if (openness < 1f) GUI.matrix = _baseMatrix;
            }
        }

        private void DrawKey(float x, float y, float width, string text)
        {
            DrawSliced(new Rect(x, y, width, 28f), _keyStyle, Paper);
            DrawText(new Rect(x, y - 1f, width, 25f), text, 19, Ink);
        }

        // Tüm yazılar buradan geçer. Boyut ve hizalama stilin üstünde değiştirilir, yeni stil üretilmez.
        private void DrawText(Rect rect, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            if (string.IsNullOrEmpty(text)) return;

            // Üstten başlayan yazılar uzun olabilir: onlar alt satıra geçen stili kullanır.
            GUIStyle style = anchor == TextAnchor.UpperLeft ? _leftStyle : _labelStyle;
            style.fontSize = size;
            style.alignment = anchor;

            Color prev = GUI.color;
            GUI.color = color;
            GUI.Label(rect, text, style);
            GUI.color = prev;
        }

        // Köşeleri esnemeyen kutu çizer.
        private void DrawSliced(Rect rect, GUIStyle style, Color color)
        {
            Color prev = GUI.color;
            GUI.color = color;
            GUI.Label(rect, GUIContent.none, style);
            GUI.color = prev;
        }

        private void DrawTexture(Rect rect, Texture2D texture, Color color)
        {
            Color prev = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, texture);
            GUI.color = prev;
        }

        // Kare bir resmi kendi merkezinde döndürerek çizer.
        private void DrawRotated(Vector2 center, float size, Texture2D texture, Color color, float angle)
        {
            SetPivotMatrix(center, angle, 1f, 1f);
            DrawTexture(new Rect(center.x - size * 0.5f, center.y - size * 0.5f, size, size), texture, color);
            GUI.matrix = _baseMatrix;
        }

        // Sonraki çizimleri "pivot" noktası etrafında döndürür ve esnetir.
        // Sıra önemli: noktayı sıfıra taşı, döndür / esnet, yerine geri taşı.
        private void SetPivotMatrix(Vector2 pivot, float angle, float scaleX, float scaleY)
        {
            Vector3 point = new Vector3(pivot.x, pivot.y, 0f);
            GUI.matrix = _baseMatrix
                * Matrix4x4.TRS(point, Quaternion.Euler(0f, 0f, angle), new Vector3(scaleX, scaleY, 1f))
                * Matrix4x4.Translate(-point);
        }

        // Tek renkli dikdörtgen çizer. GUI.color sonra eski haline döner, yoksa diğer yazılar da boyanır.
        private void DrawSolidRect(Rect rect, Color color)
        {
            DrawTexture(rect, Texture2D.whiteTexture, color);
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        // Hızlı başlayıp yumuşak duran hareket.
        private static float EaseOut(float t)
        {
            t = 1f - Mathf.Clamp01(t);
            return 1f - t * t * t;
        }

        // Harfi ve sayıyı bir kez yazıya çevirip saklar, sonra hep aynısını kullanır.
        private static string GetLetterText(char letter)
        {
            if (letter >= LetterTexts.Length) return letter.ToString();
            return LetterTexts[letter] ??= letter.ToString();
        }

        private static string GetDurationText(float seconds)
        {
            int total = Mathf.CeilToInt(seconds);
            return $"{total / 60}:{total % 60:00}";
        }

        private static string GetNumberText(int number)
        {
            if (number < 0 || number >= NumberTexts.Length) return number.ToString();
            return NumberTexts[number] ??= number.ToString();
        }
    }
}
