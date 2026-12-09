param(
  [string]$DemCacheDir = "C:\Users\Osman Güneş\.gemini\antigravity\brain\e97a2ba2-0c58-4c71-b6a9-3b83369b639b\scratch\dem_z8",
  [string]$ProjectRoot = "c:\Users\Osman Güneş\OneDrive\Desktop\OyunOne",
  [string]$PreviewPath = "C:\Users\Osman Güneş\.gemini\antigravity\brain\e97a2ba2-0c58-4c71-b6a9-3b83369b639b\scratch\real_earth_preview.png"
)

$MapDir = Join-Path $ProjectRoot "Assets\MapData"
$TexTerrain = Join-Path $ProjectRoot "Assets\Textures\Terrain"
$TexWater = Join-Path $ProjectRoot "Assets\Textures\Water"
$TexArch = Join-Path $ProjectRoot "Assets\Textures\Arch"
New-Item -ItemType Directory -Force $MapDir,$TexTerrain,$TexWater,$TexArch | Out-Null

$code = @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

public class RealEarthMapBaker {
    // World geographic bounds: Adriatic/Balkans -> Eastern Anatolia + Crimea & Sea of Azov (1432-1475 Fatih Era!)
    public const double LonMin = 19.0;
    public const double LonMax = 44.5;
    public const double LatMin = 34.5;
    public const double LatMax = 47.5;

    // Terrarium z=8 grid downloaded: X=[141..160] (20), Y=[89..102] (14)
    const int Z = 8;
    const int TileXMin = 141, TileXMax = 160;
    const int TileYMin = 89,  TileYMax = 102;
    const int GridW = (TileXMax - TileXMin + 1) * 256; // 5120
    const int GridH = (TileYMax - TileYMin + 1) * 256; // 3584

    static float Clamp01(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }
    static float Smooth(float t) { t = Clamp01(t); return t * t * (3f - 2f * t); }
    static float Lerp(float a, float b, float t) { return a + (b - a) * t; }
    static int Clamp255(int v) { return v < 0 ? 0 : (v > 255 ? 255 : v); }

    static float Hash(int x, int y) {
        int n = x * 374761393 + y * 668265263;
        n = (n ^ (n >> 13)) * 1274126177;
        return ((n ^ (n >> 16)) & 0x7fffffff) / 2147483647f;
    }
    static float Noise(float x, float y) {
        int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
        float xf = x - xi, yf = y - yi;
        float u = Smooth(xf), v = Smooth(yf);
        float a = Hash(xi, yi), b = Hash(xi + 1, yi), c = Hash(xi, yi + 1), d = Hash(xi + 1, yi + 1);
        return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
    }
    static float Fbm(float x, float y, int oct) {
        float sum = 0f, amp = 0.5f, f = 1f, norm = 0f;
        for (int i = 0; i < oct; i++) {
            sum += amp * Noise(x * f, y * f); norm += amp; f *= 2.04f; amp *= 0.5f;
        }
        return sum / norm;
    }

    static double LonToMercX(double lon) {
        return (lon + 180.0) / 360.0 * (1 << Z) * 256.0 - TileXMin * 256.0;
    }
    static double LatToMercY(double lat) {
        double rad = lat * Math.PI / 180.0;
        double ny = (1.0 - Math.Log(Math.Tan(rad) + 1.0 / Math.Cos(rad)) / Math.PI) / 2.0;
        return ny * (1 << Z) * 256.0 - TileYMin * 256.0;
    }

    static float SegDist(float px, float py, float ax, float ay, float bx, float by) {
        float vx = bx - ax, vy = by - ay;
        float l2 = vx * vx + vy * vy;
        float t = l2 < 1e-8f ? 0f : Clamp01(((px - ax) * vx + (py - ay) * vy) / l2);
        float dx = px - (ax + vx * t), dy = py - (ay + vy * t);
        return (float)Math.Sqrt(dx * dx + dy * dy);
    }

    // Major historical 1432 Imperial Roads (lat, lon pairs)
    static readonly double[][][] ROADS_LL = new double[][][] {
        // Via Militaris: Konstantiniyye -> Edirne -> Filibe -> Sofya -> Niş -> Semendire
        new[]{ new[]{41.01,28.95}, new[]{41.35,27.85}, new[]{41.68,26.56}, new[]{42.14,24.75}, new[]{42.70,23.32}, new[]{43.32,21.90}, new[]{44.15,21.25} },
        // Via Egnatia: Edirne -> Gelibolu / Edirne -> Selanik -> Üsküp / Ohri -> Akçahisar
        new[]{ new[]{41.68,26.56}, new[]{41.10,26.60}, new[]{40.41,26.67} },
        new[]{ new[]{41.68,26.56}, new[]{41.12,25.40}, new[]{40.95,24.40}, new[]{40.64,22.94}, new[]{41.12,20.80}, new[]{41.51,19.79} },
        // Yunanistan yolu: Selanik -> Teselya -> Atina -> Mistra
        new[]{ new[]{40.64,22.94}, new[]{39.64,22.42}, new[]{38.80,22.65}, new[]{37.98,23.73}, new[]{37.90,22.90}, new[]{37.07,22.37} },
        // Kuzey Balkan: Edirne -> Varna & Selanik -> Üsküp -> Novo Brdo -> Niş
        new[]{ new[]{41.68,26.56}, new[]{42.50,27.25}, new[]{43.21,27.91} },
        new[]{ new[]{40.64,22.94}, new[]{41.99,21.43}, new[]{42.62,21.43}, new[]{43.32,21.90} },
        // Anadolu İpek Yolu (Kuzey): Üsküdar -> İznik -> Bursa -> Ankara -> Amasya -> Sivas -> Erzincan -> Erzurum
        new[]{ new[]{41.02,29.06}, new[]{40.76,29.92}, new[]{40.43,29.72}, new[]{40.19,29.06} },
        new[]{ new[]{40.43,29.72}, new[]{39.78,30.52}, new[]{39.93,32.86}, new[]{40.65,35.83}, new[]{39.75,37.02}, new[]{39.75,39.49}, new[]{39.90,41.27} },
        // Karadeniz / Candar yolu: Ankara -> Kastamonu -> Sinop & Amasya -> Trabzon
        new[]{ new[]{39.93,32.86}, new[]{41.39,33.78}, new[]{42.03,35.15} },
        new[]{ new[]{40.65,35.83}, new[]{41.28,36.33}, new[]{40.98,37.88}, new[]{41.00,39.73} },
        // Batı Anadolu: Bursa -> Kütahya -> Manisa -> İzmir & Kütahya -> Konya -> Antalya
        new[]{ new[]{40.19,29.06}, new[]{39.42,29.98}, new[]{38.62,27.43}, new[]{38.42,27.13} },
        new[]{ new[]{39.42,29.98}, new[]{38.75,30.54}, new[]{37.87,32.49}, new[]{36.90,30.71} },
        // Orta -> Güney Anadolu (Gülek Boğazı): Ankara -> Konya -> Karaman -> Adana -> Maraş -> Halep
        new[]{ new[]{39.93,32.86}, new[]{38.80,32.65}, new[]{37.87,32.49}, new[]{37.18,33.22}, new[]{37.00,35.32}, new[]{37.58,36.94} },
        new[]{ new[]{37.00,35.32}, new[]{36.60,36.22}, new[]{36.20,37.13} },
        // İç -> Doğu Anadolu (Akkoyunlu yolu): Konya -> Kayseri -> Sivas & Kayseri -> Maraş -> Harput -> Diyarbakır -> Mardin & Diyarbakır -> Van
        new[]{ new[]{37.87,32.49}, new[]{38.73,35.48}, new[]{39.75,37.02} },
        new[]{ new[]{38.73,35.48}, new[]{37.58,36.94}, new[]{38.35,38.31}, new[]{38.70,39.25}, new[]{37.91,40.23}, new[]{37.31,40.74} },
        new[]{ new[]{39.75,39.49}, new[]{38.70,39.25} },
        new[]{ new[]{37.91,40.23}, new[]{38.40,42.10}, new[]{38.50,43.37} },
        // Kırım & Kuzey Karadeniz Toprak Kervan Yolları (Varna -> Akkerman -> Orkapı -> Bahçesaray -> Kefe -> Kerç -> Azak!)
        new[]{ new[]{43.21,27.91}, new[]{44.20,28.55}, new[]{45.25,28.95}, new[]{46.20,30.35}, new[]{46.65,32.60}, new[]{46.15,33.68}, new[]{45.19,33.36}, new[]{44.76,33.86}, new[]{45.03,35.38}, new[]{45.35,36.47} },
        new[]{ new[]{46.15,33.68}, new[]{46.85,35.40}, new[]{47.10,37.55}, new[]{47.10,39.42} },
    };

    // Major real rivers (lat, lon polylines for riverbed carving & lush riparian banks)
    static readonly double[][][] RIVERS_LL = new double[][][] {
        new[]{ new[]{44.65,21.20}, new[]{44.65,22.55}, new[]{43.98,22.88}, new[]{43.75,24.40}, new[]{43.88,26.00}, new[]{44.20,27.60}, new[]{45.22,28.85}, new[]{45.25,29.65} }, // Tuna (Danube -> Delta!)
        new[]{ new[]{42.20,23.90}, new[]{42.14,24.75}, new[]{41.98,25.60}, new[]{41.68,26.56}, new[]{41.20,26.40}, new[]{40.72,26.05} }, // Meriç
        new[]{ new[]{42.60,26.25}, new[]{42.15,26.55}, new[]{41.68,26.56} }, // Tunca
        new[]{ new[]{42.00,21.43}, new[]{41.45,22.15}, new[]{41.00,22.52}, new[]{40.52,22.72} }, // Vardar
        new[]{ new[]{42.50,23.10}, new[]{41.80,23.15}, new[]{41.25,23.35}, new[]{40.78,23.85} }, // Struma
        new[]{ new[]{39.75,21.65}, new[]{39.64,22.42}, new[]{39.92,22.72} }, // Peneios
        new[]{ new[]{39.35,31.15}, new[]{39.98,31.40}, new[]{40.05,30.25}, new[]{40.75,30.40}, new[]{41.13,30.65} }, // Sakarya
        new[]{ new[]{39.85,37.80}, new[]{39.72,37.00}, new[]{38.95,35.50}, new[]{38.75,34.40}, new[]{39.50,33.45}, new[]{40.65,34.45}, new[]{41.15,35.40}, new[]{41.73,35.95} }, // Kızılırmak
        new[]{ new[]{40.30,37.30}, new[]{40.65,35.83}, new[]{40.95,36.45}, new[]{41.38,36.65} }, // Yeşilırmak
        new[]{ new[]{38.95,29.20}, new[]{38.58,28.10}, new[]{38.64,27.40}, new[]{38.55,26.82} }, // Gediz
        new[]{ new[]{38.10,29.85}, new[]{37.88,28.80}, new[]{37.82,27.80}, new[]{37.55,27.20} }, // Büyük Menderes
        new[]{ new[]{38.10,35.60}, new[]{37.45,35.45}, new[]{37.00,35.32}, new[]{36.73,34.88} }, // Seyhan
        new[]{ new[]{38.20,37.20}, new[]{37.58,36.85}, new[]{37.02,35.82}, new[]{36.57,35.55} }, // Ceyhan
        new[]{ new[]{39.95,41.10}, new[]{39.75,39.49}, new[]{39.25,38.55}, new[]{38.75,38.75}, new[]{37.90,38.90}, new[]{37.15,37.98}, new[]{36.45,38.12}, new[]{35.85,38.60}, new[]{34.80,40.40} }, // Fırat
        new[]{ new[]{39.65,43.10}, new[]{39.10,41.95}, new[]{38.80,40.50}, new[]{38.75,39.20} }, // Murat Nehri
        new[]{ new[]{38.35,39.75}, new[]{37.91,40.25}, new[]{37.75,41.15}, new[]{37.33,42.18}, new[]{36.70,42.85}, new[]{35.60,43.25} }, // Dicle
        new[]{ new[]{39.55,41.55}, new[]{40.05,42.80}, new[]{40.12,44.20} }, // Aras
        new[]{ new[]{47.45,29.15}, new[]{46.85,29.65}, new[]{46.30,30.28} }, // Dinyester (Akkerman!)
        new[]{ new[]{47.45,34.85}, new[]{46.95,33.65}, new[]{46.60,32.55} }, // Dinyeper (Özü!)
        new[]{ new[]{47.45,40.80}, new[]{47.22,39.75}, new[]{47.12,39.32} }, // Don (Azak!)
    };

    // Major 1432-1475 Cities for Bannerlord-style surrounding farmland patchwork (lat, lon, farmRadiusDeg)
    static readonly double[][] FARM_CENTERS_LL = new double[][] {
        new[]{41.00,28.88,0.22}, new[]{41.72,26.74,0.34}, new[]{40.19,29.06,0.32}, new[]{40.64,22.94,0.28},
        new[]{42.14,24.75,0.28}, new[]{42.70,23.32,0.26}, new[]{43.32,21.90,0.26}, new[]{41.99,21.43,0.24},
        new[]{39.93,32.86,0.34}, new[]{37.87,32.49,0.38}, new[]{38.73,35.48,0.30}, new[]{40.65,35.83,0.26},
        new[]{39.75,37.02,0.26}, new[]{38.62,27.43,0.30}, new[]{38.42,27.13,0.24}, new[]{37.00,35.32,0.36},
        new[]{37.58,36.94,0.24}, new[]{36.20,37.13,0.34}, new[]{37.84,39.96,0.34}, new[]{39.75,39.49,0.26},
        new[]{39.90,41.27,0.26}, new[]{38.70,39.25,0.24}, new[]{38.50,43.58,0.22}, new[]{41.00,39.73,0.22},
        new[]{41.39,33.78,0.24}, new[]{39.42,29.98,0.26}, new[]{36.90,30.71,0.24}, new[]{37.98,23.73,0.22},
        new[]{44.76,33.86,0.28}, new[]{45.03,35.38,0.24}, new[]{46.20,30.35,0.26}, new[]{47.10,39.42,0.26},
    };

    // Real Major Lakes: (lat, lon, rxDegLon, ryDegLat, isSaltLake)
    static readonly double[][] LAKES_LL = new double[][] {
        new[]{ 41.05, 20.72, 0.12, 0.14, 0 }, // Ohri
        new[]{ 40.91, 21.02, 0.10, 0.10, 0 }, // Prespa
        new[]{ 40.43, 29.52, 0.19, 0.06, 0 }, // İznik
        new[]{ 40.17, 28.60, 0.12, 0.06, 0 }, // Ulubat
        new[]{ 40.20, 27.97, 0.11, 0.07, 0 }, // Manyas
        new[]{ 37.78, 31.52, 0.18, 0.17, 0 }, // Beyşehir
        new[]{ 38.05, 30.88, 0.11, 0.21, 0 }, // Eğirdir
        new[]{ 37.73, 30.18, 0.11, 0.09, 0 }, // Burdur
        new[]{ 38.78, 33.42, 0.34, 0.36, 1 }, // Tuz Gölü (crystalline salt lake!)
        new[]{ 38.62, 42.90, 0.62, 0.34, 0 }, // Van Gölü (massive volcanic lake!)
        new[]{ 38.48, 39.42, 0.11, 0.04, 0 }, // Hazar Gölü
    };

    // Map real SRTM elevation (meters) -> PLAYABLE BANNERLORD proportions (TerrainHeight = 40m, SeaLevel = 10m)
    public const float TerrainHeight = 40f;
    public const float SeaLevelY = 10f;
    static float RealMetersToUnityY(float m) {
        if (m <= 0f) {
            float d = Clamp01(-m / 2400f);
            return SeaLevelY - (float)Math.Pow(d, 0.55) * 9.2f - (m < -0.1f ? 0.25f : 0f);
        }
        // Game-design relief curve:
        // - Lowlands & valleys (0..650m): wide, flat, super playable plains (+0.2m..+4.2m)
        // - Rolling hills & Anatolian plateau (650..1800m): gentle navigable uplands (+4.2m..+13.5m)
        // - Major mountain ranges (1800..3200m): majestic scenic ridges (+13.5m..+22.5m)
        // - Extreme peaks (3200..5137m): soft compression cap (+22.5m..+27.5m — NEVER oversized!)
        float low  = Math.Min(m, 650f) / 650f * 3.8f;
        float mid  = Clamp01((m - 650f) / 1350f);
        float high = Clamp01((m - 2000f) / 3200f);
        float rise = low + (float)Math.Pow(mid, 1.15) * 10.2f + (float)Math.Pow(high, 0.72) * 13.5f;
        return SeaLevelY + 0.18f + rise;
    }

    public static string BakeAll(string cacheDir, string projectRoot, string previewPath) {
        string mapDir = Path.Combine(projectRoot, "Assets", "MapData");
        string texTerrain = Path.Combine(projectRoot, "Assets", "Textures", "Terrain");

        // 1) Load all 220 real NASA SRTM/GEBCO Terrarium z=8 tiles into float[GridW * GridH]
        float[] rawDem = new float[GridW * GridH];
        Parallel.For(TileYMin, TileYMax + 1, ty => {
            for (int tx = TileXMin; tx <= TileXMax; tx++) {
                string path = Path.Combine(cacheDir, string.Format("z{0}_{1}_{2}.png", Z, tx, ty));
                if (!File.Exists(path)) continue;
                using (var bmp = new Bitmap(path)) {
                    var rect = new Rectangle(0, 0, 256, 256);
                    var data = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
                    int stride = data.Stride;
                    byte[] buf = new byte[stride * 256];
                    Marshal.Copy(data.Scan0, buf, 0, buf.Length);
                    bmp.UnlockBits(data);
                    int ox = (tx - TileXMin) * 256;
                    int oy = (ty - TileYMin) * 256;
                    for (int y = 0; y < 256; y++) {
                        int dstRow = (oy + y) * GridW + ox;
                        int srcRow = y * stride;
                        for (int x = 0; x < 256; x++) {
                            int b = buf[srcRow + x * 3];
                            int g = buf[srcRow + x * 3 + 1];
                            int r = buf[srcRow + x * 3 + 2];
                            // Terrarium decoding: meters = (R * 256 + G + B / 256) - 32768
                            float elevM = (r * 256f + g + b / 256f) - 32768f;
                            rawDem[dstRow + x] = elevM;
                        }
                    }
                }
            }
        });

        Func<double, double, float> SampleRawMeters = (lon, lat) => {
            double mx = LonToMercX(lon);
            double my = LatToMercY(lat);
            if (mx < 0) mx = 0; if (mx > GridW - 1.001) mx = GridW - 1.001;
            if (my < 0) my = 0; if (my > GridH - 1.001) my = GridH - 1.001;
            int x0 = (int)mx, y0 = (int)my;
            float fx = (float)(mx - x0), fy = (float)(my - y0);
            int r0 = y0 * GridW, r1 = (y0 + 1) * GridW;
            float a = rawDem[r0 + x0], b = rawDem[r0 + x0 + 1], c = rawDem[r1 + x0], d = rawDem[r1 + x0 + 1];
            return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
        };

        // 2) Resample real Earth into clean equirectangular working grid (2048 x 1024)
        const int W = 2048, H = 1024;
        float[] meters = new float[W * H];
        Parallel.For(0, H, y => {
            double lat = LatMax - ((double)y / (H - 1)) * (LatMax - LatMin);
            int row = y * W;
            for (int x = 0; x < W; x++) {
                double lon = LonMin + ((double)x / (W - 1)) * (LonMax - LonMin);
                meters[row + x] = SampleRawMeters(lon, lat);
            }
        });

        // 2b) 2-Pass Median & Coastal Spike Despiker — eliminates corrupted single-pixel SRTM spikes & coastal needles!
        for (int dp = 0; dp < 2; dp++) {
            float[] cleanM = (float[])meters.Clone();
            Parallel.For(1, H - 1, y => {
                float[] nb = new float[8];
                int row = y * W;
                for (int x = 1; x < W - 1; x++) {
                    int idx = row + x;
                    float c = meters[idx];
                    if (c <= 0f) continue;
                    nb[0] = meters[idx - W - 1]; nb[1] = meters[idx - W]; nb[2] = meters[idx - W + 1];
                    nb[3] = meters[idx - 1];                              nb[4] = meters[idx + 1];
                    nb[5] = meters[idx + W - 1]; nb[6] = meters[idx + W]; nb[7] = meters[idx + W + 1];
                    int waterN = 0; float maxLandN = 0f;
                    for (int k = 0; k < 8; k++) { if (nb[k] <= 0f) waterN++; else if (nb[k] > maxLandN) maxLandN = nb[k]; }
                    Array.Sort(nb);
                    float med = (nb[3] + nb[4]) * 0.5f;
                    // Isolated coastal pinnacle / 1-px island spike surrounded by water: clamp cleanly!
                    if (waterN >= 4 && c > 240f) {
                        cleanM[idx] = Math.Min(c, Math.Max(140f, maxLandN * 0.85f));
                    } else if (c > Math.Max(0f, med) + 210f && c > nb[6] + 150f) {
                        cleanM[idx] = Math.Max(0f, med) + 120f;
                    }
                }
            });
            meters = cleanM;
        }

        // Carve crisp open Bosphorus, Golden Horn & Dardanelles so narrow straits stay unmistakably navigable water!
        Action<double[][], double> carveStraitLL = (pts, radDeg) => {
            for (int i = 0; i < pts.Length - 1; i++) {
                double lat0 = pts[i][0], lon0 = pts[i][1], lat1 = pts[i+1][0], lon1 = pts[i+1][1];
                int yMin = Math.Max(0, (int)((LatMax - Math.Max(lat0, lat1) - radDeg * 1.5) / (LatMax - LatMin) * (H - 1)));
                int yMax = Math.Min(H - 1, (int)((LatMax - Math.Min(lat0, lat1) + radDeg * 1.5) / (LatMax - LatMin) * (H - 1)));
                int xMin = Math.Max(0, (int)((Math.Min(lon0, lon1) - radDeg * 1.5 - LonMin) / (LonMax - LonMin) * (W - 1)));
                int xMax = Math.Min(W - 1, (int)((Math.Max(lon0, lon1) + radDeg * 1.5 - LonMin) / (LonMax - LonMin) * (W - 1)));
                for (int y = yMin; y <= yMax; y++) {
                    double lat = LatMax - ((double)y / (H - 1)) * (LatMax - LatMin);
                    for (int x = xMin; x <= xMax; x++) {
                        double lon = LonMin + ((double)x / (W - 1)) * (LonMax - LonMin);
                        float d = SegDist((float)lon, (float)lat, (float)lon0, (float)lat0, (float)lon1, (float)lat1);
                        if (d < radDeg) {
                            float target = -45f * Smooth(1f - d / (float)radDeg) - 8f;
                            if (meters[y * W + x] > target) meters[y * W + x] = target;
                        }
                    }
                }
            }
        };
        // Reinforce solid dry European Historic Peninsula (Fatih / Sarayburnu) so Konstantiniyye sits unmistakably on its iconic triangular headland!
        for (int y = 0; y < H; y++) {
            double lat = LatMax - ((double)y / (H - 1)) * (LatMax - LatMin);
            if (lat < 40.94 || lat > 41.08) continue;
            for (int x = 0; x < W; x++) {
                double lon = LonMin + ((double)x / (W - 1)) * (LonMax - LonMin);
                if (lon < 28.60 || lon > 29.00) continue;
                double dPen = Math.Sqrt(Math.Pow((lon - 28.80) / 0.195, 2.0) + Math.Pow((lat - 41.012) / 0.058, 2.0));
                if (dPen < 1.0) {
                    float tP = Smooth(1f - (float)dPen);
                    float targetElev = 85f * tP + 25f;
                    if (meters[y * W + x] < targetElev) meters[y * W + x] = targetElev;
                }
            }
        }
        // Bosphorus (İstanbul Boğazı — net, açık boğaz kanalı!)
        carveStraitLL(new[]{ new[]{40.94,29.030}, new[]{41.05,29.055}, new[]{41.15,29.085}, new[]{41.25,29.135} }, 0.044);
        // Golden Horn (Haliç — Tarihi Yarımada ile Galata'yı kesin ayıran masmavi koy!)
        carveStraitLL(new[]{ new[]{41.068,29.025}, new[]{41.085,28.945}, new[]{41.102,28.880} }, 0.025);
        // Dardanelles (Çanakkale Boğazı)
        carveStraitLL(new[]{ new[]{40.02,26.18}, new[]{40.14,26.39}, new[]{40.32,26.62}, new[]{40.42,26.75} }, 0.042);
        // Kerch Strait (Kerç Boğazı — Kırım ile Azak Denizi geçidi!)
        carveStraitLL(new[]{ new[]{45.06,36.52}, new[]{45.28,36.60}, new[]{45.48,36.67} }, 0.044);

        // Compute soft lake mask + river mask + road mask on (W x H)
        float[] lakeMask = new float[W * H];
        float[] saltMask = new float[W * H];
        foreach (var lk in LAKES_LL) {
            double cLat = lk[0], cLon = lk[1], rx = lk[2], ry = lk[3];
            bool isSalt = lk[4] > 0.5;
            int yMin = Math.Max(0, (int)((LatMax - (cLat + ry * 1.5)) / (LatMax - LatMin) * (H - 1)));
            int yMax = Math.Min(H - 1, (int)((LatMax - (cLat - ry * 1.5)) / (LatMax - LatMin) * (H - 1)));
            int xMin = Math.Max(0, (int)((cLon - rx * 1.5 - LonMin) / (LonMax - LonMin) * (W - 1)));
            int xMax = Math.Min(W - 1, (int)((cLon + rx * 1.5 - LonMin) / (LonMax - LonMin) * (W - 1)));
            // Sample flat basin elevation from real SRTM at lake center
            int cx = Math.Max(0, Math.Min(W - 1, (int)((cLon - LonMin) / (LonMax - LonMin) * (W - 1))));
            int cy = Math.Max(0, Math.Min(H - 1, (int)((LatMax - cLat) / (LatMax - LatMin) * (H - 1))));
            float lakeElev = meters[cy * W + cx];
            for (int y = yMin; y <= yMax; y++) {
                double lat = LatMax - ((double)y / (H - 1)) * (LatMax - LatMin);
                for (int x = xMin; x <= xMax; x++) {
                    double lon = LonMin + ((double)x / (W - 1)) * (LonMax - LonMin);
                    double dx = (lon - cLon) / rx, dy = (lat - cLat) / ry;
                    float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                    // Detect actual flat lake surface in SRTM!
                    float elevDiff = Math.Abs(meters[y * W + x] - lakeElev);
                    float flatMatch = Smooth(1f - elevDiff / (isSalt ? 18f : 28f));
                    float shape = Smooth(1.18f - dist + (Noise(x * 0.08f, y * 0.08f) - 0.5f) * 0.25f);
                    float lm = shape * Math.Max(flatMatch, Smooth(0.75f - dist));
                    if (lm > lakeMask[y * W + x]) lakeMask[y * W + x] = lm;
                    if (isSalt && lm > saltMask[y * W + x]) saltMask[y * W + x] = lm;
                }
            }
        }

        float[] riverMask = new float[W * H];
        foreach (var rv in RIVERS_LL) {
            for (int s = 0; s < rv.Length - 1; s++) {
                double lat0 = rv[s][0], lon0 = rv[s][1], lat1 = rv[s+1][0], lon1 = rv[s+1][1];
                int yMin = Math.Max(0, (int)((LatMax - Math.Max(lat0, lat1) - 0.18) / (LatMax - LatMin) * (H - 1)));
                int yMax = Math.Min(H - 1, (int)((LatMax - Math.Min(lat0, lat1) + 0.18) / (LatMax - LatMin) * (H - 1)));
                int xMin = Math.Max(0, (int)((Math.Min(lon0, lon1) - 0.18 - LonMin) / (LonMax - LonMin) * (W - 1)));
                int xMax = Math.Min(W - 1, (int)((Math.Max(lon0, lon1) + 0.18 - LonMin) / (LonMax - LonMin) * (W - 1)));
                for (int y = yMin; y <= yMax; y++) {
                    double lat = LatMax - ((double)y / (H - 1)) * (LatMax - LatMin);
                    for (int x = xMin; x <= xMax; x++) {
                        int idx = y * W + x;
                        if (meters[idx] <= 0f) continue;
                        double lon = LonMin + ((double)x / (W - 1)) * (LonMax - LonMin);
                        float wx = (float)lon + (Noise(x * 0.05f, y * 0.05f) - 0.5f) * 0.08f;
                        float wy = (float)lat + (Noise(x * 0.05f + 19f, y * 0.05f + 11f) - 0.5f) * 0.08f;
                        float d = SegDist(wx, wy, (float)lon0, (float)lat0, (float)lon1, (float)lat1);
                        float v = Smooth(1f - d / 0.065f);
                        if (v > riverMask[idx]) riverMask[idx] = v;
                    }
                }
            }
        }

        float[] roadMask = new float[W * H];
        foreach (var rd in ROADS_LL) {
            for (int s = 0; s < rd.Length - 1; s++) {
                double lat0 = rd[s][0], lon0 = rd[s][1], lat1 = rd[s+1][0], lon1 = rd[s+1][1];
                int yMin = Math.Max(0, (int)((LatMax - Math.Max(lat0, lat1) - 0.15) / (LatMax - LatMin) * (H - 1)));
                int yMax = Math.Min(H - 1, (int)((LatMax - Math.Min(lat0, lat1) + 0.15) / (LatMax - LatMin) * (H - 1)));
                int xMin = Math.Max(0, (int)((Math.Min(lon0, lon1) - 0.15 - LonMin) / (LonMax - LonMin) * (W - 1)));
                int xMax = Math.Min(W - 1, (int)((Math.Max(lon0, lon1) + 0.15 - LonMin) / (LonMax - LonMin) * (W - 1)));
                for (int y = yMin; y <= yMax; y++) {
                    double lat = LatMax - ((double)y / (H - 1)) * (LatMax - LatMin);
                    for (int x = xMin; x <= xMax; x++) {
                        int idx = y * W + x;
                        if (meters[idx] <= 2f || lakeMask[idx] > 0.4f) continue;
                        double lon = LonMin + ((double)x / (W - 1)) * (LonMax - LonMin);
                        float wx = (float)lon + (Noise(x * 0.04f + 7f, y * 0.04f) - 0.5f) * 0.09f;
                        float wy = (float)lat + (Noise(x * 0.04f + 31f, y * 0.04f + 5f) - 0.5f) * 0.09f;
                        float d = SegDist(wx, wy, (float)lon0, (float)lat0, (float)lon1, (float)lat1);
                        float v = Smooth(1f - d / 0.026f);
                        if (v > roadMask[idx]) roadMask[idx] = v;
                    }
                }
            }
        }

        // Convert real meters -> Unity height [0..TerrainHeight] with 5-pass broad geological smoothing on land
        // (creates wide playable Bannerlord plains/valleys and graceful sweeping mountains while keeping razor-sharp coastlines!)
        float[] unityY = new float[W * H];
        for (int i = 0; i < W * H; i++) unityY[i] = RealMetersToUnityY(meters[i]);
        for (int pass = 0; pass < 5; pass++) {
            float[] tmpY = (float[])unityY.Clone();
            Parallel.For(2, H - 2, y => {
                int row = y * W;
                for (int x = 2; x < W - 2; x++) {
                    int i = row + x;
                    if (meters[i] <= 0f) continue;
                    // Coastal pixel? Clamp anomalous spires to land-neighbor average + 1.4m (ZERO coastal needle spikes!)
                    if (meters[i-1] <= 0f || meters[i+1] <= 0f || meters[i-W] <= 0f || meters[i+W] <= 0f) {
                        float lSum = 0f; int lCnt = 0;
                        int[] off = new int[]{ -1, 1, -W, W, -W-1, -W+1, W-1, W+1 };
                        for (int k = 0; k < 8; k++) {
                            if (meters[i + off[k]] > 0f) { lSum += unityY[i + off[k]]; lCnt++; }
                        }
                        float maxCoastY = lCnt > 0 ? (lSum / lCnt) + 1.25f : SeaLevelY + 1.4f;
                        if (unityY[i] > maxCoastY) tmpY[i] = Lerp(unityY[i], maxCoastY, 0.80f);
                        continue;
                    }
                    float avg = (unityY[i] * 3f + unityY[i-1] + unityY[i+1] + unityY[i-W] + unityY[i+W]
                               + (unityY[i-W-1] + unityY[i-W+1] + unityY[i+W-1] + unityY[i+W+1]) * 0.5f) / 9f;
                    // Very smooth wide lowlands/valleys (<900m), graceful natural slopes on mountains
                    float blend = meters[i] < 900f ? 0.92f : 0.68f;
                    tmpY[i] = Lerp(unityY[i], avg, blend);
                }
            });
            unityY = tmpY;
        }

        // 2c) Carve real depressions into unityY for all 11 lakes so lake water sits INSIDE its basin (NEVER floods shoreline cities!)
        foreach (var lk in LAKES_LL) {
            double cLat = lk[0], cLon = lk[1], rx = lk[2], ry = lk[3];
            int cx = Math.Max(0, Math.Min(W - 1, (int)((cLon - LonMin) / (LonMax - LonMin) * (W - 1))));
            int cy = Math.Max(0, Math.Min(H - 1, (int)((LatMax - cLat) / (LatMax - LatMin) * (H - 1))));
            // Find true low basin floor near lake center (never mountain rim!)
            float floorY = unityY[cy * W + cx];
            int yMin = Math.Max(0, (int)((LatMax - (cLat + ry * 1.4)) / (LatMax - LatMin) * (H - 1)));
            int yMax = Math.Min(H - 1, (int)((LatMax - (cLat - ry * 1.4)) / (LatMax - LatMin) * (H - 1)));
            int xMin = Math.Max(0, (int)((cLon - rx * 1.4 - LonMin) / (LonMax - LonMin) * (W - 1)));
            int xMax = Math.Min(W - 1, (int)((cLon + rx * 1.4 - LonMin) / (LonMax - LonMin) * (W - 1)));
            for (int y = yMin; y <= yMax; y++) {
                double lat = LatMax - ((double)y / (H - 1)) * (LatMax - LatMin);
                for (int x = xMin; x <= xMax; x++) {
                    double lon = LonMin + ((double)x / (W - 1)) * (LonMax - LonMin);
                    double dx = (lon - cLon) / rx, dy = (lat - cLat) / ry;
                    if (dx * dx + dy * dy < 0.35 && unityY[y * W + x] < floorY) floorY = unityY[y * W + x];
                }
            }
            for (int y = yMin; y <= yMax; y++) {
                double lat = LatMax - ((double)y / (H - 1)) * (LatMax - LatMin);
                for (int x = xMin; x <= xMax; x++) {
                    double lon = LonMin + ((double)x / (W - 1)) * (LonMax - LonMin);
                    double dx = (lon - cLon) / rx, dy = (lat - cLat) / ry;
                    float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                    float wob = (Noise(x * 0.08f, y * 0.08f) - 0.5f) * 0.14f;
                    float tCarve = Smooth(1.02f - (dist + wob));
                    if (tCarve > 0.01f) {
                        float targetY = floorY - 0.85f * tCarve;
                        unityY[y * W + x] = Lerp(unityY[y * W + x], Math.Min(unityY[y * W + x], targetY), tCarve);
                    }
                }
            }
        }

        // 2d) Carve gentle natural river valleys/beds into unityY so rivers sit INSIDE natural channels (NEVER float on hilltops!)
        Parallel.For(0, H, y => {
            int row = y * W;
            for (int x = 0; x < W; x++) {
                int i = row + x;
                float rv = riverMask[i];
                if (rv > 0.05f && meters[i] > 0f && lakeMask[i] < 0.25f) {
                    float carve = Smooth((rv - 0.05f) / 0.85f) * 0.62f;
                    unityY[i] = Math.Max(SeaLevelY + 0.18f, unityY[i] - carve);
                }
            }
        });

        Func<float[], float, float, float> SampleGrid = (arr, fx, fy) => {
            fx = Math.Max(0f, Math.Min(W - 1.001f, fx));
            fy = Math.Max(0f, Math.Min(H - 1.001f, fy));
            int x0 = (int)fx, y0 = (int)fy;
            float u = fx - x0, v = fy - y0;
            int r0 = y0 * W, r1 = (y0 + 1) * W;
            float a = arr[r0 + x0], b = arr[r0 + x0 + 1], c = arr[r1 + x0], d = arr[r1 + x0 + 1];
            return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
        };

        // 3) Save 2049x2049 16-bit RAW Unity Heightmap (row 0 = South, row 2048 = North)
        const int HRES = 2049;
        byte[] raw16 = new byte[HRES * HRES * 2];
        Parallel.For(0, HRES, ty => {
            float fy = (1f - (float)ty / (HRES - 1)) * (H - 1);
            int rOff = ty * HRES * 2;
            for (int tx = 0; tx < HRES; tx++) {
                float fx = ((float)tx / (HRES - 1)) * (W - 1);
                float hy = SampleGrid(unityY, fx, fy);
                float norm = Clamp01(hy / TerrainHeight);
                ushort val16 = (ushort)Math.Round(norm * 65535f);
                raw16[rOff + tx * 2] = (byte)(val16 & 0xFF);
                raw16[rOff + tx * 2 + 1] = (byte)((val16 >> 8) & 0xFF);
            }
        });
        File.WriteAllBytes(Path.Combine(mapDir, "heightmap.raw"), raw16);

        // 4) Bake 4096x2048 REAL-EARTH MACRO ALBEDO + 4096x2048 4K DEM NORMAL MAP!
        const int MW = 4096, MH = 2048;
        using (var macroBmp = new Bitmap(MW, MH, PixelFormat.Format24bppRgb))
        using (var normBmp  = new Bitmap(MW, MH, PixelFormat.Format24bppRgb)) {
            var mRect = new Rectangle(0, 0, MW, MH);
            var md = macroBmp.LockBits(mRect, ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
            var nd = normBmp.LockBits(mRect, ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
            int mStride = md.Stride, nStride = nd.Stride;
            byte[] mb = new byte[mStride * MH];
            byte[] nb = new byte[nStride * MH];

            Parallel.For(0, MH, y => {
                double lat = LatMax - ((double)y / (MH - 1)) * (LatMax - LatMin);
                float fy = ((float)y / (MH - 1)) * (H - 1);
                int mRow = y * mStride, nRow = y * nStride;

                for (int x = 0; x < MW; x++) {
                    double lon = LonMin + ((double)x / (MW - 1)) * (LonMax - LonMin);
                    float fx = ((float)x / (MW - 1)) * (W - 1);

                    // Sample raw unsmoothed high-res DEM for razor-sharp 4K ridge normals!
                    float mC = SampleRawMeters(lon, lat);
                    float mL = SampleRawMeters(lon - 0.008, lat);
                    float mR = SampleRawMeters(lon + 0.008, lat);
                    float mU = SampleRawMeters(lon, lat + 0.006);
                    float mD = SampleRawMeters(lon, lat - 0.006);
                    float mFarAvg = (SampleRawMeters(lon - 0.08, lat) + SampleRawMeters(lon + 0.08, lat)
                                   + SampleRawMeters(lon, lat - 0.06) + SampleRawMeters(lon, lat + 0.06)) * 0.25f;

                    // Sample smoothed DEM grid for clean, realistic geological normals (ZERO 1px noise wrinkles!)
                    float uL = SampleGrid(unityY, fx - 1.0f, fy), uR = SampleGrid(unityY, fx + 1.0f, fy);
                    float uU = SampleGrid(unityY, fx, fy - 1.0f), uD = SampleGrid(unityY, fx, fy + 1.0f);
                    float dx = (uR - uL) * 0.58f;
                    float dz = (uU - uD) * 0.58f;
                    float slope = (float)Math.Sqrt(dx * dx + dz * dz);
                    float inv = 1f / (float)Math.Sqrt(dx * dx + dz * dz + 1f);
                    // Tangent-space normal map for Unity terrain (X=right, Y=north/up-Z, Z=up)
                    nb[nRow + x * 3 + 2] = (byte)Clamp255((int)((-dx * inv * 0.5f + 0.5f) * 255f));
                    nb[nRow + x * 3 + 1] = (byte)Clamp255((int)((-dz * inv * 0.5f + 0.5f) * 255f));
                    nb[nRow + x * 3 + 0] = (byte)Clamp255((int)((inv * 0.5f + 0.5f) * 255f));

                    // Real DEM Valley Ambient Occlusion + Ridge Curvature (subtle, never crushes mountains black!)
                    float curv = (mC - mFarAvg) / 420f;
                    float ao = Clamp01(0.92f + curv * 0.14f - slope * 0.08f);
                    if (ao < 0.72f) ao = 0.72f;

                    // Regional climate factors (real geography!)
                    float nMacro = Fbm((float)lon * 1.4f, (float)lat * 1.4f, 4);
                    float nFine  = Fbm((float)lon * 6.5f + 13f, (float)lat * 6.5f + 7f, 3);

                    // 1) Black Sea Pontic lush moisture (north of 40.3°N, East of 29.5°E)
                    float pontic = Smooth((float)(lat - 40.2) / 1.1f) * Smooth((float)(lon - 29.0) / 2.2f);
                    // 2) Balkans & Marmara lush European climate
                    float balkan = Smooth((float)(29.8 - lon) / 3.0f) * Smooth((float)(lat - 39.2) / 1.8f);
                    // 3) Central Anatolian Golden Steppe Plateau (Konya / Ankara / Kayseri / Tuz Gölü)
                    float dCA = (float)Math.Sqrt(Math.Pow((lon - 33.5) / 3.8, 2.0) + Math.Pow((lat - 38.7) / 1.6, 2.0));
                    float centralSteppe = Smooth(1.12f - dCA) * (1f - pontic * 0.85f);
                    // 4) Eastern Anatolian Highlands (Akkoyunlu: Sivas / Erzincan / Erzurum / Diyarbakır / Van)
                    float eastAnat = Smooth((float)(lon - 36.8) / 2.6f) * (1f - pontic * 0.88f);
                    // 5) Fertile Crescent / Syrian warm sandstone plains south of Mardin & Aleppo
                    float syria = Smooth((float)(37.1 - lat) / 1.5f) * Smooth((float)(lon - 36.6) / 2.2f);
                    // 6) Çukurova (Adana) fertile green delta
                    float dCuk = (float)Math.Sqrt(Math.Pow((lon - 35.4) / 0.85, 2.0) + Math.Pow((lat - 37.0) / 0.45, 2.0));
                    float cukurova = Smooth(1.1f - dCuk);
                    // 7) River valley green moisture
                    float rv = SampleGrid(riverMask, fx, fy);
                    float rd = SampleGrid(roadMask, fx, fy);
                    float lk = SampleGrid(lakeMask, fx, fy);
                    float sl = SampleGrid(saltMask, fx, fy);

                    float r, g, b;
                    if (mC <= 0f) {
                        // Underwater sandy-blue seabed for smooth shoreline refraction
                        float sd = Smooth(-mC / 120f);
                        r = Lerp(0.48f, 0.14f, sd);
                        g = Lerp(0.45f, 0.24f, sd);
                        b = Lerp(0.34f, 0.28f, sd);
                    } else {
                        // Rich realistic Mediterranean / Anatolian / Pontic biome palette (Bannerlord warmth!)
                        float arid = Clamp01(centralSteppe * 0.78f + eastAnat * 0.52f + syria * 0.85f
                                           - pontic * 0.90f - balkan * 0.55f - cukurova * 0.80f - rv * 0.70f);
                        // Lush Mediterranean / Balkan / Pontic green
                        float lushR = Lerp(0.27f, 0.18f, pontic) + (nMacro - 0.5f) * 0.08f;
                        float lushG = Lerp(0.40f, 0.34f, pontic) + (nMacro - 0.5f) * 0.09f;
                        float lushB = Lerp(0.18f, 0.15f, pontic);

                        // Warm Anatolian golden-ochre steppe & sunlit Syrian sandstone
                        float dryR = Lerp(0.52f, 0.62f, syria * 0.55f + nMacro * 0.45f);
                        float dryG = Lerp(0.47f, 0.54f, syria * 0.45f + nMacro * 0.55f);
                        float dryB = Lerp(0.30f, 0.37f, syria * 0.55f + nFine * 0.45f);

                        r = Lerp(lushR, dryR, arid);
                        g = Lerp(lushG, dryG, arid);
                        b = Lerp(lushB, dryB, arid);

                        // Fertile agricultural mosaic on flat lowlands & river valleys (< 580m)
                        float flatPlain = Smooth(1f - slope / 0.18f) * Smooth(1f - mC / 620f) * (1f - syria * 0.65f);
                        float patch = Smooth((nFine - 0.35f) * 2.5f);
                        r = Lerp(r, Lerp(0.34f, 0.49f, patch), flatPlain * 0.45f);
                        g = Lerp(g, Lerp(0.43f, 0.47f, patch), flatPlain * 0.45f);
                        b = Lerp(b, Lerp(0.20f, 0.25f, patch), flatPlain * 0.45f);

                        // Rich emerald forested slopes (Black Sea Pontic rainforest, Balkans, Aegean, Taurus!)
                        float treeZone = Smooth((mC - 80f) / 280f) * Smooth((2250f - mC) / 550f) * (1f - arid * 0.70f);
                        float forestPatch = treeZone * Smooth((nMacro - 0.16f) * 2.2f + pontic * 0.45f);
                        r = Lerp(r, 0.17f, forestPatch * 0.60f);
                        g = Lerp(g, 0.32f, forestPatch * 0.60f);
                        b = Lerp(b, 0.13f, forestPatch * 0.60f);

                        // Exposed mountain limestone & volcanic granite ONLY on steep rocky ridges or > 1950m!
                        float rockAmt = Clamp01(Math.Max(Smooth((slope - 0.46f) / 0.38f) * (1f - pontic * 0.55f), Smooth((mC - 1950f) / 900f) * 0.85f));
                        float rkR = Lerp(0.44f, 0.56f, nFine) + eastAnat * 0.04f;
                        float rkG = Lerp(0.41f, 0.52f, nFine);
                        float rkB = Lerp(0.36f, 0.46f, nFine) - eastAnat * 0.02f;
                        r = Lerp(r, rkR, rockAmt * 0.82f);
                        g = Lerp(g, rkG, rockAmt * 0.82f);
                        b = Lerp(b, rkB, rockAmt * 0.82f);

                        // Realistic alpine snowline (1950m Northern Balkans/Kaçkar -> 2650m Southern Taurus/Eastern Anatolia!)
                        float snowLine = 1950f + (float)(43.5 - lat) * 85f + (nFine - 0.5f) * 260f + slope * 380f;
                        float snowAmt = Smooth((mC - snowLine) / 380f);
                        r = Lerp(r, 0.86f, snowAmt);
                        g = Lerp(g, 0.89f, snowAmt);
                        b = Lerp(b, 0.93f, snowAmt);

                        // Coastal warm sand / beach strip (0m..28m, flat)
                        float beach = Smooth((28f - mC) / 28f) * Smooth((0.18f - slope) / 0.14f);
                        r = Lerp(r, 0.55f, beach * 0.75f);
                        g = Lerp(g, 0.49f, beach * 0.75f);
                        b = Lerp(b, 0.36f, beach * 0.75f);

                        // Tuz Gölü crystalline salt crust rim!
                        if (sl > 0.15f) {
                            float saltT = Smooth((sl - 0.15f) / 0.55f);
                            r = Lerp(r, 0.80f, saltT * 0.82f);
                            g = Lerp(g, 0.81f, saltT * 0.82f);
                            b = Lerp(b, 0.82f, saltT * 0.82f);
                        }

                        // Bannerlord-style medieval farmland patchwork around major cities (wheat fields, ploughed loam, olive plots!)
                        float farmAmt = 0f;
                        if (slope < 0.22f && mC > 6f && mC < 1450f && lk < 0.2f) {
                            for (int fc = 0; fc < FARM_CENTERS_LL.Length; fc++) {
                                double dLat = lat - FARM_CENTERS_LL[fc][0];
                                double dLon = (lon - FARM_CENTERS_LL[fc][1]) * 0.78;
                                double fr = FARM_CENTERS_LL[fc][2];
                                double d2 = dLat * dLat + dLon * dLon;
                                if (d2 < fr * fr) {
                                    float falloff = Smooth(1f - (float)Math.Sqrt(d2) / (float)fr);
                                    if (falloff > farmAmt) farmAmt = falloff;
                                }
                            }
                        }
                        if (farmAmt > 0.05f) {
                            // Rotated rectangular plot grid with furrow stripes & hedgerow borders
                            float uF = (float)(lon * 22.0 * 0.866 - lat * 22.0 * 0.5);
                            float vF = (float)(lon * 22.0 * 0.5   + lat * 22.0 * 0.866);
                            int cellX = (int)Math.Floor(uF), cellY = (int)Math.Floor(vF);
                            float fu = uF - cellX, fv = vF - cellY;
                            float cellId = Hash(cellX * 13 + 7, cellY * 29 + 3);
                            float hedge = (fu < 0.07f || fu > 0.93f || fv < 0.07f || fv > 0.93f) ? 1f : 0f;
                            float furrow = (float)Math.Sin((cellId > 0.5f ? fu : fv) * 38.0) * 0.025f;
                            float fR, fG, fB;
                            if (cellId < 0.30f)      { fR = 0.56f; fG = 0.47f; fB = 0.25f; } // Golden wheat
                            else if (cellId < 0.55f) { fR = 0.44f; fG = 0.34f; fB = 0.22f; } // Tilled brown earth
                            else if (cellId < 0.80f) { fR = 0.35f; fG = 0.43f; fB = 0.21f; } // Green barley/pasture
                            else                     { fR = 0.48f; fG = 0.45f; fB = 0.27f; } // Harvest stubble
                            fR = Lerp(fR + furrow, 0.21f, hedge * 0.72f);
                            fG = Lerp(fG + furrow, 0.28f, hedge * 0.72f);
                            fB = Lerp(fB + furrow, 0.14f, hedge * 0.72f);
                            float fMix = farmAmt * Smooth(1f - slope / 0.22f) * 0.68f;
                            r = Lerp(r, fR, fMix); g = Lerp(g, fG, fMix); b = Lerp(b, fB, fMix);
                        }

                        // Subtle sandy/pebble lakebed under carved lake basins
                        if (lk > 0.35f && sl < 0.2f) {
                            float lb = Smooth((lk - 0.35f) / 0.45f);
                            r = Lerp(r, 0.24f, lb * 0.75f);
                            g = Lerp(g, 0.31f, lb * 0.75f);
                            b = Lerp(b, 0.29f, lb * 0.75f);
                        }

                        // Subtle natural riparian riverbed green & damp silt along rivers!
                        if (rv > 0.18f && lk < 0.3f) {
                            float ripT = Smooth((rv - 0.18f) / 0.55f);
                            r = Lerp(r, 0.22f, ripT * 0.42f);
                            g = Lerp(g, 0.34f, ripT * 0.44f);
                            b = Lerp(b, 0.18f, ripT * 0.38f);
                        }

                        // Subtle trodden packed-dirt country road trail (NO stone paving!)
                        if (rd > 0.32f && slope < 0.32f) {
                            float rT = Smooth((rd - 0.32f) / 0.52f) * 0.46f;
                            r = Lerp(r, 0.46f, rT);
                            g = Lerp(g, 0.39f, rT);
                            b = Lerp(b, 0.27f, rT);
                        }

                        // Apply natural DEM valley ambient occlusion!
                        r *= ao; g *= ao; b *= ao;
                    }

                    mb[mRow + x * 3 + 2] = (byte)Clamp255((int)(Clamp01(r) * 255f));
                    mb[mRow + x * 3 + 1] = (byte)Clamp255((int)(Clamp01(g) * 255f));
                    mb[mRow + x * 3 + 0] = (byte)Clamp255((int)(Clamp01(b) * 255f));
                }
            });

            Marshal.Copy(mb, 0, md.Scan0, mb.Length);
            Marshal.Copy(nb, 0, nd.Scan0, nb.Length);
            macroBmp.UnlockBits(md);
            normBmp.UnlockBits(nd);
            SaveJpeg(macroBmp, Path.Combine(mapDir, "macro_albedo.jpg"), 92L);
            normBmp.Save(Path.Combine(mapDir, "macro_normal.png"), ImageFormat.Png);
        }

        // 5) Bake 2048x1024 Detail Splatmap (RGBA: R=Grass/Forest, G=Rock, B=Steppe/Sand, A=Farm/Road)
        //    + Water Depth PNG + Tree Biome Mask PNG + Shaded Atlas Minimap + Preview!
        using (var splatBmp = new Bitmap(W, H, PixelFormat.Format32bppArgb))
        using (var waterBmp = new Bitmap(W, H, PixelFormat.Format24bppRgb))
        using (var treeBmp  = new Bitmap(W, H, PixelFormat.Format24bppRgb))
        using (var miniBmp  = new Bitmap(W, H, PixelFormat.Format24bppRgb)) {
            var rect = new Rectangle(0, 0, W, H);
            var sd = splatBmp.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            var wd = waterBmp.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
            var td = treeBmp.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
            var md = miniBmp.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
            byte[] sb = new byte[sd.Stride * H];
            byte[] wb = new byte[wd.Stride * H];
            byte[] tb = new byte[td.Stride * H];
            byte[] mb = new byte[md.Stride * H];

            Parallel.For(0, H, y => {
                double lat = LatMax - ((double)y / (H - 1)) * (LatMax - LatMin);
                int sRow = y * sd.Stride, wRow = y * wd.Stride, tRow = y * td.Stride, mRow = y * md.Stride;
                int yU = Math.Max(0, y - 1), yD = Math.Min(H - 1, y + 1);
                for (int x = 0; x < W; x++) {
                    double lon = LonMin + ((double)x / (W - 1)) * (LonMax - LonMin);
                    int idx = y * W + x;
                    int xL = Math.Max(0, x - 1), xR = Math.Min(W - 1, x + 1);

                    float mC = meters[idx];
                    float dx = (unityY[y * W + xR] - unityY[y * W + xL]) * 1.15f;
                    float dz = (unityY[yU * W + x] - unityY[yD * W + x]) * 1.15f;
                    float slope = (float)Math.Sqrt(dx * dx + dz * dz);

                    float pontic = Smooth((float)(lat - 40.3) / 1.1f) * Smooth((float)(lon - 29.5) / 2.2f);
                    float balkan = Smooth((float)(29.5 - lon) / 2.8f) * Smooth((float)(lat - 39.4) / 1.5f);
                    float dCA = (float)Math.Sqrt(Math.Pow((lon - 33.4) / 3.8, 2.0) + Math.Pow((lat - 38.8) / 1.7, 2.0));
                    float centralSteppe = Smooth(1.15f - dCA) * (1f - pontic * 0.8f);
                    float eastAnat = Smooth((float)(lon - 36.8) / 2.5f) * (1f - pontic * 0.85f);
                    float syria = Smooth((float)(37.3 - lat) / 1.4f) * Smooth((float)(lon - 36.2) / 1.8f);
                    float arid = Clamp01(centralSteppe * 0.82f + eastAnat * 0.58f + syria * 0.90f - pontic * 0.85f - balkan * 0.50f);

                    float nF = Fbm((float)lon * 2.2f + 17f, (float)lat * 2.2f + 9f, 3);
                    float rd = roadMask[idx];
                    float lk = lakeMask[idx];
                    float rv = riverMask[idx];

                    // Detail splat weights (R=Grass/Forest, G=Rock, B=Steppe/Sand, A=Road/Farm)
                    float wRock = Clamp01(Math.Max(Smooth((slope - 0.18f) / 0.25f), Smooth((mC - 1700f) / 900f) * 0.8f));
                    float wRoad = (mC > 2f && slope < 0.35f) ? Smooth((rd - 0.25f) / 0.45f) : 0f;
                    float wDry  = Clamp01(arid * 0.9f + Smooth((24f - mC) / 24f));
                    float wGrs  = Math.Max(0.15f, 1f - wDry * 0.85f);
                    float rem = 1f;
                    float fRd = Math.Min(rem, wRoad); rem -= fRd;
                    float fRk = Math.Min(rem, wRock); rem -= fRk;
                    float sumLD = wGrs + wDry + 1e-5f;
                    float fGr = rem * (wGrs / sumLD);
                    float fDy = rem * (wDry / sumLD);
                    sb[sRow + x * 4 + 2] = (byte)(fGr * 255f);
                    sb[sRow + x * 4 + 1] = (byte)(fRk * 255f);
                    sb[sRow + x * 4 + 0] = (byte)(fDy * 255f);
                    sb[sRow + x * 4 + 3] = (byte)(fRd * 255f);

                    // Water Depth PNG: R=ocean depth [0..1], G=lake/river, B=land(255)/sea(0)
                    float oceanDepth = mC <= 0f ? Clamp01((float)Math.Pow(-mC / 1600f, 0.55)) : 0f;
                    wb[wRow + x * 3 + 2] = (byte)(oceanDepth * 255f);
                    wb[wRow + x * 3 + 1] = (byte)(Clamp01(Math.Max(lk, rv * 0.7f)) * 255f);
                    wb[wRow + x * 3 + 0] = (mC > 0f) ? (byte)255 : (byte)0;

                    // Tree Mask PNG: R=Conifer/Pine/Cedar, G=Oak/Broadleaf, B=Olive/Cypress
                    float conifer = 0f, oak = 0f, olive = 0f;
                    if (mC > 14f && mC < 2250f && slope < 0.68f && lk < 0.25f && rd < 0.35f) {
                        float moist = Clamp01(1f - arid * 0.84f + rv * 0.50f + pontic * 0.35f);
                        float cl = Smooth((nF - 0.18f) * 2.2f);
                        conifer = Smooth((mC - 260f) / 420f) * Smooth((2250f - mC) / 480f) * moist * cl * (0.72f + pontic * 0.65f);
                        oak     = Smooth((mC - 20f) / 180f) * Smooth((1450f - mC) / 450f) * moist * cl * (0.62f + balkan * 0.48f + pontic * 0.45f);
                        olive   = Smooth((720f - mC) / 380f) * Smooth((float)(41.2 - lat) / 2.6f) * Smooth((float)(36.5 - lon) / 4.5f) * (0.34f + cl * 0.45f);
                    }
                    tb[tRow + x * 3 + 2] = (byte)(Clamp01(conifer) * 255f);
                    tb[tRow + x * 3 + 1] = (byte)(Clamp01(oak) * 255f);
                    tb[tRow + x * 3 + 0] = (byte)(Clamp01(olive) * 255f);

                    // Shaded Atlas Minimap + Preview
                    int o = mRow + x * 3;
                    if (mC <= 0f) {
                        mb[o + 2] = (byte)Lerp(34f, 12f, oceanDepth);
                        mb[o + 1] = (byte)Lerp(122f, 44f, oceanDepth);
                        mb[o + 0] = (byte)Lerp(142f, 78f, oceanDepth);
                    } else if (lk > 0.52f) {
                        bool isSalt = saltMask[idx] > 0.4f;
                        mb[o + 2] = isSalt ? (byte)204 : (byte)38;
                        mb[o + 1] = isSalt ? (byte)210 : (byte)112;
                        mb[o + 0] = isSalt ? (byte)214 : (byte)146;
                    } else {
                        float inv = 1f / (float)Math.Sqrt(dx * dx + dz * dz + 1f);
                        float ndl = Clamp01((-dx * inv) * (-0.60f) + inv * 0.62f + (-dz * inv) * (-0.50f));
                        float lit = 0.58f + ndl * 0.62f;
                        float rr = Lerp(0.28f, 0.56f, arid);
                        float gg = Lerp(0.41f, 0.50f, arid);
                        float bb = Lerp(0.19f, 0.31f, arid);
                        rr = Lerp(rr, 0.50f, wRock * 0.65f); gg = Lerp(gg, 0.47f, wRock * 0.65f); bb = Lerp(bb, 0.42f, wRock * 0.65f);
                        float snowL = 1980f + (float)(43.5 - lat) * 85f;
                        float sn = Smooth((mC - snowL) / 380f);
                        rr = Lerp(rr, 0.90f, sn); gg = Lerp(gg, 0.92f, sn); bb = Lerp(bb, 0.95f, sn);
                        if (rv > 0.72f) { rr = 0.16f; gg = 0.46f; bb = 0.58f; }
                        if (rd > 0.60f) { rr = Lerp(rr, 0.72f, 0.48f); gg = Lerp(gg, 0.64f, 0.48f); bb = Lerp(bb, 0.48f, 0.48f); }
                        mb[o + 2] = (byte)Clamp255((int)(Clamp01(rr * lit) * 255f));
                        mb[o + 1] = (byte)Clamp255((int)(Clamp01(gg * lit) * 255f));
                        mb[o + 0] = (byte)Clamp255((int)(Clamp01(bb * lit) * 255f));
                    }
                }
            });

            Marshal.Copy(sb, 0, sd.Scan0, sb.Length);
            Marshal.Copy(wb, 0, wd.Scan0, wb.Length);
            Marshal.Copy(tb, 0, td.Scan0, tb.Length);
            Marshal.Copy(mb, 0, md.Scan0, mb.Length);
            splatBmp.UnlockBits(sd); waterBmp.UnlockBits(wd); treeBmp.UnlockBits(td); miniBmp.UnlockBits(md);
            splatBmp.Save(Path.Combine(mapDir, "detail_splat.png"), ImageFormat.Png);
            waterBmp.Save(Path.Combine(mapDir, "water_depth.png"), ImageFormat.Png);
            treeBmp.Save(Path.Combine(mapDir, "tree_mask.png"), ImageFormat.Png);
            SaveJpeg(miniBmp, Path.Combine(mapDir, "minimap.jpg"), 92L);
            miniBmp.Save(previewPath, ImageFormat.Png);
        }

        return "REAL EARTH NASA SRTM/GEBCO 4K MAP BAKED (19E..44.5E, 34.5N..44.5N — Balkans to Eastern Anatolia & Van)!";
    }

    static void SaveJpeg(Bitmap bmp, string path, long quality) {
        ImageCodecInfo jpg = null;
        foreach (var c in ImageCodecInfo.GetImageEncoders()) if (c.FormatID == ImageFormat.Jpeg.Guid) { jpg = c; break; }
        var ep = new EncoderParameters(1);
        ep.Param[0] = new EncoderParameter(Encoder.Quality, quality);
        bmp.Save(path, jpg, ep);
    }
}
"@

Add-Type -TypeDefinition $code -ReferencedAssemblies System.Drawing
[RealEarthMapBaker]::BakeAll($DemCacheDir, $ProjectRoot, $PreviewPath)
