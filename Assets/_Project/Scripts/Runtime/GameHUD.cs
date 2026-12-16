using UnityEngine;

namespace Game.Runtime
{
    public class GameHUD : MonoBehaviour
    {
        private static readonly StationColor[] AllColors =
        {
            StationColor.Red,
            StationColor.Blue,
            StationColor.Yellow
        };

        [SerializeField] private TrainCargo trainCargo;
        [SerializeField] private LocomotiveController locomotive;

        private Station[] _stations;
        private Camera _mainCam;

        private GUIStyle _topTextStyle;
        private GUIStyle _hintStyle;
        private GUIStyle _stationStyle;
        private GUIStyle _slotTextStyle;
        private GUIStyle _directionStyle;
        private GUIStyle _endTitleStyle;
        private GUIStyle _endBodyStyle;
        private GUIStyle _buttonStyle;
        private bool _stylesReady;

        private void Start()
        {
            _mainCam = Camera.main;

            if (trainCargo == null)
                trainCargo = FindFirstObjectByType<TrainCargo>();

            if (locomotive == null)
                locomotive = FindFirstObjectByType<LocomotiveController>();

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

            _slotTextStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            _slotTextStyle.normal.textColor = Color.black;

            _directionStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            _directionStyle.normal.textColor = Color.white;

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
            DrawLocomotiveDirection();
            DrawTopBar();
            DrawTrainCargoSlots();
            DrawControlHints();

            if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing)
            {
                DrawEndScreen();
            }
        }

        private void DrawTopBar()
        {
            float barHeight = 46f;
            DrawSolidRect(new Rect(0, 0, Screen.width, barHeight), new Color(0.08f, 0.08f, 0.1f, 0.92f));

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

        private void DrawTrainCargoSlots()
        {
            if (trainCargo == null) return;

            int capacity = trainCargo.CurrentCapacity;
            int load = trainCargo.PassengerCount;
            if (capacity <= 0) return;

            float slotW = 30f;
            float slotH = 22f;
            float gap = 6f;
            float totalW = (capacity * slotW) + ((capacity - 1) * gap);
            float barW = totalW + 24f;
            float barX = Mathf.Round((Screen.width - barW) * 0.5f);
            float barY = 50f;

            DrawSolidRect(new Rect(barX, barY, barW, 34f), new Color(0.08f, 0.08f, 0.1f, 0.85f));

            float startX = barX + 12f;
            float slotY = barY + 6f;

            for (int i = 0; i < capacity; i++)
            {
                Rect slotRect = new Rect(startX + i * (slotW + gap), slotY, slotW, slotH);

                if (i < load)
                {
                    PassengerData p = trainCargo.GetPassengerAt(i);

                    if (p.IsVIP)
                    {
                        Rect border = new Rect(slotRect.x - 2f, slotRect.y - 2f, slotRect.width + 4f, slotRect.height + 4f);
                        DrawSolidRect(border, new Color(1f, 0.85f, 0.1f, 1f));
                    }

                    DrawSolidRect(slotRect, GetStationUnityColor(p.TargetColor));

                    string text = p.IsVIP
                        ? $"{Mathf.CeilToInt(p.TimeRemaining)}s"
                        : GetColorShortLabel(p.TargetColor);

                    GUI.Label(slotRect, text, _slotTextStyle);
                }
                else
                {
                    DrawSolidRect(slotRect, new Color(0.28f, 0.29f, 0.34f, 0.95f));
                }
            }
        }

        private void DrawLocomotiveDirection()
        {
            if (_mainCam == null || locomotive == null) return;
            if (!locomotive.IsRewinding && locomotive.PreferredDirection == 0) return;

            Vector3 worldPos = locomotive.transform.position + Vector3.up * 2.5f;
            Vector3 screenPos = _mainCam.WorldToScreenPoint(worldPos);
            if (screenPos.z <= 0f) return;

            string text;
            Color bgColor;

            if (locomotive.IsRewinding)
            {
                text = "◄◄ GERİ SARILIYOR";
                bgColor = new Color(0.85f, 0.25f, 0.15f, 0.92f);
            }
            else if (locomotive.PreferredDirection == -1)
            {
                text = "◄ SOL MAKAS";
                bgColor = new Color(0.15f, 0.65f, 0.35f, 0.92f);
            }
            else
            {
                text = "SAĞ MAKAS ►";
                bgColor = new Color(0.15f, 0.65f, 0.35f, 0.92f);
            }

            float w = 135f;
            float h = 26f;
            Rect rect = new Rect(Mathf.Round(screenPos.x - w * 0.5f), Mathf.Round((Screen.height - screenPos.y) - h), w, h);
            DrawSolidRect(rect, bgColor);
            GUI.Label(rect, text, _directionStyle);
        }

        private void DrawStationBadges()
        {
            if (_mainCam == null || _stations == null) return;

            for (int i = 0; i < _stations.Length; i++)
            {
                Station st = _stations[i];
                if (st == null) continue;

                Vector3 worldPos = st.transform.position + st.HudOffset;
                Vector3 screenPos = _mainCam.WorldToScreenPoint(worldPos);
                if (screenPos.z <= 0f) continue;

                float w = 152f;
                float h = 56f;
                float screenY = Screen.height - screenPos.y;

                float x = Mathf.Round(Mathf.Clamp(screenPos.x - w * 0.5f, 8f, Screen.width - w - 8f));
                float y = Mathf.Round(Mathf.Clamp(screenY - h * 0.5f, 52f, Screen.height - 46f - h));

                DrawSolidRect(new Rect(x, y, w, h), new Color(0.1f, 0.1f, 0.13f, 0.88f));
                DrawSolidRect(new Rect(x, y, w, 4f), GetStationUnityColor(st.Color));

                string title = $"{st.StationName} ({st.CurrentCount}/{st.MaxCapacity})";
                GUI.Label(new Rect(x, y + 6f, w, 22f), title, _stationStyle);

                DrawWaitingSlots(st, x + 10f, y + 32f);

                if (st.WaitingVipCount > 0)
                {
                    Rect vipRect = new Rect(x + w - 40f, y + 31f, 32f, 17f);
                    DrawSolidRect(vipRect, new Color(1f, 0.82f, 0.1f, 1f));
                    GUI.Label(vipRect, "VIP", _slotTextStyle);
                }

                if (st.OverflowProgress > 0f)
                {
                    Rect barBg = new Rect(x, y + h + 2f, w, 8f);
                    Rect barFill = new Rect(x, y + h + 2f, w * st.OverflowProgress, 8f);
                    DrawSolidRect(barBg, new Color(0.25f, 0f, 0f, 0.9f));
                    DrawSolidRect(barFill, new Color(1f, 0.15f, 0.15f, 1f));
                }
            }
        }

        private void DrawWaitingSlots(Station st, float startX, float startY)
        {
            float size = 15f;
            float gap = 4f;
            int slotIndex = 0;

            for (int c = 0; c < AllColors.Length; c++)
            {
                int count = st.GetWaitingCount(AllColors[c]);
                Color unityColor = GetStationUnityColor(AllColors[c]);

                for (int k = 0; k < count && slotIndex < st.MaxCapacity; k++)
                {
                    Rect slot = new Rect(startX + slotIndex * (size + gap), startY, size, size);
                    DrawSolidRect(slot, unityColor);
                    slotIndex++;
                }
            }

            Color emptyColor = new Color(0.25f, 0.26f, 0.3f, 0.9f);
            while (slotIndex < st.MaxCapacity)
            {
                Rect slot = new Rect(startX + slotIndex * (size + gap), startY, size, size);
                DrawSolidRect(slot, emptyColor);
                slotIndex++;
            }
        }

        private void DrawControlHints()
        {
            float h = 32f;
            Rect rect = new Rect(0, Screen.height - h, Screen.width, h);
            DrawSolidRect(rect, new Color(0.08f, 0.08f, 0.1f, 0.82f));
            GUI.Label(rect, "[A / D] Makas Yönü   |   [Space / Backspace] Vagon Ekle - Çıkar   |   [Z] Geri Sar (-50 Puan)", _hintStyle);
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