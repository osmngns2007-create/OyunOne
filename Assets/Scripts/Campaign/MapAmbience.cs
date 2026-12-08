using UnityEngine;

namespace Fetih.Campaign
{
    /// <summary>
    /// Haritayı canlandıran hafif atmosfer efektleri:
    /// - Süzülen Akdeniz bulutları
    /// - Marmara ve Boğaz üzerinde dönen martılar
    /// - Denizde dalgalanan Osmanlı kadırgaları
    /// - Günün saati aydınlatma geçişi (Sabah / Öğle / İkindi / Gün Batımı)
    /// </summary>
    public class MapAmbience : MonoBehaviour
    {
        [Header("Referanslar")]
        public Light sunLight;
        public Transform cloudsRoot;
        public Transform shipsRoot;
        public Transform birdsRoot;

        public enum TimePreset { Morning, Noon, GoldenHour, Sunset }
        public TimePreset currentPreset = TimePreset.GoldenHour;

        private Transform[] _clouds;
        private Transform[] _ships;
        private Vector3[] _shipBasePos;
        private Transform[] _birds;
        private Vector3[] _birdCenters;
        private float[] _birdRadii;

        private void Start()
        {
            if (cloudsRoot != null)
            {
                _clouds = new Transform[cloudsRoot.childCount];
                for (int i = 0; i < _clouds.Length; i++) _clouds[i] = cloudsRoot.GetChild(i);
            }
            if (shipsRoot != null)
            {
                _ships = new Transform[shipsRoot.childCount];
                _shipBasePos = new Vector3[_ships.Length];
                for (int i = 0; i < _ships.Length; i++)
                {
                    _ships[i] = shipsRoot.GetChild(i);
                    _shipBasePos[i] = _ships[i].position;
                }
            }
            if (birdsRoot != null)
            {
                _birds = new Transform[birdsRoot.childCount];
                _birdCenters = new Vector3[_birds.Length];
                _birdRadii = new float[_birds.Length];
                for (int i = 0; i < _birds.Length; i++)
                {
                    _birds[i] = birdsRoot.GetChild(i);
                    _birdCenters[i] = _birds[i].position;
                    _birdRadii[i] = 18f + (i % 5) * 7f;
                }
            }
            ApplyTimePreset(currentPreset);
        }

        private void Update()
        {
            float t = Time.time;
            float dt = Time.deltaTime;

            // Süzülen bulutlar
            if (_clouds != null)
            {
                for (int i = 0; i < _clouds.Length; i++)
                {
                    var c = _clouds[i];
                    if (c == null) continue;
                    Vector3 p = c.position;
                    p.x += (3.5f + (i % 4) * 1.1f) * dt;
                    if (p.x > CampaignData.TerrainWidth + 180f) p.x = -180f;
                    c.position = p;
                }
            }

            // Marmara ve Çanakkale'de dalgalanan Osmanlı kadırgaları
            if (_ships != null)
            {
                for (int i = 0; i < _ships.Length; i++)
                {
                    var s = _ships[i];
                    if (s == null) continue;
                    float ph = i * 1.13f;
                    Vector3 p = _shipBasePos[i];
                    p.y += Mathf.Sin(t * 1.7f + ph) * 0.22f;
                    s.position = p;
                    Vector3 e = s.eulerAngles;
                    s.rotation = Quaternion.Euler(Mathf.Sin(t * 1.2f + ph) * 2.5f, e.y, Mathf.Cos(t * 1.5f + ph) * 3.2f);
                }
            }

            // Dönen martı / kartal sürüleri
            if (_birds != null)
            {
                for (int i = 0; i < _birds.Length; i++)
                {
                    var b = _birds[i];
                    if (b == null) continue;
                    float a = t * (0.28f + (i % 3) * 0.06f) + i * 1.3f;
                    float r = _birdRadii[i];
                    Vector3 c = _birdCenters[i];
                    Vector3 pos = new Vector3(
                        c.x + Mathf.Cos(a) * r,
                        c.y + Mathf.Sin(t * 1.4f + i) * 1.2f,
                        c.z + Mathf.Sin(a) * r
                    );
                    b.position = pos;
                    b.rotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, Mathf.Sin(t * 8f + i) * 12f);
                }
            }
        }

        public void CycleTimePreset()
        {
            currentPreset = (TimePreset)(((int)currentPreset + 1) % 4);
            ApplyTimePreset(currentPreset);
        }

        public string PresetLabel() => currentPreset switch
        {
            TimePreset.Morning    => "☀ Sabah",
            TimePreset.Noon       => "☀ Öğle",
            TimePreset.GoldenHour => "🌅 İkindi (Altın)",
            TimePreset.Sunset     => "🌇 Gün Batımı",
            _ => "☀ İkindi"
        };

        public void ApplyTimePreset(TimePreset preset)
        {
            currentPreset = preset;
            if (sunLight == null) return;
            switch (preset)
            {
                case TimePreset.Morning:
                    sunLight.transform.rotation = Quaternion.Euler(26f, 62f, 0f);
                    sunLight.color = new Color(1.0f, 0.94f, 0.84f);
                    sunLight.intensity = 1.38f;
                    RenderSettings.fogColor = new Color(0.73f, 0.80f, 0.85f);
                    RenderSettings.ambientSkyColor = new Color(0.42f, 0.54f, 0.70f);
                    break;
                case TimePreset.Noon:
                    sunLight.transform.rotation = Quaternion.Euler(54f, -22f, 0f);
                    sunLight.color = new Color(1.0f, 0.97f, 0.91f);
                    sunLight.intensity = 1.55f;
                    RenderSettings.fogColor = new Color(0.70f, 0.79f, 0.86f);
                    RenderSettings.ambientSkyColor = new Color(0.48f, 0.60f, 0.76f);
                    break;
                case TimePreset.GoldenHour:
                    sunLight.transform.rotation = Quaternion.Euler(31f, -48f, 0f);
                    sunLight.color = new Color(1.0f, 0.90f, 0.75f);
                    sunLight.intensity = 1.45f;
                    RenderSettings.fogColor = new Color(0.72f, 0.77f, 0.80f);
                    RenderSettings.ambientSkyColor = new Color(0.42f, 0.54f, 0.68f);
                    break;
                case TimePreset.Sunset:
                    sunLight.transform.rotation = Quaternion.Euler(14f, -72f, 0f);
                    sunLight.color = new Color(1.0f, 0.68f, 0.44f);
                    sunLight.intensity = 1.35f;
                    RenderSettings.fogColor = new Color(0.68f, 0.54f, 0.48f);
                    RenderSettings.ambientSkyColor = new Color(0.36f, 0.35f, 0.50f);
                    break;
            }
        }
    }
}
