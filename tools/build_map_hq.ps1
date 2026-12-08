param(
  [string]$SourceImage = "C:\Users\Osman Güneş\.gemini\antigravity\brain\e97a2ba2-0c58-4c71-b6a9-3b83369b639b\.user_uploaded\media_1796751928385_2b0d59be.jpg",
  [string]$ProjectRoot = "c:\Users\Osman Güneş\OneDrive\Desktop\OyunOne",
  [string]$PreviewPath = "C:\Users\Osman Güneş\.gemini\antigravity\brain\e97a2ba2-0c58-4c71-b6a9-3b83369b639b\scratch\relief_hq_preview.png"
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

public class HQMapBaker {
    static float Hash(int x, int y) {
        int n = x * 374761393 + y * 668265263;
        n = (n ^ (n >> 13)) * 1274126177;
        return ((n ^ (n >> 16)) & 0x7fffffff) / 2147483647f;
    }
    static float Smooth(float t) { return t * t * (3f - 2f * t); }
    static float Clamp01(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }
    static float Lerp(float a, float b, float t) { return a + (b - a) * t; }

    static float Noise(float x, float y) {
        int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
        float xf = x - xi, yf = y - yi;
        float u = Smooth(xf), v = Smooth(yf);
        float a = Hash(xi, yi), b = Hash(xi + 1, yi), c = Hash(xi, yi + 1), d = Hash(xi + 1, yi + 1);
        return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
    }
    static float Fbm(float x, float y, int oct) {
        float v = 0f, amp = 0.5f, f = 1f, norm = 0f;
        for (int i = 0; i < oct; i++) {
            v += amp * Noise(x * f, y * f); norm += amp; f *= 2.03f; amp *= 0.5f;
        }
        return v / norm;
    }
    static float Ridged(float x, float y, int oct) {
        float sum = 0f, amp = 0.55f, f = 1f, weight = 1f, norm = 0f;
        for (int i = 0; i < oct; i++) {
            float n = 1f - Math.Abs(Noise(x * f, y * f) * 2f - 1f);
            n = n * n * weight;
            weight = Clamp01(n * 1.85f);
            sum += n * amp; norm += amp; f *= 2.12f; amp *= 0.48f;
        }
        return sum / norm;
    }

    // Tileable (periodic) noise for seamless PBR textures
    static float THash(int x, int y, int p) {
        x = ((x % p) + p) % p; y = ((y % p) + p) % p;
        return Hash(x + p * 17, y + p * 31);
    }
    static float TNoise(float x, float y, int p) {
        int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
        float xf = x - xi, yf = y - yi;
        float u = Smooth(xf), v = Smooth(yf);
        float a = THash(xi, yi, p), b = THash(xi + 1, yi, p), c = THash(xi, yi + 1, p), d = THash(xi + 1, yi + 1, p);
        return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
    }
    static float TFbm(float u, float v, int p, int oct) {
        float sum = 0f, amp = 0.5f, norm = 0f; int f = 1;
        for (int i = 0; i < oct; i++) {
            sum += amp * TNoise(u * p * f, v * p * f, p * f);
            norm += amp; f *= 2; amp *= 0.5f;
        }
        return sum / norm;
    }
    static float TRidged(float u, float v, int p, int oct) {
        float sum = 0f, amp = 0.5f, norm = 0f; int f = 1;
        for (int i = 0; i < oct; i++) {
            float n = 1f - Math.Abs(TNoise(u * p * f, v * p * f, p * f) * 2f - 1f);
            sum += n * n * amp; norm += amp; f *= 2; amp *= 0.5f;
        }
        return sum / norm;
    }
    // Tileable Voronoi cellular distance for foam/cobblestone/rock cracks
    static float TVoronoi(float u, float v, int cells) {
        float x = u * cells, y = v * cells;
        int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
        float minD = 9f;
        for (int oy = -1; oy <= 1; oy++) for (int ox = -1; ox <= 1; ox++) {
            int cx = xi + ox, cy = yi + oy;
            float rx = cx + THash(cx, cy, cells) * 0.8f + 0.1f;
            float ry = cy + THash(cx + 97, cy + 53, cells) * 0.8f + 0.1f;
            float dx = rx - x, dy = ry - y;
            float d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d < minD) minD = d;
        }
        return minD;
    }

    static float SegDist(float px, float py, float ax, float ay, float bx, float by, out float segT) {
        float vx = bx - ax, vy = by - ay;
        float l2 = vx * vx + vy * vy;
        segT = l2 < 1e-6f ? 0f : Clamp01(((px - ax) * vx + (py - ay) * vy) / l2);
        float dx = px - (ax + vx * segT), dy = py - (ay + vy * segT);
        return (float)Math.Sqrt(dx * dx + dy * dy);
    }

    static float[] ComputeEDT(bool[] mask, int W, int H) {
        const float INF = 1e9f;
        float[] d = new float[W * H];
        for (int i = 0; i < W * H; i++) d[i] = mask[i] ? 0f : INF;
        float[] f = new float[Math.Max(W, H)];
        int[] v = new int[Math.Max(W, H)];
        float[] z = new float[Math.Max(W, H) + 1];
        for (int x = 0; x < W; x++) {
            for (int y = 0; y < H; y++) f[y] = d[y * W + x];
            Edt1D(f, H, v, z);
            for (int y = 0; y < H; y++) d[y * W + x] = f[y];
        }
        for (int y = 0; y < H; y++) {
            int row = y * W;
            for (int x = 0; x < W; x++) f[x] = d[row + x];
            Edt1D(f, W, v, z);
            for (int x = 0; x < W; x++) d[row + x] = (float)Math.Sqrt(f[x]);
        }
        return d;
    }
    static void Edt1D(float[] f, int n, int[] v, float[] z) {
        int k = 0; v[0] = 0; z[0] = -1e18f; z[1] = 1e18f;
        for (int q = 1; q < n; q++) {
            float fq = f[q];
            if (fq > 1e8f) continue;
            float s;
            while (true) {
                int vk = v[k];
                s = ((fq + q * q) - (f[vk] + vk * vk)) / (2f * q - 2f * vk);
                if (s <= z[k]) { k--; if (k < 0) { k = 0; break; } } else break;
            }
            k++; v[k] = q; z[k] = s; z[k + 1] = 1e18f;
        }
        float[] outArr = new float[n];
        int kk = 0;
        for (int q = 0; q < n; q++) {
            while (z[kk + 1] < q) kk++;
            int vk = v[kk]; float dq = q - vk;
            outArr[q] = dq * dq + f[vk];
        }
        Array.Copy(outArr, f, n);
    }

    // ---- 25 Real Mountain Ranges (1024x904 reference space) ----
    static readonly float[][][] MOUNTAINS = new float[][][] {
        new[] { new[]{355f,6f,6.6f,34f}, new[]{455f,28f,7.2f,34f}, new[]{560f,46f,6.8f,32f}, new[]{665f,54f,5.4f,28f}, new[]{738f,58f,3.8f,22f} },
        new[] { new[]{372f,106f,8.8f,34f}, new[]{395f,146f,8.4f,32f}, new[]{422f,184f,7.0f,28f} },
        new[] { new[]{422f,146f,6.6f,36f}, new[]{486f,164f,6.8f,40f}, new[]{546f,186f,5.8f,36f}, new[]{600f,192f,4.4f,28f} },
        new[] { new[]{95f,28f,7.8f,36f}, new[]{148f,66f,8.0f,36f}, new[]{196f,92f,7.6f,34f} },
        new[] { new[]{194f,94f,7.6f,34f}, new[]{170f,160f,7.2f,34f}, new[]{176f,228f,6.4f,34f}, new[]{198f,282f,5.8f,30f} },
        new[] { new[]{116f,274f,5.6f,24f}, new[]{142f,330f,5.8f,26f}, new[]{174f,382f,5.2f,26f} },
        new[] { new[]{206f,286f,7.0f,34f}, new[]{226f,350f,8.0f,36f}, new[]{248f,422f,7.8f,36f}, new[]{280f,474f,7.2f,34f}, new[]{320f,504f,7.0f,30f}, new[]{358f,520f,6.0f,24f} },
        new[] { new[]{288f,236f,5.8f,24f}, new[]{296f,284f,5.4f,22f} },
        new[] { new[]{318f,330f,9.4f,24f}, new[]{342f,365f,5.8f,18f}, new[]{368f,408f,5.0f,18f} },
        new[] { new[]{404f,284f,3.4f,18f}, new[]{430f,300f,3.7f,16f}, new[]{455f,322f,5.8f,13f} },
        new[] { new[]{736f,108f,3.0f,24f}, new[]{762f,152f,3.2f,25f}, new[]{804f,192f,2.7f,22f} },
        new[] { new[]{262f,562f,6.4f,24f}, new[]{302f,564f,7.0f,26f}, new[]{334f,575f,6.2f,22f} },
        new[] { new[]{300f,624f,6.8f,22f}, new[]{310f,686f,7.8f,22f}, new[]{320f,742f,5.6f,18f} },
        new[] { new[]{342f,634f,5.4f,18f}, new[]{356f,706f,4.8f,16f} },
        new[] { new[]{424f,492f,4.8f,18f}, new[]{462f,538f,4.2f,16f} },
        new[] { new[]{418f,556f,3.8f,16f} },
        new[] { new[]{442f,836f,6.6f,16f}, new[]{514f,842f,7.4f,20f}, new[]{594f,846f,6.0f,18f} },
        new[] { new[]{885f,256f,4.8f,18f}, new[]{932f,256f,5.2f,20f}, new[]{990f,246f,5.0f,24f} },
        new[] { new[]{884f,328f,9.0f,26f}, new[]{918f,342f,7.4f,26f} },
        new[] { new[]{678f,354f,6.5f,24f}, new[]{726f,366f,6.1f,26f} },
        new[] { new[]{758f,498f,6.0f,20f}, new[]{816f,512f,7.0f,24f}, new[]{878f,518f,6.6f,26f} },
        new[] { new[]{768f,558f,6.0f,20f}, new[]{834f,562f,6.6f,22f}, new[]{896f,564f,6.4f,24f} },
        new[] { new[]{790f,624f,6.2f,26f}, new[]{848f,648f,7.0f,30f}, new[]{896f,664f,6.6f,28f} },
        new[] { new[]{936f,382f,5.4f,42f}, new[]{986f,440f,6.2f,46f}, new[]{968f,520f,6.0f,46f}, new[]{988f,596f,5.8f,44f} },
        new[] { new[]{926f,654f,7.0f,36f}, new[]{974f,688f,8.0f,40f}, new[]{988f,748f,7.4f,38f} },
        new[] { new[]{632f,432f,3.5f,15f} }, new[] { new[]{616f,522f,3.3f,13f} },
        new[] { new[]{675f,580f,3.7f,12f} }, new[] { new[]{804f,764f,4.1f,16f} }, new[] { new[]{572f,654f,3.1f,12f} },
        new[] { new[]{274f,46f,6.4f,34f}, new[]{316f,102f,5.6f,32f} },
    };

    // ---- 12 Flat Elevated Fertile Plains (NEVER sunken!) ----
    static readonly float[][] PLAINS = new float[][] {
        new[]{ 705f, 182f, 68f, 36f, 22f, 0.78f },  // Trakya / Ergene
        new[]{ 555f, 110f, 88f, 26f,  8f, 0.85f },  // Filibe / Yukarı Trakya
        new[]{ 652f, 152f, 34f, 44f, -8f, 0.72f },  // Edirne / Meriç
        new[]{ 340f, 262f, 32f, 24f,  0f, 0.62f },  // Selanik / Vardar
        new[]{ 305f, 396f, 44f, 32f, 12f, 0.80f },  // Teselya
        new[]{ 812f, 304f, 64f, 22f,  2f, 0.70f },  // Bursa / Susurluk
        new[]{ 775f, 474f, 60f, 16f,  6f, 0.68f },  // Gediz (Manisa)
        new[]{ 808f, 586f, 70f, 15f, -3f, 0.68f },  // Büyük Menderes
        new[]{ 538f, 232f, 52f, 18f,  0f, 0.62f },  // Batı Trakya
        new[]{ 248f, 134f, 26f, 22f,  0f, 0.90f },  // Üsküp
        new[]{ 456f, 100f, 38f, 16f,  0f, 0.95f },  // Sofya / Filibe geçidi
        new[]{ 224f, 594f, 24f, 26f,  0f, 0.62f },  // Batı Mora
    };

    static readonly float[][][] RIVERS = new float[][][] {
        new[] { new[]{430f,86f}, new[]{495f,102f}, new[]{565f,106f}, new[]{618f,116f}, new[]{656f,132f}, new[]{662f,176f}, new[]{648f,218f}, new[]{624f,258f}, new[]{614f,278f} }, // Meriç -> Ege
        new[] { new[]{622f,62f}, new[]{644f,96f}, new[]{656f,132f} }, // Tunca -> Edirne
        new[] { new[]{528f,166f}, new[]{594f,152f}, new[]{656f,132f} }, // Arda -> Edirne
        new[] { new[]{370f,82f}, new[]{392f,148f}, new[]{404f,212f}, new[]{422f,258f} }, // Struma -> Ege
        new[] { new[]{432f,166f}, new[]{476f,202f}, new[]{524f,248f} }, // Mesta -> Ege
        new[] { new[]{238f,132f}, new[]{282f,178f}, new[]{316f,224f}, new[]{342f,278f} }, // Vardar -> Selanik Körfezi
        new[] { new[]{258f,372f}, new[]{298f,394f}, new[]{334f,382f}, new[]{368f,348f} }, // Peneios -> Ege
        new[] { new[]{894f,458f}, new[]{816f,476f}, new[]{748f,486f}, new[]{678f,488f} }, // Gediz -> İzmir Körfezi
        new[] { new[]{922f,580f}, new[]{834f,584f}, new[]{756f,590f}, new[]{684f,596f} }, // Büyük Menderes -> Ege
        new[] { new[]{796f,418f}, new[]{806f,354f}, new[]{816f,306f}, new[]{818f,270f} }, // Susurluk -> Marmara
        new[] { new[]{992f,296f}, new[]{966f,264f}, new[]{968f,218f}, new[]{968f,184f} }, // Sakarya -> Karadeniz
        new[] { new[]{182f,184f}, new[]{150f,124f}, new[]{108f,102f}, new[]{68f,112f} },   // Drin -> Adriyatik
    };

    static readonly float[][][] ROADS = new float[][][] {
        new[] { new[]{848f,199f}, new[]{785f,196f}, new[]{720f,174f}, new[]{656f,132f}, new[]{580f,116f}, new[]{502f,102f}, new[]{400f,74f} },
        new[] { new[]{656f,132f}, new[]{665f,205f}, new[]{676f,274f} },
        new[] { new[]{656f,132f}, new[]{572f,216f}, new[]{478f,236f}, new[]{352f,256f}, new[]{292f,258f}, new[]{212f,210f}, new[]{108f,150f} },
        new[] { new[]{352f,256f}, new[]{332f,318f}, new[]{326f,388f}, new[]{358f,458f}, new[]{412f,545f}, new[]{368f,584f}, new[]{342f,656f} },
        new[] { new[]{352f,256f}, new[]{310f,205f}, new[]{246f,120f}, new[]{246f,42f} },
        new[] { new[]{868f,308f}, new[]{912f,274f}, new[]{926f,238f}, new[]{880f,196f} },
        new[] { new[]{868f,308f}, new[]{794f,356f}, new[]{730f,486f} },
        new[] { new[]{868f,308f}, new[]{928f,354f}, new[]{942f,418f} },
        new[] { new[]{730f,486f}, new[]{788f,588f}, new[]{826f,672f} },
    };

    static readonly float[][] LAKES = new float[][] {
        new[]{ 184f, 214f, 8f, 13f },
        new[]{ 203f, 224f, 7f, 9f },
        new[]{ 908f, 278f, 13f, 5f },
        new[]{ 830f, 304f, 9f, 5f },
        new[]{ 774f, 304f, 9f, 6f },
    };

    // ---- Hydraulic Droplet Erosion (carves real alpine gullies & spurs on mountains only!) ----
    static void RunHydraulicErosion(float[] height, float[] mtnField, float[] plainField, bool[] isSea, int W, int H, int droplets) {
        var rng = new Random(1453);
        const float inertia = 0.25f;
        const float capacityFactor = 3.2f;
        const float minSlope = 0.015f;
        const float erodeSpeed = 0.28f;
        const float depositSpeed = 0.26f;
        const float evaporate = 0.025f;
        const int maxSteps = 45;

        for (int iter = 0; iter < droplets; iter++) {
            float px = (float)(rng.NextDouble() * (W - 6) + 3);
            float py = (float)(rng.NextDouble() * (H - 6) + 3);
            int si = (int)py * W + (int)px;
            if (isSea[si] || mtnField[si] < 1.4f) continue;

            float dirX = 0f, dirY = 0f, speed = 1f, water = 1f, sediment = 0f;
            for (int step = 0; step < maxSteps; step++) {
                int ix = (int)px, iy = (int)py;
                if (ix < 2 || ix >= W - 3 || iy < 2 || iy >= H - 3) break;
                int idx = iy * W + ix;
                if (isSea[idx] || height[idx] < 0.45f) break;

                float u = px - ix, v = py - iy;
                float h00 = height[idx], h10 = height[idx + 1], h01 = height[idx + W], h11 = height[idx + W + 1];
                float gx = (h10 - h00) * (1f - v) + (h11 - h01) * v;
                float gy = (h01 - h00) * (1f - u) + (h11 - h10) * u;
                float oldH = h00 * (1f - u) * (1f - v) + h10 * u * (1f - v) + h01 * (1f - u) * v + h11 * u * v;

                dirX = dirX * inertia - gx * (1f - inertia);
                dirY = dirY * inertia - gy * (1f - inertia);
                float len = (float)Math.Sqrt(dirX * dirX + dirY * dirY);
                if (len < 1e-5f) break;
                dirX /= len; dirY /= len;

                float nx = px + dirX, ny = py + dirY;
                int nix = (int)nx, niy = (int)ny;
                if (nix < 2 || nix >= W - 3 || niy < 2 || niy >= H - 3) break;
                int nidx = niy * W + nix;
                if (isSea[nidx]) break;
                float nu = nx - nix, nv = ny - niy;
                float newH = height[nidx] * (1f - nu) * (1f - nv) + height[nidx + 1] * nu * (1f - nv)
                           + height[nidx + W] * (1f - nu) * nv + height[nidx + W + 1] * nu * nv;

                float deltaH = newH - oldH;
                float cap = Math.Max(-deltaH, minSlope) * speed * water * capacityFactor;

                // Protect flat plains from erosion scars
                float mtnAllow = Clamp01((1f - plainField[idx] * 1.4f) * Clamp01(mtnField[idx] * 0.5f));
                if (mtnAllow <= 0.05f) break;

                if (sediment > cap || deltaH > 0f) {
                    float dep = (deltaH > 0f) ? Math.Min(deltaH, sediment) : (sediment - cap) * depositSpeed;
                    dep *= mtnAllow;
                    sediment -= dep;
                    height[idx]     += dep * (1f - u) * (1f - v);
                    height[idx + 1] += dep * u * (1f - v);
                    height[idx + W] += dep * (1f - u) * v;
                    height[idx + W + 1] += dep * u * v;
                } else {
                    float er = Math.Min((cap - sediment) * erodeSpeed, -deltaH) * mtnAllow * 0.65f;
                    sediment += er;
                    // 3x3 gentle brush so gullies are smooth, never jagged 1px spikes
                    for (int oy = -1; oy <= 1; oy++) for (int ox = -1; ox <= 1; ox++) {
                        int bi = (iy + oy) * W + (ix + ox);
                        if (isSea[bi]) continue;
                        float bw = (ox == 0 && oy == 0) ? 0.36f : ((ox == 0 || oy == 0) ? 0.11f : 0.05f);
                        height[bi] = Math.Max(0.45f, height[bi] - er * bw);
                    }
                }
                speed = (float)Math.Sqrt(Math.Max(0.05f, speed * speed + Math.Max(0f, -deltaH) * 4f));
                water *= (1f - evaporate);
                px = nx; py = ny;
            }
        }
    }

    public static string BakeAll(string srcPath, string projectRoot, string previewPath) {
        string mapDir = Path.Combine(projectRoot, "Assets", "MapData");
        string texTerrain = Path.Combine(projectRoot, "Assets", "Textures", "Terrain");
        string texWater = Path.Combine(projectRoot, "Assets", "Textures", "Water");
        string texArch = Path.Combine(projectRoot, "Assets", "Textures", "Arch");

        using (var bmp = new Bitmap(srcPath)) {
            int W = bmp.Width, H = bmp.Height;
            var rect = new Rectangle(0, 0, W, H);
            var data = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            int stride = data.Stride;
            byte[] rgb = new byte[stride * H];
            Marshal.Copy(data.Scan0, rgb, 0, rgb.Length);
            bmp.UnlockBits(data);

            // 1) Exact Coastline Mask from Reference Photo
            bool[] seaColor = new bool[W * H];
            bool[] darkInk = new bool[W * H];
            for (int y = 0; y < H; y++) {
                int row = y * stride;
                for (int x = 0; x < W; x++) {
                    int b = rgb[row + x * 3], g = rgb[row + x * 3 + 1], r = rgb[row + x * 3 + 2];
                    int idx = y * W + x;
                    if (r >= 172 && r <= 218 && g >= 220 && g <= 248 && b >= 240 && (b - r) >= 38 && (g - r) >= 22) seaColor[idx] = true;
                    int maxc = Math.Max(r, Math.Max(g, b)), minc = Math.Min(r, Math.Min(g, b));
                    if (maxc < 145 && (maxc - minc) < 38) darkInk[idx] = true;
                }
            }
            bool[] isSea = new bool[W * H];
            var q = new Queue<int>();
            int[,] seeds = {
                {820,40},{900,100},{520,500},{550,700},{40,600},{200,880},{950,880},
                {760,265},{790,250},{700,278},{310,520},{360,540},{260,505},
                {380,310},{480,340},{590,320},{675,510},{690,610},{730,700},
                {455,595},{120,420},{40,200}
            };
            for (int s = 0; s < seeds.GetLength(0); s++) {
                int idx = seeds[s, 1] * W + seeds[s, 0];
                if (seaColor[idx] && !isSea[idx]) { isSea[idx] = true; q.Enqueue(idx); }
            }
            int[] dx4 = {1,-1,0,0}, dy4 = {0,0,1,-1};
            while (q.Count > 0) {
                int cur = q.Dequeue(), x = cur % W, y = cur / W;
                for (int d = 0; d < 4; d++) {
                    int nx = x + dx4[d], ny = y + dy4[d];
                    if (nx < 0 || nx >= W || ny < 0 || ny >= H) continue;
                    int ni = ny * W + nx;
                    if (!isSea[ni] && seaColor[ni]) { isSea[ni] = true; q.Enqueue(ni); }
                }
            }

            // Shave coastal text labels & opening pass
            float[] dSeaPre = ComputeEDT(isSea, W, H);
            for (int i = 0; i < W * H; i++) if (!isSea[i] && darkInk[i] && dSeaPre[i] < 5.5f) isSea[i] = true;
            bool[] tmpLand = new bool[W * H];
            for (int i = 0; i < W * H; i++) tmpLand[i] = !isSea[i];
            float[] dSea0 = ComputeEDT(isSea, W, H);
            bool[] erodedLand = new bool[W * H];
            for (int i = 0; i < W * H; i++) erodedLand[i] = dSea0[i] >= 2.85f;
            float[] dEroded = ComputeEDT(erodedLand, W, H);
            for (int i = 0; i < W * H; i++) isSea[i] = !(tmpLand[i] && dEroded[i] <= 3.05f);

            // Cleanup tiny specks & Black Sea coast artifacts
            int[] comp = new int[W * H]; int cid = 0;
            var stack = new List<int>();
            for (int i = 0; i < W * H; i++) {
                if (isSea[i] || comp[i] != 0) continue;
                cid++; stack.Clear(); stack.Add(i); comp[i] = cid;
                int head = 0;
                while (head < stack.Count) {
                    int cur = stack[head++], x = cur % W, y = cur / W;
                    for (int d = 0; d < 4; d++) {
                        int nx = x + dx4[d], ny = y + dy4[d];
                        if (nx < 0 || nx >= W || ny < 0 || ny >= H) continue;
                        int ni = ny * W + nx;
                        if (!isSea[ni] && comp[ni] == 0) { comp[ni] = cid; stack.Add(ni); }
                    }
                }
                int sx = i % W, sy = i / W;
                if (stack.Count < 28 || (sx > 700 && sy < 180 && stack.Count < 450))
                    foreach (int p in stack) isSea[p] = true;
            }

            // Carve real Bosphorus, Golden Horn, Dardanelles, Corinth, Euripus straits
            Action<float[][], float> carveStrait = (pts, rad) => {
                for (int i = 0; i < pts.Length - 1; i++) {
                    float ax = pts[i][0], ay = pts[i][1], bx = pts[i+1][0], by = pts[i+1][1];
                    int minX = Math.Max(0, (int)(Math.Min(ax, bx) - rad - 2)), maxX = Math.Min(W - 1, (int)(Math.Max(ax, bx) + rad + 2));
                    int minY = Math.Max(0, (int)(Math.Min(ay, by) - rad - 2)), maxY = Math.Min(H - 1, (int)(Math.Max(ay, by) + rad + 2));
                    for (int y = minY; y <= maxY; y++) for (int x = minX; x <= maxX; x++) {
                        float t; if (SegDist(x, y, ax, ay, bx, by, out t) <= rad) isSea[y * W + x] = true;
                    }
                }
            };
            // Bosphorus & Golden Horn aligned accurately to reference photo coast (Sarayburnu preserved at 848-856, 198-202!)
            carveStrait(new[]{ new[]{863f,206f}, new[]{866f,197f}, new[]{869f,188f}, new[]{873f,179f} }, 2.2f);
            carveStrait(new[]{ new[]{843f,192f}, new[]{853f,195f}, new[]{863f,198f} }, 1.45f);
            carveStrait(new[]{ new[]{662f,295f}, new[]{678f,284f}, new[]{692f,275f} }, 2.4f);
            carveStrait(new[]{ new[]{268f,528f}, new[]{278f,523f}, new[]{288f,522f} }, 2.2f);
            carveStrait(new[]{ new[]{412f,510f}, new[]{421f,520f} }, 1.6f);

            // Smooth lakes
            float[] lakeMask = new float[W * H];
            foreach (var lk in LAKES) {
                float cx = lk[0], cy = lk[1], rx = lk[2], ry = lk[3];
                for (int y = Math.Max(0, (int)(cy - ry - 6)); y <= Math.Min(H - 1, (int)(cy + ry + 6)); y++)
                for (int x = Math.Max(0, (int)(cx - rx - 6)); x <= Math.Min(W - 1, (int)(cx + rx + 6)); x++) {
                    float dx = (x - cx) / rx, dy = (y - cy) / ry;
                    float wob = (Noise(x * 0.14f, y * 0.14f) - 0.5f) * 0.28f;
                    float lm = Smooth(Clamp01((1.22f - (float)Math.Sqrt(dx * dx + dy * dy) - wob) / 0.42f));
                    if (lm > lakeMask[y * W + x]) lakeMask[y * W + x] = lm;
                }
            }

            // 2) Distance fields & Base Topography
            bool[] isLand = new bool[W * H];
            for (int i = 0; i < W * H; i++) isLand[i] = !isSea[i];
            float[] distToSea = ComputeEDT(isSea, W, H);
            float[] distToLand = ComputeEDT(isLand, W, H);

            float[] height = new float[W * H];
            float[] mtnField = new float[W * H];
            float[] plainField = new float[W * H];

            for (int y = 0; y < H; y++) {
                for (int x = 0; x < W; x++) {
                    int idx = y * W + x;
                    if (isSea[idx]) {
                        float sd = distToLand[idx];
                        float shelf = Smooth(Clamp01(sd / 14f)) * 1.1f;
                        float basin = Smooth(Clamp01((sd - 8f) / 48f)) * 3.1f;
                        float und = (Fbm(x * 0.03f, y * 0.03f, 3) - 0.5f) * 0.3f;
                        height[idx] = -0.10f - shelf - basin + und * Clamp01(sd / 10f);
                        continue;
                    }
                    float cd = distToSea[idx];
                    float coastRamp = Smooth(Clamp01(cd / 7.5f));
                    float basePlain = 0.22f + coastRamp * 0.56f + Smooth(Clamp01(cd / 45f)) * 0.24f;

                    float pMask = 0f;
                    foreach (var pl in PLAINS) {
                        float ang = pl[4] * (float)Math.PI / 180f, cs = (float)Math.Cos(ang), sn = (float)Math.Sin(ang);
                        float ddx = x - pl[0], ddy = y - pl[1];
                        float u = (ddx * cs + ddy * sn) / pl[2], v = (-ddx * sn + ddy * cs) / pl[3];
                        float d2 = u * u + v * v;
                        if (d2 < 1.35f) {
                            float w = Smooth(Clamp01(1f - (float)Math.Sqrt(d2) / 1.15f));
                            if (w > pMask) pMask = w;
                        }
                    }
                    plainField[idx] = pMask;

                    float wx = x + (Fbm(x * 0.025f + 11f, y * 0.025f + 7f, 3) - 0.5f) * 16f;
                    float wy = y + (Fbm(x * 0.025f + 37f, y * 0.025f + 23f, 3) - 0.5f) * 16f;
                    float mtnH = 0f;
                    foreach (var range in MOUNTAINS) {
                        if (range.Length == 1) {
                            float dist = (float)Math.Sqrt((wx - range[0][0]) * (wx - range[0][0]) + (wy - range[0][1]) * (wy - range[0][1]));
                            if (dist < range[0][3] * 1.4f) {
                                float t = Smooth(Clamp01(1f - dist / (range[0][3] * 1.35f)));
                                float val = range[0][2] * (float)Math.Pow(t, 1.35);
                                if (val > mtnH) mtnH = val;
                            }
                        } else {
                            for (int s = 0; s < range.Length - 1; s++) {
                                float[] a = range[s], b = range[s + 1]; float segT;
                                float dist = SegDist(wx, wy, a[0], a[1], b[0], b[1], out segT);
                                float pw = Lerp(a[3], b[3], segT);
                                if (dist < pw * 1.45f) {
                                    float t = Smooth(Clamp01(1f - dist / (pw * 1.4f)));
                                    float val = Lerp(a[2], b[2], segT) * (float)Math.Pow(t, 1.3);
                                    if (val > mtnH) mtnH = val;
                                }
                            }
                        }
                    }
                    mtnH *= (1f - pMask * 0.85f);
                    mtnField[idx] = mtnH;

                    float ridgeMain = Ridged(x * 0.032f + 5f, y * 0.032f + 9f, 5);
                    float ridgeFine = Ridged(x * 0.085f + 19f, y * 0.085f + 3f, 3);
                    float foothills = Fbm(x * 0.022f + 41f, y * 0.022f + 13f, 4);
                    float gentleHills = (1f - pMask) * coastRamp * (foothills * 1.12f);
                    float plainUnd = pMask * (Fbm(x * 0.04f, y * 0.04f, 2) - 0.35f) * 0.14f;
                    float mtnCoast = Smooth(Clamp01(cd / 4.8f));
                    float sculptedMtn = mtnH * mtnCoast * (0.42f + 0.50f * ridgeMain + 0.18f * ridgeFine);
                    float plateau = Smooth(Clamp01((x - 860f) / 110f)) * (1f - pMask * 0.7f) * coastRamp * 0.95f;
                    float h = basePlain + gentleHills + plainUnd + sculptedMtn + plateau;
                    if (lakeMask[idx] > 0f) h = Lerp(h, Math.Max(0.45f, h * 0.65f + 0.18f), lakeMask[idx]);
                    height[idx] = h;
                }
            }

            // 3) REAL HYDRAULIC EROSION ON MOUNTAINS (140,000 droplets!)
            RunHydraulicErosion(height, mtnField, plainField, isSea, W, H, 140000);

            // Smooth lowlands gently so plains stay silky flat
            float[] smoothH = (float[])height.Clone();
            for (int y = 2; y < H - 2; y++) for (int x = 2; x < W - 2; x++) {
                int idx = y * W + x;
                if (isSea[idx] || mtnField[idx] > 1.8f) continue;
                float sum = 0f, wsum = 0f;
                for (int oy = -2; oy <= 2; oy++) for (int ox = -2; ox <= 2; ox++) {
                    int ni = (y + oy) * W + (x + ox);
                    if (isSea[ni]) continue;
                    float wt = 1f / (1f + ox * ox + oy * oy);
                    sum += height[ni] * wt; wsum += wt;
                }
                if (wsum > 0f) smoothH[idx] = Lerp(height[idx], sum / wsum, Clamp01(plainField[idx] * 0.88f + 0.25f));
            }
            height = smoothH;

            // River & Road masks (1024x904)
            float[] riverMask = new float[W * H];
            foreach (var rv in RIVERS) {
                for (int s = 0; s < rv.Length - 1; s++) {
                    float ax = rv[s][0], ay = rv[s][1], bx = rv[s+1][0], by = rv[s+1][1];
                    int minX = Math.Max(0, (int)(Math.Min(ax, bx) - 6)), maxX = Math.Min(W - 1, (int)(Math.Max(ax, bx) + 6));
                    int minY = Math.Max(0, (int)(Math.Min(ay, by) - 6)), maxY = Math.Min(H - 1, (int)(Math.Max(ay, by) + 6));
                    for (int y = minY; y <= maxY; y++) for (int x = minX; x <= maxX; x++) {
                        int idx = y * W + x; if (isSea[idx]) continue;
                        float wobX = x + (Noise(x * 0.09f, y * 0.09f) - 0.5f) * 4.5f;
                        float wobY = y + (Noise(x * 0.09f + 17f, y * 0.09f + 11f) - 0.5f) * 4.5f;
                        float t; float d = SegDist(wobX, wobY, ax, ay, bx, by, out t);
                        float v = Smooth(Clamp01(1f - d / 2.2f));
                        if (v > riverMask[idx]) riverMask[idx] = v;
                    }
                }
            }

            float[] roadMask = new float[W * H];
            foreach (var rd in ROADS) {
                for (int s = 0; s < rd.Length - 1; s++) {
                    float ax = rd[s][0], ay = rd[s][1], bx = rd[s+1][0], by = rd[s+1][1];
                    int minX = Math.Max(0, (int)(Math.Min(ax, bx) - 8)), maxX = Math.Min(W - 1, (int)(Math.Max(ax, bx) + 8));
                    int minY = Math.Max(0, (int)(Math.Min(ay, by) - 8)), maxY = Math.Min(H - 1, (int)(Math.Max(ay, by) + 8));
                    for (int y = minY; y <= maxY; y++) for (int x = minX; x <= maxX; x++) {
                        int idx = y * W + x; if (isSea[idx] || height[idx] < 0.28f) continue;
                        float wobX = x + (Noise(x * 0.06f + 3f, y * 0.06f) - 0.5f) * 5.0f;
                        float wobY = y + (Noise(x * 0.06f + 29f, y * 0.06f + 7f) - 0.5f) * 5.0f;
                        float t; float d = SegDist(wobX, wobY, ax, ay, bx, by, out t);
                        float v = Smooth(Clamp01(1f - d / 2.6f));
                        if (v > roadMask[idx]) roadMask[idx] = v;
                    }
                }
            }

            // Bilinear sampler
            Func<float[], float, float, float> Sample = (arr, fx, fy) => {
                fx = Math.Max(0f, Math.Min(W - 1.001f, fx));
                fy = Math.Max(0f, Math.Min(H - 1.001f, fy));
                int x0 = (int)fx, y0 = (int)fy;
                float u = fx - x0, v = fy - y0;
                int r0 = y0 * W, r1 = (y0 + 1) * W;
                float a = arr[r0 + x0], b = arr[r0 + x0 + 1], c = arr[r1 + x0], d = arr[r1 + x0 + 1];
                return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
            };

            // 4) Save ULTRA-SHARP 2049x2049 16-bit RAW Unity Heightmap!
            const int RES = 2049;
            byte[] raw16 = new byte[RES * RES * 2];
            for (int ty = 0; ty < RES; ty++) {
                float fy = (1f - (float)ty / (RES - 1)) * (H - 1);
                for (int tx = 0; tx < RES; tx++) {
                    float fx = ((float)tx / (RES - 1)) * (W - 1);
                    float hv = Sample(height, fx, fy);
                    // Add crisp micro-ridge detail on mountains at 2049 resolution
                    if (hv > 1.8f) {
                        float mf = Sample(mtnField, fx, fy);
                        hv += (Ridged(fx * 0.16f + 4f, fy * 0.16f + 11f, 3) - 0.45f) * Clamp01(mf * 0.18f) * 0.28f;
                    }
                    float norm = Clamp01((hv + 4.5f) / 16.0f);
                    ushort val16 = (ushort)Math.Round(norm * 65535f);
                    int o = (ty * RES + tx) * 2;
                    raw16[o] = (byte)(val16 & 0xFF);
                    raw16[o + 1] = (byte)((val16 >> 8) & 0xFF);
                }
            }
            File.WriteAllBytes(Path.Combine(mapDir, "heightmap.raw"), raw16);

            // 5) Save 1024x1024 8-Layer Unity Splatmaps (splat0.png + splat1.png, row 0 = North -> flipped in Unity loader)
            const int SRES = 1024;
            using (var s0 = new Bitmap(SRES, SRES, PixelFormat.Format32bppArgb))
            using (var s1 = new Bitmap(SRES, SRES, PixelFormat.Format32bppArgb)) {
                var sr = new Rectangle(0, 0, SRES, SRES);
                var d0 = s0.LockBits(sr, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                var d1 = s1.LockBits(sr, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                byte[] b0 = new byte[d0.Stride * SRES];
                byte[] b1 = new byte[d1.Stride * SRES];

                for (int sy = 0; sy < SRES; sy++) {
                    float fy = ((float)sy / (SRES - 1)) * (H - 1);
                    int r0 = sy * d0.Stride, r1 = sy * d1.Stride;
                    for (int sx = 0; sx < SRES; sx++) {
                        float fx = ((float)sx / (SRES - 1)) * (W - 1);
                        float h = Sample(height, fx, fy);
                        float pl = Sample(plainField, fx, fy);
                        float rd = Sample(roadMask, fx, fy);
                        float hL = Sample(height, fx - 1.1f, fy), hR = Sample(height, fx + 1.1f, fy);
                        float hU = Sample(height, fx, fy - 1.1f), hD = Sample(height, fx, fy + 1.1f);
                        float slope = (float)Math.Sqrt((hR - hL) * (hR - hL) + (hD - hU) * (hD - hU)) * 0.5f;
                        float south = Smooth(Clamp01((fy - 280f) / 480f));
                        float anat = Smooth(Clamp01((fx - 730f) / 140f)) * Smooth(Clamp01((fy - 310f) / 200f));
                        float nF = Fbm(fx * 0.045f + 55f, fy * 0.045f + 12f, 3);
                        float nM = Fbm(fx * 0.06f + 3f, fy * 0.06f + 7f, 3);

                        // Compute raw weights for 8 layers
                        float wBeach  = (h < 0.45f) ? Smooth(Clamp01((0.45f - h) / 0.38f)) * (1f - Smooth(Clamp01((slope - 0.16f) / 0.15f))) : 0f;
                        if (h <= 0.02f) wBeach = 1f;
                        float wRock   = Clamp01(Math.Max(Smooth(Clamp01((slope - 0.22f) / 0.26f)), Smooth(Clamp01((h - 3.6f) / 1.7f)) * 0.85f));
                        float snowL   = 6.2f + south * 0.65f + (nF - 0.5f) * 0.9f + slope * 1.1f;
                        float wSnow   = Smooth(Clamp01((h - snowL) / 0.85f));
                        float wRoad   = (h > 0.30f && slope < 0.35f) ? Smooth(Clamp01((rd - 0.25f) / 0.45f)) * 0.92f : 0f;
                        float wForest = Smooth(Clamp01((h - 1.05f) / 1.1f)) * (1f - Smooth(Clamp01((h - 4.3f) / 1.4f)))
                                      * (1f - pl * 0.88f) * Clamp01((nF - 0.20f) * 2.1f) * (1f - anat * 0.45f);
                        float wFarm   = (h > 0.35f && h < 1.55f && slope < 0.16f) ? Smooth(Clamp01((pl - 0.15f) / 0.45f)) * (0.55f + nM * 0.45f) : 0f;
                        float wSteppe = (h > 0.45f) ? Clamp01(anat * (1f - pl * 0.65f) * 0.80f + south * (1f - pl * 0.5f) * 0.30f) * (1f - wForest * 0.7f) : 0f;
                        float wGrass  = Math.Max(0.15f, 1f - wFarm * 0.8f - wForest * 0.85f - wSteppe * 0.8f);

                        // Priority blending: snow > road > rock > beach > land biomes
                        float rem = 1f;
                        float fSnow = Math.Min(rem, wSnow); rem -= fSnow;
                        float fRoad = Math.Min(rem, wRoad); rem -= fRoad;
                        float fRock = Math.Min(rem, wRock); rem -= fRock;
                        float fBeach = Math.Min(rem, wBeach); rem -= fBeach;
                        float landSum = wGrass + wFarm + wForest + wSteppe + 1e-5f;
                        float fGrass = rem * (wGrass / landSum);
                        float fFarm  = rem * (wFarm / landSum);
                        float fFor   = rem * (wForest / landSum);
                        float fStep  = rem * (wSteppe / landSum);

                        // Format32bppArgb bytes = [B, G, R, A]
                        int o0 = r0 + sx * 4, o1 = r1 + sx * 4;
                        b0[o0 + 2] = (byte)Math.Round(fGrass * 255f); // R = Layer 0 Grass
                        b0[o0 + 1] = (byte)Math.Round(fFarm  * 255f); // G = Layer 1 Farm
                        b0[o0 + 0] = (byte)Math.Round(fFor   * 255f); // B = Layer 2 Forest
                        b0[o0 + 3] = (byte)Math.Round(fStep  * 255f); // A = Layer 3 Steppe

                        b1[o1 + 2] = (byte)Math.Round(fRock  * 255f); // R = Layer 4 Rock
                        b1[o1 + 1] = (byte)Math.Round(fSnow  * 255f); // G = Layer 5 Snow
                        b1[o1 + 0] = (byte)Math.Round(fBeach * 255f); // B = Layer 6 Sand
                        b1[o1 + 3] = (byte)Math.Round(fRoad  * 255f); // A = Layer 7 Road
                    }
                }
                Marshal.Copy(b0, 0, d0.Scan0, b0.Length);
                Marshal.Copy(b1, 0, d1.Scan0, b1.Length);
                s0.UnlockBits(d0); s1.UnlockBits(d1);
                s0.Save(Path.Combine(mapDir, "splat0.png"), ImageFormat.Png);
                s1.Save(Path.Combine(mapDir, "splat1.png"), ImageFormat.Png);
            }

            // 6) Water Depth + River/Lake + Biome Tree Mask (1024x904)
            using (var wBmp = new Bitmap(W, H, PixelFormat.Format24bppRgb))
            using (var tBmp = new Bitmap(W, H, PixelFormat.Format24bppRgb)) {
                var wData = wBmp.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
                var tData = tBmp.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
                byte[] wb = new byte[wData.Stride * H];
                byte[] tb = new byte[tData.Stride * H];
                for (int y = 0; y < H; y++) {
                    int wr = y * wData.Stride, tr = y * tData.Stride;
                    for (int x = 0; x < W; x++) {
                        int idx = y * W + x;
                        float h = height[idx];
                        float dep = Clamp01(-h / 4.5f);
                        float pl = plainField[idx];
                        float rv = riverMask[idx];
                        float lk = lakeMask[idx];
                        // Water depth PNG: R=ocean depth, G=river/lake water ribbon, B=land(255)/sea(0)
                        wb[wr + x * 3 + 2] = (byte)Math.Round(dep * 255f);
                        wb[wr + x * 3 + 1] = (byte)Math.Round(Clamp01(Math.Max(rv, lk)) * 255f);
                        wb[wr + x * 3 + 0] = (h > 0.0f) ? (byte)255 : (byte)0;

                        // Tree Biome PNG: R=conifer density, G=oak/broadleaf density, B=olive/cypress density
                        float fN = Fbm(x * 0.045f + 55f, y * 0.045f + 12f, 3);
                        float alt = Smooth(Clamp01((h - 0.85f) / 0.9f)) * (1f - Smooth(Clamp01((h - 4.4f) / 1.1f)));
                        float anat = Smooth(Clamp01((x - 730f) / 140f)) * Smooth(Clamp01((y - 310f) / 200f));
                        float forest = alt * (1f - pl * 0.90f) * Clamp01((fN - 0.22f) * 2.2f) * (1f - anat * 0.45f) * (1f - roadMask[idx]);
                        float conifer = forest * Smooth(Clamp01((h - 1.9f) / 1.2f));
                        float oak = forest * (1f - Smooth(Clamp01((h - 2.6f) / 1.0f)));
                        float olive = (h > 0.38f && h < 1.8f && !isSea[idx]) ? Smooth(Clamp01((y - 260f) / 360f)) * (0.25f + (1f - pl) * 0.35f) * (1f - roadMask[idx]) : 0f;
                        tb[tr + x * 3 + 2] = (byte)Math.Round(Clamp01(conifer) * 255f);
                        tb[tr + x * 3 + 1] = (byte)Math.Round(Clamp01(oak) * 255f);
                        tb[tr + x * 3 + 0] = (byte)Math.Round(Clamp01(olive) * 255f);
                    }
                }
                Marshal.Copy(wb, 0, wData.Scan0, wb.Length);
                Marshal.Copy(tb, 0, tData.Scan0, tb.Length);
                wBmp.UnlockBits(wData); tBmp.UnlockBits(tData);
                wBmp.Save(Path.Combine(mapDir, "water_depth.png"), ImageFormat.Png);
                tBmp.Save(Path.Combine(mapDir, "tree_mask.png"), ImageFormat.Png);
            }

            // 7) Render Shaded Atlas Minimap (1024x904 -> minimap.jpg) + High-Res Relief Preview!
            using (var mBmp = new Bitmap(W, H, PixelFormat.Format24bppRgb)) {
                var mData = mBmp.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
                byte[] mb = new byte[mData.Stride * H];
                for (int y = 1; y < H - 1; y++) {
                    int row = y * mData.Stride;
                    for (int x = 1; x < W - 1; x++) {
                        int idx = y * W + x;
                        float h = height[idx];
                        int o = row + x * 3;
                        if (h <= 0f) {
                            float t = Clamp01((-h) / 3.8f);
                            mb[o + 2] = (byte)Lerp(46f, 16f, t);
                            mb[o + 1] = (byte)Lerp(148f, 52f, t);
                            mb[o + 0] = (byte)Lerp(162f, 88f, t);
                        } else {
                            float dx = (height[idx + 1] - height[idx - 1]) * 2.4f;
                            float dz = (height[idx + W] - height[idx - W]) * 2.4f;
                            float slope = (float)Math.Sqrt(dx * dx + dz * dz) * 0.25f;
                            float inv = 1f / (float)Math.Sqrt(dx * dx + dz * dz + 1f);
                            float ndl = Clamp01((-dx * inv) * (-0.62f) + inv * 0.58f + (-dz * inv) * (-0.52f));
                            float lit = 0.52f + ndl * 0.72f;

                            float pl = plainField[idx];
                            float r = Lerp(0.36f, 0.58f, pl), g = Lerp(0.50f, 0.59f, pl), b = Lerp(0.24f, 0.30f, pl);
                            float rk = Smooth(Clamp01((h - 3.2f) / 2.0f + slope * 0.6f));
                            r = Lerp(r, 0.55f, rk); g = Lerp(g, 0.52f, rk); b = Lerp(b, 0.47f, rk);
                            float sn = Smooth(Clamp01((h - 6.3f) / 1.0f));
                            r = Lerp(r, 0.94f, sn); g = Lerp(g, 0.95f, sn); b = Lerp(b, 0.97f, sn);
                            float rw = Clamp01(Math.Max(riverMask[idx], lakeMask[idx]));
                            if (rw > 0.35f) { r = 0.16f; g = 0.44f; b = 0.56f; }
                            if (roadMask[idx] > 0.45f) { r = Lerp(r, 0.76f, 0.6f); g = Lerp(g, 0.68f, 0.6f); b = Lerp(b, 0.50f, 0.6f); }

                            mb[o + 2] = (byte)(Clamp01(r * lit) * 255f);
                            mb[o + 1] = (byte)(Clamp01(g * lit) * 255f);
                            mb[o + 0] = (byte)(Clamp01(b * lit) * 255f);
                        }
                    }
                }
                Marshal.Copy(mb, 0, mData.Scan0, mb.Length);
                mBmp.UnlockBits(mData);
                SaveJpeg(mBmp, Path.Combine(mapDir, "minimap.jpg"), 90L);
                mBmp.Save(previewPath, ImageFormat.Png);
            }
        }

        // 8) Generate 8 Seamless Tiled 512x512 PBR Terrain Textures (Albedo + Normal)
        BakeTerrainPBR(texTerrain);
        // 9) Generate Seamless Water Normal, Water Foam, Soft Cloud & Architectural PBR Textures
        BakeWaterAndArchTextures(texWater, texArch);

        return "HQ Map + Erosion + 2049 RAW + 8 Splatmaps + 8 PBR Layers + Water/Arch Textures BAKED!";
    }

    static void BakeTerrainPBR(string dir) {
        const int S = 512;
        // Helper to save albedo JPG + tangent-space normal PNG from procedural height + RGB
        Action<string, Func<float, float, float[]>, float> makeLayer = (name, eval, nStrength) => {
            float[] hf = new float[S * S];
            using (var alb = new Bitmap(S, S, PixelFormat.Format24bppRgb)) {
                var r = new Rectangle(0, 0, S, S);
                var ad = alb.LockBits(r, ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
                byte[] ab = new byte[ad.Stride * S];
                for (int y = 0; y < S; y++) {
                    float v = (float)y / S;
                    int row = y * ad.Stride;
                    for (int x = 0; x < S; x++) {
                        float u = (float)x / S;
                        float[] res = eval(u, v); // {R, G, B, H}
                        ab[row + x * 3 + 2] = (byte)(Clamp01(res[0]) * 255f);
                        ab[row + x * 3 + 1] = (byte)(Clamp01(res[1]) * 255f);
                        ab[row + x * 3 + 0] = (byte)(Clamp01(res[2]) * 255f);
                        hf[y * S + x] = res[3];
                    }
                }
                Marshal.Copy(ab, 0, ad.Scan0, ab.Length);
                alb.UnlockBits(ad);
                SaveJpeg(alb, Path.Combine(dir, name + "_albedo.jpg"), 92L);
            }
            SaveNormalMap(hf, S, nStrength, Path.Combine(dir, name + "_normal.png"));
        };

        // 0: Realistic Mediterranean Meadow Grass (Bannerlord earthy olive-moss, NO neon lime!)
        makeLayer("grass", (u, v) => {
            float n1 = TFbm(u, v, 6, 4), n2 = TFbm(u, v, 24, 3), blade = TNoise(u * 96f, v * 96f, 96);
            float patch = Smooth(Clamp01((n1 - 0.30f) * 2.4f));
            float h = n1 * 0.42f + n2 * 0.33f + blade * 0.25f;
            float r = Lerp(0.20f, 0.34f, patch) + (blade - 0.5f) * 0.05f;
            float g = Lerp(0.28f, 0.40f, patch * 0.7f + n2 * 0.3f) + (blade - 0.5f) * 0.06f;
            float b = Lerp(0.13f, 0.19f, n2);
            return new[]{ r, g, b, h };
        }, 3.6f);

        // 1: Natural Cultivated Plains & Wheat Fields (organic earthy golden-olive mosaic, ZERO corduroy stripes!)
        makeLayer("farm", (u, v) => {
            float n1 = TFbm(u, v, 5, 4), n2 = TFbm(u, v, 20, 3), fine = TNoise(u * 80f, v * 80f, 80);
            float patch = Smooth(Clamp01((n1 - 0.36f) * 2.8f));
            float plow = (float)Math.Sin((u * 32f + n1 * 2.2f) * Math.PI * 2.0) * 0.018f;
            float h = n1 * 0.35f + n2 * 0.40f + fine * 0.25f + plow * 3f;
            float r = Lerp(0.32f, 0.48f, patch) + (n2 - 0.5f) * 0.06f + plow;
            float g = Lerp(0.36f, 0.44f, patch) + (fine - 0.5f) * 0.05f + plow;
            float b = Lerp(0.18f, 0.24f, patch);
            return new[]{ r, g, b, h };
        }, 3.2f);

        // 2: Forest Floor (deep woodland pine needles, damp moss & humus)
        makeLayer("forest", (u, v) => {
            float n1 = TFbm(u, v, 8, 4), n2 = TFbm(u, v, 32, 3), needle = TNoise(u * 80f, v * 80f, 80);
            float moss = Smooth(Clamp01((n1 - 0.42f) * 2.4f));
            float h = n1 * 0.4f + n2 * 0.35f + needle * 0.25f;
            float r = Lerp(0.16f, 0.15f, moss) + (needle - 0.5f) * 0.04f;
            float g = Lerp(0.19f, 0.26f, moss) + (n2 - 0.5f) * 0.05f;
            float b = Lerp(0.10f, 0.11f, moss);
            return new[]{ r, g, b, h };
        }, 4.5f);

        // 3: Anatolian Dry Steppe & Weathered Ochre Earth
        makeLayer("steppe", (u, v) => {
            float n1 = TFbm(u, v, 8, 4), n2 = TFbm(u, v, 28, 3), grit = TNoise(u * 72f, v * 72f, 72);
            float h = n1 * 0.45f + n2 * 0.35f + grit * 0.2f;
            float r = Lerp(0.38f, 0.52f, n1) + (grit - 0.5f) * 0.06f;
            float g = Lerp(0.34f, 0.45f, n1 * 0.8f + n2 * 0.2f);
            float b = Lerp(0.21f, 0.29f, n2);
            return new[]{ r, g, b, h };
        }, 4.5f);

        // 4: Stratified Mediterranean Limestone Cliff Rock (weathered dark-grey/taupe stone, crisp fractures!)
        makeLayer("rock", (u, v) => {
            float warp = TFbm(u, v, 6, 3) * 0.14f;
            float ledges = TRidged(u * 0.5f, v * 2.2f + warp, 8, 4);
            float crack = TVoronoi(u + warp * 0.35f, v * 1.4f, 12);
            float fine = TFbm(u, v, 32, 3);
            float grit = TNoise(u * 128f, v * 128f, 128);
            float fracture = Smooth(Clamp01((crack - 0.12f) / 0.25f));
            float h = ledges * 0.45f + fracture * 0.30f + fine * 0.17f + grit * 0.08f;
            float shade = 0.70f + 0.32f * fracture + (grit - 0.5f) * 0.12f;
            float r = Lerp(0.26f, 0.48f, ledges) * shade;
            float g = Lerp(0.25f, 0.45f, ledges) * shade;
            float b = Lerp(0.23f, 0.41f, ledges) * shade;
            return new[]{ r, g, b, h };
        }, 13.0f);

        // 5: Wind-Swept Alpine Snow (crisp natural albedo, never clips white!)
        makeLayer("snow", (u, v) => {
            float drift = TFbm(u * 1.0f, v * 2.0f, 6, 4);
            float fine = TFbm(u, v, 32, 3);
            float h = drift * 0.7f + fine * 0.3f;
            float r = Lerp(0.72f, 0.86f, h);
            float g = Lerp(0.76f, 0.88f, h);
            float b = Lerp(0.82f, 0.92f, h);
            return new[]{ r, g, b, h };
        }, 3.5f);

        // 6: Mediterranean Coastal Sand & Shingle (natural warm sand, NO glowing yellow!)
        makeLayer("sand", (u, v) => {
            float rip = (float)Math.Sin((v * 14f + TFbm(u, v, 6, 3) * 1.2f) * Math.PI * 2.0) * 0.5f + 0.5f;
            float grain = TNoise(u * 96f, v * 96f, 96);
            float h = rip * 0.50f + grain * 0.50f;
            float r = Lerp(0.49f, 0.60f, h);
            float g = Lerp(0.44f, 0.54f, h);
            float b = Lerp(0.32f, 0.41f, h);
            return new[]{ r, g, b, h };
        }, 3.2f);

        // 7: Authentic Roman / Ottoman Packed Earth & Gravel Road (Via Egnatia — ZERO polka dots!)
        makeLayer("road", (u, v) => {
            float n1 = TFbm(u, v, 10, 4);
            float n2 = TFbm(u, v, 32, 3);
            float gravel = TNoise(u * 128f, v * 128f, 128);
            float cob = Smooth(Clamp01((TVoronoi(u, v, 26) - 0.08f) / 0.16f));
            float h = n1 * 0.42f + n2 * 0.28f + gravel * 0.18f + cob * 0.12f;
            float r = Lerp(0.38f, 0.50f, n1 * 0.6f + cob * 0.25f + gravel * 0.15f);
            float g = Lerp(0.33f, 0.44f, n1 * 0.6f + cob * 0.25f + gravel * 0.15f);
            float b = Lerp(0.24f, 0.33f, n1 * 0.6f + cob * 0.25f + gravel * 0.15f);
            return new[]{ r, g, b, h };
        }, 4.8f);
    }

    static void BakeWaterAndArchTextures(string waterDir, string archDir) {
        const int S = 512;
        // Seamless Ocean Wave Normal Map (multi-directional swells)
        float[] wh = new float[S * S];
        for (int y = 0; y < S; y++) {
            float v = (float)y / S;
            for (int x = 0; x < S; x++) {
                float u = (float)x / S;
                float n1 = TFbm(u, v, 6, 5);
                float n2 = TRidged(u + 0.23f, v + 0.41f, 10, 4) * 0.45f;
                float swell = (float)Math.Sin((u * 4f + v * 2f + n1 * 0.6f) * Math.PI * 2.0) * 0.12f;
                wh[y * S + x] = n1 * 0.6f + n2 * 0.4f + swell;
            }
        }
        SaveNormalMap(wh, S, 7.0f, Path.Combine(waterDir, "water_normal.png"));

        // Seamless Cellular Sea Foam Texture
        using (var fBmp = new Bitmap(S, S, PixelFormat.Format24bppRgb)) {
            var r = new Rectangle(0, 0, S, S);
            var d = fBmp.LockBits(r, ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
            byte[] b = new byte[d.Stride * S];
            for (int y = 0; y < S; y++) {
                float v = (float)y / S; int row = y * d.Stride;
                for (int x = 0; x < S; x++) {
                    float u = (float)x / S;
                    float w = TFbm(u, v, 8, 3) * 0.08f;
                    float c1 = TVoronoi(u + w, v - w, 14);
                    float c2 = TVoronoi(u - w, v + w, 28);
                    float lace = Clamp01(Smooth(Clamp01((c1 - 0.22f) * 2.4f)) * 0.7f + Smooth(Clamp01((c2 - 0.24f) * 2.4f)) * 0.45f);
                    byte val = (byte)(lace * 255f);
                    b[row + x * 3] = val; b[row + x * 3 + 1] = val; b[row + x * 3 + 2] = val;
                }
            }
            Marshal.Copy(b, 0, d.Scan0, b.Length);
            fBmp.UnlockBits(d);
            fBmp.Save(Path.Combine(waterDir, "water_foam.png"), ImageFormat.Png);
        }

        // Soft Fluffy Cumulus Cloud Sprite (512x512 RGBA)
        using (var cBmp = new Bitmap(S, S, PixelFormat.Format32bppArgb)) {
            using (var gr = Graphics.FromImage(cBmp)) gr.Clear(Color.Transparent);
            var rng = new Random(777);
            var r = new Rectangle(0, 0, S, S);
            var d = cBmp.LockBits(r, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            byte[] cb = new byte[d.Stride * S];
            float[,] puffs = new float[28, 3];
            for (int i = 0; i < 28; i++) {
                puffs[i, 0] = 0.5f + (float)(rng.NextDouble() - 0.5) * 0.52f;
                puffs[i, 1] = 0.5f + (float)(rng.NextDouble() - 0.5) * 0.24f;
                puffs[i, 2] = 0.11f + (float)rng.NextDouble() * 0.13f;
            }
            for (int y = 0; y < S; y++) {
                float v = (float)y / S; int row = y * d.Stride;
                for (int x = 0; x < S; x++) {
                    float u = (float)x / S;
                    float a = 0f;
                    for (int i = 0; i < 28; i++) {
                        float dx = u - puffs[i, 0], dy = v - puffs[i, 1];
                        float dist = (float)Math.Sqrt(dx * dx + dy * dy) / puffs[i, 2];
                        if (dist < 1f) a += (1f - dist * dist) * 0.32f;
                    }
                    a = Clamp01(a * (0.75f + TFbm(u, v, 6, 3) * 0.45f));
                    float shade = Lerp(1.0f, 0.84f, Smooth(Clamp01((v - 0.45f) * 2.2f)));
                    cb[row + x * 4 + 3] = (byte)(a * 230f);
                    cb[row + x * 4 + 2] = (byte)(shade * 255f);
                    cb[row + x * 4 + 1] = (byte)(shade * 252f);
                    cb[row + x * 4 + 0] = (byte)(shade * 246f);
                }
            }
            Marshal.Copy(cb, 0, d.Scan0, cb.Length);
            cBmp.UnlockBits(d);
            cBmp.Save(Path.Combine(waterDir, "cloud_soft.png"), ImageFormat.Png);
        }

        // Architectural Texture 1: Weathered Byzantine alternating limestone + red brick (Theodosian Walls!)
        using (var bmp = new Bitmap(256, 256, PixelFormat.Format24bppRgb)) {
            using (var g = Graphics.FromImage(bmp)) {
                g.Clear(Color.FromArgb(132, 120, 98));
                var rng = new Random(1453);
                int y = 0, row = 0;
                while (y < 256) {
                    bool brick = (row % 6) >= 4;
                    int bh = brick ? 6 : 14, bw = brick ? 18 : 30;
                    for (int x = -(row % 2) * bw / 2; x < 256; x += bw) {
                        int j = rng.Next(-14, 15);
                        Color c = brick
                            ? Color.FromArgb(Clamp255(126 + j), Clamp255(62 + j/2), Clamp255(46 + j/2))
                            : Color.FromArgb(Clamp255(166 + j), Clamp255(152 + j), Clamp255(126 + j));
                        using (var br = new SolidBrush(c)) g.FillRectangle(br, x + 1, y + 1, bw - 2, bh - 2);
                    }
                    y += bh; row++;
                }
            }
            SaveJpeg(bmp, Path.Combine(archDir, "arch_byz_wall.jpg"), 92L);
        }

        // Architectural Texture 2: Weathered Ottoman warm limestone ashlar (realistic, never blows out!)
        using (var bmp = new Bitmap(256, 256, PixelFormat.Format24bppRgb)) {
            using (var g = Graphics.FromImage(bmp)) {
                g.Clear(Color.FromArgb(128, 120, 102));
                var rng = new Random(1361);
                for (int r = 0; r < 16; r++) for (int x = -(r % 2) * 16; x < 256; x += 32) {
                    int j = rng.Next(-12, 13);
                    using (var br = new SolidBrush(Color.FromArgb(Clamp255(178 + j), Clamp255(168 + j), Clamp255(146 + j))))
                        g.FillRectangle(br, x + 1, r * 16 + 1, 30, 14);
                }
            }
            SaveJpeg(bmp, Path.Combine(archDir, "arch_ashlar.jpg"), 92L);
        }

        // Architectural Texture 3: Weathered Mediterranean terracotta barrel roof tiles
        using (var bmp = new Bitmap(256, 256, PixelFormat.Format24bppRgb)) {
            using (var g = Graphics.FromImage(bmp)) {
                g.Clear(Color.FromArgb(112, 50, 32));
                var rng = new Random(444);
                for (int r = 0; r < 16; r++) for (int k = 0; k < 17; k++) {
                    int off = (r % 2) * 8;
                    int j = rng.Next(-16, 17);
                    using (var br = new SolidBrush(Color.FromArgb(Clamp255(146 + j), Clamp255(66 + j/2), Clamp255(42 + j/2))))
                        g.FillEllipse(br, k * 16 + off - 8, r * 16 - 2, 15, 18);
                }
            }
            SaveJpeg(bmp, Path.Combine(archDir, "arch_roof.jpg"), 92L);
        }

        // Architectural Texture 4: Organic Leafy Foliage Texture for 3D Trees (breaks up smooth shapes!)
        using (var bmp = new Bitmap(256, 256, PixelFormat.Format24bppRgb)) {
            var r = new Rectangle(0, 0, 256, 256);
            var d = bmp.LockBits(r, ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
            byte[] fb = new byte[d.Stride * 256];
            for (int y = 0; y < 256; y++) {
                float v = (float)y / 256f; int row = y * d.Stride;
                for (int x = 0; x < 256; x++) {
                    float u = (float)x / 256f;
                    float n1 = TFbm(u, v, 8, 4);
                    float leaf = TVoronoi(u, v, 20);
                    float vShade = Clamp01(0.55f + (1f - leaf) * 0.45f + (n1 - 0.5f) * 0.35f);
                    fb[row + x * 3 + 2] = (byte)(Clamp01(vShade * 0.90f) * 255f);
                    fb[row + x * 3 + 1] = (byte)(Clamp01(vShade * 1.00f) * 255f);
                    fb[row + x * 3 + 0] = (byte)(Clamp01(vShade * 0.82f) * 255f);
                }
            }
            Marshal.Copy(fb, 0, d.Scan0, fb.Length);
            bmp.UnlockBits(d);
            SaveJpeg(bmp, Path.Combine(archDir, "tree_foliage.jpg"), 90L);
        }

        // Architectural Texture 5: Ottoman Crimson Hilal & Star Banner
        using (var bmp = new Bitmap(256, 160, PixelFormat.Format24bppRgb)) {
            using (var g = Graphics.FromImage(bmp)) {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.Clear(Color.FromArgb(148, 20, 22));
                using (var pen = new Pen(Color.FromArgb(204, 164, 54), 6)) g.DrawRectangle(pen, 5, 5, 246, 150);
                using (var wb = new SolidBrush(Color.FromArgb(236, 228, 210))) g.FillEllipse(wb, 62, 34, 92, 92);
                using (var rb = new SolidBrush(Color.FromArgb(148, 20, 22))) g.FillEllipse(rb, 82, 42, 76, 76);
                var pts = new PointF[16];
                for (int i = 0; i < 16; i++) {
                    float rad = (i % 2 == 0) ? 24f : 10f;
                    double a = i * Math.PI / 8.0;
                    pts[i] = new PointF(176f + (float)Math.Cos(a) * rad, 80f + (float)Math.Sin(a) * rad);
                }
                using (var wb = new SolidBrush(Color.FromArgb(236, 228, 210))) g.FillPolygon(wb, pts);
            }
            bmp.Save(Path.Combine(archDir, "banner_ottoman.png"), ImageFormat.Png);
        }

        // Architectural Texture 6: Byzantine Imperial Palaiologos Banner (Burgundy + Gold Cross + 4 Betas)
        using (var bmp = new Bitmap(256, 160, PixelFormat.Format24bppRgb)) {
            using (var g = Graphics.FromImage(bmp)) {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.Clear(Color.FromArgb(108, 24, 56));
                using (var pen = new Pen(Color.FromArgb(212, 172, 54), 5)) g.DrawRectangle(pen, 4, 4, 248, 152);
                using (var gb = new SolidBrush(Color.FromArgb(216, 176, 56))) {
                    g.FillRectangle(gb, 114, 14, 28, 132);
                    g.FillRectangle(gb, 24, 66, 208, 28);
                    // 4 Imperial corner medallions
                    g.FillEllipse(gb, 50, 26, 26, 26); g.FillEllipse(gb, 180, 26, 26, 26);
                    g.FillEllipse(gb, 50, 108, 26, 26); g.FillEllipse(gb, 180, 108, 26, 26);
                }
            }
            bmp.Save(Path.Combine(archDir, "banner_byzantine.png"), ImageFormat.Png);
        }

        // Architectural Texture 7: Genoese Cross Banner (Galata / Midilli)
        using (var bmp = new Bitmap(256, 160, PixelFormat.Format24bppRgb)) {
            using (var g = Graphics.FromImage(bmp)) {
                g.Clear(Color.FromArgb(216, 208, 194));
                using (var rb = new SolidBrush(Color.FromArgb(156, 26, 28))) {
                    g.FillRectangle(rb, 114, 0, 28, 160);
                    g.FillRectangle(rb, 0, 66, 256, 28);
                }
            }
            bmp.Save(Path.Combine(archDir, "banner_genoa.png"), ImageFormat.Png);
        }

        // Architectural Texture 8: Knights of Rhodes Hospitaller Cross Banner
        using (var bmp = new Bitmap(256, 160, PixelFormat.Format24bppRgb)) {
            using (var g = Graphics.FromImage(bmp)) {
                g.Clear(Color.FromArgb(148, 26, 26));
                using (var wb = new SolidBrush(Color.FromArgb(228, 222, 210))) {
                    g.FillRectangle(wb, 114, 16, 28, 128);
                    g.FillRectangle(wb, 44, 66, 168, 28);
                }
            }
            bmp.Save(Path.Combine(archDir, "banner_knights.png"), ImageFormat.Png);
        }
    }

    static int Clamp255(int v) { return v < 0 ? 0 : (v > 255 ? 255 : v); }

    static void SaveNormalMap(float[] hf, int S, float strength, string path) {
        using (var bmp = new Bitmap(S, S, PixelFormat.Format24bppRgb)) {
            var r = new Rectangle(0, 0, S, S);
            var d = bmp.LockBits(r, ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
            byte[] nb = new byte[d.Stride * S];
            for (int y = 0; y < S; y++) {
                int yU = ((y - 1 + S) % S) * S, yD = ((y + 1) % S) * S, row = y * d.Stride;
                for (int x = 0; x < S; x++) {
                    int xL = (x - 1 + S) % S, xR = (x + 1) % S;
                    float dx = (hf[y * S + xR] - hf[y * S + xL]) * strength;
                    float dy = (hf[yD + x] - hf[yU + x]) * strength;
                    float inv = 1f / (float)Math.Sqrt(dx * dx + dy * dy + 1f);
                    nb[row + x * 3 + 2] = (byte)((-dx * inv * 0.5f + 0.5f) * 255f);
                    nb[row + x * 3 + 1] = (byte)((dy * inv * 0.5f + 0.5f) * 255f);
                    nb[row + x * 3 + 0] = (byte)((inv * 0.5f + 0.5f) * 255f);
                }
            }
            Marshal.Copy(nb, 0, d.Scan0, nb.Length);
            bmp.UnlockBits(d);
            bmp.Save(path, ImageFormat.Png);
        }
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
[HQMapBaker]::BakeAll($SourceImage, $ProjectRoot, $PreviewPath)
