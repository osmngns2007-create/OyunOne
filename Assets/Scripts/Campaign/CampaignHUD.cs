using UnityEngine;

namespace Fetih.Campaign
{
    /// <summary>
    /// Bannerlord tarzı Sefer Haritası Arayüzü:
    /// - Sultan II. Murad ve Şehzade Mehmed portreleri
    /// - Etkileşimli sağ alt Minimap (tıkla-git kamera + canlı Murad Han ve şehir noktaları)
    /// - Hızlı zaman kontrolü (Boşluk / 1 / 2 / 3) ve Günün Saati (Sabah/Öğle/İkindi/Gün Batımı)
    /// - Yakın/seçili şehir etkileşim kartı
    /// </summary>
    public class CampaignHUD : MonoBehaviour
    {
        [Header("Referanslar")]
        public PlayerPartyController player;
        public CampaignCamera campaignCamera;
        public MapAmbience ambience;
        public Terrain terrain;

        [Header("Görseller")]
        public Texture2D muradPortrait;
        public Texture2D mehmedPortrait;
        public Texture2D minimapTexture;

        private float _dayProgress;
        private int _day = 30;
        private int _month = 3;
        private int _year = 1432;
        private int _treasury = 2500;
        private int _armyCount = 8500;
        private bool _showMinimap = true;
        private static readonly System.Collections.Generic.List<Rect> _uiRects = new();

        public static bool IsPointerOverHUD()
        {
            Vector2 guiPos = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            for (int i = 0; i < _uiRects.Count; i++)
                if (_uiRects[i].Contains(guiPos)) return true;
            return false;
        }

        private static readonly string[] Months =
        {
            "", "Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran",
            "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık"
        };

        private GUIStyle _panelStyle;
        private GUIStyle _goldBorderStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _subStyle;
        private GUIStyle _bodyStyle;
        private GUIStyle _btnStyle;
        private GUIStyle _regionStyle;
        private Texture2D _bgTex;
        private Texture2D _goldTex;

        private static readonly (string name, float lat, float lon, bool isSea)[] RegionLabels =
        {
            ("KARADENİZ",       42.90f, 34.00f, true),
            ("MARMARA DENİZİ",  40.70f, 28.05f, true),
            ("EGE DENİZİ",      38.50f, 25.10f, true),
            ("AKDENİZ",         35.30f, 29.80f, true),
            ("RUMELİ",          42.20f, 23.00f, false),
            ("TRAKYA",          41.55f, 27.10f, false),
            ("MORA",            37.45f, 22.25f, false),
            ("GİRİT",           35.22f, 24.95f, false),
            ("KIBRIS",          35.05f, 33.25f, false),
            ("BATI ANADOLU",    39.10f, 28.80f, false),
            ("İÇ ANADOLU",      39.00f, 33.60f, false),
            ("KARAMAN",         37.65f, 33.10f, false),
            ("CANDAROĞULLARI",  41.55f, 34.45f, false),
            ("TRABZON",         40.85f, 39.20f, false),
            ("DOĞU ANADOLU",    39.75f, 40.20f, false),
            ("AKKOYUNLU",       38.25f, 40.35f, false),
            ("KARAKOYUNLU",     38.90f, 43.30f, false),
            ("MEMLÜKLER",       35.75f, 37.80f, false),
        };

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.M)) _showMinimap = !_showMinimap;
            if (player == null || player.timeScale <= 0f) return;

            _dayProgress += Time.deltaTime * player.timeScale * 0.45f;
            if (_dayProgress >= 1f)
            {
                _dayProgress -= 1f;
                _day++;
                if (_day > 30)
                {
                    _day = 1;
                    _month++;
                    if (_month > 12) { _month = 1; _year++; }
                }
            }
        }

        private void InitStyles()
        {
            if (_panelStyle != null) return;
            _bgTex = MakeTex(new Color(0.08f, 0.055f, 0.038f, 0.90f));
            _goldTex = MakeTex(new Color(0.82f, 0.66f, 0.24f, 0.90f));

            _panelStyle = new GUIStyle(GUI.skin.box);
            _panelStyle.normal.background = _bgTex;

            _goldBorderStyle = new GUIStyle(GUI.skin.box);
            _goldBorderStyle.normal.background = _goldTex;

            _titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold };
            _titleStyle.normal.textColor = new Color(0.96f, 0.85f, 0.50f);

            _subStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold };
            _subStyle.normal.textColor = new Color(0.80f, 0.72f, 0.54f);

            _bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true };
            _bodyStyle.normal.textColor = new Color(0.94f, 0.90f, 0.82f);

            _btnStyle = new GUIStyle(GUI.skin.button) { fontSize = 12, fontStyle = FontStyle.Bold };
            _btnStyle.normal.textColor = new Color(0.97f, 0.91f, 0.74f);

            _regionStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        }

        private static Texture2D MakeTex(Color col)
        {
            var t = new Texture2D(1, 1);
            t.SetPixel(0, 0, col);
            t.Apply();
            return t;
        }

        private void DrawFramedBox(Rect r)
        {
            if (Event.current.type == EventType.Layout) _uiRects.Add(r);
            GUI.Box(new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2), GUIContent.none, _goldBorderStyle);
            GUI.Box(r, GUIContent.none, _panelStyle);
        }

        private void OnGUI()
        {
            InitStyles();
            if (Event.current.type == EventType.Layout) _uiRects.Clear();
            float sw = Screen.width, sh = Screen.height;

            // ---- 0) STRATEJİK BÖLGE & DENİZ İSİMLERİ (Uzaklaşılınca zarifçe belirir!) ----
            if (campaignCamera != null && campaignCamera.distance > 220f && Camera.main != null)
            {
                float alpha = Mathf.InverseLerp(220f, 380f, campaignCamera.distance) * 0.80f;
                Camera cam = Camera.main;
                foreach (var reg in RegionLabels)
                {
                    Vector3 wp = CampaignData.LatLonToWorld(reg.lat, reg.lon, terrain);
                    wp.y = Mathf.Max(wp.y, CampaignData.SeaLevelY) + 10f;
                    Vector3 sp = cam.WorldToScreenPoint(wp);
                    if (sp.z <= 0f) continue;
                    float gy = sh - sp.y;
                    if (sp.x < 40 || sp.x > sw - 40 || gy < 75 || gy > sh - 65) continue;
                    Rect rr = new Rect(sp.x - 95, gy - 12, 190, 24);
                    _regionStyle.normal.textColor = new Color(0f, 0f, 0f, alpha * 0.72f);
                    GUI.Label(new Rect(rr.x + 1, rr.y + 1, rr.width, rr.height), reg.name, _regionStyle);
                    _regionStyle.normal.textColor = reg.isSea
                        ? new Color(0.76f, 0.91f, 0.98f, alpha)
                        : new Color(0.96f, 0.89f, 0.70f, alpha);
                    GUI.Label(rr, reg.name, _regionStyle);
                }
            }

            // ---- 1) ÜST BAR (Portreli Hükümdar & Tarih & Hazine) ----
            Rect top = new Rect(12, 10, sw - 24, 58);
            DrawFramedBox(top);

            float tx = 20f;
            if (muradPortrait != null)
            {
                GUI.Box(new Rect(tx - 1, 14, 50, 50), GUIContent.none, _goldBorderStyle);
                GUI.DrawTexture(new Rect(tx, 15, 48, 48), muradPortrait, ScaleMode.ScaleAndCrop);
                tx += 58f;
            }
            GUI.Label(new Rect(tx, 14, 190, 22), "Sultan II. Murad", _titleStyle);
            GUI.Label(new Rect(tx, 37, 190, 18), $"{_day} {Months[_month]} {_year}", _bodyStyle);

            float mx = tx + 185f;
            if (mehmedPortrait != null && sw > 680)
            {
                GUI.Box(new Rect(mx - 1, 17, 42, 42), GUIContent.none, _goldBorderStyle);
                GUI.DrawTexture(new Rect(mx, 18, 40, 40), mehmedPortrait, ScaleMode.ScaleAndCrop);
                mx += 48f;
            }
            int mehmedAge = Mathf.Max(0, _year - 1432 - (_month < 3 ? 1 : 0));
            if (sw > 600)
            {
                GUI.Label(new Rect(mx, 16, 170, 20), "Şehzade Mehmed", _subStyle);
                GUI.Label(new Rect(mx, 35, 170, 18), $"{mehmedAge} yaşında · Veliaht", _bodyStyle);
            }

            GUI.Label(new Rect(sw - 260, 16, 240, 20), $"⚔ Ordu: {_armyCount:N0}", _titleStyle);
            GUI.Label(new Rect(sw - 260, 38, 240, 18), $"💰 Hazine: {_treasury:N0} Akçe", _bodyStyle);

            // ---- 2) SOL ÜST: KISA KONTROL REHBERİ & HIZLI ŞEHİR / DEVLET GEÇİŞİ ----
            Rect left = new Rect(12, 78, 250, 118);
            DrawFramedBox(left);
            GUI.Label(new Rect(20, 82, 234, 34), "Sol Tık / WASD: Yürüt · Sağ Tık / Q-E: Döndür\nTekerlek: Zoom · M: Minimap", _bodyStyle);

            if (campaignCamera != null)
            {
                float bx = 18f, by = 120f;
                if (GUI.Button(new Rect(bx, by, 76, 21), "Edirne", _btnStyle)) FocusCity("edirne");
                if (GUI.Button(new Rect(bx + 80, by, 80, 21), "Konstantin.", _btnStyle)) FocusCity("konstantiniyye");
                if (GUI.Button(new Rect(bx + 164, by, 72, 21), "Bursa", _btnStyle)) FocusCity("bursa");

                if (GUI.Button(new Rect(bx, by + 24, 76, 21), "Konya", _btnStyle)) FocusCity("konya");
                if (GUI.Button(new Rect(bx + 80, by + 24, 80, 21), "Diyarbakır", _btnStyle)) FocusCity("diyarbakir");
                if (GUI.Button(new Rect(bx + 164, by + 24, 72, 21), "Trabzon", _btnStyle)) FocusCity("trabzon");

                if (GUI.Button(new Rect(bx, by + 48, 76, 21), "Erzurum", _btnStyle)) FocusCity("erzurum");
                if (GUI.Button(new Rect(bx + 80, by + 48, 80, 21), "Kastamonu", _btnStyle)) FocusCity("kastamonu");
                if (GUI.Button(new Rect(bx + 164, by + 48, 72, 21), "Atina", _btnStyle)) FocusCity("atina");
            }

            // ---- 3) ALT ORTA: BANNERLORD ZAMAN + IŞIK ÇUBUĞU ----
            float bw = Mathf.Min(520f, sw - 24f);
            float bh = 42f;
            Rect bot = new Rect((sw - bw) * 0.5f, sh - bh - 10, bw, bh);
            DrawFramedBox(bot);

            float x = bot.x + 8, y = bot.y + 7;
            if (player != null)
            {
                if (GUI.Button(new Rect(x, y, 68, 28), player.timeScale == 0f ? "▶ Devam" : "⏸ Dur", _btnStyle))
                    player.timeScale = player.timeScale == 0f ? 1f : 0f;
                if (GUI.Button(new Rect(x + 72, y, 36, 28), "1x", _btnStyle)) player.timeScale = 1f;
                if (GUI.Button(new Rect(x + 112, y, 36, 28), "2x", _btnStyle)) player.timeScale = 2f;
                if (GUI.Button(new Rect(x + 152, y, 36, 28), "4x", _btnStyle)) player.timeScale = 4f;
            }
            if (campaignCamera != null && GUI.Button(new Rect(x + 194, y, 134, 28), "Murad Han (F)", _btnStyle))
                campaignCamera.FollowPlayer();
            if (ambience != null && bw >= 480 && GUI.Button(new Rect(x + 334, y, 128, 28), ambience.PresetLabel(), _btnStyle))
                ambience.CycleTimePreset();
            if (bw >= 510 && GUI.Button(new Rect(x + 466, y, 44, 28), "🗺", _btnStyle))
                _showMinimap = !_showMinimap;

            // ---- 4) SAĞ ALT: ETKİLEŞİMLİ MİNİMAP (2:1 Balkanlar -> Doğu Anadolu) ----
            if (_showMinimap && minimapTexture != null && sw > 780 && sh > 460)
            {
                float mw = 264f, mh = 136f;
                Rect mr = new Rect(sw - mw - 14, sh - mh - 62, mw, mh);
                DrawFramedBox(new Rect(mr.x - 3, mr.y - 3, mr.width + 6, mr.height + 6));
                GUI.DrawTexture(mr, minimapTexture, ScaleMode.StretchToFill);

                // Şehir noktaları (devlet renkleriyle!)
                foreach (var c in CampaignData.Cities)
                {
                    float nx = Mathf.Clamp01((c.lon - CampaignData.LonMin) / (CampaignData.LonMax - CampaignData.LonMin));
                    float ny = 1f - Mathf.Clamp01((c.lat - CampaignData.LatMin) / (CampaignData.LatMax - CampaignData.LatMin));
                    Color fc = CampaignData.Factions.TryGetValue(c.factionId, out var f) ? f.color : Color.white;
                    GUI.color = fc;
                    float sz = c.tier == CityTier.Town ? 4f : 6f;
                    GUI.DrawTexture(new Rect(mr.x + nx * mw - sz * 0.5f, mr.y + ny * mh - sz * 0.5f, sz, sz), Texture2D.whiteTexture);
                }

                // Oyuncu (Murad Han) parlayan altın noktası
                if (player != null)
                {
                    Vector2 pn = CampaignData.WorldToNorm(player.transform.position);
                    float pulse = 6f + Mathf.Sin(Time.unscaledTime * 6f) * 1.5f;
                    GUI.color = new Color(1f, 0.92f, 0.45f, 1f);
                    GUI.DrawTexture(new Rect(mr.x + pn.x * mw - pulse * 0.5f, mr.y + pn.y * mh - pulse * 0.5f, pulse, pulse), Texture2D.whiteTexture);
                }
                GUI.color = Color.white;

                // Minimap'e tıklayınca kamerayı oraya uçur
                Event e = Event.current;
                if (campaignCamera != null && (e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && e.button == 0 && mr.Contains(e.mousePosition))
                {
                    float u = Mathf.Clamp01((e.mousePosition.x - mr.x) / mw);
                    float v = Mathf.Clamp01((e.mousePosition.y - mr.y) / mh);
                    Vector3 wp = CampaignData.NormToWorld(u, v, terrain);
                    campaignCamera.FocusOn(wp, 155f);
                    e.Use();
                }
            }

            // ---- 5) SAĞ ÜST: YAKIN / SEÇİLİ ŞEHİR KARTI ----
            CityMarker focus = player != null ? (player.nearbyCity != null ? player.nearbyCity : player.selectedCity) : null;
            if (focus != null)
            {
                Rect rp = new Rect(sw - 260, 78, 248, 152);
                DrawFramedBox(rp);
                string factionName = CampaignData.Factions.TryGetValue(focus.factionId, out var f) ? f.name : focus.factionId;
                GUI.Label(new Rect(rp.x + 12, rp.y + 10, 224, 22), focus.displayName, _titleStyle);
                GUI.Label(new Rect(rp.x + 12, rp.y + 34, 224, 18), factionName, _subStyle);
                GUI.Label(new Rect(rp.x + 12, rp.y + 56, 224, 18), $"Garnizon: {focus.garrison:N0} · Vergi: {focus.taxPerMonth}/ay", _bodyStyle);

                bool isNear = player != null && player.nearbyCity == focus;
                if (isNear)
                {
                    GUI.Label(new Rect(rp.x + 12, rp.y + 82, 224, 18), "Ordun şehrin kapısında!", _titleStyle);
                    if (GUI.Button(new Rect(rp.x + 12, rp.y + 108, 224, 30), "Şehre Gir (Bölüm 2: 3D Sahne)", _btnStyle))
                        Debug.Log($"[Fetih] {focus.displayName} kapısında — Bölüm 2'de 3D şehir/savaş sahnesi açılacak.");
                }
                else if (player != null && GUI.Button(new Rect(rp.x + 12, rp.y + 102, 224, 30), "Ordunu Buraya Yürüt", _btnStyle))
                {
                    player.SetDestination(focus.transform.position);
                }
            }
        }

        private void FocusCity(string cityId)
        {
            if (campaignCamera == null) return;
            foreach (var c in CampaignData.Cities)
            {
                if (c.id == cityId)
                {
                    campaignCamera.FocusOn(CampaignData.LatLonToWorld(c.lat, c.lon, terrain), 85f);
                    return;
                }
            }
        }
    }
}
