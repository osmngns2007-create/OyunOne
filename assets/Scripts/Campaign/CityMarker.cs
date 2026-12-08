using UnityEngine;

namespace Fetih.Campaign
{
    /// <summary>
    /// Haritadaki 3D şehir işaretçisi.
    /// İleride kendi 3D modelini (.fbx/.glb) bu objenin altındaki "ModelSlot" içine koyabilirsin.
    /// </summary>
    public class CityMarker : MonoBehaviour
    {
        public string cityId;
        public string displayName;
        public string factionId;
        public CityTier tier;
        public int garrison;
        public int taxPerMonth;
        public bool isPort;

        private Camera _cam;
        private Color _factionColor = Color.white;
        private GUIStyle _labelStyle;

        private void Start()
        {
            _cam = Camera.main;
            if (CampaignData.Factions.TryGetValue(factionId, out var f))
                _factionColor = f.color;
        }

        private void OnGUI()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;

            float dist = Vector3.Distance(_cam.transform.position, transform.position);
            // Çok uzakta sadece büyük şehirleri göster
            if (tier == CityTier.Town && dist > 480f) return;

            Vector3 worldTop = transform.position + Vector3.up * (tier == CityTier.GreatCity ? 18f : 12f);
            Vector3 screen = _cam.WorldToScreenPoint(worldTop);
            if (screen.z <= 0f) return;

            if (_labelStyle == null)
            {
                _labelStyle = new GUIStyle(GUI.skin.box)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold,
                    fontSize = tier == CityTier.Town ? 12 : 14,
                    padding = new RectOffset(8, 8, 3, 3),
                };
                _labelStyle.normal.textColor = new Color(0.97f, 0.93f, 0.84f);
            }

            string text = tier == CityTier.Capital ? $"★ {displayName}" : displayName;
            GUIContent content = new GUIContent(text);
            Vector2 size = _labelStyle.CalcSize(content);
            float sx = screen.x - size.x * 0.5f;
            float sy = Screen.height - screen.y - size.y * 0.5f;

            // Arka plan ve devlet renk çubuğu
            Color prev = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0.08f, 0.06f, 0.04f, 0.85f);
            GUI.Box(new Rect(sx, sy, size.x, size.y), content, _labelStyle);

            // Sol devlet renk şeridi
            Texture2D px = Texture2D.whiteTexture;
            GUI.color = _factionColor;
            GUI.DrawTexture(new Rect(sx, sy, 4f, size.y), px);
            GUI.color = Color.white;
            GUI.backgroundColor = prev;
        }
    }
}
