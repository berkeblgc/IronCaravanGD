using UnityEngine;

namespace Game.Runtime
{
    public class GameHUD : MonoBehaviour
    {
        [SerializeField] private TrainCargo trainCargo;
        [SerializeField] private float stationLabelHeight = 2.2f;

        private Station[] _stations;
        private Camera _mainCam;

        private GUIStyle _topTextStyle;
        private GUIStyle _hintStyle;
        private GUIStyle _stationStyle;
        private GUIStyle _endTitleStyle;
        private GUIStyle _endBodyStyle;
        private GUIStyle _buttonStyle;
        private bool _stylesReady;

        private void Start()
        {
            _mainCam = Camera.main;

            if (trainCargo == null)
                trainCargo = FindFirstObjectByType<TrainCargo>();

            _stations = FindObjectsByType<Station>(FindObjectsSortMode.None);
        }

        private void InitStyles()
        {
            if (_stylesReady) return;

            _topTextStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            _topTextStyle.normal.textColor = Color.white;

            _hintStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                alignment = TextAnchor.MiddleCenter
            };
            _hintStyle.normal.textColor = new Color(0.9f, 0.9f, 0.9f, 0.9f);

            _stationStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            _stationStyle.normal.textColor = Color.white;

            _endTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 32,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };

            _endBodyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            _endBodyStyle.normal.textColor = Color.white;

            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold
            };

            _stylesReady = true;
        }

        private void OnGUI()
        {
            InitStyles();

            DrawStationBadges();
            DrawTopBar();
            DrawControlHints();

            if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing)
            {
                DrawEndScreen();
            }
        }

        private void DrawTopBar()
        {
            float barHeight = 52f;
            DrawSolidRect(new Rect(0, 0, Screen.width, barHeight), new Color(0.08f, 0.08f, 0.1f, 0.85f));

            int score = trainCargo != null ? trainCargo.Score : 0;
            int delivered = trainCargo != null ? trainCargo.TotalDelivered : 0;
            int target = GameManager.Instance != null ? GameManager.Instance.TargetDeliveries : 15;
            int load = trainCargo != null ? trainCargo.PassengerCount : 0;
            int capacity = trainCargo != null ? trainCargo.CurrentCapacity : 0;

            float timeLeft = GameManager.Instance != null ? GameManager.Instance.TimeRemaining : 0f;
            int mins = Mathf.FloorToInt(timeLeft / 60f);
            int secs = Mathf.FloorToInt(timeLeft % 60f);

            float colWidth = Screen.width / 4f;

            GUI.Label(new Rect(0, 0, colWidth, barHeight), $"SKOR: {score}", _topTextStyle);
            GUI.Label(new Rect(colWidth, 0, colWidth, barHeight), $"TESLİMAT: {delivered} / {target}", _topTextStyle);
            GUI.Label(new Rect(colWidth * 2f, 0, colWidth, barHeight), $"SÜRE: {mins:00}:{secs:00}", _topTextStyle);
            GUI.Label(new Rect(colWidth * 3f, 0, colWidth, barHeight), $"TREN YÜKÜ: {load} / {capacity}", _topTextStyle);
        }

        private void DrawControlHints()
        {
            float h = 32f;
            Rect rect = new Rect(0, Screen.height - h, Screen.width, h);
            DrawSolidRect(rect, new Color(0.08f, 0.08f, 0.1f, 0.7f));
            GUI.Label(rect, "[A / D] Makas Yönü   |   [Space / Backspace] Vagon Ekle - Çıkar   |   [Z] Geri Sar (-50 Puan)", _hintStyle);
        }

        private void DrawStationBadges()
        {
            if (_mainCam == null || _stations == null) return;

            for (int i = 0; i < _stations.Length; i++)
            {
                Station st = _stations[i];
                if (st == null) continue;

                Vector3 worldPos = st.transform.position + Vector3.up * stationLabelHeight;
                Vector3 screenPos = _mainCam.WorldToScreenPoint(worldPos);

                if (screenPos.z <= 0f) continue;

                float x = screenPos.x - 65f;
                float y = (Screen.height - screenPos.y) - 24f;
                Rect boxRect = new Rect(x, y, 130f, 44f);

                DrawSolidRect(boxRect, new Color(0.1f, 0.1f, 0.12f, 0.85f));
                DrawSolidRect(new Rect(x, y, 130f, 5f), GetStationUnityColor(st.Color));

                string label = $"{st.StationName}\nKuyruk: {st.CurrentCount} / {st.MaxCapacity}";
                GUI.Label(new Rect(x, y + 5f, 130f, 38f), label, _stationStyle);

                if (st.OverflowProgress > 0f)
                {
                    Rect barBg = new Rect(x, y + 46f, 130f, 10f);
                    Rect barFill = new Rect(x, y + 46f, 130f * st.OverflowProgress, 10f);
                    DrawSolidRect(barBg, new Color(0.2f, 0f, 0f, 0.9f));
                    DrawSolidRect(barFill, new Color(1f, 0.15f, 0.15f, 1f));
                }
            }
        }
        private void DrawEndScreen()
        {
            bool isWin = GameManager.Instance.State == GameState.Won;

            DrawSolidRect(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.7f));

            float panelW = 480f;
            float panelH = 260f;
            float px = (Screen.width - panelW) * 0.5f;
            float py = (Screen.height - panelH) * 0.5f;

            DrawSolidRect(new Rect(px, py, panelW, panelH), new Color(0.12f, 0.13f, 0.16f, 0.98f));

            _endTitleStyle.normal.textColor = isWin ? new Color(0.3f, 0.95f, 0.45f) : new Color(1f, 0.3f, 0.3f);
            string title = isWin ? "VARDİYA TAMAMLANDI!" : "OYUN BİTTİ";
            GUI.Label(new Rect(px + 20f, py + 24f, panelW - 40f, 45f), title, _endTitleStyle);

            GUI.Label(new Rect(px + 30f, py + 82f, panelW - 60f, 70f), GameManager.Instance.EndReason, _endBodyStyle);

            if (GUI.Button(new Rect(px + 130f, py + 178f, panelW - 260f, 48f), "TEKRAR OYNA (R)", _buttonStyle))
            {
                GameManager.Instance.RestartGame();
            }
        }
        private Color GetStationUnityColor(StationColor color)
        {
            return color switch
            {
                StationColor.Red => new Color(0.95f, 0.25f, 0.25f),
                StationColor.Blue => new Color(0.25f, 0.55f, 1f),
                StationColor.Yellow => new Color(1f, 0.85f, 0.2f),
                _ => Color.white
            };
        }
        private void DrawSolidRect(Rect rect, Color color)
        {
            Color prev = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = prev;
        }
    }
}