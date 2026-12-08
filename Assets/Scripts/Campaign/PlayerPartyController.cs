using UnityEngine;
using UnityEngine.EventSystems;

namespace Fetih.Campaign
{
    /// <summary>
    /// Sefer haritasında Sultan II. Murad / Fatih Sultan Mehmed birliğini yönetir.
    /// - Sol tıkla hedefe yürü (Bannerlord tarzı)
    /// - Veya WASD ile doğrudan serbest sürüş
    /// - Denizden geçmez, dik dağ yamaçlarında gerçekçi olarak yavaşlar
    /// </summary>
    public class PlayerPartyController : MonoBehaviour
    {
        [Header("Referanslar")]
        public Terrain terrain;
        public Camera mainCamera;
        public Transform visualRoot;
        public Transform destinationMarker;
        public ParticleSystem dustParticles;

        [Header("Hareket")]
        public float baseMoveSpeed = 36f;
        public float turnSpeed = 10f;
        public float maxClimbSlopeDeg = 46f;
        public float seaMargin = 0.6f;

        [Header("Durum")]
        public float timeScale = 1f;
        public CityMarker nearbyCity;
        public CityMarker selectedCity;

        private Vector3 _destination;
        private bool _hasDestination;
        private float _bobTimer;
        private CityMarker[] _allCities;

        private void Start()
        {
            if (mainCamera == null) mainCamera = Camera.main;
            _allCities = FindObjectsByType<CityMarker>(FindObjectsSortMode.None);
            SnapToGround();
            if (destinationMarker != null) destinationMarker.gameObject.SetActive(false);
        }

        private void Update()
        {
            HandleTimeShortcuts();
            HandleClickMove();
            UpdateMovement();
            DetectNearbyCity();
        }

        private void HandleTimeShortcuts()
        {
            if (Input.GetKeyDown(KeyCode.Space))
                timeScale = timeScale > 0f ? 0f : 1f;
            if (Input.GetKeyDown(KeyCode.Alpha1)) timeScale = 1f;
            if (Input.GetKeyDown(KeyCode.Alpha2)) timeScale = 2f;
            if (Input.GetKeyDown(KeyCode.Alpha3)) timeScale = 4f;
        }

        private void HandleClickMove()
        {
            if (!Input.GetMouseButtonDown(0)) return;
            if (CampaignHUD.IsPointerOverHUD()) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            if (mainCamera == null) return;

            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            if (!Physics.Raycast(ray, out RaycastHit hit, 2500f)) return;

            // Şehir tıklandıysa hedef o şehir olsun
            CityMarker city = hit.collider.GetComponentInParent<CityMarker>();
            if (city != null)
            {
                selectedCity = city;
                SetDestination(city.transform.position);
                if (timeScale <= 0f) timeScale = 1f;
                return;
            }

            // Kara üzerine tıklandıysa oraya git
            if (IsWalkable(hit.point.x, hit.point.z))
            {
                selectedCity = null;
                SetDestination(hit.point);
                if (timeScale <= 0f) timeScale = 1f;
            }
        }

        public void SetDestination(Vector3 worldPos)
        {
            _destination = worldPos;
            _destination.y = SampleY(worldPos.x, worldPos.z);
            _hasDestination = true;
            if (destinationMarker != null)
            {
                destinationMarker.position = _destination + Vector3.up * 0.6f;
                destinationMarker.gameObject.SetActive(true);
            }
        }

        private void UpdateMovement()
        {
            float dt = Time.deltaTime;
            Vector3 moveDir = Vector3.zero;

            // 1) WASD ile doğrudan kontrol (kamera yönüne göre)
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            if (Mathf.Abs(h) > 0.05f || Mathf.Abs(v) > 0.05f)
            {
                _hasDestination = false;
                if (destinationMarker != null) destinationMarker.gameObject.SetActive(false);

                Vector3 camFwd = mainCamera != null ? mainCamera.transform.forward : Vector3.forward;
                camFwd.y = 0f; camFwd.Normalize();
                Vector3 camRight = new Vector3(camFwd.z, 0f, -camFwd.x);
                moveDir = (camFwd * v + camRight * h).normalized;
                if (timeScale <= 0f) timeScale = 1f;
            }
            // 2) Tıklanan hedefe doğru yürüyüş
            else if (_hasDestination && timeScale > 0f)
            {
                Vector3 toDest = _destination - transform.position;
                toDest.y = 0f;
                if (toDest.magnitude < 2.2f)
                {
                    _hasDestination = false;
                    if (destinationMarker != null) destinationMarker.gameObject.SetActive(false);
                }
                else
                {
                    moveDir = toDest.normalized;
                }
            }

            if (moveDir.sqrMagnitude > 0.001f && timeScale > 0f)
            {
                float slopeDeg = SampleSlopeDeg(transform.position.x, transform.position.z);
                float terrainFactor = Mathf.Lerp(1.0f, 0.42f, Mathf.InverseLerp(8f, maxClimbSlopeDeg, slopeDeg));
                float step = baseMoveSpeed * terrainFactor * timeScale * dt;

                Vector3 nextPos = transform.position + moveDir * step;
                if (IsWalkable(nextPos.x, nextPos.z))
                {
                    nextPos.y = SampleY(nextPos.x, nextPos.z);
                    transform.position = nextPos;
                }
                else
                {
                    // Kıyı boyunca kayarak ilerlemeyi dene
                    Vector3 slideX = new Vector3(transform.position.x + moveDir.x * step, 0f, transform.position.z);
                    Vector3 slideZ = new Vector3(transform.position.x, 0f, transform.position.z + moveDir.z * step);
                    if (IsWalkable(slideX.x, slideX.z))
                    {
                        slideX.y = SampleY(slideX.x, slideX.z);
                        transform.position = slideX;
                    }
                    else if (IsWalkable(slideZ.x, slideZ.z))
                    {
                        slideZ.y = SampleY(slideZ.x, slideZ.z);
                        transform.position = slideZ;
                    }
                    else
                    {
                        _hasDestination = false;
                        if (destinationMarker != null) destinationMarker.gameObject.SetActive(false);
                    }
                }

                Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * dt);

                // Hafif at yürüyüşü salınımı ve nal tozu
                if (visualRoot != null)
                {
                    _bobTimer += dt * 11f * Mathf.Clamp(timeScale, 1f, 2.5f);
                    visualRoot.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(_bobTimer)) * 0.45f, 0f);
                }
                if (dustParticles != null && !dustParticles.isEmitting) dustParticles.Play();
            }
            else
            {
                if (visualRoot != null)
                    visualRoot.localPosition = Vector3.Lerp(visualRoot.localPosition, Vector3.zero, dt * 8f);
                if (dustParticles != null && dustParticles.isEmitting) dustParticles.Stop();
            }
        }

        private void DetectNearbyCity()
        {
            nearbyCity = null;
            if (_allCities == null) return;
            float best = 18f;
            foreach (var c in _allCities)
            {
                if (c == null) continue;
                float d = Vector3.Distance(transform.position, c.transform.position);
                if (d < best) { best = d; nearbyCity = c; }
            }
        }

        public bool IsWalkable(float x, float z)
        {
            if (x < 10f || x > CampaignData.TerrainWidth - 10f || z < 10f || z > CampaignData.TerrainLength - 10f)
                return false;
            float y = SampleY(x, z);
            if (y < CampaignData.SeaLevelY + seaMargin) return false;
            if (SampleSlopeDeg(x, z) > maxClimbSlopeDeg) return false;
            return true;
        }

        private float SampleY(float x, float z)
        {
            if (terrain == null) return CampaignData.SeaLevelY + 2f;
            return terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y;
        }

        private float SampleSlopeDeg(float x, float z)
        {
            if (terrain == null || terrain.terrainData == null) return 0f;
            float nx = Mathf.Clamp01((x - terrain.transform.position.x) / terrain.terrainData.size.x);
            float nz = Mathf.Clamp01((z - terrain.transform.position.z) / terrain.terrainData.size.z);
            return terrain.terrainData.GetSteepness(nx, nz);
        }

        private void SnapToGround()
        {
            Vector3 p = transform.position;
            p.y = SampleY(p.x, p.z);
            transform.position = p;
        }
    }
}
