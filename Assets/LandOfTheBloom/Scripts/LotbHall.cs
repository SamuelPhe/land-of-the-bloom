using System.Collections.Generic;
using UnityEngine;

namespace LandOfTheBloom
{
    // Latar aula dalam ruangan (Ruins / Citadel / Final), digambar dengan kode: dinding bata + jendela berlengkung,
    // lapisan tengah pilar, lengkung atap, panji, dan obor yang berkedip. Dua lapis parallax (0.15 dan 0.45).
    public class HallBg
    {
        class Pal { public Color b, mortar, glow, accent, window, banner; public Color[] brick, pillar, fire; }
        static Color H(string s) => U.Hex(s);
        static readonly Dictionary<string, Pal> PAL = new Dictionary<string, Pal>
        {
            { "ruins", new Pal { b = H("#141f27"), brick = new[] { H("#24343e"), H("#203039"), H("#2a3b46") }, mortar = H("#101920"), glow = H("#8fe3ff"), accent = H("#3f6b4a"), pillar = new[] { H("#33454f"), H("#283840"), H("#3f535e") }, fire = new[] { H("#9ff0ff"), H("#3fa0d0") }, window = H("#0c2a38"), banner = H("#3a1858") } },
            { "citadel", new Pal { b = H("#120c1a"), brick = new[] { H("#231832"), H("#1e152b"), H("#2a1e3a") }, mortar = H("#0d0912"), glow = H("#c080ff"), accent = H("#5a2a7a"), pillar = new[] { H("#2d2140"), H("#221832"), H("#3a2c50") }, fire = new[] { H("#ffd080"), H("#ff7030") }, window = H("#2a1040"), banner = H("#3a1858") } },
            { "final", new Pal { b = H("#140810"), brick = new[] { H("#2a1220"), H("#24101c"), H("#321628") }, mortar = H("#0e050a"), glow = H("#ff5080"), accent = H("#6a1030"), pillar = new[] { H("#341a2a"), H("#28121f"), H("#422236") }, fire = new[] { H("#ffb0d0"), H("#ff3070") }, window = H("#3a0820"), banner = H("#5a0e26") } },
        };
        const int W = 480, HH = 280; const float LW = W / 16f;
        static readonly Dictionary<string, (Sprite wall, Sprite mid, List<Vector2> torches)> cache = new Dictionary<string, (Sprite, Sprite, List<Vector2>)>();

        // ---- kanvas piksel kecil (y = 0 di atas, seperti canvas web)
        class Canvas
        {
            public readonly Color[] px = new Color[W * HH];
            public void Rect(float x, float y, float w, float h, Color c)
            {
                int x0 = Mathf.Max(0, Mathf.RoundToInt(x)), y0 = Mathf.Max(0, Mathf.RoundToInt(y)), x1 = Mathf.Min(W, Mathf.RoundToInt(x + w)), y1 = Mathf.Min(HH, Mathf.RoundToInt(y + h));
                for (int yy = y0; yy < y1; yy++) for (int xx = x0; xx < x1; xx++) Put(xx, yy, c);
            }
            public void Put(int x, int y, Color c)
            {
                if (x < 0 || y < 0 || x >= W || y >= HH) return; int i = y * W + x; var d = px[i];
                float a = c.a + d.a * (1 - c.a); if (a <= 0) return;
                px[i] = new Color((c.r * c.a + d.r * d.a * (1 - c.a)) / a, (c.g * c.a + d.g * d.a * (1 - c.a)) / a, (c.b * c.a + d.b * d.a * (1 - c.a)) / a, a);
            }
            public void HalfEllipse(float cx, float cy, float rx, float ry, Color c) // separuh atas
            {
                for (int y = Mathf.FloorToInt(cy - ry); y <= cy; y++) for (int x = Mathf.FloorToInt(cx - rx); x <= cx + rx; x++)
                { float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry; if (dx * dx + dy * dy <= 1) Put(x, y, c); }
            }
            public Sprite ToSprite()
            {
                var t = new Texture2D(W, HH, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                var flip = new Color[W * HH]; for (int y = 0; y < HH; y++) System.Array.Copy(px, y * W, flip, (HH - 1 - y) * W, W);
                t.SetPixels(flip); t.Apply(); return Sprite.Create(t, new UnityEngine.Rect(0, 0, W, HH), Vector2.zero, 16);
            }
        }
        static Color A(Color c, float a) { c.a = a; return c; }

        static (Sprite, Sprite, List<Vector2>) Build(string kind)
        {
            if (cache.TryGetValue(kind, out var hit)) return hit;
            var P = PAL[kind]; int seed = kind.Length * 977; System.Func<float> rnd = () => (seed = (int)((seed * 16807L) % 2147483647)) / 2147483647f;
            var g = new Canvas(); g.Rect(0, 0, W, HH, P.b);
            for (int y = 0, r = 0; y < HH; y += 10, r++) for (int x = (r % 2) * -10; x < W; x += 20)
            {
                g.Rect(x + 1, y + 1, 18, 8, P.brick[Mathf.Min(2, Mathf.FloorToInt(rnd() * 3))]);
                if (rnd() < 0.12f) g.Rect(x + 3 + rnd() * 10, y + 3, 4, 2, new Color(0, 0, 0, 0.25f));
            }
            for (int i = 0; i < 3; i++)
            {
                float cx = 80 + i * 160, top = 50, w = 44, h = 110;
                g.Rect(cx - w / 2 - 3, top, w + 6, h, P.mortar); g.HalfEllipse(cx, top, w / 2 + 3, w / 2 + 3, P.mortar);
                g.Rect(cx - w / 2, top, w, h, P.window); g.HalfEllipse(cx, top, w / 2, w / 2, P.window);
                for (int Y = (int)(top - w / 2); Y < top + h; Y++) for (int X = (int)(cx - w / 2); X < cx + w / 2; X++)
                {
                    float ddx = X + 0.5f - cx, ddy = Y + 0.5f - top; bool inside = Y >= top || ddx * ddx + ddy * ddy <= (w / 2) * (w / 2);
                    if (inside) g.Put(X, Y, A(P.glow, 0.33f * (1 - (Y - (top - 20)) / (h + 20))));
                }
                g.Rect(cx - 1, top - w / 2, 2, h + w / 2, P.mortar); g.Rect(cx - w / 2, top + 30, w, 2, P.mortar);
            }
            if (kind == "ruins") for (int i = 0; i < 26; i++) { float x = rnd() * W, l = 20 + rnd() * 60; for (int y = 0; y < l; y += 3) g.Rect(x + Mathf.Sin(y * 0.3f) * 2, y, 2, 3, P.accent); }
            if (kind == "final") for (int i = 0; i < 9; i++) { float x = rnd() * W, y = 0; while (y < HH) { float nx = x + (rnd() - 0.5f) * 16; for (int s = 0; s < 12; s++) g.Rect(Mathf.Lerp(x, nx, s / 12f), y + s, 2, 1, P.accent); x = nx; y += 12; } }
            for (int y = 0; y < HH; y++) { float k = y / (float)HH, a = k < 0.5f ? Mathf.Lerp(0.55f, 0.1f, k * 2) : Mathf.Lerp(0.1f, 0.5f, (k - 0.5f) * 2); g.Rect(0, y, W, 1, new Color(0, 0, 0, a)); }
            var wall = g.ToSprite();

            var m = new Canvas(); var torches = new List<Vector2>();
            for (int i = 0; i < 2; i++)
            {
                float px = 120 + i * 240, pw = 30;
                m.Rect(px - pw / 2, 0, pw, 220, P.pillar[1]); m.Rect(px - pw / 2, 0, 5, 220, P.pillar[2]); m.Rect(px + pw / 2 - 6, 0, 6, 220, P.pillar[0]);
                for (int y = 8; y < 220; y += 22) m.Rect(px - pw / 2, y, pw, 1, new Color(0, 0, 0, 0.3f));
                m.Rect(px - pw / 2 - 5, 24, pw + 10, 7, P.pillar[2]); m.Rect(px - pw / 2 - 6, 196, pw + 12, 24, P.pillar[2]); m.Rect(px - pw / 2 - 6, 214, pw + 12, 6, new Color(0, 0, 0, 0.35f));
                torches.Add(new Vector2(px - pw / 2 - 4, 112)); torches.Add(new Vector2(px + pw / 2 + 4, 112));
                for (int s = -1; s <= 1; s += 2) { m.Rect(px + s * (pw / 2 + 1) - (s < 0 ? 4 : 0), 116, 4, 3, H("#3a3030")); m.Rect(px + s * (pw / 2 + 3) - 1, 113, 3, 10, H("#3a3030")); }
                if (kind != "ruins")
                {
                    float bx = px + 60; m.Rect(bx - 10, 36, 20, 60, P.banner);
                    for (int k = 0; k < 10; k++) for (int xx = 0; xx < 20; xx++) if (Mathf.Abs(xx + 0.5f - 10) < 10 - k) m.px[(95 - k) * W + (int)(bx - 10 + xx)] = new Color(0, 0, 0, 0); // ujung panji berbentuk V
                    m.Rect(bx - 3, 52, 6, 6, P.glow); m.Rect(bx - 1, 46, 2, 18, P.glow); m.Rect(bx - 12, 34, 24, 3, H("#8a7a5a"));
                }
                else { m.Rect(px - pw / 2 + 4, 60, 8, 3, new Color(0, 0, 0, 0.4f)); m.Rect(px + 2, 150, 10, 3, new Color(0, 0, 0, 0.4f)); }
            }
            for (int i = 0; i < 2; i++) { float ax = 120 + i * 240 + 120; for (int y = 0; y < 24; y++) for (int x = (int)(ax - 120); x < ax + 120; x++) { float dx = (x + 0.5f - ax) / 108f, dy = (y + 0.5f - 24) / 30f; if (dx * dx + dy * dy > 1 || Mathf.Abs(x - ax) > 108) m.Put(((x % W) + W) % W, y, P.pillar[1]); } }
            m.Rect(0, 0, W, 10, P.pillar[1]);
            foreach (var t in torches) for (int y = -34; y <= 34; y++) for (int x = -34; x <= 34; x++) { float d = Mathf.Sqrt(x * x + y * y); if (d < 34) m.Put((int)t.x + x, (int)t.y + y, A(P.fire[1], 0.33f * (1 - d / 34))); }
            var res = (wall, m.ToSprite(), torches); cache[kind] = res; return res;
        }

        readonly Transform root; readonly SpriteRenderer back; readonly SpriteRenderer[,] lay = new SpriteRenderer[2, 3];
        readonly List<(SpriteRenderer outer, SpriteRenderer inner, float tx, float ty, int k)> flames = new List<(SpriteRenderer, SpriteRenderer, float, float, int)>();
        string kind;
        public HallBg(Transform parent)
        {
            root = new GameObject("Hall").transform; root.SetParent(parent, false);
            var bg = new GameObject("Base"); bg.transform.SetParent(root, false); back = Res.SR(bg); back.sprite = Res.White; back.sortingOrder = -110;
            for (int i = 0; i < 2; i++) for (int k = 0; k < 3; k++) { var go = new GameObject("H" + i + k); go.transform.SetParent(root, false); lay[i, k] = Res.SR(go); lay[i, k].sortingOrder = -105 + i; }
            root.gameObject.SetActive(false);
        }
        public void Set(string k)
        {
            if (k == kind) { root.gameObject.SetActive(k != null); return; }
            kind = k; root.gameObject.SetActive(k != null); if (k == null) return;
            var hb = Build(k); var P = PAL[k]; back.color = P.b;
            for (int i = 0; i < 3; i++) { lay[0, i].sprite = hb.Item1; lay[1, i].sprite = hb.Item2; }
            foreach (var f in flames) { Object.Destroy(f.outer.gameObject); Object.Destroy(f.inner.gameObject); }
            flames.Clear();
            for (int i = 0; i < 3; i++) foreach (var t in hb.Item3)
            {
                var o = new GameObject("fo"); o.transform.SetParent(lay[1, i].transform, false); var so = Res.SR(o); so.sprite = Res.White; so.color = P.fire[1]; so.sortingOrder = -103;
                var n = new GameObject("fi"); n.transform.SetParent(lay[1, i].transform, false); var sn = Res.SR(n); sn.sprite = Res.White; sn.color = P.fire[0]; sn.sortingOrder = -102;
                flames.Add((so, sn, t.x, t.y, i));
            }
        }
        public void Update(float camLeft, float camBottom, float viewW, float viewH, float t)
        {
            if (kind == null) return;
            back.transform.position = new Vector3(camLeft + viewW / 2, camBottom + viewH / 2, 0); back.transform.localScale = new Vector3(viewW + 1, viewH + 1, 1);
            float by = camBottom + viewH - HH / 16f + 0.5f; // atas gambar sedikit di atas layar
            float[] F = { 0.15f, 0.45f };
            for (int i = 0; i < 2; i++)
            {
                float off = -((camLeft * F[i]) % LW); if (off > 0) off -= LW;
                for (int k = 0; k < 3; k++) lay[i, k].transform.position = new Vector3(Mathf.Round((camLeft + off + k * LW) * 16) / 16f, Mathf.Round(by * 16) / 16f, 0);
            }
            foreach (var f in flames)
            {
                float fl = Mathf.Sin(t * 13 + f.tx) * 1.2f + Mathf.Sin(t * 7.3f + f.tx * 2);
                float x = f.tx / 16f, y = (HH - f.ty) / 16f;
                f.outer.transform.localPosition = new Vector3(x, y + (2 + fl * 0.5f) / 16f, 0); f.outer.transform.localScale = new Vector3(4 / 16f, 6 / 16f, 1);
                f.inner.transform.localPosition = new Vector3(x, y + (1.5f + fl * 0.5f) / 16f, 0); f.inner.transform.localScale = new Vector3(2 / 16f, 3 / 16f, 1);
            }
            if (Random.value < 0.05f) Particles.Burst(camLeft + Random.value * viewW, camBottom, 1, PAL[kind].glow, 10, 3, -12);
        }
    }
}
