using UnityEngine;

namespace Fetih.Campaign
{
    /// <summary>
    /// Bannerlord tarzı Sefer Haritası Arayüzü (tarih, hükümdar, hız, yakın şehir etkileşimi).
    /// </summary>
    public class CampaignHUD : MonoBehaviour
    {
        public PlayerPartyController player;
        public CampaignCamera campaignCamera;

        private float _dayProgress;
        private int _day = 30;
        private int _month = 3; // Mart 1432 - Şehzade Mehmed'in doğumu
        private int _year = 1432;
        private int _treasury = 2500;
        private int _armyCount = 8500;

        private static readonly string[] Months =
        {
            "", "Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran",
            "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık"
        };

        private GUIStyle _panelStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _bodyStyle;
        private GUIStyle _btnStyle;

        private void Update()
        {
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
            _panelStyle = new GUIStyle(GUI.skin.box);
            _panelStyle.normal.background = MakeTex(new Color(0.09f, 0.06f, 0.04f, 0.88f));

            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
            };
            _titleStyle.normal.textColor = new Color(0.95f, 0.84f, 0.48f);

            _bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true };
            _bodyStyle.normal.textColor = new Color(0.94f, 0.90f, 0.82f);

            _btnStyle = new GUIStyle(GUI.skin.button) { fontSize = 13, fontStyle = FontStyle.Bold };
            _btnStyle.normal.textColor = new Color(0.96f, 0.90f, 0.72f);
        }

        private static Texture2D MakeTex(Color col)
        {
            var t = new Texture2D(1, 1);
            t.SetPixel(0, 0, col);
            t.Apply();
            return t;
        }

        private void OnGUI()
        {
            InitStyles();

            // ---- ÜST BAR ----
            Rect top = new Rect(12, 12, Screen.width - 24, 48);
            GUI.Box(top, GUIContent.none, _panelStyle);
            GUI.Label(new Rect(24, 18, 220, 26), $"{_day} {Months[_month]} {_year}", _titleStyle);
            int mehmedAge = Mathf.Max(0, _year - 1432 - (_month < 3 ? 1 : 0));
            GUI.Label(new Rect(230, 20, 340, 24), $"Sultan II. Murad  |  Şehzade Mehmed ({mehmedAge} yaş)", _bodyStyle);
            GUI.Label(new Rect(Screen.width - 300, 20, 280, 24), $"Ordu: {_armyCount:N0}   ·   Hazine: {_treasury:N0} Akçe", _bodyStyle);

            // ---- ALT ORTA: ZAMAN VE KAMERA ÇUBUĞU (Bannerlord Stili) ----
            float bw = 420f, bh = 44f;
            Rect bot = new Rect((Screen.width - bw) * 0.5f, Screen.height - bh - 12, bw, bh);
            GUI.Box(bot, GUIContent.none, _panelStyle);

            float x = bot.x + 10;
            float y = bot.y + 8;
            if (player != null)
            {
                if (GUI.Button(new Rect(x, y, 76, 28), player.timeScale == 0f ? "▶ Devam" : "⏸ Dur", _btnStyle))
                    player.timeScale = player.timeScale == 0f ? 1f : 0f;
                if (GUI.Button(new Rect(x + 82, y, 42, 28), "1x", _btnStyle)) player.timeScale = 1f;
                if (GUI.Button(new Rect(x + 128, y, 42, 28), "2x", _btnStyle)) player.timeScale = 2f;
                if (GUI.Button(new Rect(x + 174, y, 42, 28), "4x", _btnStyle)) player.timeScale = 4f;
            }
            if (campaignCamera != null && GUI.Button(new Rect(x + 226, y, 174, 28), "Murad Han'a Odaklan (F)", _btnStyle))
                campaignCamera.FollowPlayer();

            // ---- SOL ALT: KONTROL İPUCU ----
            Rect hint = new Rect(12, Screen.height - 62, 310, 50);
            GUI.Box(hint, GUIContent.none, _panelStyle);
            GUI.Label(new Rect(22, Screen.height - 56, 290, 42),
                "Sol Tık / WASD: Karakteri yürüt\nSağ Tık / Q-E: Döndür  ·  Tekerlek: Yakınlaş", _bodyStyle);

            // ---- SAĞ PANEL: YAKIN VEYA SEÇİLİ ŞEHİR ----
            CityMarker focus = player != null ? (player.nearbyCity != null ? player.nearbyCity : player.selectedCity) : null;
            if (focus != null)
            {
                Rect rp = new Rect(Screen.width - 280, 72, 268, 170);
                GUI.Box(rp, GUIContent.none, _panelStyle);
                string factionName = CampaignData.Factions.TryGetValue(focus.factionId, out var f) ? f.name : focus.factionId;
                GUI.Label(new Rect(rp.x + 14, rp.y + 12, 240, 26), focus.displayName, _titleStyle);
                GUI.Label(new Rect(rp.x + 14, rp.y + 40, 240, 22), factionName, _bodyStyle);
                GUI.Label(new Rect(rp.x + 14, rp.y + 64, 240, 22), $"Garnizon: {focus.garrison:N0}   ·   Vergi: {focus.taxPerMonth}/ay", _bodyStyle);

                bool isNear = player != null && player.nearbyCity == focus;
                if (isNear)
                {
                    GUI.Label(new Rect(rp.x + 14, rp.y + 92, 240, 22), "Ordun şehrin kapısında!", _titleStyle);
                    if (GUI.Button(new Rect(rp.x + 14, rp.y + 122, 240, 32), "Şehre Gir / 3D Sahne (Bölüm 2)", _btnStyle))
                        Debug.Log($"[Fetih] {focus.displayName} şehrine girildi (Bölüm 2'de 3D şehir/savaş sahnesine bağlanacak).");
                }
                else if (player != null && GUI.Button(new Rect(rp.x + 14, rp.y + 114, 240, 32), "Ordunu Buraya Yürüt", _btnStyle))
                {
                    player.SetDestination(focus.transform.position);
                }
            }
        }
    }
}
