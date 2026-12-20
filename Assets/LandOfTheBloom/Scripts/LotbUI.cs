// =====================================================================
// LAND OF THE BLOOM — UI: menu, dialog box + portrait besar, narasi, HUD, mode bertahan
// Digambar dengan IMGUI di resolusi virtual 270 px tinggi (sama seperti demo web),
// teks digambar pada resolusi layar asli supaya tetap tajam di HD.
// =====================================================================
using System;
using System.Collections.Generic;
using UnityEngine;

namespace LandOfTheBloom
{
    // ------------------------------------------------------------ gambar piksel kecil (hati, ikon item)
    public static class UIArt
    {
        static readonly string[] HeartRows = { "01100110", "11111111", "11111111", "01111110", "00111100", "00011000" };
        static Texture2D heartFull, heartEmpty, white; static Sprite heartSprite;
        static readonly Dictionary<string, Texture2D> items = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Sprite> itemSprites = new Dictionary<string, Sprite>();

        public static Texture2D WhiteTex
        {
            get
            {
                if (white != null) return white;
                white = new Texture2D(2, 2); white.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white }); white.Apply(); return white;
            }
        }
        static Texture2D NewTex(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h]; t.SetPixels32(px); return t;
        }
        public static Texture2D HeartTex(bool full)
        {
            if (full && heartFull != null) return heartFull; if (!full && heartEmpty != null) return heartEmpty;
            var t = NewTex(8, 6);
            for (int r = 0; r < 6; r++) for (int c = 0; c < 8; c++) if (HeartRows[r][c] == '1')
                t.SetPixel(c, 5 - r, full ? (r < 2 && c < 3 ? U.Hex("#ff9aa8") : U.Hex("#e8344a")) : U.Hex("#3a2a34"));
            t.Apply(); if (full) heartFull = t; else heartEmpty = t; return t;
        }
        public static Sprite Heart(bool full)
        {
            if (heartSprite != null && full) return heartSprite;
            var s = Sprite.Create(HeartTex(full), new Rect(0, 0, 8, 6), new Vector2(0.5f, 0f), 12f);
            if (full) heartSprite = s; return s;
        }
        // ikon item 16x16 (titik tengah di 8,8; koordinat y ke bawah seperti versi web)
        static void R(Texture2D t, int x, int y, int w, int h, Color c) { for (int i = 0; i < w; i++) for (int j = 0; j < h; j++) { int px = 8 + x + i, py = 8 + y + j; if (px >= 0 && px < 16 && py >= 0 && py < 16) t.SetPixel(px, 15 - py, c); } }
        static void Circle(Texture2D t, float r, Color c) { for (int x = -8; x < 8; x++) for (int y = -8; y < 8; y++) if ((x + 0.5f) * (x + 0.5f) + (y + 0.5f) * (y + 0.5f) <= r * r) R(t, x, y, 1, 1, c); }
        public static Texture2D Item(string id)
        {
            if (items.TryGetValue(id, out var t)) return t;
            t = NewTex(16, 16); Color col = Story.Items.ContainsKey(id) ? Story.Items[id].color : Color.white;
            R(t, -6, 5, 12, 2, new Color(0, 0, 0, 0.4f));
            switch (id)
            {
                case "compass": R(t, -5, -5, 10, 10, col); R(t, -4, -4, 8, 8, U.Hex("#3a2a10")); R(t, -1, -4, 2, 4, U.Hex("#ff4040")); R(t, -1, 0, 2, 4, Color.white); break;
                case "flower": R(t, -1, -1, 2, 7, U.Hex("#60a060")); R(t, -4, -4, 3, 3, col); R(t, 2, -4, 3, 3, col); R(t, -4, 0, 3, 3, col); R(t, 2, 0, 3, 3, col); R(t, -1, -6, 3, 3, col); R(t, -1, -3, 2, 2, U.Hex("#fff8a0")); break;
                case "crystal": for (int y = -6; y <= 6; y++) { int hw = 5 - Mathf.Abs(y) * 5 / 6; R(t, -hw, y, hw * 2 + 1, 1, col); } R(t, -1, -3, 2, 3, U.Hex("#ffd0a0")); break;
                case "water": for (int y = -6; y <= 1; y++) { int hw = (y + 6) * 4 / 7; R(t, -hw, y, hw * 2 + 1, 1, col); } for (int y = 2; y <= 5; y++) { int hw = (int)Mathf.Sqrt(16 - (y - 2) * (y - 2) * 1.2f); R(t, -hw, y, hw * 2, 1, col); } R(t, -2, 0, 2, 2, U.Hex("#e0fbff")); break;
                case "emblem": R(t, -5, -5, 10, 10, col); R(t, -3, -3, 6, 6, U.Hex("#4a2a6a")); R(t, -1, -5, 2, 10, col); R(t, -5, -1, 10, 2, col); break;
                case "seed": Circle(t, 7, new Color(col.r, col.g, col.b, 0.4f)); Circle(t, 4, col); break;
                case "potion": case "elixir":
                    R(t, -1, -6, 2, 3, U.Hex("#c8b090")); R(t, -2, -7, 4, 1, U.Hex("#8a6a40"));
                    for (int y = -3; y <= 5; y++) { int hw = y < -1 ? 2 : y > 3 ? 3 : 4; R(t, -hw, y, hw * 2, 1, U.Hex("#d8e8f0")); }
                    for (int y = -1; y <= 4; y++) { int hw = y > 3 ? 2 : 3; R(t, -hw, y, hw * 2, 1, col); }
                    R(t, -2, 0, 1, 2, Color.white); break;
                case "skill": for (int y = -6; y <= 6; y++) { int x0 = (int)(Mathf.Sqrt(Mathf.Max(0, 36 - y * y)) * 0.55f); R(t, x0 - 2, y, 3, 1, U.Hex("#e8fcff")); } break;
                case "lock": R(t, -3, -5, 6, 1, U.Hex("#888888")); R(t, -4, -4, 1, 4, U.Hex("#888888")); R(t, 3, -4, 1, 4, U.Hex("#888888")); R(t, -4, 0, 8, 6, U.Hex("#888888")); R(t, -1, 2, 2, 2, U.Hex("#333333")); break;
                default:
                    if (Story.Items.TryGetValue(id, out var W) && W.isWeapon)
                    {
                        if (W.type == "spear") { for (int i = -6; i <= 5; i++) R(t, -i, i, 1, 1, U.Hex("#8a6a40")); for (int i = 0; i < 4; i++) R(t, 4 + i - 1, -7 + i, 2, 1, col); R(t, 5, -6, 2, 2, col); if (W.shock) R(t, 6, -7, 1, 1, Color.white); }
                        else if (W.type == "dagger") { for (int k = 0; k < 2; k++) { int o = k == 0 ? -3 : 2; R(t, o, -6, 2, 7, col); R(t, o, -6, 1, 6, Color.white); R(t, o - 1, 1, 4, 1, U.Hex("#c8a040")); R(t, o, 2, 2, 3, U.Hex("#6a4a2a")); } }
                        else if (W.type == "heavy" && W.quake) { R(t, -1, -2, 2, 9, U.Hex("#6a4a2a")); R(t, -5, -7, 10, 6, col); R(t, -4, -6, 8, 1, U.Hex("#fff4c0")); R(t, -5, -2, 10, 1, U.Hex("#8a6020")); }
                        else if (W.type == "heavy") { R(t, -1, -6, 2, 13, U.Hex("#6a4a2a")); for (int y = -7; y <= -1; y++) R(t, 1, y, 5 - Mathf.Abs(y + 4) / 2, 1, U.Hex("#b8c0c8")); R(t, 5, -6, 1, 4, Color.white); }
                        else if (W.type == "bow") { for (int y = -6; y <= 6; y++) R(t, -3 + Mathf.Abs(y) / 2, y, 2, 1, U.Hex("#a07040")); R(t, 1, -6, 1, 13, Color.white); R(t, -3, 0, 9, 1, col); R(t, 5, -1, 2, 3, col); }
                        else if (W.type == "staff") { R(t, -1, -3, 2, 10, U.Hex("#7a5a3a")); for (int y = -8; y <= -3; y++) { int hw = 3 - Mathf.Abs(y + 5) * 3 / 3; R(t, -hw, y, hw * 2 + 1, 1, col); } R(t, 0, -7, 1, 2, Color.white); }
                        else
                        {
                            for (int i = -6; i <= 2; i++) { R(t, -i, i, 1, 1, col); R(t, -i + 1, i, 1, 1, Color.Lerp(col, Color.white, 0.5f)); }
                            R(t, -4, 2, 5, 2, U.Hex("#8a6a40")); R(t, -4, 4, 2, 2, U.Hex("#5a3a22")); R(t, -6, 5, 2, 2, U.Hex("#e0c060"));
                        }
                    }
                    break;
            }
            t.Apply(); items[id] = t; return t;
        }
        public static Sprite ItemSprite(string id)
        {
            if (itemSprites.TryGetValue(id, out var s)) return s;
            s = Sprite.Create(Item(id), new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f); itemSprites[id] = s; return s;
        }
    }

    // ------------------------------------------------------------ helper gambar (koordinat virtual, y ke bawah)
    public static class Gfx
    {
        public static float S = 4, VW = 480, VH = 270; // S = piksel layar per piksel virtual
        static GUIStyle style; static readonly GUIContent gc = new GUIContent();
        static readonly Dictionary<string, List<string>> wrapCache = new Dictionary<string, List<string>>();
        public static readonly Color PanelFill = new Color(16 / 255f, 18 / 255f, 32 / 255f, 0.95f), Border = U.Hex("#e8d8a8"), Gold = U.Hex("#ffe080");

        public static void Begin()
        {
            S = Screen.height / VH; VW = Screen.width / S;
            if (style == null) { style = new GUIStyle(GUI.skin.label) { wordWrap = false, clipping = TextClipping.Overflow, richText = false, padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0) };
                var pf = Resources.Load<Font>("LOTB/BoldPixels"); if (pf != null) style.font = pf; }  // font BoldPixels oleh YukiPixels (CC BY-SA 4.0)
        }
        public static float HK = 1, HX = 0, HY = 0; // transform HUD lokal (skala + offset) untuk skill bar yang diperkecil
        public static void HudScale(float k, float px, float py) { HK = k; HX = px - px * k; HY = py - py * k; }
        public static void HudReset() { HK = 1; HX = HY = 0; }
        public static Rect HR(Rect r) => new Rect(r.x * HK + HX, r.y * HK + HY, r.width * HK, r.height * HK);
        public static Rect R(float x, float y, float w, float h) => new Rect((x * HK + HX) * S, (y * HK + HY) * S, w * HK * S, h * HK * S);
        public static void Fill(float x, float y, float w, float h, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(R(x, y, w, h), UIArt.WhiteTex); GUI.color = o; }
        public static void Panel(float x, float y, float w, float h, Color? fill = null, Color? border = null)
        {
            Fill(x, y, w, h, fill ?? PanelFill); var b = border ?? Border;
            Fill(x, y, w, 1, b); Fill(x, y + h - 1, w, 1, b); Fill(x, y, 1, h, b); Fill(x + w - 1, y, 1, h, b);
            Fill(x + 1, y + h, w, 1, new Color(0, 0, 0, 0.5f));
        }
        public static void Tex(Texture t, float x, float y, float w, float h, Color? tint, bool flipX)
        {
            if (!flipX) { Tex(t, x, y, w, h, tint); return; }
            if (t == null) return; var o = GUI.color; GUI.color = tint ?? Color.white; GUI.DrawTextureWithTexCoords(R(x, y, w, h), t, new Rect(1, 0, -1, 1), true); GUI.color = o;
        }
        public static void Tex(Texture t, float x, float y, float w, float h, Color? tint = null)
        {
            if (t == null) return; var o = GUI.color; GUI.color = tint ?? Color.white; GUI.DrawTexture(R(x, y, w, h), t, ScaleMode.StretchToFill, true); GUI.color = o;
        }
        static void Setup(float size, Color c, TextAnchor a, bool bold)
        {
            style.fontSize = Mathf.Max(5, Mathf.RoundToInt(size * S * HK)); style.fontStyle = style.font != null && style.font.name == "BoldPixels" ? FontStyle.Normal : (bold ? FontStyle.Bold : FontStyle.Normal);
            style.alignment = a; style.normal.textColor = c;
        }
        // align: -1 kiri, 0 tengah, 1 kanan. y = sisi atas teks
        public static void Text(string s, float x, float y, float size = 8, Color? color = null, int align = -1, bool shadow = true, bool bold = true)
        {
            if (string.IsNullOrEmpty(s)) return;
            var a = align < 0 ? TextAnchor.UpperLeft : align == 0 ? TextAnchor.UpperCenter : TextAnchor.UpperRight;
            float w = 2000; float rx = align < 0 ? x : align == 0 ? x - w / 2 : x - w;
            var c = color ?? Color.white;
            if (shadow) { Setup(size, new Color(0, 0, 0, 0.75f * c.a), a, bold); gc.text = s; GUI.Label(R(rx + size / 8, y + size / 8 - size * 0.15f, w, size * 2), gc, style); }
            Setup(size, c, a, bold); gc.text = s; GUI.Label(R(rx, y - size * 0.15f, w, size * 2), gc, style);
        }
        public static float Measure(string s, float size, bool bold = true) { Setup(size, Color.white, TextAnchor.UpperLeft, bold); gc.text = s; return style.CalcSize(gc).x / (S * HK); }
        public static List<string> Wrap(string text, float maxW, float size)
        {
            string key = size + "|" + maxW + "|" + text;
            if (wrapCache.TryGetValue(key, out var res)) return res;
            res = new List<string>(); string cur = "";
            foreach (var w in text.Split(' '))
            {
                string t = cur.Length > 0 ? cur + " " + w : w;
                if (Measure(t, size) > maxW && cur.Length > 0) { res.Add(cur); cur = w; } else cur = t;
            }
            if (cur.Length > 0) res.Add(cur);
            if (wrapCache.Count > 400) wrapCache.Clear();
            wrapCache[key] = res; return res;
        }
        // gambar frame sprite animasi: x = tengah, yb = kaki (bawah)
        public static void DrawSprite(Sprite sp, float x, float yb, float scale = 1, bool flip = false, float alpha = 1)
        {
            if (sp == null) return;
            var tr = sp.textureRect; var tex = sp.texture; float k = 16f / sp.pixelsPerUnit * scale;
            float w = tr.width * k, h = tr.height * k, left = x - sp.pivot.x * k, top = yb - (tr.height - sp.pivot.y) * k;
            if (flip) left = x - (tr.width - sp.pivot.x) * k;
            var uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
            if (flip) { uv.x += uv.width; uv.width = -uv.width; }
            var o = GUI.color; GUI.color = new Color(1, 1, 1, alpha); GUI.DrawTextureWithTexCoords(R(left, top, w, h), tex, uv, true); GUI.color = o;
        }
        public static void Anim(string anim, string an, float t, float x, float yb, bool flip = false, float scale = 1)
        {
            var c = Res.Clip(anim, an); if (c != null) DrawSprite(c.At(t), x, yb, scale, flip);
        }
        public static void ItemIcon(string id, float cx, float cy, float s = 1, Color? tint = null)
        {
            // bahan cerita memakai ikon lukis 32x32 (ui/it_*), lainnya ikon piksel 16x16
            var f = Res.ImageFile("ui/it_" + id); var pt = f != null ? Res.Tex(f) : null;
            if (pt != null) { float z = 15 * s; Tex(pt, cx - z / 2, cy - z / 2, z, z, tint); return; }
            Tex(UIArt.Item(id), cx - 8 * s, cy - 8 * s, 16 * s, 16 * s, tint);
        }
        public static void SkillTex(string id, float cx, float cy, float size)
        {
            var f = Res.ImageFile("ui/sk_" + id); var t = f != null ? Res.Tex(f) : null;
            if (t != null) Tex(t, cx - size / 2, cy - size / 2, size, size);
        }
        public static void Heart(float x, float y, bool full) { Tex(UIArt.HeartTex(full), x, y, 8, 6); }
        public static bool Inside(Rect r, Vector2 p) => p.x >= r.x && p.x <= r.x + r.width && p.y >= r.y && p.y <= r.y + r.height;
    }

    // ------------------------------------------------------------ menu generik (keyboard, gamepad, mouse)
    public class MenuItem
    {
        public string label; public Func<string> value; public Action action; public Action<int> change; public bool disabled;
        public MenuItem(string label, Action action = null, Func<string> value = null, Action<int> change = null) { this.label = label; this.action = action; this.value = value; this.change = change; }
    }
    public class Menu
    {
        public string title, hint; public List<MenuItem> items; public int sel; public Action back; public bool compact;
        readonly List<Rect> rects = new List<Rect>(); Vector2 lastMouse;
        public Menu(string title, List<MenuItem> items, Action back = null, string hint = null) { this.title = title; this.items = items; this.back = back; this.hint = hint; }
        public void Update(Vector2 mouse)
        {
            int n = items.Count;
            if (InputHub.Hit(Act.Down)) { int k = 0; do { sel = (sel + 1) % n; } while (items[sel].disabled && ++k < n); AudioHub.I.Play("select"); }
            if (InputHub.Hit(Act.Up)) { int k = 0; do { sel = (sel + n - 1) % n; } while (items[sel].disabled && ++k < n); AudioHub.I.Play("select"); }
            var it = items[sel];
            if (it.change != null && (InputHub.Hit(Act.Left) || InputHub.Hit(Act.Right))) { it.change(InputHub.Hit(Act.Right) ? 1 : -1); AudioHub.I.Play("select"); }
            bool click = false;
            if ((mouse - lastMouse).sqrMagnitude > 0.01f) { for (int i = 0; i < rects.Count; i++) if (Gfx.Inside(rects[i], mouse)) sel = i; lastMouse = mouse; }
            if (InputHub.Clicked) for (int i = 0; i < rects.Count; i++) if (Gfx.Inside(rects[i], mouse)) { sel = i; click = true; }
            if (InputHub.Hit(Act.Ok) || InputHub.Hit(Act.Jump) || click)
            {
                InputHub.ConsumeAll(); var it2 = items[sel]; AudioHub.I.Play("ok");
                if (it2.action != null) it2.action(); else if (it2.change != null) it2.change(1);
                return;
            }
            if ((InputHub.Hit(Act.Pause) || InputHub.Hit(Act.Back) || InputHub.Hit(Act.Attack) || InputHub.Hit(Act.Opt)) && back != null) { InputHub.ConsumeAll(); AudioHub.I.Play("select"); back(); }
        }
        public void Draw(float cx, float y, float w)
        {
            int n = items.Count; float ih = compact ? 11 : 16, fs = compact ? 7 : 9, h = n * ih + (title != null ? 26 : 10), x = cx - w / 2;
            Gfx.Panel(x, y, w, h, new Color(14 / 255f, 12 / 255f, 28 / 255f, 0.86f));
            if (title != null) Gfx.Text(title, cx, y + 7, 10, Gfx.Gold, 0);
            rects.Clear();
            for (int i = 0; i < n; i++)
            {
                var it = items[i]; float iy = y + (title != null ? 24 : 6) + i * ih; bool s = i == sel;
                if (s) Gfx.Fill(x + 4, iy - 2, w - 8, ih - 2, new Color(232 / 255f, 216 / 255f, 168 / 255f, 0.18f));
                if (it.disabled && it.value != null) // baris info (halaman Kontrol)
                {
                    Gfx.Text(it.label, x + 12, iy, fs, U.Hex("#c8c0b0"), -1, true, false); Gfx.Text(it.value(), x + w - 12, iy, fs, Gfx.Gold, 1, true, false);
                    rects.Add(new Rect(-999, -999, 0, 0)); continue;
                }
                string lab = it.value != null ? it.label + ":  ◄ " + it.value() + " ►" : it.label;
                Gfx.Text((s ? "► " : "   ") + lab, it.value != null ? x + 14 : cx, iy, fs, it.disabled ? Color.gray : s ? Color.white : U.Hex("#c8c0b0"), it.value != null ? -1 : 0);
                rects.Add(new Rect(x + 4, iy - 2, w - 8, ih - 2));
            }
            if (hint != null) Gfx.Text(hint, cx, y + h + 6, 6, new Color(1, 1, 1, 0.6f), 0, true, false);
        }
    }

    // ------------------------------------------------------------ state UI dalam game
    public class GameUI
    {
        // dialog
        (string, string)[] lines; int li; float shown, blipT, autoT; public bool dialogActive, dialogFinished = true;
        public bool DialogActive => dialogActive;
        public HashSet<string> DialogSpeakers() { var h = new HashSet<string>(); if (lines != null) foreach (var l in lines) h.Add(l.Item1); return h; }
        // narasi
        string[] narr; int ni; float nShown, nAuto; public bool NarrActive => narr != null;
        // kartu stage, banner, popup, objektif
        public float cardT = -1; public string cardTitle, cardSub; public string banner, bannerSub; public float bannerT; public Rect bagButton, potButton;
        public class Popup { public string id, text; public float t; }
        public class TutCard { public int step, total; public string title, hint; public string[] keys; public float t0, done; }
        public TutCard tut;
        public readonly List<Popup> popups = new List<Popup>();
        public string objective = ""; public float objT;
        public float fade = 1, fadeTarget = 0, fadeSpeed = 2;

        public void ShowDialog((string, string)[] l) { lines = l; li = 0; shown = 0; dialogActive = true; dialogFinished = false; }
        public void ShowNarr(string[] l) { narr = l; ni = 0; nShown = 0; }
        public void Card(string title, string sub) { cardTitle = title; cardSub = sub; cardT = 0; }
        public bool CardActive => cardT >= 0;
        public void Reset() { dialogActive = false; dialogFinished = true; narr = null; cardT = -1; banner = null; bannerSub = null; popups.Clear(); objective = ""; tut = null; }

        public static bool AdvancePressed()
        {
            Act[] keys = { Act.Jump, Act.Attack, Act.Ok, Act.Talk };
            foreach (var k in keys) if (InputHub.Hit(k)) { InputHub.Consume(k); return true; }
            if (InputHub.Clicked) { InputHub.Clicked = false; return true; }
            return false;
        }
        public void Update(float dt)
        {
            if (narr != null)
            {
                string line = narr[ni]; bool fast = InputHub.Down(Act.Run);
                nShown = Mathf.Min(line.Length, nShown + dt * (fast ? 200 : 40));
                bool auto = fast && nShown >= line.Length && (nAuto += dt) > 0.4f;
                if (AdvancePressed() || auto)
                {
                    nAuto = 0;
                    if (nShown < line.Length) nShown = line.Length; else { ni++; nShown = 0; if (ni >= narr.Length) narr = null; }
                }
            }
            if (dialogActive)
            {
                string line = lines[li].Item2; bool fast = InputHub.Down(Act.Run);
                if (shown < line.Length)
                {
                    shown = Mathf.Min(line.Length, shown + dt * (fast ? 200 : 48));
                    blipT -= dt; if (blipT <= 0) { AudioHub.I.Play("blip"); blipT = 0.07f; }
                }
                bool full = shown >= line.Length;
                bool auto = fast && full && (autoT += dt) > 0.25f;
                if (AdvancePressed() || auto)
                {
                    autoT = 0;
                    if (!full) shown = line.Length; else { li++; shown = 0; if (li >= lines.Length) { dialogActive = false; dialogFinished = true; } }
                }
            }
            if (cardT >= 0) { cardT += dt; if (cardT > 2.6f || (cardT > 0.5f && AdvancePressed())) cardT = -1; }
            if (banner != null) { bannerT += dt; if (bannerSub != null && bannerT > 4) { banner = null; bannerSub = null; } }
            for (int i = popups.Count - 1; i >= 0; i--) { popups[i].t += dt; if (popups[i].t >= 2.4f) popups.RemoveAt(i); }
            objT += dt;
        }

        // ======================================================= gambar
        public void DrawDialog(float time)
        {
            if (!dialogActive) return;
            var (who, line) = lines[li];
            // ekspresi: "darian:sick" -> potret portrait_blacksmith_sick (kalau ada)
            string expr = null; int ci = who.IndexOf(':'); if (ci >= 0) { expr = who.Substring(ci + 1); who = who.Substring(0, ci); }
            Story.Speakers.TryGetValue(who, out var spk); if (spk == null) spk = new Speaker { name = who, portrait = null };
            float VW = Gfx.VW, VH = Gfx.VH, bw = Mathf.Min(VW - 20, 520), bh = 62, bx = (VW - bw) / 2, by = VH - bh - 8;
            if (spk.portrait != null)
            {
                string key = "portrait/" + spk.portrait;
                if (expr != null && Res.ImageSize(key + "_" + expr).y > 0) key += "_" + expr;
                var size = Res.ImageSize(key);
                if (size.y > 0)
                {
                    float ph = Mathf.Min(150, VH * 0.56f), pw = size.x / size.y * ph, px = spk.right ? bx + bw - pw - 10 : bx + 10;
                    Gfx.Fill(px + pw * 0.1f, by + 1, pw * 0.8f, 6, new Color(0, 0, 0, 0.3f));
                    // potret ikut arah hadap tokoh: potret NPC aslinya menghadap kiri, potret Aren menghadap kanan
                    float face = GameManager.I.SpeakerFace(who), native = spk.portrait == "aren" ? 1 : -1;
                    Gfx.Tex(Res.Tex(Res.ImageFile(key)), Mathf.Round(px), Mathf.Round(by - ph + 8), pw, ph, null, face != native);
                }
            }
            Gfx.Panel(bx, by, bw, bh);
            float nw = Mathf.Max(60, spk.name.Length * 6 + 16), nx = spk.right ? bx + bw - nw - 8 : bx + 8;
            Gfx.Panel(nx, by - 11, nw, 13, U.Hex("#3a2a4a"), Gfx.Border);
            Gfx.Text(spk.name, nx + nw / 2, by - 9, 8, Gfx.Gold, 0);
            var wl = Gfx.Wrap(line, bw - 24, 9); int left = Mathf.FloorToInt(shown);
            for (int k = 0; k < wl.Count; k++)
            {
                string l = wl[k]; string s = left <= 0 ? "" : left >= l.Length ? l : l.Substring(0, left); left -= l.Length + 1;
                Gfx.Text(s, bx + 12, by + 10 + k * 12, 9, U.Hex("#f4f0e0"));
            }
            if (shown >= line.Length && Mathf.FloorToInt(time * 3) % 2 == 0) Gfx.Text("▼", bx + bw - 14, by + bh - 13, 8, Gfx.Gold);
            Gfx.Text("Z/Enter: lanjut   Shift: percepat", bx + 12, by + bh - 11, 6, new Color(1, 1, 1, 0.45f), -1, false, false);
        }
        public void DrawNarr(float time)
        {
            if (narr == null) return;
            float VW = Gfx.VW, VH = Gfx.VH; Gfx.Fill(0, 0, VW, VH, new Color(0, 0, 0, 0.9f));
            string line = narr[ni]; var wl = Gfx.Wrap(line, Mathf.Min(380, VW - 60), 10);
            int left = Mathf.FloorToInt(nShown); float y0 = VH / 2 - wl.Count * 7;
            for (int k = 0; k < wl.Count; k++)
            {
                string l = wl[k]; string s = left <= 0 ? "" : left >= l.Length ? l : l.Substring(0, left); left -= l.Length + 1;
                Gfx.Text(s, VW / 2, y0 + k * 14, 10, line == "THE END" ? Gfx.Gold : U.Hex("#e8e0d0"), 0);
            }
            if (nShown >= line.Length && Mathf.FloorToInt(time * 3) % 2 == 0) Gfx.Text("▼", VW / 2, y0 + wl.Count * 14 + 8, 8, Gfx.Gold, 0);
        }
        public void DrawCard()
        {
            if (cardT < 0) return;
            float VW = Gfx.VW, VH = Gfx.VH, a = Mathf.Max(0, Mathf.Min(1, Mathf.Min(cardT * 3, (2.6f - cardT) * 3)));
            Gfx.Fill(0, VH / 2 - 30, VW, 60, new Color(0, 0, 0, 0.7f * a));
            var b = Gfx.Border; b.a = a; Gfx.Fill(0, VH / 2 - 30, VW, 1, b); Gfx.Fill(0, VH / 2 + 29, VW, 1, b);
            Gfx.Text(cardTitle, VW / 2, VH / 2 - 22, 9, b, 0);
            Gfx.Text(cardSub.ToUpper(), VW / 2, VH / 2 - 8, 18, new Color(1, 1, 1, a), 0);
        }
        static void SkillIcon(string id, float cx, float cy, Color c)
        {
            if (id == "flurry") { for (int b = 0; b < 3; b++) for (int k = 0; k < 5; k++) Gfx.Fill(cx - 7 + b * 4 + k * 2, cy + 4 - k * 2.4f, 2, 2, k == 2 ? Color.white : c); return; } // tiga garis tebasan miring
            if (id == "wind") { Gfx.ItemIcon("skill", cx, cy, 0.8f); return; }
            if (id == "quake") { for (int k = 0; k < 3; k++) Gfx.Fill(cx - 6 + k * 4, cy + 4 - (k == 1 ? 9 : 6), 3, k == 1 ? 9 : 6, c); Gfx.Fill(cx - 7, cy + 4, 14, 2, U.Hex("#8a6a40")); return; }
            if (id == "shield") { Gfx.Fill(cx - 5, cy - 6, 10, 2, c); Gfx.Fill(cx - 5, cy - 6, 2, 8, c); Gfx.Fill(cx + 3, cy - 6, 2, 8, c); Gfx.Fill(cx - 3, cy + 2, 6, 2, c); Gfx.Fill(cx - 1, cy + 4, 2, 2, c); return; }
            // petir
            Gfx.Fill(cx, cy - 7, 3, 5, c); Gfx.Fill(cx - 2, cy - 3, 5, 2, c); Gfx.Fill(cx - 2, cy - 1, 3, 4, c); Gfx.Fill(cx - 4, cy + 3, 3, 4, c);
        }
        // kartu latihan tutorial: muncul dari atas, tombol digambar seperti tuts keyboard / mouse, ada progres tahap
        static bool IsWord(string k) { if (k == "+") return true; if (k.Length < 2) return false; foreach (var ch in k) if (ch < 'a' || ch > 'z') return false; return true; }
        void DrawTut(GameManager g)
        {
            var C = tut; float VW = Gfx.VW, age = g.time - C.t0; bool done = C.done >= 0; float dage = done ? g.time - C.done : 0;
            var keys = C.keys ?? new string[0]; float kw = 0;
            System.Func<string, float> cap = l => l == "LMB" || l == "RMB" ? 12 : Mathf.Max(14, Gfx.Measure(l, 7) + 9);
            foreach (var k in keys) kw += IsWord(k) ? Gfx.Measure(k, 7) + 8 : cap(k) + 4;
            var hint = Gfx.Wrap(C.hint ?? "", 236, 6);
            float w = Mathf.Max(250, kw + 24), h = 22 + (keys.Length > 0 ? 19 : 0) + hint.Count * 8 + 12;
            float x = Mathf.Round(Mathf.Max(204, Mathf.Min(VW - w - 4, VW / 2 - w / 2))), y = Mathf.Round(6 - Mathf.Max(0, 1 - age / 0.25f) * (h + 10)), mid = x + w / 2;
            Color border = done ? U.Hex("#7cf08a") : (Mathf.FloorToInt(age * 2) % 2 == 0 && age < 2 ? Gfx.Gold : U.Hex("#c8b080"));
            Gfx.Panel(x, y, w, h, new Color(14 / 255f, 12 / 255f, 30 / 255f, 0.92f), border);
            Gfx.Fill(x + 1, y + 1, w - 2, 13, done ? new Color(60 / 255f, 140 / 255f, 70 / 255f, 0.85f) : new Color(90 / 255f, 60 / 255f, 140 / 255f, 0.85f));
            Gfx.Text("LATIHAN " + C.step + "/" + C.total, x + 6, y + 3, 6, done ? U.Hex("#e8ffe8") : Gfx.Gold);
            Gfx.Text(C.title, x + w - 6, y + 3, 7, Color.white, 1);
            float cy = y + 19; var dark = U.Hex("#2a2438");
            if (done) Gfx.Text("✓ BERHASIL!", mid, cy + 6 - (1 - Mathf.Min(1, dage / 0.15f)) * 4, 10, U.Hex("#7cf08a"), 0);
            else if (keys.Length > 0)
            {
                float kx = Mathf.Round(mid - kw / 2);
                foreach (var k in keys)
                {
                    if (IsWord(k)) { Gfx.Text(k, kx + 4, cy + 4, 7, U.Hex("#a8a0b8"), -1, false); kx += Gfx.Measure(k, 7) + 8; continue; }
                    float cw = cap(k); int press = Mathf.FloorToInt(age * 2.5f) % 2 == 0 ? 0 : 1;
                    if (k == "LMB" || k == "RMB") // ikon mouse, sisi kiri/kanan menyala
                    {
                        Gfx.Fill(kx, cy + 1, cw, 15, dark); Gfx.Fill(kx + 1, cy + 2, cw - 2, 13, U.Hex("#e8e0d0"));
                        Gfx.Fill(k == "LMB" ? kx + 1 : kx + cw / 2, cy + 2, cw / 2 - 1, 6, press == 1 ? U.Hex("#ffd040") : U.Hex("#ffb020"));
                        Gfx.Fill(kx + cw / 2 - 0.5f, cy + 2, 1, 6, dark); Gfx.Fill(kx + 1, cy + 8, cw - 2, 1, dark);
                    }
                    else // tuts keyboard dengan bayangan bawah (berkedip seperti ditekan)
                    {
                        Gfx.Fill(kx, cy + 1, cw, 15, dark); Gfx.Fill(kx + 1, cy + 2 + press, cw - 2, 13 - press, U.Hex("#8a8098"));
                        Gfx.Fill(kx + 1, cy + 2 + press, cw - 2, 10 - press, U.Hex("#f4eee0"));
                        Gfx.Text(k, kx + cw / 2, cy + 4 + press, 7, dark, 0, false);
                    }
                    kx += cw + 4;
                }
                cy += 19;
            }
            if (!done) for (int i = 0; i < hint.Count; i++) Gfx.Text(hint[i], mid, cy + i * 8, 6, U.Hex("#d8d0c0"), 0, true, false);
            // progres tahap
            float dx = 9, px0 = mid - (C.total - 1) * dx / 2, py = y + h - 6;
            for (int i = 1; i <= C.total; i++)
            {
                bool on = i < C.step || (i == C.step && done), cur = i == C.step && !done; float r = cur ? 2.5f : 2f;
                Gfx.Fill(px0 + (i - 1) * dx - r, py - r, r * 2, r * 2, on ? U.Hex("#ffd860") : cur ? (Mathf.FloorToInt(age * 4) % 2 == 1 ? Color.white : Gfx.Gold) : U.Hex("#4a4460"));
            }
        }
        // ---- bilah skill: slot berlencana, jeda + angka detik, kilau saat siap, tuts di bawah, nama skill terpilih
        void DrawSkillBar(GameManager g)
        {
            Gfx.HudScale(0.76f, 8, 36);
            try { DrawSkillBarInner(g); } finally { Gfx.HudReset(); }
        }
        void DrawSkillBarInner(GameManager g)
        {
            float y = 36; var dark = new Color(12 / 255f, 10 / 255f, 24 / 255f, 0.82f);
            var Wd = Story.Items.TryGetValue(g.weapon, out var wi) && wi.isWeapon ? wi : Story.Items["wood"]; int lv = g.wlv.TryGetValue(g.weapon, out var lvv) ? lvv : 0;
            Gfx.Panel(8, y, 22, 22, dark, Wd.color); Gfx.Fill(9, y + 1, 20, 9, new Color(1, 1, 1, 0.06f));
            Gfx.ItemIcon(g.weapon, 19, y + 11, 1.05f);
            if (lv > 0) Gfx.Text("+" + lv, 28, y + 14, 6, Gfx.Gold, 1);
            Gfx.Text(Story.WeaponTypeName.TryGetValue(Wd.type ?? "sword", out var tn) ? tn : "", 19, y + 24, 5, U.Hex("#c8c0a0"), 0, true, false);
            for (int i = 0; i < 5; i++)
            {
                var S = Story.Skills[i]; float x = 33 + i * 21, cx = x + 10, cy = y + 11; bool open = i < g.skillLv, sel = open && i == g.skillSel;
                float cd = g.skillCds[i], full = g.SkillCd(i);
                Gfx.Panel(x, y, 20, 20, new Color(0, 0, 0, 0.55f), sel ? Gfx.Gold : open ? S.color : U.Hex("#4a4450"));
                if (open)
                {
                    Gfx.SkillTex(S.id, cx, cy - 1, 18);
                    if (cd > 0)
                    {
                        Gfx.Fill(x + 1, y + 1, 18, 18 * Mathf.Clamp01(cd / full), new Color(8 / 255f, 6 / 255f, 16 / 255f, 0.68f));
                        Gfx.Text(cd >= 1 ? Mathf.CeilToInt(cd).ToString() : cd.ToString("0.0"), cx, cy - 5, 7, Color.white, 0); g.skReady[i] = 0;
                    }
                    else if (g.skReady[i] < 0.45f)
                    {
                        g.skReady[i] += Time.unscaledDeltaTime; float k = g.skReady[i] / 0.45f, e = k * 5;
                        Gfx.Panel(x - e, y - e, 20 + e * 2, 20 + e * 2, Color.clear, new Color(1, 1, 1, 1 - k));
                    }
                    if (sel) { float a = g.time * 3; for (int j = 0; j < 2; j++) Gfx.Fill(cx + Mathf.Cos(a + j * Mathf.PI) * 12 - 1, cy + Mathf.Sin(a + j * Mathf.PI) * 12 - 1, 2, 2, Gfx.Gold); }
                }
                else Gfx.ItemIcon("lock", cx, cy, 0.8f);
                Gfx.Panel(cx - 5, y + 20, 10, 8, open ? new Color(40 / 255f, 34 / 255f, 60 / 255f, 0.95f) : new Color(25 / 255f, 22 / 255f, 30 / 255f, 0.9f), open ? U.Hex("#c8b8e8") : U.Hex("#4a4450"));
                Gfx.Text(S.key, cx, y + 21, 5, open ? Color.white : U.Hex("#666666"), 0, false);
            }
            if (g.skTip > 0 && g.skillLv > 0)
            {
                g.skTip -= Time.unscaledDeltaTime; var S = Story.Skills[g.skillSel]; float a = Mathf.Min(1, g.skTip * 2), tw = Gfx.Measure(S.name, 6) + 10;
                var c = S.color; c.a = a; Gfx.Panel(141, y + 5, tw, 10, new Color(12 / 255f, 10 / 255f, 24 / 255f, 0.85f * a), c); Gfx.Text(S.name, 146, y + 7, 6, c);
            }
            float bx = 8; y += 34; Gfx.Panel(bx, y, 24, 22, dark, Gfx.Border);
            Gfx.Fill(bx + 7, y + 6, 10, 9, U.Hex("#8a6a40")); Gfx.Fill(bx + 7, y + 6, 10, 3, U.Hex("#b08a50")); Gfx.Fill(bx + 10, y + 3, 4, 3, U.Hex("#5a4020")); Gfx.Fill(bx + 11, y + 9, 2, 2, Gfx.Gold);
            Gfx.Text("TAS", bx + 12, y + 15, 5, Gfx.Gold, 0, false);
            Gfx.Panel(bx + 7, y + 20, 10, 8, new Color(40 / 255f, 34 / 255f, 60 / 255f, 0.95f), U.Hex("#c8b8e8")); Gfx.Text("B", bx + 12, y + 21, 5, Color.white, 0, false);
            bagButton = Gfx.HR(new Rect(bx, y, 24, 22));
            int np = 0; foreach (var b in g.bag) if (Story.Items[b].Consumable) np++;
            { float px2 = bx + 27; Gfx.Panel(px2, y, 34, 22, dark, np > 0 ? U.Hex("#ff8aa0") : U.Hex("#4a4450"));
                Gfx.ItemIcon("potion", px2 + 9, y + 10, 0.9f, np > 0 ? (Color?)null : new Color(0, 0, 0, 0.5f));
                Gfx.Text("×" + np, px2 + 18, y + 6, 7, np > 0 ? U.Hex("#ffd0d8") : U.Hex("#777777"), -1, true, true);
                Gfx.Panel(px2 + 12, y + 20, 10, 8, new Color(40 / 255f, 34 / 255f, 60 / 255f, 0.95f), U.Hex("#c8b8e8")); Gfx.Text("Q", px2 + 17, y + 21, 5, Color.white, 0, false);
                potButton = Gfx.HR(new Rect(px2, y, 34, 22)); }
        }
        // ---- baki bahan pemurnian (kanan atas): 3 bahan utama + kompas & lambang; yang belum didapat tampil sebagai siluet
        void DrawIngredients(GameManager g)
        {
            string[] main = { "flower", "crystal", "water" }, rel = { "compass", "emblem" };
            bool any = g.items.Contains("seed"); foreach (var id in main) any |= g.items.Contains(id); foreach (var id in rel) any |= g.items.Contains(id);
            if (!any && g.stageIdx == 0) return;
            bool seed = g.items.Contains("seed"); float sz = 17, w = 8 + main.Length * (sz + 2) + 5 + rel.Length * (sz + 2) + (seed ? sz + 4 : 0), x0 = Gfx.VW - 6 - w, y = 4;
            Gfx.Panel(x0, y, w, sz + 15, new Color(12 / 255f, 10 / 255f, 24 / 255f, 0.78f), U.Hex("#8a7a5a"));
            Gfx.Text("BAHAN PEMURNIAN", x0 + 4, y + 2, 5, U.Hex("#e8d8a8"), -1, false);
            int n = 0; foreach (var id in main) if (g.items.Contains(id)) n++;
            Gfx.Text(n + "/3", x0 + w - 4, y + 2, 5, n == 3 ? U.Hex("#80ffa0") : U.Hex("#e8d8a8"), 1, false);
            float x = x0 + 4;
            System.Action<string, float> slot = (id, sx) =>
            {
                bool h = g.items.Contains(id); float cx = sx + sz / 2, cy = y + 10 + sz / 2;
                Gfx.Fill(sx, y + 10, sz, sz, h ? new Color(1, 0.94f, 0.78f, 0.08f) : new Color(0, 0, 0, 0.45f));
                Gfx.Fill(sx, y + 10 + sz - 1, sz, 1, h ? Story.Items[id].color : U.Hex("#3a3444"));
                if (h) { float p = 0.5f + Mathf.Sin(g.time * 3 + sx) * 0.5f; Gfx.Fill(cx - 7, cy - 7, 14, 14, new Color(1, 1, 1, 0.04f + p * 0.05f)); Gfx.ItemIcon(id, cx, cy, 1f); }
                else { Gfx.ItemIcon(id, cx, cy, 1f, new Color(0, 0, 0, 0.55f)); Gfx.Text("?", cx, cy - 3, 6, U.Hex("#6a6474"), 0, false); }
            };
            foreach (var id in main) { slot(id, x); x += sz + 2; }
            Gfx.Fill(x + 1, y + 12, 1, sz - 4, U.Hex("#5a5060")); x += 5;
            foreach (var id in rel) { slot(id, x); x += sz + 2; }
            if (seed) slot("seed", x + 2);
        }
        public void DrawHud(GameManager g)
        {
            var P = g.player; if (P == null) return; float VW = Gfx.VW, VH = Gfx.VH;
            for (int i = 0; i < P.maxHp; i++) Gfx.Heart(8 + i * 11, 8, i < P.hp);
            var coinTex = Res.Tex(Res.ImageFile("ui/coin"));
            if (coinTex != null) GUI.DrawTextureWithTexCoords(Gfx.R(8, 18, 8, 8), coinTex, new Rect(0, 0, 16f / coinTex.width, 1));
            Gfx.Text(g.coins.ToString(), 19, 18, 8, Gfx.Gold);
            Gfx.Text(g.room != null ? g.level.roomTitle : g.stage.title + " · " + g.stage.subtitle, 8, 29, 6, new Color(1, 1, 1, 0.7f), -1, true, false);
            // senjata, skill, tas
            DrawSkillBar(g);
            if (tut == null) DrawIngredients(g);
            if (tut != null && narr == null) DrawTut(g);
            else if (!string.IsNullOrEmpty(objective) && !dialogActive && narr == null)
            {
                var wl = Gfx.Wrap(objective, Mathf.Min(200, VW - 280), 7); float w = 0;
                foreach (var l in wl) w = Mathf.Max(w, Gfx.Measure(l, 7));
                w += 14; float h = wl.Count * 9 + 6, x = VW / 2 - w / 2;
                bool pulse = objT < 1.2f && Mathf.FloorToInt(objT * 6) % 2 == 0;
                Gfx.Panel(x, 6, w, h, new Color(10 / 255f, 10 / 255f, 24 / 255f, 0.78f), pulse ? Gfx.Gold : U.Hex("#8a7a5a"));
                for (int k = 0; k < wl.Count; k++) Gfx.Text(wl[k], VW / 2, 9 + k * 9, 7, U.Hex("#fff4d0"), 0);
            }
            if (g.boss != null && !g.boss.dead && g.boss.state != "intro") DrawBossBar(g, g.boss);  // bar HP boss di atas kepala boss
            for (int k = 0; k < popups.Count; k++)
            {
                var p = popups[k]; float a = Mathf.Min(1, (2.4f - p.t) * 2), y = VH * 0.32f + k * 20 - Mathf.Min(p.t, 0.3f) * 20;
                if (p.id != null)
                {
                    var it = Story.Items[p.id]; var bc = it.color; bc.a = a;
                    string ms = "Mendapatkan: " + it.name; float pw = Mathf.Ceil(Gfx.Measure(ms, 7)) + 32, px0 = Mathf.Round(VW / 2 - pw / 2);
                    Gfx.Panel(px0, y, pw, 18, new Color(20 / 255f, 16 / 255f, 40 / 255f, 0.9f * a), bc);
                    Gfx.ItemIcon(p.id, px0 + 11, y + 9, 0.85f); Gfx.Text(ms, px0 + 22, y + 5, 7, new Color(1, 1, 1, a), -1);
                }
                else { var c = Gfx.Gold; c.a = a; Gfx.Text(p.text, VW / 2, y, 9, c, 0); }
            }
            if (banner != null)
            {
                float s = Mathf.Min(1, bannerT * 3);
                if (bannerSub != null) Gfx.Fill(0, VH / 2 - 30, VW, 44, new Color(0, 0, 0, 0.6f));
                Gfx.Text(banner, VW / 2, VH / 2 - (bannerSub != null ? 24 : 16), (bannerSub != null ? 13 : 18) * s + 1, Gfx.Gold, 0);
                if (bannerSub != null) Gfx.Text(bannerSub, VW / 2, VH / 2 - 2, 7, U.Hex("#bff4ff"), 0);
            }
            if (P.dead) Gfx.Text(g.deathMsg ?? "", VW / 2, VH / 2 - 10, 12, U.Hex("#ff8080"), 0);
        }
        float bossTrail = -1; Boss trailOf;
        // nama + bar HP boss di atas kepalanya (bukan di tengah layar), bingkai emas + jejak darah
        void DrawBossBar(GameManager g, Boss b)
        {
            const float P = K.PX;
            float k = Mathf.Max(0, (float)b.hp / b.maxHp); if (trailOf != b) { trailOf = b; bossTrail = k; }
            bossTrail = Mathf.Max(k, bossTrail - 0.25f * Time.deltaTime);
            float vis = b.h * 1.15f + 10 * P; var p = g.WorldToUI(b.x, b.y + vis + 14 * P);
            float w = Mathf.Round(Mathf.Clamp(b.w / P * 1.6f, 64, 110)), x = Mathf.Round(p.x - w / 2), y = Mathf.Max(16, Mathf.Round(p.y));
            string name = b.d.name.Split(new[] { ", ", " · ", " - " }, System.StringSplitOptions.None)[0];
            float nw = Mathf.Ceil(Gfx.Measure(name, 8, false)) + 16, nx = Mathf.Round(p.x - nw / 2);
            Gfx.Fill(nx, y - 11, nw, 10, new Color(20 / 255f, 8 / 255f, 16 / 255f, 0.82f)); Gfx.Fill(nx, y - 11, nw, 1, U.Hex("#c8a050")); Gfx.Fill(nx, y - 2, nw, 1, U.Hex("#c8a050"));
            Gfx.Fill(nx + 3, y - 7, 3, 3, U.Hex("#e04060")); Gfx.Fill(nx + nw - 6, y - 7, 3, 3, U.Hex("#e04060"));
            Gfx.Text(name, p.x, y - 11, 8, U.Hex("#ffe4b0"), 0, false, false);
            Gfx.Fill(x - 2, y, w + 4, 8, U.Hex("#1a0c12"));
            var gold = U.Hex("#c8a050"); Gfx.Fill(x - 1, y + 1, w + 2, 1, gold); Gfx.Fill(x - 1, y + 6, w + 2, 1, gold); Gfx.Fill(x - 1, y + 1, 1, 6, gold); Gfx.Fill(x + w, y + 1, 1, 6, gold);
            Gfx.Fill(x, y + 2, w, 4, U.Hex("#3a1420")); Gfx.Fill(x, y + 2, Mathf.Round(w * bossTrail), 4, U.Hex("#ffd080"));
            float hw = Mathf.Round(w * k); Gfx.Fill(x, y + 2, hw, 4, U.Hex(k > 0.5f ? "#e0304a" : k > 0.25f ? "#ff6a20" : "#ff2a2a"));
            Gfx.Fill(x, y + 2, hw, 1, new Color(1, 1, 1, 0.35f));
            for (int i = 1; i < 10; i++) Gfx.Fill(x + Mathf.Round(w * i / 10f), y + 2, 1, 4, new Color(0, 0, 0, 0.35f));
            if (b.d.next != null) Gfx.Fill(x + w + 3, y + 2, 3, 4, U.Hex("#b080ff"));
        }
        public void DrawNpcPrompt(GameManager g)
        {
            var n = g.nearNpc; if (n == null || dialogActive || g.scriptsBusy) return;
            var p = g.WorldToUI(n.DrawX, n.y); float b = Mathf.Sin(g.time * 5) * 1.5f;
            Gfx.Panel(p.x - 6, p.y - 48 + b, 12, 10); Gfx.Text("E", p.x, p.y - 47 + b, 7, Gfx.Gold, 0, false);
        }
        public void DrawDefense(Defense d)
        {
            float VW = Gfx.VW, VH = Gfx.VH; var units = d.cfg.units; float bw = 74, gap = 4; int n = units.Length + 1;
            float tw = n * bw + (n - 1) * gap, x0 = (VW - tw) / 2, y = VH - 34;
            d.rects.Clear();
            Gfx.Panel(x0, y - 12, tw, 9, new Color(10 / 255f, 10 / 255f, 20 / 255f, 0.85f));
            Gfx.Fill(x0 + 1, y - 11, (tw - 2) * d.energy / d.max, 7, U.Hex("#3a6ad0"));
            Gfx.Text("ENERGI " + Mathf.FloorToInt(d.energy) + "/" + d.max, x0 + tw / 2, y - 11, 6, Color.white, 0);
            for (int i = 0; i < units.Length; i++)
            {
                var u = Story.Units[units[i]]; float x = x0 + i * (bw + gap); bool ok = d.CanSummon(units[i]);
                Gfx.Panel(x, y, bw, 26, ok ? new Color(30 / 255f, 50 / 255f, 30 / 255f, 0.9f) : new Color(30 / 255f, 20 / 255f, 20 / 255f, 0.85f), ok ? U.Hex("#a0ff90") : U.Hex("#806060"));
                Gfx.Anim(u.anim, "idle", d.t, x + 12, y + 24, false, u.anim == "unit_cavalry" ? 0.42f : 0.55f);
                Gfx.Text("[" + (i + 1) + "] " + u.label, x + 22, y + 4, 6, Color.white);
                Gfx.Text(u.cost.ToString(), x + 22, y + 14, 7, d.energy >= u.cost ? Gfx.Gold : U.Hex("#a08080"));
                float cd = d.Cd(units[i]);
                if (cd > 0) { float full = cd > 1.2f ? u.scd : 1.2f, k = Mathf.Min(1, cd / full); Gfx.Fill(x + 1, y + 25 - 24 * k, bw - 2, 24 * k, new Color(0, 0, 0, 0.5f)); Gfx.Text(cd.ToString("0.0") + "s", x + bw - 4, y + 14, 6, U.Hex("#c0d0ff"), 1); }
                d.rects.Add(new Rect(x, y, bw, 26));
            }
            {
                float x = x0 + units.Length * (bw + gap); int c = d.UpgradeCost(); bool ok = c > 0 && d.energy >= c;
                Gfx.Panel(x, y, bw, 26, ok ? new Color(30 / 255f, 30 / 255f, 60 / 255f, 0.9f) : new Color(20 / 255f, 20 / 255f, 30 / 255f, 0.85f), ok ? U.Hex("#90b0ff") : U.Hex("#606080"));
                Gfx.Text("[4] Energi Lv" + d.lvl, x + 5, y + 4, 6, Color.white); Gfx.Text(c <= 0 ? "MAKS" : c.ToString(), x + 5, y + 14, 7, ok ? Gfx.Gold : U.Hex("#8080a0"));
                d.rects.Add(new Rect(x, y, bw, 26));
            }
            Gfx.Text("Musuh tersisa: " + (d.final ? "∞" : d.Remaining().ToString()), VW - 8, 30, 7, U.Hex("#ffd0d0"), 1);
            Gfx.Text("Pasukan " + d.Alive() + "/" + d.cap, x0 + tw, y - 21, 6, U.Hex("#d0e8ff"), 1);
        }
        public void DrawFade() { if (fade > 0) Gfx.Fill(0, 0, Gfx.VW, Gfx.VH, new Color(0, 0, 0, fade)); }
    }
}
