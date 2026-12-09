using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Fetih.Campaign
{
    /// <summary>
    /// Bannerlord tarzı 3D Dünya-Uzayı Yerleşim İsim Tabelası:
    /// - Tüm 36 şehir, 32 kırsal köy/kervansaray/geçit kalesi ve Boğaz hisarlarında
    ///   hem Play Mode'da hem Scene View'da net, kameraya dönük, mesafeye duyarlı Türkçe isim gösterir.
    /// </summary>
    [ExecuteAlways]
    public class SettlementNameplate : MonoBehaviour
    {
        public string settlementName = "";
        public string subtitle = "";
        public Color factionColor = new Color(0.74f, 0.14f, 0.14f);
        public bool isMajorCity = false;
        public bool isVillage = false;
        public float heightOffset = 10.5f;

        private Canvas _canvas;
        private CanvasGroup _group;
        private Transform _board;

        public static SettlementNameplate Attach(
            Transform parent,
            string displayName,
            string sub,
            Color factionCol,
            bool majorCity,
            bool village,
            float yOffset)
        {
            var existing = parent.Find("Nameplate_Anchor");
            if (existing != null) DestroyImmediate(existing.gameObject);

            var anchor = new GameObject("Nameplate_Anchor");
            anchor.transform.SetParent(parent, false);
            anchor.transform.localPosition = new Vector3(0f, yOffset, 0f);

            var np = anchor.AddComponent<SettlementNameplate>();
            np.settlementName = displayName;
            np.subtitle = sub;
            np.factionColor = factionCol;
            np.isMajorCity = majorCity;
            np.isVillage = village;
            np.heightOffset = yOffset;
            np.BuildVisual();
            return np;
        }

        private void OnEnable()
        {
            if (_board == null)
            {
                _board = transform.Find("NameplateCanvas");
                if (_board != null)
                {
                    _canvas = _board.GetComponent<Canvas>();
                    _group = _board.GetComponent<CanvasGroup>();
                }
            }
        }

        public void BuildVisual()
        {
            var old = transform.Find("NameplateCanvas");
            if (old != null) DestroyImmediate(old.gameObject);

            var cGo = new GameObject("NameplateCanvas");
            cGo.transform.SetParent(transform, false);
            _board = cGo.transform;

            _canvas = cGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.WorldSpace;
            _canvas.sortingOrder = isMajorCity ? 30 : (isVillage ? 10 : 20);
            _group = cGo.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;

            var rt = cGo.GetComponent<RectTransform>();
            float w = isVillage ? 195f : (isMajorCity ? 255f : 220f);
            float h = isVillage ? 38f  : (isMajorCity ? 54f  : 46f);
            rt.sizeDelta = new Vector2(w, h);
            float baseScale = isVillage ? 0.020f : (isMajorCity ? 0.028f : 0.024f);
            cGo.transform.localScale = Vector3.one * baseScale;

            // İnce zarif antik altın çerçeve
            var borderGo = new GameObject("GoldBorder");
            borderGo.transform.SetParent(cGo.transform, false);
            var borderImg = borderGo.AddComponent<Image>();
            borderImg.color = isVillage
                ? new Color(0.55f, 0.48f, 0.34f, 0.68f)
                : new Color(0.76f, 0.62f, 0.30f, 0.88f);
            Stretch(borderGo.GetComponent<RectTransform>(), 0f);

            // Koyu yarı-saydam Bannerlord parşömen/obsidyen zemin
            var bgGo = new GameObject("Bg");
            bgGo.transform.SetParent(cGo.transform, false);
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.color = isVillage
                ? new Color(0.08f, 0.07f, 0.055f, 0.78f)
                : new Color(0.07f, 0.055f, 0.042f, 0.86f);
            Stretch(bgGo.GetComponent<RectTransform>(), isVillage ? 1.8f : 2.2f);

            // Sol devlet arması şeridi
            var barGo = new GameObject("FactionBar");
            barGo.transform.SetParent(cGo.transform, false);
            var barImg = barGo.AddComponent<Image>();
            barImg.color = new Color(factionColor.r, factionColor.g, factionColor.b, 0.94f);
            var barRt = barGo.GetComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0f, 0f);
            barRt.anchorMax = new Vector2(0f, 1f);
            barRt.offsetMin = new Vector2(3f, 3f);
            barRt.offsetMax = new Vector2(isVillage ? 9f : 12f, -3f);

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Ana yerleşim adı
            var txtGo = new GameObject("Title");
            txtGo.transform.SetParent(cGo.transform, false);
            var txt = txtGo.AddComponent<Text>();
            txt.font = font;
            txt.text = settlementName;
            txt.fontSize = isVillage ? 18 : (isMajorCity ? 23 : 20);
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.color = isVillage
                ? new Color(0.90f, 0.86f, 0.76f, 1f)
                : new Color(0.97f, 0.91f, 0.74f, 1f);
            var shadow = txtGo.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.92f);
            shadow.effectDistance = new Vector2(1.2f, -1.2f);

            var txtRt = txtGo.GetComponent<RectTransform>();
            txtRt.anchorMin = new Vector2(0f, string.IsNullOrEmpty(subtitle) ? 0f : 0.34f);
            txtRt.anchorMax = new Vector2(1f, 1f);
            txtRt.offsetMin = new Vector2(isVillage ? 12f : 16f, 1f);
            txtRt.offsetMax = new Vector2(-6f, -1f);

            // Alt başlık (devlet veya köy türü)
            if (!string.IsNullOrEmpty(subtitle))
            {
                var subGo = new GameObject("Subtitle");
                subGo.transform.SetParent(cGo.transform, false);
                var sub = subGo.AddComponent<Text>();
                sub.font = font;
                sub.text = subtitle;
                sub.fontSize = isMajorCity ? 12 : 11;
                sub.fontStyle = FontStyle.Normal;
                sub.alignment = TextAnchor.MiddleCenter;
                sub.horizontalOverflow = HorizontalWrapMode.Overflow;
                sub.color = new Color(0.76f, 0.71f, 0.60f, 0.92f);
                var subRt = subGo.GetComponent<RectTransform>();
                subRt.anchorMin = new Vector2(0f, 0f);
                subRt.anchorMax = new Vector2(1f, 0.38f);
                subRt.offsetMin = new Vector2(14f, 2f);
                subRt.offsetMax = new Vector2(-6f, 0f);
            }
        }

        private static void Stretch(RectTransform rt, float pad)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad, pad);
            rt.offsetMax = new Vector2(-pad, -pad);
        }

        private void LateUpdate()
        {
            if (_board == null) return;
            Camera cam = null;
            if (Application.isPlaying)
                cam = Camera.main;
#if UNITY_EDITOR
            else if (SceneView.lastActiveSceneView != null)
                cam = SceneView.lastActiveSceneView.camera;
#endif
            if (cam == null) return;

            // Kameraya dönük temiz billboard
            _board.rotation = Quaternion.LookRotation(_board.position - cam.transform.position, cam.transform.up);

            float dist = Vector3.Distance(cam.transform.position, _board.position);
            // Zarif, küçük ve çakışmayan mesafe ölçeklemesi!
            float baseScale = isVillage ? 0.017f : (isMajorCity ? 0.025f : 0.021f);
            float distFactor = Mathf.Clamp(dist / 95f, 0.52f, isMajorCity ? 3.2f : (isVillage ? 1.35f : 2.3f));
            _board.localScale = Vector3.one * (baseScale * distFactor);

            if (_group != null)
            {
                float fadeStart = isVillage ? 105f : (isMajorCity ? 950f : 420f);
                float fadeEnd   = isVillage ? 175f : (isMajorCity ? 1500f : 680f);
                _group.alpha = 1f - Mathf.InverseLerp(fadeStart, fadeEnd, dist);
            }
        }
    }
}
