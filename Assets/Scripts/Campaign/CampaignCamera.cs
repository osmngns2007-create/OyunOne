using UnityEngine;

namespace Fetih.Campaign
{
    /// <summary>
    /// Mount & Blade: Bannerlord tarzı Sefer Haritası Kamerası.
    /// - Mouse tekerleği: yakınlaş/uzaklaş (otomatik eğim açısı)
    /// - Sağ tık sürükle veya Q/E: kamerayı döndür
    /// - Orta tık sürükle veya Ok tuşları: haritada serbest gez
    /// - F tuşu: Murad Han / Fatih karakterine odaklan ve takip et
    /// </summary>
    public class CampaignCamera : MonoBehaviour
    {
        [Header("Referanslar")]
        public Terrain terrain;
        public Transform followTarget;

        [Header("Mesafe ve Açı (Bannerlord Stili)")]
        public float distance = 85f;
        public float minDistance = 20f;
        public float maxDistance = 880f;
        public float minPitch = 26f;
        public float maxPitch = 68f;
        public float yaw = 0f;

        [Header("Hızlar")]
        public float zoomSpeed = 340f;
        public float rotateSpeed = 160f;
        public float keyRotateSpeed = 70f;
        public float panSpeed = 240f;
        public float smoothTime = 10f;

        private Vector3 _pivot;
        private Vector3 _desiredPivot;
        private float _desiredDistance;
        private float _desiredYaw;
        private bool _isFollowing = true;

        private void Start()
        {
            if (followTarget != null)
                _pivot = followTarget.position;
            else
                _pivot = CampaignData.LatLonToWorld(41.68f, 26.56f, terrain); // Edirne

            _desiredPivot = _pivot;
            _desiredDistance = distance;
            _desiredYaw = yaw;
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;

            // 1) Zoom (fare tekerleği)
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.0001f)
            {
                _desiredDistance -= scroll * zoomSpeed * (0.4f + _desiredDistance / 180f);
                _desiredDistance = Mathf.Clamp(_desiredDistance, minDistance, maxDistance);
            }

            // 2) Döndürme (Sağ tık sürükle veya Q / E)
            if (Input.GetMouseButton(1))
            {
                _desiredYaw += Input.GetAxis("Mouse X") * rotateSpeed * dt * 2.2f;
            }
            if (Input.GetKey(KeyCode.Q)) _desiredYaw -= keyRotateSpeed * dt;
            if (Input.GetKey(KeyCode.E)) _desiredYaw += keyRotateSpeed * dt;

            // 3) Serbest kaydırma (Orta tık veya Ok tuşları — takipten çıkar)
            Vector3 right = Quaternion.Euler(0f, _desiredYaw, 0f) * Vector3.right;
            Vector3 forward = Quaternion.Euler(0f, _desiredYaw, 0f) * Vector3.forward;

            float panScale = panSpeed * (0.35f + _desiredDistance / 160f) * dt;
            Vector3 panDelta = Vector3.zero;

            if (Input.GetKey(KeyCode.LeftArrow))  panDelta -= right * panScale;
            if (Input.GetKey(KeyCode.RightArrow)) panDelta += right * panScale;
            if (Input.GetKey(KeyCode.UpArrow))    panDelta += forward * panScale;
            if (Input.GetKey(KeyCode.DownArrow))  panDelta -= forward * panScale;

            if (Input.GetMouseButton(2))
            {
                panDelta -= right * (Input.GetAxis("Mouse X") * panScale * 1.4f);
                panDelta -= forward * (Input.GetAxis("Mouse Y") * panScale * 1.4f);
            }

            if (panDelta.sqrMagnitude > 0.0001f)
            {
                _isFollowing = false;
                _desiredPivot += panDelta;
            }

            // 4) F tuşuyla oyuncuya geri odaklan
            if (Input.GetKeyDown(KeyCode.F) && followTarget != null)
            {
                _isFollowing = true;
            }

            if (_isFollowing && followTarget != null)
            {
                _desiredPivot = followTarget.position;
            }

            // Harita sınırlarında tut
            _desiredPivot.x = Mathf.Clamp(_desiredPivot.x, 40f, CampaignData.TerrainWidth - 40f);
            _desiredPivot.z = Mathf.Clamp(_desiredPivot.z, 40f, CampaignData.TerrainLength - 40f);
            _desiredPivot.y = SampleGroundY(_desiredPivot.x, _desiredPivot.z);

            // Yumuşak geçiş
            float k = 1f - Mathf.Exp(-smoothTime * dt);
            _pivot = Vector3.Lerp(_pivot, _desiredPivot, k);
            distance = Mathf.Lerp(distance, _desiredDistance, k);
            yaw = Mathf.LerpAngle(yaw, _desiredYaw, k);

            // Zoom'a göre Bannerlord pitch açısı
            float zoomT = Mathf.InverseLerp(minDistance, maxDistance, distance);
            float pitch = Mathf.Lerp(minPitch, maxPitch, Mathf.SmoothStep(0f, 1f, zoomT));

            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 camPos = _pivot - (rot * Vector3.forward) * distance;

            // Kamera asla dağın veya denizin altına girmesin
            float minCamY = SampleGroundY(camPos.x, camPos.z) + 6f;
            if (camPos.y < minCamY) camPos.y = minCamY;

            transform.position = camPos;
            transform.LookAt(_pivot + Vector3.up * 2f);
        }

        public void FocusOn(Vector3 worldPos, float targetDistance = -1f)
        {
            _isFollowing = false;
            _desiredPivot = worldPos;
            if (targetDistance > 0f)
                _desiredDistance = Mathf.Clamp(targetDistance, minDistance, maxDistance);
        }

        public void FollowPlayer()
        {
            _isFollowing = true;
        }

        private float SampleGroundY(float x, float z)
        {
            if (terrain == null) return CampaignData.SeaLevelY;
            float h = terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y;
            return Mathf.Max(h, CampaignData.SeaLevelY);
        }
    }
}
