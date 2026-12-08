using UnityEngine;

namespace Fetih.Campaign
{
    /// <summary>
    /// Sefer haritasında şehirler arasında canlı olarak devriye gezen Osmanlı, Akkoyunlu,
    /// Karaman, Candar, Bizans ve Venedik süvari birlikleri / İpek Yolu kervanları.
    /// </summary>
    public class MapPatrolParty : MonoBehaviour
    {
        public Terrain terrain;
        public Vector3 pointA;
        public Vector3 pointB;
        public float speed = 14f;
        public string label = "Akıncı Birliği";

        private bool _toB = true;
        private float _bob;

        private void Start()
        {
            if (terrain == null) terrain = FindFirstObjectByType<Terrain>();
            Snap();
        }

        private void Update()
        {
            Vector3 target = _toB ? pointB : pointA;
            Vector3 diff = target - transform.position;
            diff.y = 0f;
            if (diff.magnitude < 3.5f)
            {
                _toB = !_toB;
                return;
            }
            Vector3 dir = diff.normalized;
            Vector3 next = transform.position + dir * (speed * Time.deltaTime);
            if (terrain != null)
            {
                float y = terrain.SampleHeight(next) + terrain.transform.position.y;
                next.y = Mathf.Max(y, CampaignData.SeaLevelY + 0.35f);
            }
            transform.position = next;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir, Vector3.up), 6f * Time.deltaTime);
            _bob += Time.deltaTime * 10f;
            if (transform.childCount > 0)
                transform.GetChild(0).localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(_bob)) * 0.28f, 0f);
        }

        private void Snap()
        {
            if (terrain == null) return;
            Vector3 p = transform.position;
            p.y = Mathf.Max(terrain.SampleHeight(p) + terrain.transform.position.y, CampaignData.SeaLevelY + 0.35f);
            transform.position = p;
        }
    }
}
