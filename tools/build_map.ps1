param(
  [string]$SourceImage = "C:\Users\Osman Güneş\.gemini\antigravity\brain\e97a2ba2-0c58-4c71-b6a9-3b83369b639b\.user_uploaded\media_1796751928385_2b0d59be.jpg",
  [string]$OutDir = "c:\Users\Osman Güneş\OneDrive\Desktop\OyunOne\Assets\MapData",
  [string]$PreviewPath = "C:\Users\Osman Güneş\.gemini\antigravity\brain\e97a2ba2-0c58-4c71-b6a9-3b83369b639b\scratch\relief_preview.png"
)

New-Item -ItemType Directory -Force $OutDir | Out-Null

$code = @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

public class MapBaker {
    // ---- Fast deterministic 2D noise ----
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
            v += amp * Noise(x * f, y * f);
            norm += amp;
            f *= 2.03f; amp *= 0.5f;
        }
        return v / norm;
    }
    // Sharp eroded ridged multifractal noise (realistic mountain crests & spurs)
    static float Ridged(float x, float y, int oct) {
        float sum = 0f, amp = 0.55f, f = 1f, weight = 1f, norm = 0f;
        for (int i = 0; i < oct; i++) {
            float n = 1f - Math.Abs(Noise(x * f, y * f) * 2f - 1f);
            n = n * n * weight;
            weight = Clamp01(n * 1.8f);
            sum += n * amp;
            norm += amp;
            f *= 2.12f; amp *= 0.48f;
        }
        return sum / norm;
    }

    static float SegDist(float px, float py, float ax, float ay, float bx, float by, out float segT) {
        float vx = bx - ax, vy = by - ay;
        float l2 = vx * vx + vy * vy;
        segT = l2 < 1e-6f ? 0f : Clamp01(((px - ax) * vx + (py - ay) * vy) / l2);
        float dx = px - (ax + vx * segT), dy = py - (ay + vy * segT);
        return (float)Math.Sqrt(dx * dx + dy * dy);
    }

    // Distance field using 2-pass Chamfer / Jump-Flood style exact EDT (1D squared EDT in X then Y)
    static float[] ComputeEDT(bool[] mask, int W, int H) {
        const float INF = 1e9f;
        float[] d = new float[W * H];
        for (int i = 0; i < W * H; i++) d[i] = mask[i] ? 0f : INF;
        float[] f = new float[Math.Max(W, H)];
        int[] v = new int[Math.Max(W, H)];
        float[] z = new float[Math.Max(W, H) + 1];

        // Columns
        for (int x = 0; x < W; x++) {
            for (int y = 0; y < H; y++) f[y] = d[y * W + x];
            Edt1D(f, H, v, z);
            for (int y = 0; y < H; y++) d[y * W + x] = f[y];
        }
        // Rows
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
                if (s <= z[k]) { k--; if (k < 0) { k = 0; break; } }
                else break;
            }
            k++; v[k] = q; z[k] = s; z[k + 1] = 1e18f;
        }
        float[] outArr = new float[n];
        int kk = 0;
        for (int q = 0; q < n; q++) {
            while (z[kk + 1] < q) kk++;
            int vk = v[kk];
            float dq = q - vk;
            outArr[q] = dq * dq + f[vk];
        }
        Array.Copy(outArr, f, n);
    }

    // ---- Mountain Ridge definitions in 1024x904 pixel space ----
    // Each node: { px, py, peakHeight, halfWidthPx }
    static readonly float[][][] MOUNTAINS = new float[][][] {
        // 1. Stara Planina (Balkan Mountains)
        new[] { new[]{355f,6f,6.4f,34f}, new[]{455f,28f,7.0f,34f}, new[]{560f,46f,6.5f,32f}, new[]{665f,54f,5.2f,28f}, new[]{738f,58f,3.6f,22f} },
        // 2. Rila & Pirin (Musala & Vihren - highest peaks in Balkans)
        new[] { new[]{372f,106f,8.6f,34f}, new[]{395f,146f,8.2f,32f}, new[]{422f,184f,6.8f,28f} },
        // 3. Rodop Dağları (Rhodopes)
        new[] { new[]{422f,146f,6.4f,36f}, new[]{486f,164f,6.5f,40f}, new[]{546f,186f,5.5f,36f}, new[]{600f,192f,4.2f,28f} },
        // 4. Dinaric / Prokletije / North Albania
        new[] { new[]{95f,28f,7.6f,36f}, new[]{148f,66f,7.8f,36f}, new[]{196f,92f,7.4f,34f} },
        // 5. Šar, Korab, Jablanica (Macedonia / Inland Albania)
        new[] { new[]{194f,94f,7.5f,34f}, new[]{170f,160f,7.0f,34f}, new[]{176f,228f,6.2f,34f}, new[]{198f,282f,5.6f,30f} },
        // 6. Southern Albania / Epirus coastal mountains
        new[] { new[]{116f,274f,5.4f,24f}, new[]{142f,330f,5.6f,26f}, new[]{174f,382f,5.0f,26f} },
        // 7. Pindus Spine (Great backbone of Greece)
        new[] { new[]{206f,286f,6.8f,34f}, new[]{226f,350f,7.8f,36f}, new[]{248f,422f,7.6f,36f}, new[]{280f,474f,7.0f,34f}, new[]{320f,504f,6.8f,30f}, new[]{358f,520f,5.8f,24f} },
        // 8. Vermio / Voras (west of Thessalonica plain)
        new[] { new[]{288f,236f,5.6f,24f}, new[]{296f,284f,5.2f,22f} },
        // 9. Mount Olympus & Ossa & Pelion (east rim of Thessaly)
        new[] { new[]{318f,330f,9.2f,24f}, new[]{342f,365f,5.6f,18f}, new[]{368f,408f,4.8f,18f} },
        // 10. Chalkidiki & Mount Athos
        new[] { new[]{404f,284f,3.2f,18f}, new[]{430f,300f,3.5f,16f}, new[]{455f,322f,5.6f,13f} },
        // 11. Istranca / Yıldız Dağları (low lush forested ridge along Thracian Black Sea)
        new[] { new[]{736f,108f,2.9f,24f}, new[]{762f,152f,3.1f,25f}, new[]{804f,192f,2.6f,22f} },
        // 12. Peloponnese North (Erymanthos / Aroania / Cyllene)
        new[] { new[]{262f,562f,6.2f,24f}, new[]{302f,564f,6.8f,26f}, new[]{334f,575f,6.0f,22f} },
        // 13. Peloponnese Taygetus (behind Mistra!) & Parnon
        new[] { new[]{300f,624f,6.6f,22f}, new[]{310f,686f,7.6f,22f}, new[]{320f,742f,5.4f,18f} },
        new[] { new[]{342f,634f,5.2f,18f}, new[]{356f,706f,4.6f,16f} },
        // 14. Evia (Mount Dirfi) & Attica hills
        new[] { new[]{424f,492f,4.6f,18f}, new[]{462f,538f,4.0f,16f} },
        new[] { new[]{418f,556f,3.6f,16f} },
        // 15. Crete (Lefka Ori, Psiloritis / Ida, Dikti) - aligned to Crete's exact spine (y=834..848)
        new[] { new[]{442f,836f,6.4f,16f}, new[]{514f,842f,7.2f,20f}, new[]{594f,846f,5.8f,18f} },
        // 16. Samanlı Dağları (Kocaeli / Yalova)
        new[] { new[]{885f,256f,4.6f,18f}, new[]{932f,256f,5.0f,20f}, new[]{990f,246f,4.8f,24f} },
        // 17. Uludağ (Bithynian Olympus - towering right behind Bursa!)
        new[] { new[]{884f,328f,8.8f,26f}, new[]{918f,342f,7.2f,26f} },
        // 18. Kaz Dağları (Mount Ida - Biga / Troad)
        new[] { new[]{678f,354f,6.4f,24f}, new[]{726f,366f,6.0f,26f} },
        // 19. Spil & Bozdağlar (between Gediz/Manisa and Küçük Menderes)
        new[] { new[]{758f,498f,5.8f,20f}, new[]{816f,512f,6.8f,24f}, new[]{878f,518f,6.5f,26f} },
        // 20. Aydın Dağları (north of Büyük Menderes)
        new[] { new[]{768f,558f,5.8f,20f}, new[]{834f,562f,6.5f,22f}, new[]{896f,564f,6.2f,24f} },
        // 21. Menteşe Dağları (SW Anatolia)
        new[] { new[]{790f,624f,6.0f,26f}, new[]{848f,648f,6.8f,30f}, new[]{896f,664f,6.4f,28f} },
        // 22. Phrygian / Murat & Türkmen Highlands (Kütahya / Germiyan)
        new[] { new[]{936f,382f,5.2f,42f}, new[]{986f,440f,6.0f,46f}, new[]{968f,520f,5.8f,46f}, new[]{988f,596f,5.6f,44f} },
        // 23. Batı Toroslar / Bey Dağları (Teke - SE corner)
        new[] { new[]{926f,654f,6.8f,36f}, new[]{974f,688f,7.8f,40f}, new[]{988f,748f,7.2f,38f} },
        // 24. Major Aegean Islands (Lesbos, Chios, Samos, Rhodes, Naxos)
        new[] { new[]{632f,432f,3.4f,15f} },
        new[] { new[]{616f,522f,3.2f,13f} },
        new[] { new[]{675f,580f,3.6f,12f} },
        new[] { new[]{804f,764f,4.0f,16f} },
        new[] { new[]{572f,654f,3.0f,12f} },
        // 25. Eastern Macedonia / Kopaonik / Osogovo (north of Skopje)
        new[] { new[]{274f,46f,6.2f,34f}, new[]{316f,102f,5.4f,32f} },
    };

    // ---- Major Flat Fertile Plains (cx, cy, rx, ry, angleDeg, targetElevation) ----
    // Explicitly keeps plains flat, smooth, and naturally elevated (NEVER sunken pits!)
    static readonly float[][] PLAINS = new float[][] {
        new[]{ 705f, 182f, 68f, 36f, 22f, 0.78f },  // Trakya / Ergene Ovası
        new[]{ 555f, 110f, 88f, 26f,  8f, 0.85f },  // Yukarı Trakya / Filibe (Maritsa) Ovası
        new[]{ 652f, 152f, 34f, 44f, -8f, 0.72f },  // Edirne / Meriç Ovası
        new[]{ 340f, 262f, 32f, 24f,  0f, 0.62f },  // Selanik / Vardar Ovası
        new[]{ 305f, 396f, 44f, 32f, 12f, 0.80f },  // Teselya Ovası (Larissa - Trikala)
        new[]{ 812f, 304f, 64f, 22f,  2f, 0.70f },  // Bursa / Susurluk Ovası
        new[]{ 775f, 474f, 60f, 16f,  6f, 0.68f },  // Gediz (Manisa) Ovası
        new[]{ 808f, 586f, 70f, 15f, -3f, 0.68f },  // Büyük Menderes Ovası
        new[]{ 538f, 232f, 52f, 18f,  0f, 0.62f },  // Batı Trakya (Gümülcine / Kavala) kıyı ovası
        new[]{ 248f, 134f, 26f, 22f,  0f, 0.90f },  // Üsküp (Vardar) Ovası
        new[]{ 456f, 100f, 38f, 16f,  0f, 0.95f },  // Sofya / Filibe geçidi
        new[]{ 224f, 594f, 24f, 26f,  0f, 0.62f },  // Elis / Batı Mora kıyı ovası
    };

    // ---- Real Rivers in 1024x904 pixel space (each polyline + width) ----
    static readonly float[][][] RIVERS = new float[][][] {
        // Meriç (Maritsa)
        new[] { new[]{430f,86f}, new[]{495f,102f}, new[]{565f,106f}, new[]{618f,116f}, new[]{656f,132f}, new[]{660f,176f}, new[]{648f,218f}, new[]{622f,256f} },
        // Tunca
        new[] { new[]{622f,62f}, new[]{644f,96f}, new[]{656f,132f} },
        // Arda
        new[] { new[]{528f,166f}, new[]{594f,152f}, new[]{656f,132f} },
        // Struma (Strymon)
        new[] { new[]{370f,82f}, new[]{392f,148f}, new[]{404f,212f}, new[]{418f,248f} },
        // Mesta (Nestos)
        new[] { new[]{432f,166f}, new[]{476f,202f}, new[]{514f,234f} },
        // Vardar (Axios)
        new[] { new[]{238f,132f}, new[]{282f,178f}, new[]{316f,224f}, new[]{342f,268f} },
        // Peneios (Teselya)
        new[] { new[]{262f,374f}, new[]{298f,394f}, new[]{332f,386f}, new[]{348f,354f} },
        // Gediz
        new[] { new[]{888f,458f}, new[]{816f,476f}, new[]{748f,486f}, new[]{692f,485f} },
        // Büyük Menderes
        new[] { new[]{912f,580f}, new[]{834f,584f}, new[]{756f,590f}, new[]{706f,592f} },
        // Susurluk
        new[] { new[]{796f,408f}, new[]{806f,348f}, new[]{818f,292f} },
        // Sakarya
        new[] { new[]{992f,296f}, new[]{966f,264f}, new[]{968f,222f} },
        // Drin (Albania)
        new[] { new[]{182f,184f}, new[]{150f,124f}, new[]{108f,102f}, new[]{82f,112f} },
    };

    // ---- Trade Roads (between major cities in pixel space) ----
    static readonly float[][][] ROADS = new float[][][] {
        // Via Egnatia / Imperial Highway: Constantinople -> Edirne -> Philippopolis -> Sofia
        new[] { new[]{846f,224f}, new[]{785f,212f}, new[]{720f,178f}, new[]{656f,132f}, new[]{580f,116f}, new[]{502f,102f}, new[]{400f,74f} },
        // Edirne -> Gallipoli
        new[] { new[]{656f,132f}, new[]{665f,205f}, new[]{668f,278f} },
        // Via Egnatia: Edirne -> Thessalonica -> Ohrid -> Kroja
        new[] { new[]{656f,132f}, new[]{572f,216f}, new[]{478f,236f}, new[]{364f,260f}, new[]{292f,258f}, new[]{212f,210f}, new[]{108f,150f} },
        // Thessalonica -> Larissa -> Athens -> Mistra
        new[] { new[]{364f,260f}, new[]{332f,318f}, new[]{326f,388f}, new[]{358f,458f}, new[]{424f,568f}, new[]{368f,584f}, new[]{316f,686f} },
        // Thessalonica -> Skopje -> Novo Brdo
        new[] { new[]{364f,260f}, new[]{310f,205f}, new[]{244f,136f}, new[]{246f,42f} },
        // Anatolia: Bursa -> Constantinople (via Nicomedia) & Bursa -> Manisa -> Smyrna & Bursa -> Kütahya
        new[] { new[]{866f,304f}, new[]{912f,274f}, new[]{926f,238f}, new[]{862f,224f} },
        new[] { new[]{866f,304f}, new[]{794f,356f}, new[]{748f,484f} },
        new[] { new[]{866f,304f}, new[]{928f,354f}, new[]{972f,394f} },
        new[] { new[]{748f,484f}, new[]{788f,588f}, new[]{826f,672f} },
    };

    // ---- Major lakes (cx, cy, rx, ry) ----
    static readonly float[][] LAKES = new float[][] {
        new[]{ 184f, 214f, 8f, 13f },  // Lake Ohrid
        new[]{ 203f, 224f, 7f, 9f },   // Lake Prespa
        new[]{ 908f, 278f, 13f, 5f },  // Lake İznik
        new[]{ 830f, 304f, 9f, 5f },   // Lake Ulubat
        new[]{ 774f, 304f, 9f, 6f },   // Lake Manyas
    };

    public static string Bake(string srcPath, string outDir, string previewPath) {
        using (var bmp = new Bitmap(srcPath)) {
            int W = bmp.Width, H = bmp.Height;
            var rect = new Rectangle(0, 0, W, H);
            var data = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            int stride = data.Stride;
            byte[] rgb = new byte[stride * H];
            Marshal.Copy(data.Scan0, rgb, 0, rgb.Length);
            bmp.UnlockBits(data);

            // 1) Extract Sea Mask
            bool[] seaColor = new bool[W * H];
            bool[] darkInk = new bool[W * H];
            bool[] warmLand = new bool[W * H];
            for (int y = 0; y < H; y++) {
                int row = y * stride;
                for (int x = 0; x < W; x++) {
                    int b = rgb[row + x * 3], g = rgb[row + x * 3 + 1], r = rgb[row + x * 3 + 2];
                    int idx = y * W + x;
                    if (r >= 172 && r <= 218 && g >= 220 && g <= 248 && b >= 240 && (b - r) >= 38 && (g - r) >= 22)
                        seaColor[idx] = true;
                    int maxc = Math.Max(r, Math.Max(g, b)), minc = Math.Min(r, Math.Min(g, b));
                    if (maxc < 145 && (maxc - minc) < 38) darkInk[idx] = true;
                    // Distinct interior land fill colors (excludes black text & sea blue)
                    if (!seaColor[idx] && !darkInk[idx] && maxc > 148) warmLand[idx] = true;
                }
            }

            bool[] isSea = new bool[W * H];
            var q = new Queue<int>();
            int[,] seeds = new int[,] {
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

            // Shave dark coastal text strokes touching the sea, then run EDT opening (r = 2.65px)
            float[] dSeaPre = ComputeEDT(isSea, W, H);
            for (int i = 0; i < W * H; i++) {
                if (!isSea[i] && darkInk[i] && dSeaPre[i] < 5.5f) isSea[i] = true;
            }
            bool[] tmpLand = new bool[W * H];
            for (int i = 0; i < W * H; i++) tmpLand[i] = !isSea[i];
            float[] dSea0 = ComputeEDT(isSea, W, H);
            bool[] erodedLand = new bool[W * H];
            for (int i = 0; i < W * H; i++) erodedLand[i] = dSea0[i] >= 2.85f;
            float[] dEroded = ComputeEDT(erodedLand, W, H);
            for (int i = 0; i < W * H; i++) {
                isSea[i] = !(tmpLand[i] && dEroded[i] <= 3.05f);
            }
            // Also remove any tiny leftover specks < 28px
            int[] comp = new int[W * H];
            int cid = 0;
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
                if (stack.Count < 28) foreach (int p in stack) isSea[p] = true;
            }
            // Clean Black Sea coastal text specks (Mesembria/Anchialos/Sozopolis labels)
            for (int y = 0; y < 120; y++) for (int x = 720; x < 810; x++) {
                int idx = y * W + x;
                if (!isSea[idx] && dSea0[idx] < 6.0f && darkInk[idx]) isSea[idx] = true;
            }
            // Also remove any tiny isolated islands < 45px in the Black Sea (x > 700, y < 180)
            Array.Clear(comp, 0, comp.Length); cid = 0;
            for (int i = 0; i < W * H; i++) {
                if (isSea[i] || comp[i] != 0) continue;
                int sx = i % W, sy = i / W;
                if (sx < 700 || sy > 180) continue;
                cid++; stack.Clear(); stack.Add(i); comp[i] = cid;
                int head = 0;
                while (head < stack.Count) {
                    int cur = stack[head++], cx = cur % W, cy = cur / W;
                    for (int d = 0; d < 4; d++) {
                        int nx = cx + dx4[d], ny = cy + dy4[d];
                        if (nx < 0 || nx >= W || ny < 0 || ny >= H) continue;
                        int ni = ny * W + nx;
                        if (!isSea[ni] && comp[ni] == 0) { comp[ni] = cid; stack.Add(ni); }
                    }
                }
                if (stack.Count < 450) foreach (int p in stack) isSea[p] = true;
            }

            // Open the Bosphorus, Golden Horn (Haliç), Dardanelles, and Corinth Strait cleanly!
            Action<float[][], float> carveStrait = (pts, rad) => {
                for (int i = 0; i < pts.Length - 1; i++) {
                    float ax = pts[i][0], ay = pts[i][1], bx = pts[i+1][0], by = pts[i+1][1];
                    int minX = Math.Max(0, (int)(Math.Min(ax, bx) - rad - 2));
                    int maxX = Math.Min(W - 1, (int)(Math.Max(ax, bx) + rad + 2));
                    int minY = Math.Max(0, (int)(Math.Min(ay, by) - rad - 2));
                    int maxY = Math.Min(H - 1, (int)(Math.Max(ay, by) + rad + 2));
                    for (int y = minY; y <= maxY; y++) for (int x = minX; x <= maxX; x++) {
                        float t;
                        if (SegDist(x, y, ax, ay, bx, by, out t) <= rad) isSea[y * W + x] = true;
                    }
                }
            };
            // Bosphorus (İstanbul Boğazı)
            carveStrait(new[]{ new[]{854f,228f}, new[]{858f,214f}, new[]{865f,200f}, new[]{872f,184f} }, 2.7f);
            // Golden Horn (Haliç)
            carveStrait(new[]{ new[]{837f,214f}, new[]{847f,218f}, new[]{856f,222f} }, 2.0f);
            // Dardanelles (ensure open)
            carveStrait(new[]{ new[]{662f,295f}, new[]{678f,284f}, new[]{692f,275f} }, 2.4f);
            // Gulf of Corinth mouth (Rio-Antirrio)
            carveStrait(new[]{ new[]{268f,528f}, new[]{278f,523f}, new[]{288f,522f} }, 2.2f);
            // Euripus Strait (between Evia and Boeotia)
            carveStrait(new[]{ new[]{412f,510f}, new[]{421f,520f} }, 1.6f);

            // Lakes (smooth basin mask 0..1)
            float[] lakeMask = new float[W * H];
            foreach (var lk in LAKES) {
                float cx = lk[0], cy = lk[1], rx = lk[2], ry = lk[3];
                for (int y = Math.Max(0, (int)(cy - ry - 6)); y <= Math.Min(H - 1, (int)(cy + ry + 6)); y++) {
                    for (int x = Math.Max(0, (int)(cx - rx - 6)); x <= Math.Min(W - 1, (int)(cx + rx + 6)); x++) {
                        float dx = (x - cx) / rx, dy = (y - cy) / ry;
                        float wob = (Noise(x * 0.14f, y * 0.14f) - 0.5f) * 0.30f;
                        float d = (float)Math.Sqrt(dx * dx + dy * dy) + wob;
                        float lm = Smooth(Clamp01((1.25f - d) / 0.45f));
                        if (lm > lakeMask[y * W + x]) lakeMask[y * W + x] = lm;
                    }
                }
            }

            // 2) Signed Distance Field from Coastline
            bool[] isLand = new bool[W * H];
            for (int i = 0; i < W * H; i++) isLand[i] = !isSea[i];
            float[] distToSea = ComputeEDT(isSea, W, H);   // positive inside land
            float[] distToLand = ComputeEDT(isLand, W, H); // positive inside sea

            // 3) Compute Real Topography Heightmap (1024 x 904)
            // Height range: -4.5 (deep sea) to +10.0 (highest peaks like Olympus/Rila)
            float[] height = new float[W * H];
            float[] mtnField = new float[W * H];
            float[] plainField = new float[W * H];

            for (int y = 0; y < H; y++) {
                for (int x = 0; x < W; x++) {
                    int idx = y * W + x;
                    if (isSea[idx]) {
                        float sd = distToLand[idx];
                        // Smooth realistic bathymetry (coastal shelf -> continental slope -> deep basin)
                        float shelf = Smooth(Clamp01(sd / 14f)) * 1.1f;
                        float basin = Smooth(Clamp01((sd - 8f) / 48f)) * 3.1f;
                        float und = (Fbm(x * 0.03f, y * 0.03f, 3) - 0.5f) * 0.35f;
                        height[idx] = -0.10f - shelf - basin + und * Clamp01(sd / 10f);
                        continue;
                    }

                    // Inside Land:
                    float cd = distToSea[idx]; // distance inland in pixels
                    // Smooth coastal rise (gentle beaches & headlands, NO flat cliff step, NO sunken plains!)
                    float coastRamp = Smooth(Clamp01(cd / 7.5f));
                    float basePlain = 0.22f + coastRamp * 0.56f + Smooth(Clamp01(cd / 45f)) * 0.25f;

                    // Compute Plain Mask (1.0 inside flat fertile plains)
                    float pMask = 0f;
                    foreach (var pl in PLAINS) {
                        float ang = pl[4] * (float)Math.PI / 180f;
                        float cs = (float)Math.Cos(ang), sn = (float)Math.Sin(ang);
                        float ddx = x - pl[0], ddy = y - pl[1];
                        float u = (ddx * cs + ddy * sn) / pl[2];
                        float v = (-ddx * sn + ddy * cs) / pl[3];
                        float d2 = u * u + v * v;
                        if (d2 < 1.35f) {
                            float w = Smooth(Clamp01(1f - (float)Math.Sqrt(d2) / 1.15f));
                            if (w > pMask) pMask = w;
                        }
                    }
                    plainField[idx] = pMask;

                    // Compute Mountain Mask from all 25 real ranges (domain-warped for organic geology!)
                    float wx = x + (Fbm(x * 0.025f + 11f, y * 0.025f + 7f, 3) - 0.5f) * 16f;
                    float wy = y + (Fbm(x * 0.025f + 37f, y * 0.025f + 23f, 3) - 0.5f) * 16f;
                    float mtnH = 0f;
                    foreach (var range in MOUNTAINS) {
                        if (range.Length == 1) {
                            float px0 = range[0][0], py0 = range[0][1], ph = range[0][2], pw = range[0][3];
                            float dist = (float)Math.Sqrt((wx - px0) * (wx - px0) + (wy - py0) * (wy - py0));
                            if (dist < pw * 1.4f) {
                                float t = Smooth(Clamp01(1f - dist / (pw * 1.35f)));
                                float val = ph * (float)Math.Pow(t, 1.35);
                                if (val > mtnH) mtnH = val;
                            }
                        } else {
                            for (int s = 0; s < range.Length - 1; s++) {
                                float[] a = range[s], b = range[s + 1];
                                float segT;
                                float dist = SegDist(wx, wy, a[0], a[1], b[0], b[1], out segT);
                                float pw = Lerp(a[3], b[3], segT);
                                if (dist < pw * 1.45f) {
                                    float ph = Lerp(a[2], b[2], segT);
                                    float t = Smooth(Clamp01(1f - dist / (pw * 1.4f)));
                                    float val = ph * (float)Math.Pow(t, 1.3);
                                    if (val > mtnH) mtnH = val;
                                }
                            }
                        }
                    }

                    // Suppress mountain bleed cleanly inside major flat plains!
                    mtnH *= (1f - pMask * 0.85f);
                    mtnField[idx] = mtnH;

                    // Sculpted alpine ridges & eroded spurs ONLY where mountains exist!
                    float ridgeMain = Ridged(x * 0.032f + 5f, y * 0.032f + 9f, 5);
                    float ridgeFine = Ridged(x * 0.085f + 19f, y * 0.085f + 3f, 3);
                    float foothills = Fbm(x * 0.022f + 41f, y * 0.022f + 13f, 4);

                    // Non-plain rolling hills (gentle 0.3..1.2 outside flat plains)
                    float gentleHills = (1f - pMask) * coastRamp * (foothills * 1.15f);
                    // Plains stay smooth & elevated (gentle ±0.08 undulation, NEVER sunken!)
                    float plainUndulation = pMask * (Fbm(x * 0.04f, y * 0.04f, 2) - 0.35f) * 0.16f;

                    // Mountain profile: smooth coastal taper so islands rise naturally from sea, sharp sculpted ridges inland
                    float mtnCoast = Smooth(Clamp01(cd / 4.5f));
                    float sculptedMtn = mtnH * mtnCoast * (0.42f + 0.50f * ridgeMain + 0.18f * ridgeFine);

                    // Eastern Anatolia elevated plateau (~x > 870)
                    float plateau = Smooth(Clamp01((x - 860f) / 110f)) * (1f - pMask * 0.7f) * coastRamp * 0.95f;

                    float h = basePlain + gentleHills + plainUndulation + sculptedMtn + plateau;

                    // Lakes stay level with surrounding valley (NO sinkhole pits!) — painted directly in albedo
                    if (lakeMask[idx] > 0f) h = Lerp(h, Math.Max(0.42f, h * 0.65f + 0.18f), lakeMask[idx]);

                    height[idx] = h;
                }
            }

            // Subtle 2-pass Gaussian smoothing ONLY on lowlands (mtnField < 1.2) to keep plains silky-smooth!
            float[] smoothH = (float[])height.Clone();
            for (int y = 2; y < H - 2; y++) {
                for (int x = 2; x < W - 2; x++) {
                    int idx = y * W + x;
                    if (isSea[idx] || lakeMask[idx] > 0.1f || mtnField[idx] > 1.8f) continue;
                    float sum = 0f, wsum = 0f;
                    for (int oy = -2; oy <= 2; oy++) for (int ox = -2; ox <= 2; ox++) {
                        int ni = (y + oy) * W + (x + ox);
                        if (isSea[ni] || lakeMask[ni] > 0.1f) continue;
                        float wt = 1f / (1f + ox * ox + oy * oy);
                        sum += height[ni] * wt; wsum += wt;
                    }
                    if (wsum > 0f) {
                        float blend = Clamp01(plainField[idx] * 0.85f + 0.2f);
                        smoothH[idx] = Lerp(height[idx], sum / wsum, blend);
                    }
                }
            }
            height = smoothH;

            // Compute River Mask at 1024x904 (for both subtle valley moisture and painting!)
            float[] riverMask = new float[W * H];
            foreach (var rv in RIVERS) {
                for (int s = 0; s < rv.Length - 1; s++) {
                    float ax = rv[s][0], ay = rv[s][1], bx = rv[s+1][0], by = rv[s+1][1];
                    int minX = Math.Max(0, (int)(Math.Min(ax, bx) - 6));
                    int maxX = Math.Min(W - 1, (int)(Math.Max(ax, bx) + 6));
                    int minY = Math.Max(0, (int)(Math.Min(ay, by) - 6));
                    int maxY = Math.Min(H - 1, (int)(Math.Max(ay, by) + 6));
                    for (int y = minY; y <= maxY; y++) for (int x = minX; x <= maxX; x++) {
                        int idx = y * W + x;
                        if (isSea[idx]) continue;
                        float wobX = x + (Noise(x * 0.09f, y * 0.09f) - 0.5f) * 4.5f;
                        float wobY = y + (Noise(x * 0.09f + 17f, y * 0.09f + 11f) - 0.5f) * 4.5f;
                        float segT;
                        float dist = SegDist(wobX, wobY, ax, ay, bx, by, out segT);
                        float v = Smooth(Clamp01(1f - dist / 2.2f));
                        if (v > riverMask[idx]) riverMask[idx] = v;
                    }
                }
            }

            // 4) Save Unity-native 16-bit RAW Heightmap (1025x1025, little-endian, row 0 = South)
            //    + water_depth.png (1024x904) for URP FetihWater.shader
            Func<float[], float, float, float> SampleBase = (arr, fx, fy) => {
                fx = Math.Max(0f, Math.Min(W - 1.001f, fx));
                fy = Math.Max(0f, Math.Min(H - 1.001f, fy));
                int x0 = (int)fx, y0 = (int)fy;
                float u = fx - x0, v = fy - y0;
                int row0 = y0 * W, row1 = (y0 + 1) * W;
                float a = arr[row0 + x0], b = arr[row0 + x0 + 1], c = arr[row1 + x0], d = arr[row1 + x0 + 1];
                return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
            };
            const int RES = 1025;
            byte[] raw16 = new byte[RES * RES * 2];
            for (int ty = 0; ty < RES; ty++) {
                // Unity SetHeights row 0 = South (worldZ = 0 -> bottom of image py = H - 1)
                float fy = (1f - (float)ty / (RES - 1)) * (H - 1);
                for (int tx = 0; tx < RES; tx++) {
                    float fx = ((float)tx / (RES - 1)) * (W - 1);
                    float hv = SampleBase(height, fx, fy);
                    float norm = Clamp01((hv + 4.5f) / 16.0f);
                    ushort val16 = (ushort)Math.Round(norm * 65535f);
                    int o = (ty * RES + tx) * 2;
                    raw16[o] = (byte)(val16 & 0xFF);
                    raw16[o + 1] = (byte)((val16 >> 8) & 0xFF);
                }
            }
            File.WriteAllBytes(Path.Combine(outDir, "heightmap.raw"), raw16);

            // Water bathymetry & plain mask PNG for URP water shader
            using (var wBmp = new Bitmap(W, H, PixelFormat.Format24bppRgb)) {
                var wData = wBmp.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
                byte[] wBytes = new byte[wData.Stride * H];
                for (int y = 0; y < H; y++) {
                    int row = y * wData.Stride;
                    for (int x = 0; x < W; x++) {
                        int idx = y * W + x;
                        // R = water depth normalized [0..4.5] (0 on land, 1 in deep sea)
                        float dep = Clamp01(-height[idx] / 4.5f);
                        // G = plain mask (0..1)
                        float plv = Clamp01(plainField[idx]);
                        // B = land mask (255 = land, 0 = sea)
                        byte bLand = height[idx] > 0.0f ? (byte)255 : (byte)0;
                        wBytes[row + x * 3] = bLand;
                        wBytes[row + x * 3 + 1] = (byte)Math.Round(plv * 255f);
                        wBytes[row + x * 3 + 2] = (byte)Math.Round(dep * 255f);
                    }
                }
                Marshal.Copy(wBytes, 0, wData.Scan0, wBytes.Length);
                wBmp.UnlockBits(wData);
                wBmp.Save(Path.Combine(outDir, "water_depth.png"), ImageFormat.Png);
            }

            // Bilinear helper to sample 1024x904 fields at 2048x1808!
            Func<float[], float, float, float> Sample = (arr, fx, fy) => {
                fx = Math.Max(0f, Math.Min(W - 1.001f, fx));
                fy = Math.Max(0f, Math.Min(H - 1.001f, fy));
                int x0 = (int)fx, y0 = (int)fy;
                float u = fx - x0, v = fy - y0;
                int row0 = y0 * W, row1 = (y0 + 1) * W;
                float a = arr[row0 + x0], b = arr[row0 + x0 + 1], c = arr[row1 + x0], d = arr[row1 + x0 + 1];
                return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
            };

            // 5) Render Ultra-High-Quality Satellite-Realistic Albedo (2048x1808) & Normal Map (2048x1808)
            int TW = W * 2, TH = H * 2;
            float[] hiHeight = new float[TW * TH];
            byte[] alb = new byte[TW * TH * 3]; // BGR for Format24bppRgb

            // Realistic Mediterranean / Satellite Palette (R,G,B 0..1)
            float[] cSeabedDeep = {0.10f, 0.22f, 0.24f};
            float[] cSeabed     = {0.66f, 0.62f, 0.48f};
            float[] cBeach      = {0.84f, 0.78f, 0.62f};
            float[] cPlainLush  = {0.44f, 0.56f, 0.27f};
            float[] cPlainWarm  = {0.58f, 0.57f, 0.33f};
            float[] cWheat      = {0.72f, 0.62f, 0.34f};
            float[] cPlowed     = {0.50f, 0.41f, 0.28f};
            float[] cOliveGrove = {0.42f, 0.49f, 0.28f};
            float[] cForest     = {0.22f, 0.34f, 0.16f};
            float[] cPineDark   = {0.17f, 0.26f, 0.14f};
            float[] cSteppe     = {0.67f, 0.59f, 0.38f};
            float[] cScree      = {0.52f, 0.49f, 0.43f};
            float[] cLimestone  = {0.63f, 0.60f, 0.55f};
            float[] cSlateDark  = {0.38f, 0.37f, 0.34f};
            float[] cSnow       = {0.93f, 0.94f, 0.96f};
            float[] cRiver      = {0.16f, 0.43f, 0.55f};
            float[] cRiparian   = {0.31f, 0.48f, 0.21f};

            for (int py = 0; py < TH; py++) {
                float fy = (py + 0.5f) * 0.5f - 0.5f;
                for (int px = 0; px < TW; px++) {
                    float fx = (px + 0.5f) * 0.5f - 0.5f;
                    float h = Sample(height, fx, fy);
                    float pl = Sample(plainField, fx, fy);
                    float mt = Sample(mtnField, fx, fy);
                    float rv = Sample(riverMask, fx, fy);
                    float lk = Sample(lakeMask, fx, fy);

                    // Add crisp micro-detail to height for normal map
                    float nFine = Fbm(fx * 0.35f, fy * 0.35f, 3);
                    float nMicro = Noise(fx * 1.4f, fy * 1.4f);
                    float nMacro = Fbm(fx * 0.045f + 3f, fy * 0.045f + 7f, 3);
                    float microRelief = (h > 0.05f) ? ((nFine - 0.5f) * (0.12f + Clamp01(mt * 0.25f) * 0.55f) + (nMicro - 0.5f) * 0.04f) : 0f;
                    hiHeight[py * TW + px] = h + microRelief;

                    // Compute local slope & cavity AO directly from base height
                    float hL = Sample(height, fx - 1.1f, fy), hR = Sample(height, fx + 1.1f, fy);
                    float hU = Sample(height, fx, fy - 1.1f), hD = Sample(height, fx, fy + 1.1f);
                    float slope = (float)Math.Sqrt((hR - hL) * (hR - hL) + (hD - hU) * (hD - hU)) * 0.5f;
                    float avg4 = (hL + hR + hU + hD) * 0.25f;
                    // Cavity AO: valleys darken subtly, ridges catch light!
                    float cavity = Clamp01(0.88f + (h - avg4) * 1.6f);

                    float r, g, b;
                    if (h < 0.02f) {
                        float t = Clamp01((h + 2.6f) / 2.6f);
                        r = Lerp(cSeabedDeep[0], cSeabed[0], t);
                        g = Lerp(cSeabedDeep[1], cSeabed[1], t);
                        b = Lerp(cSeabedDeep[2], cSeabed[2], t);
                    } else {
                        // Latitude warmth (southern Greece / Crete / SW Anatolia slightly drier & warmer than Rumelia)
                        float south = Smooth(Clamp01((fy - 280f) / 480f));
                        float anatolia = Smooth(Clamp01((fx - 730f) / 140f)) * Smooth(Clamp01((fy - 310f) / 200f));

                        // Base lowland greenery
                        r = Lerp(cPlainLush[0], cPlainWarm[0], Clamp01(nMacro * 1.1f + south * 0.35f - 0.15f));
                        g = Lerp(cPlainLush[1], cPlainWarm[1], Clamp01(nMacro * 1.1f + south * 0.35f - 0.15f));
                        b = Lerp(cPlainLush[2], cPlainWarm[2], Clamp01(nMacro * 1.1f + south * 0.35f - 0.15f));

                        // Anatolian dry steppe plateau
                        float steppeT = anatolia * (1f - pl * 0.7f) * Smooth(Clamp01((h - 0.8f) / 1.5f)) * 0.65f;
                        r = Lerp(r, cSteppe[0], steppeT); g = Lerp(g, cSteppe[1], steppeT); b = Lerp(b, cSteppe[2], steppeT);

                        // Subtle natural agricultural fields STRICTLY on flat fertile plains!
                        if (pl > 0.18f && slope < 0.16f && h > 0.35f && h < 1.5f) {
                            float fwx = fx + (nFine - 0.5f) * 2.2f, fwy = fy + (nMacro - 0.5f) * 2.2f;
                            float u = (fwx * 0.866f - fwy * 0.5f) / 3.8f;
                            float v = (fwx * 0.5f + fwy * 0.866f) / 2.8f;
                            int fu = (int)Math.Floor(u), fv = (int)Math.Floor(v);
                            float cell = Hash(fu, fv);
                            float edge = Math.Min(u - fu, v - fv);
                            float fMix = Smooth(Clamp01((pl - 0.18f) / 0.45f)) * (edge > 0.08f ? 0.34f : 0.14f);
                            float[] fc = cell < 0.30f ? cWheat : (cell < 0.58f ? cPlainLush : (cell < 0.80f ? cOliveGrove : cPlowed));
                            r = Lerp(r, fc[0], fMix); g = Lerp(g, fc[1], fMix); b = Lerp(b, fc[2], fMix);
                            hiHeight[py * TW + px] += (float)Math.Sin((cell < 0.5f ? u : v) * 24f) * 0.008f * fMix;
                        }

                        // Forests on foothills & mountain slopes (NOT covering flat plains!)
                        float fNoise = Fbm(fx * 0.04f + 55f, fy * 0.04f + 12f, 3);
                        float forestT = Smooth(Clamp01((h - 1.1f) / 1.2f)) * (1f - Smooth(Clamp01((h - 4.4f) / 1.6f)))
                                      * (1f - pl * 0.85f) * Clamp01((fNoise - 0.22f) * 2.1f) * (1f - anatolia * 0.45f);
                        float pineMix = Smooth(Clamp01((h - 2.3f) / 1.5f));
                        float fr = Lerp(cForest[0], cPineDark[0], pineMix);
                        float fg = Lerp(cForest[1], cPineDark[1], pineMix);
                        float fb = Lerp(cForest[2], cPineDark[2], pineMix);
                        r = Lerp(r, fr, forestT * 0.88f); g = Lerp(g, fg, forestT * 0.88f); b = Lerp(b, fb, forestT * 0.88f);

                        // Mountain rock strata & limestone cliffs (realistic Mediterranean grey-buff rock!)
                        float rockSlope = Smooth(Clamp01((slope - 0.22f) / 0.30f));
                        float rockAlt = Smooth(Clamp01((h - 3.6f) / 1.8f));
                        float rockT = Clamp01(Math.Max(rockSlope, rockAlt * 0.85f));
                        float strata = Noise(fx * 0.25f, h * 3.5f);
                        float[] rk = strata > 0.58f ? cLimestone : (strata > 0.25f ? cScree : cSlateDark);
                        r = Lerp(r, rk[0], rockT); g = Lerp(g, rk[1], rockT); b = Lerp(b, rk[2], rockT);

                        // Alpine snow ONLY on the highest peaks (> 6.4), clinging realistically to flatter spots!
                        float snowLine = 6.3f + south * 0.65f + (nFine - 0.5f) * 0.9f + slope * 1.1f;
                        float snowT = Smooth(Clamp01((h - snowLine) / 0.85f));
                        r = Lerp(r, cSnow[0], snowT); g = Lerp(g, cSnow[1], snowT); b = Lerp(b, cSnow[2], snowT);

                        // Coastal sandy beach (only on gentle low coasts; steep coasts stay rocky!)
                        float beachT = Smooth(Clamp01((0.38f - h) / 0.32f)) * (1f - Smooth(Clamp01((slope - 0.14f) / 0.14f)));
                        r = Lerp(r, cBeach[0], beachT); g = Lerp(g, cBeach[1], beachT); b = Lerp(b, cBeach[2], beachT);

                        // Riparian green strip + crisp river water ribbon + natural freshwater lakes
                        if (rv > 0.02f) {
                            float rip = Smooth(Clamp01(rv * 2.2f)) * 0.55f;
                            r = Lerp(r, cRiparian[0], rip); g = Lerp(g, cRiparian[1], rip); b = Lerp(b, cRiparian[2], rip);
                            float waterT = Smooth(Clamp01((rv - 0.42f) / 0.32f));
                            r = Lerp(r, cRiver[0], waterT); g = Lerp(g, cRiver[1], waterT); b = Lerp(b, cRiver[2], waterT);
                            hiHeight[py * TW + px] -= waterT * 0.06f;
                        }
                        if (lk > 0.02f) {
                            float reed = Smooth(Clamp01(lk * 2.5f)) * 0.45f;
                            r = Lerp(r, cRiparian[0], reed); g = Lerp(g, cRiparian[1], reed); b = Lerp(b, cRiparian[2], reed);
                            float lakeW = Smooth(Clamp01((lk - 0.35f) / 0.35f));
                            float deep = Smooth(Clamp01((lk - 0.65f) / 0.35f));
                            r = Lerp(r, Lerp(0.18f, 0.11f, deep), lakeW);
                            g = Lerp(g, Lerp(0.46f, 0.34f, deep), lakeW);
                            b = Lerp(b, Lerp(0.56f, 0.48f, deep), lakeW);
                            hiHeight[py * TW + px] = Lerp(hiHeight[py * TW + px], h, lakeW);
                        }

                        // Apply natural cavity AO & subtle micro-grain
                        float grain = (nMicro - 0.5f) * 0.045f;
                        r = Clamp01(r * cavity + grain);
                        g = Clamp01(g * cavity + grain);
                        b = Clamp01(b * cavity + grain * 0.8f);
                    }

                    int o = (py * TW + px) * 3;
                    alb[o] = (byte)(b * 255f);
                    alb[o + 1] = (byte)(g * 255f);
                    alb[o + 2] = (byte)(r * 255f);
                }
            }

            // Save Albedo PNG & draw crisp subtle historical roads onto it
            using (var aBmp = new Bitmap(TW, TH, PixelFormat.Format24bppRgb)) {
                var aRect = new Rectangle(0, 0, TW, TH);
                var aData = aBmp.LockBits(aRect, ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
                for (int y = 0; y < TH; y++) Marshal.Copy(alb, y * TW * 3, aData.Scan0 + y * aData.Stride, TW * 3);
                aBmp.UnlockBits(aData);

                using (var gr = Graphics.FromImage(aBmp)) {
                    gr.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    foreach (var road in ROADS) {
                        for (int s = 0; s < road.Length - 1; s++) {
                            float ax = road[s][0], ay = road[s][1], bx = road[s+1][0], by = road[s+1][1];
                            int steps = Math.Max(10, (int)Math.Sqrt((bx - ax)*(bx - ax) + (by - ay)*(by - ay)));
                            float nx = -(by - ay), ny = bx - ax;
                            float nl = (float)Math.Sqrt(nx * nx + ny * ny) + 1e-5f;
                            nx /= nl; ny /= nl;
                            var segPts = new List<PointF>();
                            Action flush = () => {
                                if (segPts.Count >= 2) {
                                    using (var pOut = new Pen(Color.FromArgb(55, 65, 50, 32), 4.0f))
                                    using (var pIn = new Pen(Color.FromArgb(130, 206, 186, 144), 1.8f)) {
                                        pOut.LineJoin = System.Drawing.Drawing2D.LineJoin.Round;
                                        pIn.LineJoin = System.Drawing.Drawing2D.LineJoin.Round;
                                        gr.DrawLines(pOut, segPts.ToArray());
                                        gr.DrawLines(pIn, segPts.ToArray());
                                    }
                                }
                                segPts.Clear();
                            };
                            for (int i = 0; i <= steps; i++) {
                                float t = (float)i / steps;
                                float wob = (float)Math.Sin(t * Math.PI) * (Noise(t * 5f + s, ax * 0.03f) - 0.5f) * 9f;
                                float rx = ax + (bx - ax) * t + nx * wob;
                                float ry = ay + (by - ay) * t + ny * wob;
                                if (Sample(height, rx, ry) < 0.25f) { flush(); continue; }
                                segPts.Add(new PointF(rx * 2f, ry * 2f));
                            }
                            flush();
                        }
                    }
                }
                SaveJpeg(aBmp, Path.Combine(outDir, "albedo.jpg"), 92L);

                // Also build a shaded relief preview image so we can inspect mountains & plains right now!
                using (var pBmp = new Bitmap(aBmp)) {
                    var pData = pBmp.LockBits(aRect, ImageLockMode.ReadWrite, PixelFormat.Format24bppRgb);
                    byte[] pb = new byte[pData.Stride * TH];
                    Marshal.Copy(pData.Scan0, pb, 0, pb.Length);
                    // Sun from WNW (-0.65, 0.55, -0.52)
                    for (int py = 1; py < TH - 1; py++) {
                        int row = py * pData.Stride;
                        for (int px = 1; px < TW - 1; px++) {
                            float h = hiHeight[py * TW + px];
                            int o = row + px * 3;
                            if (h <= 0.0f) {
                                float t = Clamp01((-h) / 3.5f);
                                pb[o]     = (byte)Lerp(175f, 88f, t);
                                pb[o + 1] = (byte)Lerp(155f, 52f, t);
                                pb[o + 2] = (byte)Lerp(55f, 18f, t);
                            } else {
                                float dx = (hiHeight[py * TW + px + 1] - hiHeight[py * TW + px - 1]) * 3.2f;
                                float dz = (hiHeight[(py + 1) * TW + px] - hiHeight[(py - 1) * TW + px]) * 3.2f;
                                float inv = 1f / (float)Math.Sqrt(dx * dx + dz * dz + 1f);
                                float nx = -dx * inv, ny = inv, nz = -dz * inv;
                                float ndl = Clamp01(nx * (-0.62f) + ny * 0.58f + nz * (-0.52f));
                                float lit = 0.52f + ndl * 0.72f;
                                pb[o]     = (byte)(Clamp01(pb[o] / 255f * lit) * 255f);
                                pb[o + 1] = (byte)(Clamp01(pb[o + 1] / 255f * lit) * 255f);
                                pb[o + 2] = (byte)(Clamp01(pb[o + 2] / 255f * lit) * 255f);
                            }
                        }
                    }
                    Marshal.Copy(pb, 0, pData.Scan0, pb.Length);
                    pBmp.UnlockBits(pData);
                    pBmp.Save(previewPath, ImageFormat.Png);
                }
            }

            // 6) Save High-Res Tangent-Space Normal Map (2048x1808)
            using (var nBmp = new Bitmap(TW, TH, PixelFormat.Format24bppRgb)) {
                var nRect = new Rectangle(0, 0, TW, TH);
                var nData = nBmp.LockBits(nRect, ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
                byte[] nb = new byte[nData.Stride * TH];
                // World spacing per pixel: MAP_W/TW = 300/2048 = 0.1465
                float invStep = 1f / (2f * (300f / TW));
                for (int py = 0; py < TH; py++) {
                    int row = py * nData.Stride;
                    int yU = Math.Max(0, py - 1) * TW, yD = Math.Min(TH - 1, py + 1) * TW;
                    for (int px = 0; px < TW; px++) {
                        int xL = Math.Max(0, px - 1), xR = Math.Min(TW - 1, px + 1);
                        float dx = (hiHeight[py * TW + xR] - hiHeight[py * TW + xL]) * invStep * 0.85f;
                        float dz = (hiHeight[yD + px] - hiHeight[yU + px]) * invStep * 0.85f;
                        float inv = 1f / (float)Math.Sqrt(dx * dx + dz * dz + 1f);
                        int o = row + px * 3;
                        nb[o + 2] = (byte)((-dx * inv * 0.5f + 0.5f) * 255f); // R = -dh/dx
                        nb[o + 1] = (byte)((dz * inv * 0.5f + 0.5f) * 255f);  // G = +dh/dz (= -dh/dV)
                        nb[o]     = (byte)((inv * 0.5f + 0.5f) * 255f);       // B = Z
                    }
                }
                Marshal.Copy(nb, 0, nData.Scan0, nb.Length);
                nBmp.UnlockBits(nData);
                SaveJpeg(nBmp, Path.Combine(outDir, "normal.jpg"), 93L);
            }

            return string.Format("Baked OK! heightmap={0}x{1}, albedo/normal={2}x{3}", W, H, TW, TH);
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
[MapBaker]::Bake($SourceImage, $OutDir, $PreviewPath)
