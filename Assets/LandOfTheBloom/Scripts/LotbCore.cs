// =====================================================================
// LAND OF THE BLOOM — inti: manifest aset, sprite cache, pengaturan, input
// Unity 6 (6000.0+), template Universal 2D.
// =====================================================================
using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace LandOfTheBloom
{
    public static class K
    {
        public const float PX = 1f / 16f;   // 1 piksel dunia = 1/16 unit (1 tile = 1 unit)
        public const int ROWS = 17;
        public const int CHUNK = 32;        // lebar chunk dalam tile
        public const float GRAV = 980f * PX;
        public const float STEP = 1f / 120f; // logika jalan tetap 120 Hz
    }

    // ------------------------------------------------------------ manifest (dibuat dari pipeline aset)
    [Serializable] public class AnimSet { public string an; public string file; public int fw, fh, n; public float fps, ax; public bool loop; } // ax > 0: titik pijak khusus set ini
    [Serializable] public class AnimDef { public string name; public float ppu, ax, ay; public AnimSet[] set; }
    [Serializable] public class ImgDef { public string key; public string file; public int w, h; }
    [Serializable] public class BgDef { public string key; public string[] layers; public string tiles; }
    [Serializable] public class FxDef { public string key, file; public int fw, fh, n; public float fps, px, py, by, cx, cy; public bool loop; } // by: pivot->dasar, cx/cy: pivot->pusat visual (piksel)
    [Serializable] public class HandDef { public string an; public float[] v; }   // per frame: x, y (piksel, y ke bawah dari titik pijak), sudut; 999 = tanpa senjata
    [Serializable] public class WpnDef { public string id, file, type; public float gx, gy, s; }
    [Serializable] public class ManifestData { public AnimDef[] anims; public ImgDef[] images; public BgDef[] bg; public FxDef[] fx; public HandDef[] hands; public WpnDef[] wpn; }

    public class AnimClip
    {
        public Sprite[] frames; public float fps; public bool loop;
        public float Duration => frames.Length / Mathf.Max(1f, fps);
        public Sprite At(float t)
        {
            int f = Mathf.FloorToInt(t * fps);
            f = loop ? ((f % frames.Length) + frames.Length) % frames.Length : Mathf.Clamp(f, 0, frames.Length - 1);
            return frames[f];
        }
    }

    public static class Res
    {
        static ManifestData data;
        static readonly Dictionary<string, AnimDef> animDefs = new Dictionary<string, AnimDef>();
        static readonly Dictionary<string, AnimClip> clips = new Dictionary<string, AnimClip>();
        static readonly Dictionary<string, ImgDef> imgDefs = new Dictionary<string, ImgDef>();
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, BgDef> bgDefs = new Dictionary<string, BgDef>();
        static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        static Sprite white;

        public static void Init()
        {
            if (data != null) return;
            var ta = Resources.Load<TextAsset>("LOTB/manifest");
            data = JsonUtility.FromJson<ManifestData>(ta.text);
            foreach (var a in data.anims) animDefs[a.name] = a;
            foreach (var i in data.images) imgDefs[i.key] = i;
            foreach (var b in data.bg) bgDefs[b.key] = b;
            if (data.fx != null) foreach (var f in data.fx) fxDefs[f.key] = f;
            if (data.hands != null) foreach (var h in data.hands) handDefs[h.an] = h;
            if (data.wpn != null) foreach (var w in data.wpn) wpnDefs[w.id] = w;
        }
        static readonly Dictionary<string, HandDef> handDefs = new Dictionary<string, HandDef>();
        static readonly Dictionary<string, WpnDef> wpnDefs = new Dictionary<string, WpnDef>();
        static readonly Dictionary<string, Sprite> wpnSprites = new Dictionary<string, Sprite>();
        public static FxDef Fx(string key) { if (key == null) return null; fxDefs.TryGetValue(key, out var d); return d; }
        public static HandDef Hands(string an) { if (an == null) return null; handDefs.TryGetValue(an, out var h); return h; }
        public static WpnDef Wpn(string id) { if (id == null) return null; wpnDefs.TryGetValue(id, out var w); return w; }
        // sprite senjata di tangan: ikon asli dengan pivot di titik genggam; renderer memakai flipX (bilah menunjuk kanan-atas)
        public static Sprite WpnSprite(WpnDef w)
        {
            if (w == null) return null; if (wpnSprites.TryGetValue(w.id, out var s)) return s;
            var t = Tex(w.file); if (t == null) return null; int W = t.width, H = t.height;
            s = Sprite.Create(t, new Rect(0, 0, W, H), new Vector2((W - 1 - w.gx + 0.5f) / W, (H - w.gy - 0.5f) / H), 16f, 0, SpriteMeshType.FullRect);
            wpnSprites[w.id] = s; return s;
        }
        static readonly Dictionary<string, FxDef> fxDefs = new Dictionary<string, FxDef>();
        static readonly Dictionary<string, AnimClip> fxClips = new Dictionary<string, AnimClip>();
        // efek sprite (PVFX Foundry / Super Pixel Effects): pivot dari manifest
        public static AnimClip FxClip(string key)
        {
            if (key == null) return null; if (fxClips.TryGetValue(key, out var c)) return c;
            if (!fxDefs.TryGetValue(key, out var d)) return null; var tex = Tex(d.file); if (tex == null) return null;
            c = new AnimClip { frames = new Sprite[d.n], fps = d.fps, loop = d.loop }; var pv = new Vector2(d.px / d.fw, (d.fh - d.py) / d.fh);
            for (int i = 0; i < d.n; i++) c.frames[i] = Sprite.Create(tex, new Rect(i * d.fw, 0, d.fw, d.fh), pv, 16f, 0, SpriteMeshType.FullRect);
            fxClips[key] = c; return c;
        }

        public static Texture2D Tex(string file)
        {
            if (textures.TryGetValue(file, out var t) && t != null) return t;
            t = Resources.Load<Texture2D>("LOTB/" + file);
            if (t != null) { t.filterMode = file.StartsWith("portrait_") ? FilterMode.Bilinear : FilterMode.Point; t.wrapMode = TextureWrapMode.Clamp; }  // potret anime halus, sisanya pixel art
            textures[file] = t; return t;
        }
        // streaming: lepaskan tekstur latar yang tidak dipakai stage sekarang
        public static void UnloadBgExcept(ICollection<string> keep)
        {
            foreach (var b in data.bg)
            {
                if (keep.Contains(b.key)) continue;
                foreach (var l in b.layers)
                    if (textures.TryGetValue(l, out var t) && t != null) { Resources.UnloadAsset(t); textures.Remove(l); sprites.Remove("bg:" + l); }
            }
        }

        public static AnimDef Def(string name) { animDefs.TryGetValue(name, out var d); return d; }
        public static bool HasSet(string name, string an) { var d = Def(name); if (d == null) return false; foreach (var x in d.set) if (x.an == an) return true; return false; }

        public static AnimClip Clip(string name, string an)
        {
            string key = name + "/" + an;
            if (clips.TryGetValue(key, out var c)) return c;
            var d = Def(name); if (d == null) return null;
            AnimSet s = null;
            foreach (var x in d.set) if (x.an == an) s = x;
            if (s == null) { foreach (var x in d.set) if (x.an == "idle") s = x; }
            if (s == null) s = d.set[0];
            if (s.an != an && clips.TryGetValue(name + "/" + s.an, out c)) { clips[key] = c; return c; }
            var tex = Tex(s.file);
            c = new AnimClip { frames = new Sprite[s.n], fps = s.fps, loop = s.loop };
            var pivot = new Vector2((s.ax > 0 ? s.ax : d.ax) / s.fw, (s.fh - d.ay) / s.fh);
            for (int i = 0; i < s.n; i++)
                c.frames[i] = Sprite.Create(tex, new Rect(i * s.fw, 0, s.fw, s.fh), pivot, d.ppu * 16f, 0, SpriteMeshType.FullRect);
            clips[key] = c; return c;
        }

        public static Sprite Image(string key, Vector2? pivot = null)
        {
            string k = key + (pivot.HasValue ? pivot.Value.ToString() : "");
            if (sprites.TryGetValue(k, out var s)) return s;
            if (!imgDefs.TryGetValue(key, out var d)) return null;
            var tex = Tex(d.file);
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot ?? new Vector2(0.5f, 0f), 32f, 0, SpriteMeshType.FullRect);
            sprites[k] = s; return s;
        }
        public static string ImageFile(string key) { return imgDefs.TryGetValue(key, out var d) ? d.file : null; }
        public static Vector2 ImageSize(string key) { return imgDefs.TryGetValue(key, out var d) ? new Vector2(d.w, d.h) : Vector2.zero; }

        public static BgDef Bg(string key) { bgDefs.TryGetValue(key, out var b); return b; }
        public static Sprite BgLayer(string file)
        {
            string k = "bg:" + file;
            if (sprites.TryGetValue(k, out var s) && s != null) return s;
            var tex = Tex(file);
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0f, 0f), 32f, 0, SpriteMeshType.FullRect);
            sprites[k] = s; return s;
        }

        // material sprite tanpa cahaya: aman untuk URP 2D (tanpa Light 2D) maupun Built-in
        static Material spriteMat; static bool matTried;
        public static Material SpriteMat
        {
            get
            {
                if (matTried) return spriteMat; matTried = true;
                spriteMat = Resources.Load<Material>("LOTB_SpriteUnlit");
                if (spriteMat == null)
                {
                    var sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                    if (sh == null) sh = Shader.Find("Sprites/Default");
                    if (sh != null) spriteMat = new Material(sh);
                }
                return spriteMat;
            }
        }
        public static SpriteRenderer SR(GameObject go)
        {
            var sr = go.AddComponent<SpriteRenderer>(); if (SpriteMat != null) sr.sharedMaterial = SpriteMat; return sr;
        }

        public static Sprite White
        {
            get
            {
                if (white != null) return white;
                var t = new Texture2D(4, 4); var px = new Color[16]; for (int i = 0; i < 16; i++) px[i] = Color.white;
                t.SetPixels(px); t.filterMode = FilterMode.Point; t.Apply();
                white = Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f); // 1x1 unit: skala = ukuran dalam unit
                return white;
            }
        }

        // sprite piksel dari pola teks ('1' = warna utama, '2' = warna kedua)
        public static Sprite Pattern(string[] rows, Color c1, Color c2, float ppu = 16f, float pivotY = 0.5f)
        {
            int h = rows.Length, w = rows[0].Length;
            var t = new Texture2D(w, h); t.filterMode = FilterMode.Point;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                char ch = rows[h - 1 - y][x];
                t.SetPixel(x, y, ch == '1' ? c1 : ch == '2' ? c2 : Color.clear);
            }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, pivotY), ppu);
        }
    }

    // ------------------------------------------------------------ pengaturan (disimpan di PlayerPrefs)
    public static class Settings
    {
        public static float Music = 0.5f, Sfx = 0.7f;
        public static bool TwoBit = false, HD = true, ShowFps = false;
        public static int FpsCap = 0; // 0 = ikuti layar (vSync)
        public static void Load()
        {
            Music = PlayerPrefs.GetFloat("lotb_music", 0.5f); Sfx = PlayerPrefs.GetFloat("lotb_sfx", 0.7f);
            TwoBit = PlayerPrefs.GetInt("lotb_2bit", 0) == 1; HD = PlayerPrefs.GetInt("lotb_hd", 1) == 1;
            ShowFps = PlayerPrefs.GetInt("lotb_fps", 0) == 1; FpsCap = PlayerPrefs.GetInt("lotb_cap", 0);
            Apply();
        }
        public static void Save()
        {
            PlayerPrefs.SetFloat("lotb_music", Music); PlayerPrefs.SetFloat("lotb_sfx", Sfx);
            PlayerPrefs.SetInt("lotb_2bit", TwoBit ? 1 : 0); PlayerPrefs.SetInt("lotb_hd", HD ? 1 : 0);
            PlayerPrefs.SetInt("lotb_fps", ShowFps ? 1 : 0); PlayerPrefs.SetInt("lotb_cap", FpsCap); PlayerPrefs.Save();
            Apply();
        }
        public static void Apply()
        {
            // FPS: vSync mengikuti refresh layar (60/120/144). Batas manual mematikan vSync.
            if (FpsCap <= 0) { QualitySettings.vSyncCount = 1; Application.targetFrameRate = -1; }
            else { QualitySettings.vSyncCount = 0; Application.targetFrameRate = FpsCap; }
            var gm = GameManager.I; if (gm != null) gm.OnSettingsChanged();
        }
    }

    // ------------------------------------------------------------ input (keyboard, gamepad, tombol sentuh/UI)
    public enum Act { Left, Right, Up, Down, Jump, Attack, Talk, Ok, Pause, Run, Back, U1, U2, U3, U4, Skill, Potion, Bag, Sk2, Sk3, Sk4, SkSel, Del, SkCast, Dash, Sk5, Opt }

    public static class InputHub
    {
        static readonly int N = System.Enum.GetValues(typeof(Act)).Length; // ikut jumlah Act (sebelumnya 24, kurang untuk Dash)
        static readonly bool[] down = new bool[N], prev = new bool[N], pressed = new bool[N];
        public static readonly bool[] Virtual = new bool[N]; // untuk tombol sentuh
        public static Vector2 Mouse; public static bool Clicked, RightClicked; public static float Wheel; // klik kiri = serang, klik kanan = skill

        public static void Poll()
        {
            for (int i = 0; i < N; i++) { prev[i] = down[i]; down[i] = Virtual[i]; }
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k != null)
            {
                Or(Act.Left, k.leftArrowKey.isPressed || k.aKey.isPressed); Or(Act.Right, k.rightArrowKey.isPressed || k.dKey.isPressed);
                Or(Act.Up, k.upArrowKey.isPressed || k.wKey.isPressed); Or(Act.Down, k.downArrowKey.isPressed || k.sKey.isPressed);
                Or(Act.Jump, k.zKey.isPressed || k.spaceKey.isPressed || k.kKey.isPressed); Or(Act.Attack, k.xKey.isPressed || k.jKey.isPressed);
                Or(Act.Talk, k.eKey.isPressed); Or(Act.Ok, k.enterKey.isPressed || k.numpadEnterKey.isPressed);
                Or(Act.Pause, k.pKey.isPressed); Or(Act.Opt, k.escapeKey.isPressed); // ESC = Setting
                if (k.f11Key.wasPressedThisFrame) Screen.fullScreen = !Screen.fullScreen; // F11 = layar penuh
                Or(Act.Run, k.leftShiftKey.isPressed || k.rightShiftKey.isPressed || k.lKey.isPressed);
                Or(Act.Back, k.backspaceKey.isPressed);
                Or(Act.U1, k.digit1Key.isPressed); Or(Act.U2, k.digit2Key.isPressed); Or(Act.U3, k.digit3Key.isPressed); Or(Act.U4, k.digit4Key.isPressed);
                Or(Act.Skill, k.cKey.isPressed); Or(Act.Sk2, k.vKey.isPressed); Or(Act.Sk3, k.fKey.isPressed); Or(Act.Sk4, k.rKey.isPressed); Or(Act.Sk5, k.gKey.isPressed); Or(Act.SkSel, k.tabKey.isPressed);
                Or(Act.Potion, k.qKey.isPressed); Or(Act.Bag, k.iKey.isPressed || k.bKey.isPressed); Or(Act.Del, k.deleteKey.isPressed);
            }
            var g = Gamepad.current;
            if (g != null)
            {
                var st = g.leftStick.ReadValue();
                Or(Act.Left, st.x < -0.4f || g.dpad.left.isPressed); Or(Act.Right, st.x > 0.4f || g.dpad.right.isPressed);
                Or(Act.Up, st.y > 0.5f || g.dpad.up.isPressed); Or(Act.Down, st.y < -0.5f || g.dpad.down.isPressed);
                Or(Act.Jump, g.buttonSouth.isPressed); Or(Act.Ok, g.buttonSouth.isPressed); Or(Act.Attack, g.buttonWest.isPressed);
                Or(Act.Talk, g.buttonNorth.isPressed); Or(Act.Back, g.buttonEast.isPressed); Or(Act.Pause, g.startButton.isPressed);
                Or(Act.Run, g.rightShoulder.isPressed || g.rightTrigger.isPressed);
                Or(Act.SkCast, g.leftTrigger.isPressed); Or(Act.Dash, g.leftShoulder.isPressed); Or(Act.Bag, g.selectButton.isPressed);
            }
            var m = UnityEngine.InputSystem.Mouse.current;
            if (m != null) { Mouse = m.position.ReadValue(); Clicked |= m.leftButton.wasPressedThisFrame; RightClicked |= m.rightButton.wasPressedThisFrame; float sc = m.scroll.ReadValue().y; if (sc != 0) Wheel = sc < 0 ? 1 : -1; }
            var ts = Touchscreen.current;
            if (ts != null && ts.primaryTouch.press.wasPressedThisFrame) { Mouse = ts.primaryTouch.position.ReadValue(); Clicked = true; }
#else
            Or(Act.Left, Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)); Or(Act.Right, Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D));
            Or(Act.Up, Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W)); Or(Act.Down, Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S));
            Or(Act.Jump, Input.GetKey(KeyCode.Z) || Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.K)); Or(Act.Attack, Input.GetKey(KeyCode.X) || Input.GetKey(KeyCode.J));
            Or(Act.Talk, Input.GetKey(KeyCode.E)); Or(Act.Ok, Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.KeypadEnter));
            Or(Act.Pause, Input.GetKey(KeyCode.P)); Or(Act.Opt, Input.GetKey(KeyCode.Escape)); // ESC = Setting
            if (Input.GetKeyDown(KeyCode.F11)) Screen.fullScreen = !Screen.fullScreen; // F11 = layar penuh
            Or(Act.Run, Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || Input.GetKey(KeyCode.L));
            Or(Act.Back, Input.GetKey(KeyCode.Backspace));
            Or(Act.Skill, Input.GetKey(KeyCode.C)); Or(Act.Sk2, Input.GetKey(KeyCode.V)); Or(Act.Sk3, Input.GetKey(KeyCode.F)); Or(Act.Sk4, Input.GetKey(KeyCode.R)); Or(Act.Sk5, Input.GetKey(KeyCode.G)); Or(Act.SkSel, Input.GetKey(KeyCode.Tab));
            Or(Act.Potion, Input.GetKey(KeyCode.Q)); Or(Act.Bag, Input.GetKey(KeyCode.I) || Input.GetKey(KeyCode.B)); Or(Act.Del, Input.GetKey(KeyCode.Delete));
            Or(Act.U1, Input.GetKey(KeyCode.Alpha1)); Or(Act.U2, Input.GetKey(KeyCode.Alpha2)); Or(Act.U3, Input.GetKey(KeyCode.Alpha3)); Or(Act.U4, Input.GetKey(KeyCode.Alpha4));
            Mouse = Input.mousePosition; Clicked |= Input.GetMouseButtonDown(0); RightClicked |= Input.GetMouseButtonDown(1); if (Input.mouseScrollDelta.y != 0) Wheel = Input.mouseScrollDelta.y < 0 ? 1 : -1;
#endif
            for (int i = 0; i < N; i++) pressed[i] = pressed[i] || (down[i] && !prev[i]); // dikumpulkan sampai langkah logika berikutnya
        }
        static void Or(Act a, bool v) { if (v) down[(int)a] = true; }
        public static bool Down(Act a) => down[(int)a];
        public static bool Hit(Act a) => pressed[(int)a];
        public static void Consume(Act a) { pressed[(int)a] = false; }
        public static void ConsumeAll() { for (int i = 0; i < N; i++) pressed[i] = false; Clicked = false; RightClicked = false; Wheel = 0; }
    }

    // ------------------------------------------------------------ util
    public static class U
    {
        public static float Sign(float v) => v > 0 ? 1 : v < 0 ? -1 : 0;
        public static float Approach(float v, float target, float d) => v < target ? Mathf.Min(target, v + d) : Mathf.Max(target, v - d);
        public static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        public static float Rand(float a, float b) => UnityEngine.Random.Range(a, b);
    }
}
