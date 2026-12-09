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
            float w = isVillage ? 250f : (isMajorCity ? 340f : 290f);
            float h = isVillage ? 50f  : (isMajorCity ? 72f  : 60f);
            rt.sizeDelta = new Vector2(w, h);
            float baseScale = isVillage ? 0.032f : (isMajorCity ? 0.048f : 0.040f);
            cGo.transform.localScale = Vector3.one * baseScale;

            // Altın dış çerçeve (parşömen/Bannerlord madalyonu)
            var borderGo = new GameObject("GoldBorder");
            borderGo.transform.SetParent(cGo.transform, false);
            var borderImg = borderGo.AddComponent<Image>();
            borderImg.color = isVillage
                ? new Color(0.58f, 0.50f, 0.34f, 0.78f)
                : new Color(0.84f, 0.68f, 0.28f, 0.94f);
            Stretch(borderGo.GetComponent<RectTransform>(), 0f);

            // Koyu obsidyen / koyu deri zemin
            var bgGo = new GameObject("Bg");
            bgGo.transform.SetParent(cGo.transform, false);
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.color = isVillage
                ? new Color(0.10f, 0.085f, 0.065f, 0.82f)
                : new Color(0.08f, 0.055f, 0.040f, 0.90f);
            Stretch(bgGo.GetComponent<RectTransform>(), isVillage ? 2.5f : 3.5f);

            // Sol devlet arması şeridi
            var barGo = new GameObject("FactionBar");
            barGo.transform.SetParent(cGo.transform, false);
            var barImg = barGo.AddComponent<Image>();
            barImg.color = new Color(factionColor.r, factionColor.g, factionColor.b, 0.96f);
            var barRt = barGo.GetComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0f, 0f);
            barRt.anchorMax = new Vector2(0f, 1f);
            barRt.offsetMin = new Vector2(4f, 4f);
            barRt.offsetMax = new Vector2(isVillage ? 13f : 18f, -4f);

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Ana yerleşim adı (Türkçe karakter tam destekli!)
            var txtGo = new GameObject("Title");
            txtGo.transform.SetParent(cGo.transform, false);
            var txt = txtGo.AddComponent<Text>();
            txt.font = font;
            txt.text = settlementName;
            txt.fontSize = isVillage ? 23 : (isMajorCity ? 30 : 26);
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.color = isVillage
                ? new Color(0.92f, 0.88f, 0.78f, 1f)
                : new Color(0.99f, 0.93f, 0.74f, 1f);
            var shadow = txtGo.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.92f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);

            var txtRt = txtGo.GetComponent<RectTransform>();
            txtRt.anchorMin = new Vector2(0f, string.IsNullOrEmpty(subtitle) ? 0f : 0.34f);
            txtRt.anchorMax = new Vector2(1f, 1f);
            txtRt.offsetMin = new Vector2(isVillage ? 16f : 22f, 2f);
            txtRt.offsetMax = new Vector2(-8f, -2f);

            // Alt başlık (devlet veya köy türü)
            if (!string.IsNullOrEmpty(subtitle))
            {
                var subGo = new GameObject("Subtitle");
                subGo.transform.SetParent(cGo.transform, false);
                var sub = subGo.AddComponent<Text>();
                sub.font = font;
                sub.text = subtitle;
                sub.fontSize = isMajorCity ? 16 : 14;
                sub.fontStyle = FontStyle.Normal;
                sub.alignment = TextAnchor.MiddleCenter;
                sub.horizontalOverflow = HorizontalWrapMode.Overflow;
                sub.color = new Color(0.80f, 0.75f, 0.62f, 0.95f);
                var subRt = subGo.GetComponent<RectTransform>();
                subRt.anchorMin = new Vector2(0f, 0f);
                subRt.anchorMax = new Vector2(1f, 0.40f);
                subRt.offsetMin = new Vector2(20f, 3f);
                subRt.offsetMax = new Vector2(-8f, 0f);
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
            // Mesafeye göre okunaklı ölçekleme + uzaklaştıkça köy isimlerini yumuşakça gizle (kalabalık yapmasın!)
            float baseScale = isVillage ? 0.024f : (isMajorCity ? 0.036f : 0.030f);
            float distFactor = Mathf.Clamp(dist / 78f, 0.55f, isMajorCity ? 4.4f : (isVillage ? 1.8f : 3.2f));
            _board.localScale = Vector3.one * (baseScale * distFactor);

            if (_group != null)
            {
                float fadeStart = isVillage ? 160f : (isMajorCity ? 1200f : 650f);
                float fadeEnd   = isVillage ? 280f : (isMajorCity ? 1850f : 980f);
                _group.alpha = 1f - Mathf.InverseLerp(fadeStart, fadeEnd, dist);
            }
        }
    }
}
