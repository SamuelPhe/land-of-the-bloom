// =====================================================================
// LAND OF THE BLOOM — GameManager: boot, menu, loop 120 Hz, stage, kamera, API skrip cerita,
// mode bertahan, simpan data. Cukup satu GameObject dengan komponen ini di scene.
// =====================================================================
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LandOfTheBloom
{
    // ------------------------------------------------------------ pelari coroutine cerita (ikut langkah logika, bisa dijeda)
    public class ScriptRunner
    {
        readonly Stack<IEnumerator> st = new Stack<IEnumerator>(); public bool dead;
        public bool Done => dead || st.Count == 0;
        public ScriptRunner(IEnumerator e) { if (e != null) st.Push(e); }
        public void Step()
        {
            for (int guard = 0; guard < 200 && st.Count > 0 && !dead; guard++)
            {
                var top = st.Peek();
                bool more = top.MoveNext();
                if (dead) return;
                if (!more) { st.Pop(); continue; }
                if (top.Current is IEnumerator e) { st.Push(e); continue; }
                return; // yield return null = tunggu satu langkah
            }
        }
    }

    // ------------------------------------------------------------ mode bertahan (ala Metal Slug Defense)
    public class BaseTarget : Body, ITarget
    {
        public int hp, maxHp; public float hitT;
        public float X => x; public float Y => y;
        public void Damage(int n) { hp -= n; hitT = 0.15f; Particles.Burst(x, y + 20 * K.PX, 3, U.Hex("#ffb060"), 50, 0.3f); }
    }

    public class Defense
    {
        readonly GameManager g; public readonly DefenseCfg cfg;
        public float x0, x1, energy = 30, max = 100, rate = 5, t, gcd; public int lvl = 1, cap = 5; public bool done, final;
        public readonly List<Ally> allies = new List<Ally>(); public readonly BaseTarget baseT; public Body baseBody => baseT;
        public readonly List<Rect> rects = new List<Rect>();
        readonly List<(float t, string type)> spawns = new List<(float, string)>(); int idx;
        readonly Dictionary<string, float> cds = new Dictionary<string, float>();
        readonly Transform root; readonly SpriteRenderer hpFill, flash, seed;

        public Defense(GameManager g, DefenseCfg cfg)
        {
            this.g = g; this.cfg = cfg; x0 = cfg.x0; x1 = cfg.x1 + 1; final = cfg.boss != null;
            float by = g.level.SurfaceY(cfg.baseX);
            baseT = new BaseTarget { x = cfg.baseX + 0.5f, y = by, w = 26 * K.PX, h = 40 * K.PX, hp = cfg.baseHp, maxHp = cfg.baseHp };
            BuildSpawns(0);
            // tampilan barikade / mekanisme pemurnian
            root = new GameObject("DefenseBase").transform; root.SetParent(g.world, false); root.localPosition = new Vector3(baseT.x, by, 0);
            float P = K.PX;
            if (final)
            {
                Level.Quad(root, new Vector2(0, 26 * P), new Vector2(44 * P, 44 * P), new Color(1, 0.97f, 0.75f, 0.18f), 3);
                Level.Quad(root, new Vector2(0, 5 * P), new Vector2(28 * P, 10 * P), U.Hex("#4a3a6a"), 4);
                Level.Quad(root, new Vector2(0, 12 * P), new Vector2(20 * P, 4 * P), U.Hex("#8a7ab0"), 4);
                var sgo = new GameObject("DawnSeed"); sgo.transform.SetParent(root, false); seed = Res.SR(sgo);
                seed.sprite = UIArt.ItemSprite("seed"); seed.sortingOrder = 5; sgo.transform.localScale = Vector3.one * 1.3f;
            }
            else
            {
                var cgo = new GameObject("Barricade"); cgo.transform.SetParent(root, false); var csr = Res.SR(cgo);
                csr.sprite = Res.Image("prop/crates"); csr.sortingOrder = 4;
                Level.Quad(root, new Vector2(13.5f * P, 20 * P), new Vector2(3 * P, 40 * P), U.Hex("#7a5530"), 4);
                Level.Quad(root, new Vector2(20 * P, 36.5f * P), new Vector2(10 * P, 7 * P), U.Hex("#e8d8a8"), 4);
            }
            flash = Level.Quad(root, new Vector2(0, 20 * P), new Vector2(36 * P, 40 * P), new Color(1, 0.3f, 0.25f, 0.35f), 6);
            Level.Quad(root, new Vector2(0, 46 * P), new Vector2(32 * P, 4 * P), Color.black, 6);
            hpFill = Level.Quad(root, new Vector2(0, 46 * P), new Vector2(30 * P, 2 * P), U.Hex("#60e070"), 7);
        }
        void BuildSpawns(float off)
        {
            foreach (var w in cfg.waves) for (int i = 0; i < w.n; i++) spawns.Add((off + w.at + i * w.gap, w.type));
            spawns.Sort((a, b) => a.t.CompareTo(b.t));
        }
        public void Damage(int n) => baseT.Damage(n);
        public ITarget NearestTarget(Enemy e)
        {
            ITarget best = baseT; float bx = baseT.x; bool right = e.x >= baseT.x;   // musuh bisa datang dari dua sisi
            foreach (var a in allies) if (!a.dead && (right ? (a.x <= e.x + 12 * K.PX && a.x > bx) : (a.x >= e.x - 12 * K.PX && a.x < bx))) { best = a; bx = a.x; }
            return best;
        }
        public float Cd(string key) { cds.TryGetValue(key, out var c); return Mathf.Max(c, gcd); }
        public int Alive() { int n = 0; foreach (var a in allies) if (!a.dead) n++; return n; }
        // summon dibuat lebih sulit: jeda per unit (scd), jeda global 1,2 dtk, dan batas pasukan hidup
        public bool CanSummon(string key) { var u = Story.Units[key]; return energy >= u.cost && Cd(key) <= 0; }
        public void Summon(int i)
        {
            if (i >= cfg.units.Length) return; string key = cfg.units[i]; var u = Story.Units[key];
            if (!CanSummon(key)) { AudioHub.I.Play("clink"); return; }
            if (Alive() >= cap) { AudioHub.I.Play("clink"); g.ui.popups.Add(new GameUI.Popup { text = "Pasukan penuh (" + cap + ")" }); return; }
            energy -= u.cost; cds[key] = u.scd; gcd = 1.2f;
            int dir = 1;
            if (cfg.twoSided)
            {   // pasukan dikirim ke arah musuh terdekat dari barikade
                float bd = 1e9f;
                foreach (var a in g.actors) if (a is Enemy e && e.defense && e.state != "die" && Mathf.Abs(e.x - baseT.x) < bd) { bd = Mathf.Abs(e.x - baseT.x); dir = e.x < baseT.x ? -1 : 1; }
            }
            allies.Add(new Ally(key, baseT.x + 16 * K.PX * dir, baseT.y) { dir = dir, face = dir }); AudioHub.I.Play("summon");
            Particles.Burst(baseT.x + 16 * K.PX * dir, baseT.y + 14 * K.PX, 10, Gfx.Gold, 60, 0.4f); FX.Add("summon", baseT.x + 16 * K.PX * dir, baseT.y, 0.55f, floor: true);
        }
        public int UpgradeCost() => lvl >= 5 ? -1 : 25 * lvl;
        public void Upgrade()
        {
            int c = UpgradeCost(); if (c < 0 || energy < c) { AudioHub.I.Play("clink"); return; }
            energy -= c; lvl++; max += 25; rate += 1.5f; if (lvl % 2 == 1) cap++; AudioHub.I.Play("item"); FX.Add("levelup", baseT.x, baseT.y, 0.6f, floor: true);
        }
        public int Remaining()
        {
            int n = spawns.Count - idx;
            foreach (var a in g.actors) if (a is Enemy e && e.defense && e.state != "die") n++;
            return n;
        }
        public void Update(float dt)
        {
            t += dt; energy = Mathf.Min(max, energy + rate * dt); baseT.hitT -= dt;
            var keys = new List<string>(cds.Keys); foreach (var k in keys) cds[k] -= dt; gcd -= dt;
            while (idx < spawns.Count && spawns[idx].t <= t)
            {
                bool left = cfg.twoSided && idx % 2 == 0;
                var s = spawns[idx++]; bool fl = Story.Enemies[s.type].ai == "flyer";
                float x = left ? x0 + 20 * K.PX : x1 - 20 * K.PX, sy = g.level.SurfaceY(Mathf.FloorToInt(x));
                float y = fl ? sy + (50 + UnityEngine.Random.value * 30) * K.PX : sy;
                g.actors.Add(new Enemy(s.type, x, y, true) { face = left ? 1 : -1 });
            }
            if (cfg.loopWaves && idx >= spawns.Count && g.boss != null && !g.boss.dead) { spawns.Clear(); idx = 0; t = 0; BuildSpawns(4); }
            for (int i = allies.Count - 1; i >= 0; i--) { allies[i].Tick(dt, g); if (allies[i].remove) { allies[i].Kill(); allies.RemoveAt(i); } }
            if (!g.ui.DialogActive && !g.player.frozen)
            {
                if (InputHub.Hit(Act.U1)) Summon(0); if (InputHub.Hit(Act.U2)) Summon(1); if (InputHub.Hit(Act.U3)) Summon(2);
                if (InputHub.Hit(Act.U4)) Upgrade();
                if (InputHub.Clicked)
                    for (int i = 0; i < rects.Count; i++) if (Gfx.Inside(rects[i], g.mouseUI)) { InputHub.Clicked = false; if (i < cfg.units.Length) Summon(i); else Upgrade(); break; }
            }
            if (baseT.hp <= 0 && !g.player.dead) { g.player.dead = true; g.deathT = 1.5f; g.deathMsg = final ? "Mekanisme pemurnian hancur!" : "Pertahanan jebol!"; }
            bool alive = false; foreach (var a in g.actors) if (a is Enemy e && e.defense && e.state != "die") { alive = true; break; }
            if (final)
            {
                if (g.boss != null && g.boss.dead)
                {
                    done = true;
                    for (int i = 0; i < g.actors.Count; i++) if (g.actors[i] is Enemy e) e.Hurt(99, 1, g);
                }
            }
            else if (idx >= spawns.Count && !alive) done = true;
        }
        public void Render(float time)
        {
            hpFill.transform.localScale = new Vector3(30 * K.PX * Mathf.Max(0, (float)baseT.hp / baseT.maxHp), 2 * K.PX, 1);
            hpFill.transform.localPosition = new Vector3(-15 * K.PX + hpFill.transform.localScale.x / 2, 46 * K.PX, 0);
            flash.enabled = baseT.hitT > 0;
            if (seed != null) seed.transform.localPosition = new Vector3(0, (28 + Mathf.Sin(time * 2) * 2) * K.PX, 0);
            foreach (var a in allies) a.Render();
        }
        public void Clear()
        {
            foreach (var a in allies) a.Kill(); allies.Clear();
            if (root != null) UnityEngine.Object.Destroy(root.gameObject);
        }
    }

    // ------------------------------------------------------------ area: luar (stage) atau ruangan dalam rumah
    public class Area
    {
        public string id; public RoomDef R; public Transform root; public Level level;
        public readonly List<Actor> actors = new List<Actor>(); public readonly List<Npc> npcs = new List<Npc>();
        public readonly List<(Builder.Trig trig, bool fired)> triggers = new List<(Builder.Trig, bool)>();
        public readonly List<Mover> movers = new List<Mover>(); public readonly List<Builder.DoorDef> doors = new List<Builder.DoorDef>();
        public Vector2? camLock; public Transform exitDoor;
    }
    // hadiah balok "?" yang melompat keluar
    public class BlockPop { public SpriteRenderer sr; public float x, y, t; }

    // ------------------------------------------------------------ GAME MANAGER
    [DefaultExecutionOrder(-50)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager I;

        [Header("Opsional")]
        [Tooltip("Kosongkan: kamera dibuat otomatis")] public Camera worldCamera;
        [Tooltip("Mulai langsung dari stage tertentu (-1 = menu utama). Berguna saat mengetes.")] public int debugStartStage = -1;

        // ---- dunia
        [NonSerialized] public Transform world; [NonSerialized] public Level level; [NonSerialized] public Player player;
        [NonSerialized] public List<Actor> actors = new List<Actor>(); readonly List<Proj> projs = new List<Proj>(); List<Npc> npcs = new List<Npc>();
        [NonSerialized] public Transform area; public Transform SpawnParent => area != null ? area : world; // entitas baru masuk ke area aktif
        [NonSerialized] public List<string> bag = new List<string>(); [NonSerialized] public string weapon = "wood";
        [NonSerialized] public int skillLv, bagSel, skillSel; [NonSerialized] public float[] skillCds = new float[5]; [NonSerialized] public float shieldT; HallBg hall; [NonSerialized] public bool clickAttack, clickSkill, clickDash, night;
        [NonSerialized] public string room; [NonSerialized] public Builder.DoorDef nearDoor;
        public bool OnDoor(float px) { if (cur == null) return false; foreach (var d in cur.doors) if (!d.exit && Mathf.Abs(d.x + 0.5f - px) < 22 * K.PX) return true; return false; }
        Area cur, outside; readonly Dictionary<string, Area> roomCache = new Dictionary<string, Area>();
        readonly List<BlockPop> blockPops = new List<BlockPop>(); float msgT;
        readonly List<(Rect r, Action fn)> hudRects = new List<(Rect, Action)>(); readonly List<(Rect r, int i)> bagRects = new List<(Rect, int)>();
        int startSkill; string startWeapon = "wood"; List<string> startBag = new List<string>();
        // tempa senjata (level per senjata, maks +3) dan peningkatan permanen dari Orin (hati maks, jeda skill)
        [NonSerialized] public Dictionary<string, int> wlv = new Dictionary<string, int>(); [NonSerialized] public int perkHp, perkCd, hubNext = 1;
        Dictionary<string, int> startWlv = new Dictionary<string, int>(); int startPerkHp, startPerkCd;
        [NonSerialized] public float skTip; [NonSerialized] public float[] skReady = new float[5];
        [NonSerialized] public Boss boss; [NonSerialized] public Defense defense; [NonSerialized] public Companion companion;
        public Vector2? camLock; [NonSerialized] public float time, deathT; [NonSerialized] public string deathMsg;
        public readonly float viewH = 270f / 16f; [NonSerialized] public float viewW;
        [NonSerialized] public GameUI ui = new GameUI();
        [NonSerialized] public int coins; [NonSerialized] public HashSet<string> items = new HashSet<string>();
        [NonSerialized] public StageDef stage; [NonSerialized] public Npc nearNpc, talkNpc; [NonSerialized] public readonly List<Npc> dialogNpcs = new List<Npc>(); [NonSerialized] public Vector2 mouseUI;
        public bool scriptsBusy => scripts.Count > 0;
        public bool Busy => scripts.Count > 0 || (ui != null && ui.DialogActive);

        // ---- state
        string state = "boot"; Menu menu; float menuX, creditT, acc, fpsT; int fpsN, fps;
        [NonSerialized] public int stageIdx = -1; [NonSerialized] public HashSet<string> flags = new HashSet<string>(); int? cp; bool compOn, retrying; int leversOn; int startCoins; List<string> startItems = new List<string>();
        readonly List<ScriptRunner> scripts = new List<ScriptRunner>();
        List<(Builder.Trig trig, bool fired)> triggers = new List<(Builder.Trig, bool)>();
        string bgKey = "village_pagi"; float camX, shakeT, shakeM;
        Parallax parallax; Camera cam, screenCam; RenderTexture rt; Material twoBitMat;

        // ======================================================= boot
        void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this; useGUILayout = false;
            Res.Init(); Story.AttachOutros();
            if (AudioHub.I == null) gameObject.AddComponent<AudioHub>();
            Settings.Load();
            viewW = viewH * Screen.width / Mathf.Max(1f, Screen.height);
            SetupCameras();
            parallax = new Parallax(transform);
            world = new GameObject("World").transform;
            var sh = Resources.Load<Shader>("LOTB_TwoBit"); if (sh != null) twoBitMat = new Material(sh);
        }
        void Start()
        {
            AudioHub.I.SetVolumes();
            if (debugStartStage >= 0 && debugStartStage < Story.Stages.Count) NewRun(debugStartStage, ItemsFor(debugStartStage), 0, new List<string> { "potion", "potion" }, WeaponFor(debugStartStage), SkillFor(debugStartStage));
            else ToMenu();
        }
        void SetupCameras()
        {
            cam = worldCamera != null ? worldCamera : Camera.main;
            if (cam == null) { var go = new GameObject("WorldCamera"); cam = go.AddComponent<Camera>(); }
            cam.orthographic = true; cam.orthographicSize = viewH / 2f; cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = U.Hex("#0a0812"); cam.nearClipPlane = 0.1f; cam.farClipPlane = 100f;
            cam.transform.position = new Vector3(0, viewH / 2, -10);
            // kamera kedua hanya membersihkan layar; dunia digambar ke RenderTexture lalu ditampilkan oleh OnGUI (bisa diberi filter 2-bit)
            var sgo = new GameObject("ScreenCamera"); sgo.transform.SetParent(transform, false);
            screenCam = sgo.AddComponent<Camera>(); screenCam.cullingMask = 0; screenCam.clearFlags = CameraClearFlags.SolidColor;
            screenCam.backgroundColor = Color.black; screenCam.orthographic = true; screenCam.depth = cam.depth + 1;
            EnsureRT();
        }
        void EnsureRT()
        {
            int h = Settings.HD ? Screen.height : Mathf.Max(270, Screen.height / 2), w = Mathf.Max(1, Mathf.RoundToInt(h * (float)Screen.width / Mathf.Max(1, Screen.height)));
            if (rt != null && rt.width == w && rt.height == h) return;
            if (rt != null) { cam.targetTexture = null; rt.Release(); Destroy(rt); }
            rt = new RenderTexture(w, h, 16) { filterMode = Settings.HD ? FilterMode.Point : FilterMode.Bilinear, name = "LOTB_World" };
            cam.targetTexture = rt;
        }
        public void OnSettingsChanged() { if (AudioHub.I != null) AudioHub.I.SetVolumes(); if (cam != null) { if (rt != null) rt.filterMode = Settings.HD ? FilterMode.Point : FilterMode.Bilinear; EnsureRTForce(); } }
        void EnsureRTForce() { if (rt != null) { cam.targetTexture = null; rt.Release(); Destroy(rt); rt = null; } EnsureRT(); }

        // ======================================================= menu
        void ToMenu()
        {
            state = "menu"; ClearWorld(); scripts.Clear(); ui.Reset(); ui.fade = 1; ui.fadeTarget = 0; ui.fadeSpeed = 2;
            bgKey = "village_pagi"; parallax.Set(bgKey); AudioHub.I.Music("menu"); menu = MainMenu();
        }
        Menu MainMenu() => new Menu(null, new List<MenuItem> {
            new MenuItem("PLAY", () => menu = PlayMenu()),
            new MenuItem("OPTION", () => menu = OptionMenu(() => { menu = MainMenu(); menu.sel = 1; })),
            new MenuItem("EXIT", () => menu = ExitMenu()),
        }, null, "↑ ↓ pilih   Z / Enter / klik untuk memilih");
        Menu PlayMenu()
        {
            var items = new List<MenuItem>();
            int saved = PlayerPrefs.GetInt("lotb_save_stage", 0);
            if (saved > 0 && saved < Story.Stages.Count)
                items.Add(new MenuItem("Lanjutkan (" + Story.Stages[saved].title + ")", () => NewRunSaved(saved, SplitList(PlayerPrefs.GetString("lotb_save_items", "")), PlayerPrefs.GetInt("lotb_save_coins", 0),
                    SplitList(PlayerPrefs.GetString("lotb_save_bag", "potion")), PlayerPrefs.GetString("lotb_save_weapon", "wood"), LoadSkill(saved))));
            if (PlayerPrefs.GetInt("lotb_save_done", 0) == 1)
                items.Add(new MenuItem("Desa Luma (Tamat ✓)", () => { fromSave = true; postRun = true; NewRun(0, SplitList(PlayerPrefs.GetString("lotb_save_items", "")), PlayerPrefs.GetInt("lotb_save_coins", 0),
                    SplitList(PlayerPrefs.GetString("lotb_save_bag", "potion")), PlayerPrefs.GetString("lotb_save_weapon", "wood"), 5); }));
            items.Add(new MenuItem("Mulai Baru", () => NewRun(0, new List<string>(), 0, new List<string> { "potion" }, "wood", 1)));
            items.Add(new MenuItem("Pilih Stage (demo)", () => menu = StageMenu()));
            items.Add(new MenuItem("Kembali", () => menu = MainMenu()));
            return new Menu("PLAY", items, () => menu = MainMenu());
        }
        Menu StageMenu()
        {
            var items = new List<MenuItem>();
            for (int i = 0; i < Story.Stages.Count; i++) { int k = i; items.Add(new MenuItem(Story.Stages[i].title + " - " + Story.Stages[i].subtitle, () => NewRun(k, ItemsFor(k), 0, new List<string> { "potion", "potion" }, WeaponFor(k), SkillFor(k)))); }
            items.Add(new MenuItem("Kembali", () => menu = PlayMenu()));
            return new Menu("PILIH STAGE", items, () => menu = PlayMenu());
        }
        static List<string> SplitList(string s) => new List<string>(s.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
        static int SkillFor(int i) { int[] t = { 1, 1, 2, 3, 4, 4, 5 }; return t[Mathf.Clamp(i, 0, 6)]; } // skill 1 (Tebasan Beruntun) terbuka sejak awal
        // simpanan lama (sebelum ada Tebasan Beruntun) belum menghitung skill pertama, jadi ditambah 1
        static int LoadSkill(int saved) { int v = PlayerPrefs.GetInt("lotb_save_skill", SkillFor(saved)); return PlayerPrefs.GetInt("lotb_save_sv", 0) >= 2 ? v : Mathf.Min(5, v + 1); }
        static string WeaponFor(int i) { string[] t = { "wood", "wood", "iron", "flame", "spear", "spear", "moon" }; return t[Mathf.Clamp(i, 0, 6)]; }
        static List<string> ItemsFor(int i) { var all = new[] { "compass", "flower", "crystal", "water", "emblem" }; int[] n = { 0, 1, 2, 3, 4, 5, 5 }; return new List<string>(all).GetRange(0, n[Mathf.Clamp(i, 0, 6)]); }
        Menu OptionMenu(Action back)
        {
            Func<float, int, float> vol = (v, d) => Mathf.Round(Mathf.Clamp01(v + d * 0.1f) * 10) / 10f;
            int[] caps = { 0, 60, 120 };
            return new Menu("OPTION", new List<MenuItem> {
                new MenuItem("Musik", null, () => Mathf.RoundToInt(Settings.Music * 10) + "/10", d => { Settings.Music = vol(Settings.Music, d); Settings.Save(); }),
                new MenuItem("Efek Suara", null, () => Mathf.RoundToInt(Settings.Sfx * 10) + "/10", d => { Settings.Sfx = vol(Settings.Sfx, d); Settings.Save(); }),
                new MenuItem("Warna", null, () => Settings.TwoBit ? "2-Bit (4 warna)" : "Asli", d => { Settings.TwoBit = !Settings.TwoBit; Settings.Save(); }),
                new MenuItem("Kualitas", null, () => Settings.HD ? "HD (tajam)" : "Performa", d => { Settings.HD = !Settings.HD; Settings.Save(); }),
                new MenuItem("Batas FPS", null, () => Settings.FpsCap > 0 ? Settings.FpsCap.ToString() : "Ikuti layar", d => { int i = Array.IndexOf(caps, Settings.FpsCap); if (i < 0) i = 0; Settings.FpsCap = caps[(i + d + caps.Length) % caps.Length]; Settings.Save(); }),
                new MenuItem("Tampilkan FPS", null, () => Settings.ShowFps ? "Ya" : "Tidak", d => { Settings.ShowFps = !Settings.ShowFps; Settings.Save(); }),
                new MenuItem("Layar Penuh", () => Screen.fullScreen = !Screen.fullScreen),
                new MenuItem("Kontrol", () => { var self = menu; menu = ControlsMenu(() => menu = self); }),
                new MenuItem("Kembali", back),
            }, back, "← → ubah nilai");
        }
        Menu ControlsMenu(Action back)
        {
            string[,] rows = {
                { "Gerak", "← → / A D" }, { "Lompat (2x di udara)", "Z / Spasi / ↑" }, { "Serang (combo 3x)", "X / J / klik kiri" },
                { "Dash (kebal sesaat)", "Klik kanan" }, { "Lari", "Tahan Shift" }, { "Meluncur", "↓ + Shift" }, { "Skill 1-5", "C  V  F  R  G" },
                { "Tas", "B" }, { "Ramuan cepat", "Q" }, { "Bicara / pintu", "E / ↑" }, { "Jeda", "P" }, { "Setting", "Esc" }, { "Layar penuh", "Setting / F11" },
            };
            var items = new List<MenuItem>();
            for (int i = 0; i < rows.GetLength(0); i++) { string v = rows[i, 1]; items.Add(new MenuItem(rows[i, 0], null, () => v) { disabled = true }); }
            items.Add(new MenuItem("Kembali", back));
            var m = new Menu("KONTROL", items, back, "Tempel dinding saat jatuh, lalu lompat = wall jump"); m.sel = items.Count - 1; m.compact = true; return m;
        }
        Menu ExitMenu() => new Menu("Keluar dari game?", new List<MenuItem> {
            new MenuItem("Tidak", () => { menu = MainMenu(); menu.sel = 2; }),
            new MenuItem("Ya, keluar", Quit),
        }, () => menu = MainMenu());
        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        Menu PauseMenu() => new Menu("JEDA", new List<MenuItem> {
            new MenuItem("Lanjutkan", () => state = "play"),
            new MenuItem("Ulangi dari checkpoint", Retry),
            new MenuItem("Option", () => menu = OptionMenu(() => menu = PauseMenu())),
            new MenuItem("Menu Utama", ToMenu),
        }, () => state = "play");
        void GameOver()
        {
            state = "gameover"; AudioHub.I.Play("die");
            menu = new Menu(deathMsg ?? "Aren tumbang...", new List<MenuItem> { new MenuItem("Coba Lagi", Retry), new MenuItem("Menu Utama", ToMenu) });
        }

        // ======================================================= run & simpan
        bool fromSave, postRun;
        void NewRunSaved(int idx, List<string> its, int c, List<string> bg, string wp, int skill) { fromSave = true; NewRun(idx, its, c, bg, wp, skill); }
        void NewRun(int idx, List<string> its, int c, List<string> bg, string wp, int skill)
        {
            flags.Clear(); coins = c; items = new HashSet<string>(its); bag = new List<string>(bg); weapon = Story.Items.ContainsKey(wp) ? wp : "wood"; skillLv = skill;
            wlv = new Dictionary<string, int>(); perkHp = 0; perkCd = 0;
            if (fromSave)
            {
                foreach (var kv in SplitList(PlayerPrefs.GetString("lotb_save_wlv", ""))) { var p = kv.Split(':'); if (p.Length == 2 && int.TryParse(p[1], out var lv)) wlv[p[0]] = lv; }
                perkHp = PlayerPrefs.GetInt("lotb_save_php", 0); perkCd = PlayerPrefs.GetInt("lotb_save_pcd", 0);
            }
            fromSave = false; postGame = postRun; postRun = false;
            if (postGame) { hubNext = 1; LoadStage(Story.Hub, false); } else LoadStage(Story.Stages[idx], false);
        }
        public bool postGame; // sudah tamat: kembali ke Desa Luma untuk menjelajah ulang
        void WriteSave(int idx, bool done = false)
        {
            if (done) PlayerPrefs.SetInt("lotb_save_done", 1);
            PlayerPrefs.SetInt("lotb_save_stage", idx); PlayerPrefs.SetInt("lotb_save_coins", coins);
            PlayerPrefs.SetString("lotb_save_items", string.Join(",", items)); PlayerPrefs.SetString("lotb_save_bag", string.Join(",", bag));
            PlayerPrefs.SetString("lotb_save_weapon", weapon); PlayerPrefs.SetInt("lotb_save_skill", skillLv); PlayerPrefs.SetInt("lotb_save_sv", 2);
            var wl = new List<string>(); foreach (var kv in wlv) wl.Add(kv.Key + ":" + kv.Value);
            PlayerPrefs.SetString("lotb_save_wlv", string.Join(",", wl)); PlayerPrefs.SetInt("lotb_save_php", perkHp); PlayerPrefs.SetInt("lotb_save_pcd", perkCd); PlayerPrefs.Save();
        }

        // ======================================================= memuat stage
        void ClearWorld()
        {
            foreach (var r in scripts) r.dead = true;
            if (defense != null) { defense.Clear(); defense = null; }
            if (world != null) Destroy(world.gameObject);
            world = new GameObject("World").transform;
            actors = new List<Actor>(); projs.Clear(); npcs = new List<Npc>(); triggers = new List<(Builder.Trig, bool)>();
            level = null; player = null; boss = null; companion = null; camLock = null; nearNpc = null; nearDoor = null;
            cur = null; outside = null; room = null; area = null; roomCache.Clear(); blockPops.Clear(); Phys.Movers = new List<Mover>(); night = false;
            if (parallax != null) parallax.SetVisible(true);
        }
        public void LoadStage(StageDef st, bool retry)
        {
            stage = st; stageIdx = Story.Stages.IndexOf(st);
            var keep = new List<string> { st.bg, st.tiles, "village_pagi" }; keep.AddRange(st.extraBg);
            Res.UnloadBgExcept(keep);
            if (!retry) { startCoins = coins; startItems = new List<string>(items); startBag = new List<string>(bag); startWeapon = weapon; startSkill = skillLv; startWlv = new Dictionary<string, int>(wlv); startPerkHp = perkHp; startPerkCd = perkCd; cp = null; compOn = st.companion; }
            else { coins = startCoins; items = new HashSet<string>(startItems); bag = new List<string>(startBag); weapon = startWeapon; skillLv = startSkill; wlv = new Dictionary<string, int>(startWlv); perkHp = startPerkHp; perkCd = startPerkCd; }
            hazard = null; ClearErupts(); skTip = 0;
            retrying = retry; for (int i = 0; i < 5; i++) skillCds[i] = 0; shieldT = 0; skillSel = 0; ClearSkillFx();
            ClearWorld(); scripts.Clear(); ui.Reset(); Particles.Init(world); FX.Init(world);
            bgKey = st.bg; parallax.Set(bgKey); leversOn = 0; deathT = 0; deathMsg = null; tutLock = null; ui.tut = null;
            var B = st.build(); stretches = B.stretches;
            var A = BuildArea("outside", B, st.tiles, null, null);
            foreach (var t in B.triggers) A.triggers.Add((t, cp.HasValue && t.x <= cp.Value));
            Enter(A);
            float sx = (cp ?? st.start) + 0.5f;
            player = new Player(sx, level.SurfaceY(Mathf.FloorToInt(sx))) { weapon = weapon };
            player.maxHp = player.hp = 5 + perkHp;
            if (compOn)
            {
                companion = new Companion(sx - 20 * K.PX, player.y);
                var nara = NpcById("nara"); if (nara != null) nara.visible = false; // Nara sudah ikut: jangan muncul dobel saat mengulang
            }
            CamSnap(); ui.fade = 1; ui.fadeTarget = 0; ui.fadeSpeed = 2;
            AudioHub.I.Music(st.music);
            state = "play";
            if (!retry || triggers.Count == 0) Run(st.script(this)); // stage tanpa pemicu (Luma, Final) diulang dari awal
            else if (!string.IsNullOrEmpty(savedObjective)) Objective(savedObjective);
        }

        // membangun satu area (luar / ruangan): level, musuh, koin, NPC, props, pijakan bergerak, pintu
        Area BuildArea(string id, Builder B, string tiles, string interior, RoomDef R)
        {
            var A = new Area { id = id, R = R };
            A.root = new GameObject("Area_" + id).transform; A.root.SetParent(world, false);
            var prevArea = area; area = A.root;
            A.level = new Level(B, tiles, tiles, A.root, interior); A.level.roomTitle = R != null ? R.title : null;
            var L = A.level; int rows = L.rows;
            foreach (var e in B.ents)
            {
                float x = e.x + 0.5f, y = e.y >= 0 ? rows - 1 - e.y : L.SurfaceY(e.x);
                A.actors.Add(e.type == "dummy" ? (Actor)new Dummy(x, y) : new Enemy(e.type, x, y));
            }
            foreach (var lv in B.levers) A.actors.Add(new Lever(lv.x + 0.5f, rows - 1 - lv.y));
            foreach (var c in B.coins) A.actors.Add(new Pickup("coin", c.x + 0.5f, rows - 1 - c.y));
            foreach (var n in B.npcs) A.npcs.Add(new Npc(n, L.SurfaceY(n.x)));
            foreach (var p in B.props) BuildProp(A, p, interior != null);
            foreach (var m in B.movers) A.movers.Add(new Mover(m, L, A.root));
            foreach (var d in B.doors) A.doors.Add(new Builder.DoorDef { x = d.x, room = d.room, locked = d.locked });
            if (R != null)
            {
                A.doors.Add(new Builder.DoorDef { x = R.entry, exit = true }); A.camLock = new Vector2(0, L.W);
                // pintu keluar digambar di dinding ruangan
                var dr = new GameObject("ExitDoor").transform; dr.SetParent(A.root, false); dr.localPosition = new Vector3(R.entry + 0.5f, L.SurfaceY(R.entry), 0);
                float P = K.PX;
                Level.Quad(dr, new Vector2(0, 20 * P), new Vector2(20 * P, 40 * P), U.Hex("#7a4e2c"), -8);
                Level.Quad(dr, new Vector2(0, 20 * P), new Vector2(2 * P, 40 * P), U.Hex("#5a3820"), -7);
                Level.Quad(dr, new Vector2(6 * P, 20 * P), new Vector2(2 * P, 2 * P), U.Hex("#e0c060"), -7);
                Level.Quad(dr, new Vector2(0, 33 * P), new Vector2(12 * P, 6 * P), U.Hex("#ffe6a0"), -7);
                A.exitDoor = dr;
            }
            area = prevArea;
            return A;
        }
        // bangunan sedikit "tertanam" ke tanah + bayangan + rumput di depannya, supaya menyatu dengan tanah
        void BuildProp(Area A, Builder.Prop p, bool interior)
        {
            var spr = Res.Image("prop/" + p.name); if (spr == null) return;
            var size = Res.ImageSize("prop/" + p.name); float w = size.x / 32f, sink = p.yOff != 0 ? 0 : (size.y > 240 ? 4 : 2) * K.PX;
            float sy = A.level.SurfaceY(p.x);
            var go = new GameObject("Prop_" + p.name); go.transform.SetParent(A.root, false);
            go.transform.position = new Vector3(p.x + 0.5f, sy + p.yOff - sink, 0);
            var sr = Res.SR(go); sr.sprite = spr; sr.sortingOrder = -5;
            float cx0 = p.x + 0.5f - w / 2 - 1, cx1 = p.x + 0.5f + w / 2 + 1; A.level.AddCull(go, cx0, cx1);
            if (p.yOff != 0) return;
            var sh = Level.Quad(A.root, new Vector2(p.x + 0.5f, sy - 1.5f * K.PX), new Vector2(w - 4 * K.PX, 3 * K.PX), new Color(0, 0, 0, 0.22f), 3);
            if (sh != null) A.level.AddCull(sh.gameObject, cx0, cx1);
            if (interior) return;
            var tg = new GameObject("Tufts"); tg.transform.SetParent(A.root, false); tg.transform.position = new Vector3(p.x + 0.5f, sy - 1 * K.PX, 0);
            var tsr = Res.SR(tg); tsr.sprite = TuftSprite(Mathf.RoundToInt(w * 16) + 4, Mathf.FloorToInt(p.x * 16)); tsr.sortingOrder = 3; A.level.AddCull(tg, cx0, cx1);
        }
        static readonly Dictionary<string, string[]> Tuft = new Dictionary<string, string[]> {
            { "village_pagi", new[] { "#2f7a22", "#49a82e", "#7fd04a" } }, { "village_sore", new[] { "#2f6a22", "#48902c", "#78b844" } },
            { "village_malam", new[] { "#1c3a26", "#2a5236", "#3e6e48" } }, { "village_siang", new[] { "#2f7a22", "#49a82e", "#7fd04a" } },
            { "whispering_forest", new[] { "#1e3a3a", "#2c5a52", "#4a8a70" } }, { "ashen_mountain", new[] { "#3a2a24", "#5a4030", "#7a5a40" } },
            { "forgotten_ruins", new[] { "#264a3a", "#3a6a4a", "#5a8a5a" } }, { "hollow_citadel", new[] { "#2a1e3a", "#3e2e56", "#5a4478" } } };
        Sprite TuftSprite(int wpx, float seedF)
        {
            int seed = Mathf.Abs(Mathf.FloorToInt(seedF));
            string key = state == "menu" ? "village_pagi" : stage != null ? stage.tiles : "village_pagi";
            string[] C; if (!Tuft.TryGetValue(key, out C)) C = Tuft["village_pagi"];
            var t = new Texture2D(wpx, 8) { filterMode = FilterMode.Point }; var clear = new Color[wpx * 8]; t.SetPixels(clear);
            for (int i = 0; i < wpx; i += 3)
            {
                int h = 2 + ((i * 7 + seed) % 5); var c = U.Hex(C[(i + seed) % 3]);
                for (int yy = 0; yy <= h && yy < 8; yy++) for (int xx = 0; xx < 2 && i + xx < wpx; xx++) t.SetPixel(i + xx, yy, c);
            }
            t.Apply(); return Sprite.Create(t, new Rect(0, 0, wpx, 8), new Vector2(0.5f, 0f), 16f);
        }
        // mengaktifkan satu area
        void Enter(Area A)
        {
            cur = A; level = A.level; actors = A.actors; npcs = A.npcs; triggers = A.triggers; camLock = A.camLock; area = A.root;
            Phys.Movers = A.movers; A.root.gameObject.SetActive(true);
            foreach (var p in projs) p.Kill(); projs.Clear();
            parallax.SetVisible(A.R == null);
            if (A.level.interior != null) A.level.SetNight(night);
        }
        string savedObjective;
        void Retry() { LoadStage(stage, true); }
        ScriptRunner Run(IEnumerator e) { var r = new ScriptRunner(e); scripts.Add(r); return r; }

        // ======================================================= API SKRIP (dipakai LotbStory.cs)
        public IEnumerator Say(params (string, string)[] lines) { ui.ShowDialog(lines); while (!ui.dialogFinished) yield return null; }
        public IEnumerator Narrate(params string[] lines) { ui.ShowNarr(lines); while (ui.NarrActive) yield return null; }
        public IEnumerator Wait(float s) { float t = 0; while ((t += K.STEP) < s) yield return null; }
        public IEnumerator Until(Func<bool> fn) { while (!fn()) yield return null; }
        // ---- tutorial bertahap: tutLock = kemampuan yang sudah diajarkan (null = semua terbuka)
        [NonSerialized] public HashSet<string> tutLock; float deniedT;
        public bool Can(string a) => tutLock == null || tutLock.Contains(a);
        public void Allow(params string[] a) { if (tutLock != null) foreach (var k in a) tutLock.Add(k); }
        public void Denied(string what)
        {
            if (deniedT > time) return; deniedT = time + 1.6f; AudioHub.I.Play("clink");
            ui.popups.Add(new GameUI.Popup { text = what + " belum bisa dipakai. Ikuti latihan Pak Bram dulu!" });
        }
        // kartu latihan: nomor tahap, judul, tombol (keycap) dan petunjuk singkat
        public void Tut(int step, int total, string title, string[] keys, string hint) { ui.objective = ""; ui.tut = new GameUI.TutCard { step = step, total = total, title = title, keys = keys, hint = hint, t0 = time, done = -1 }; }
        public IEnumerator TutDone() { if (ui.tut == null) yield break; ui.tut.done = time; AudioHub.I.Play("ok"); yield return Wait(0.9f); ui.tut = null; }
        public IEnumerator FadeOut(float s = 0.8f) { ui.fadeTarget = 1; ui.fadeSpeed = 1 / s; while (ui.fade < 1) yield return null; }
        public IEnumerator FadeIn(float s = 0.8f) { ui.fadeTarget = 0; ui.fadeSpeed = 1 / s; while (ui.fade > 0) yield return null; }
        public IEnumerator WalkTo(float x) { player.autoX = x; while (player.autoX.HasValue) yield return null; }
        public IEnumerator StageCard() { if (retrying) yield break; ui.Card(stage.title, stage.subtitle); while (ui.CardActive) yield return null; }
        public void Objective(string t) { ui.objective = t; savedObjective = t; ui.objT = 0; }
        public void AddTrigger(int x, Func<GameManager, IEnumerator> fn) { var A = room == null ? cur : outside; A.triggers.Add((new Builder.Trig { x = x, fn = fn }, false)); }
        public void SetNight(bool v) { night = v; if (level != null && level.interior != null) level.SetNight(v); }
        public Builder.DoorDef DoorOf(string roomId)
        {
            var list = outside != null ? outside.doors : cur.doors;
            foreach (var d in list) if (d.room == roomId) return d;
            return new Builder.DoorDef();
        }
        // ---- ruangan dalam rumah
        public Area RoomState(string id)
        {
            if (roomCache.TryGetValue(id, out var A)) return A;
            var R = stage.rooms[id];
            A = BuildArea(id, R.build(), stage.tiles, R.kind, R); A.root.gameObject.SetActive(false);
            roomCache[id] = A; return A;
        }
        public Npc RoomNpc(string id, string npcId) { foreach (var n in RoomState(id).npcs) if (n.id == npcId) return n; return null; }
        public void SwapToRoom(string id, int? xTile = null)
        {
            var A = RoomState(id);
            if (room == null) outside = cur; cur.camLock = camLock; cur.root.gameObject.SetActive(false);
            room = id; Enter(A);
            var P = player; P.x = (xTile ?? A.R.entry) + 0.5f; P.y = A.level.SurfaceY(Mathf.FloorToInt(P.x)); P.vx = P.vy = 0;
            if (companion != null) companion.go.SetActive(false);
            CamSnap();
        }
        public void SwapToOutside(int xTile)
        {
            if (outside == null) return;
            cur.root.gameObject.SetActive(false); room = null; var O = outside; outside = null; Enter(O);
            var P = player; P.x = xTile + 0.5f; P.y = level.SurfaceY(xTile); P.vx = P.vy = 0;
            if (companion != null) { companion.go.SetActive(true); companion.x = P.x - 20 * K.PX; companion.y = P.y; }
            CamSnap();
        }
        IEnumerator UseDoor(Builder.DoorDef d)
        {
            var P = player; P.frozen = true; P.vx = 0;
            if (d.locked != null) { yield return Say(("aren", d.locked)); P.frozen = false; yield break; }
            AudioHub.I.Play("lever"); yield return FadeOut(0.35f);
            if (d.exit) SwapToOutside(DoorOf(room).x); else SwapToRoom(d.room);
            if (room != null) ui.popups.Add(new GameUI.Popup { text = level.roomTitle });
            yield return FadeIn(0.35f); P.frozen = false;
        }
        // ---- tas, senjata, skill
        // barang sejenis ditumpuk dalam 1 slot (ramuan x2), kecuali senjata: tiap senjata 1 slot
        public struct Stack { public string id; public int n, idx; }
        public List<Stack> BagStacks()
        {
            var o = new List<Stack>(); var at = new Dictionary<string, int>();
            for (int i = 0; i < bag.Count; i++)
            {
                var id = bag[i]; bool wpn = Story.Items[id].isWeapon;
                if (!wpn && at.TryGetValue(id, out var k)) { var s = o[k]; s.n++; o[k] = s; continue; }
                if (!wpn) at[id] = o.Count; o.Add(new Stack { id = id, n = 1, idx = i });
            }
            return o;
        }
        public bool BagFull(string id)
        {
            var st = BagStacks(); if (st.Count < Story.BagSize) return false;
            if (id == null || Story.Items[id].isWeapon) return true;
            foreach (var s in st) if (s.id == id) return false; return true;
        }
        public bool AddToBag(string id)
        {
            if (BagFull(id)) { if (msgT <= 0) { ui.popups.Add(new GameUI.Popup { text = "Tas penuh! (buka dengan I)" }); msgT = 2; } return false; }
            bag.Add(id); ui.popups.Add(new GameUI.Popup { id = id }); AudioHub.I.Play("item"); return true;
        }
        public void UseBagItem(int i)
        {
            if (i < 0 || i >= bag.Count) return; var id = bag[i]; var it = Story.Items[id];
            if (it.isWeapon) { bag[i] = weapon; weapon = id; player.weapon = id; AudioHub.I.Play("item"); ui.popups.Add(new GameUI.Popup { text = "Senjata: " + it.name }); return; }
            if (!it.Consumable) return;
            var P = player; if (P.hp >= P.maxHp) { AudioHub.I.Play("clink"); return; }
            P.hp = Mathf.Min(P.maxHp, P.hp + it.heal); bag.RemoveAt(i); AudioHub.I.Play("ok"); FX.Add("potion", P.x, P.y, 0.6f, false, 0, P, floor: true); FX.Add("heal", P.x, P.y + 30 * K.PX, 0.5f, false, 0, P); Particles.Burst(P.x, P.y + 1.2f, 12, U.Hex("#ff8090"), 60, 0.6f, -60);
        }
        public void QuickPotion() { if (!Can("bag")) { Denied("Ramuan"); return; } int i = bag.IndexOf("potion"); if (i < 0) { AudioHub.I.Play("clink"); return; } UseBagItem(i); }
        public void DropItem(string id, float x, float y) { actors.Add(new Pickup("item", x, y, 200 * K.PX, id)); }
        public void UnlockSkill(int lv)
        {
            if (skillLv >= lv) return; skillLv = lv; var S = Story.Skills[Mathf.Clamp(lv - 1, 0, 4)]; skillSel = lv - 1;
            ui.banner = "SKILL BARU: " + S.name.ToUpper(); ui.bannerSub = S.desc + "  (Tombol " + S.key + ")"; ui.bannerT = 0; AudioHub.I.Play("clear");
        }
        // balok "?" dipukul dari bawah: hadiah langsung didapat, dengan animasi melompat dari balok
        public void HitBlock(int tx, int tyU)
        {
            var L = level; int row = L.rows - 1 - tyU; L.B.bonus.TryGetValue(tx * 100 + row, out var what); if (what == null) what = "coin";
            L.SetTile(tx, tyU, 'U'); AudioHub.I.Play("thud");
            float x = tx + 0.5f, y = tyU + 1;
            var go = new GameObject("BlockPop"); go.transform.SetParent(area, false); var sr = Res.SR(go); sr.sortingOrder = 25;
            if (what == "coin") { sr.sprite = Pickup.Coin0(); coins += 3; AudioHub.I.Play("coin"); ui.popups.Add(new GameUI.Popup { text = "+3 koin" }); }
            else if (what == "heart") { sr.sprite = UIArt.Heart(true); player.hp = Mathf.Min(player.maxHp, player.hp + 1); AudioHub.I.Play("ok"); }
            else { sr.sprite = UIArt.ItemSprite(what); if (!AddToBag(what)) DropItem(what, x, y + 0.5f); }
            blockPops.Add(new BlockPop { sr = sr, x = x, y = y });
            Particles.Burst(x, y, 8, U.Hex("#ffd870"), 60, 0.4f);
            foreach (var a in actors) if (a is Enemy e && e.state != "die" && Mathf.Abs(e.x - x) < 14 * K.PX && Mathf.Abs(e.y - y) < 4 * K.PX) e.Hurt(9, 1, this);
        }
        public Npc NpcById(string id) { foreach (var n in npcs) if (n.id == id) return n; return null; }
        public bool Has<T>() where T : Actor { foreach (var a in actors) if (a is T && !a.remove) return true; return false; }
        public void Sfx(string n) => AudioHub.I.Play(n);
        public void Shake(float t, float m) { shakeT = t; shakeM = m; }
        public void SetBg(string k) { bgKey = k; parallax.Set(k); }
        public void GiveItem(string id) { items.Add(id); ui.popups.Add(new GameUI.Popup { id = id }); AudioHub.I.Play("item"); }
        // posisi tile asli -> posisi setelah area stage diperluas (Builder.Stretch / Widen)
        List<(int at, int n)> stretches = new List<(int, int)>();
        public int Tx(int x) { int o = x; foreach (var s in stretches) if (x >= s.at) o += s.n; return o; }
        public float Tx(float x) => Tx(Mathf.FloorToInt(x)) + (x - Mathf.FloorToInt(x));
        public void Checkpoint(int x) { if (cp.HasValue && cp.Value >= x) return; cp = x; ui.popups.Add(new GameUI.Popup { text = "Checkpoint!" }); AudioHub.I.Play("ok"); }
        public void JoinCompanion(string id, float x) { compOn = true; if (companion == null) companion = new Companion(x, player.y); var n = NpcById(id); if (n != null) n.visible = false; }
        public void LockCamera(float a, float b) { camLock = new Vector2(a, b); }
        public void CamSnap()
        {
            if (level == null || player == null) return;
            if (camLock.HasValue && camLock.Value.y - camLock.Value.x <= viewW) camX = (camLock.Value.x + camLock.Value.y) / 2 - viewW / 2;
            else if (level.W <= viewW) camX = (level.W - viewW) / 2;
            else camX = Mathf.Clamp(player.x - viewW / 2, 0, level.W - viewW);
        }
        public void ShowCredits() { postGame = false; WriteSave(0, true); ClearWorld(); scripts.Clear(); ui.Reset(); state = "credits"; creditT = 0; parallax.Set("village_pagi"); AudioHub.I.Music("ending"); }

        public IEnumerator BossFight(string type, int xTile)
        {
            var b = new Boss(type, xTile, level.SurfaceY(xTile)); boss = b;
            AudioHub.I.Music(b.d.music); Particles.Burst(xTile, b.y + 30 * K.PX, 30, U.Hex("#c080ff"), 140, 0.8f);
            while (!b.dead) yield return null;
            Particles.Burst(b.x, b.y + 30 * K.PX, 40, U.Hex("#fff8c0"), 160, 1f);
            lastBossX = new Vector2(b.x, b.y); b.Kill(); boss = null; AudioHub.I.Music(stage.music); AudioHub.I.Play("clear");
            BossReward(type, b.x, b.y);
        }
        void BossReward(string type, float x, float y)
        {
            if (Story.BossDrops.TryGetValue(type, out var drop) && !AddToBag(drop)) DropItem(drop, x, y + 1);
            if (Story.BossSkill.TryGetValue(type, out var lv)) UnlockSkill(lv);
        }
        // boss menjatuhkan bahan cerita; stage baru lanjut setelah Aren mengambilnya
        public IEnumerator BossFight(string type, int xTile, string keyItem)
        {
            yield return BossFight(type, xTile);
            var bx = lastBossX; actors.Add(new Pickup("key", bx.x, bx.y + 1.5f, 220 * K.PX, keyItem));
            Objective("Ambil " + (Story.Items.ContainsKey(keyItem) ? Story.Items[keyItem].name : keyItem) + "!");
            while (!items.Contains(keyItem)) yield return null;
            Objective("");
        }
        Vector2 lastBossX;
        // ---- last boss berubah wujud: panel komik dramatis lalu muncul fase 2
        int leechN;
        public IEnumerator BossPhase2(Boss b)
        {
            var P = player; P.frozen = true; P.vx = 0; Shake(1.2f, 6); AudioHub.I.Play("rumble");
            FX.Add("void", b.x, b.y + 30 * K.PX, 1.6f); FX.Add("darkmist", b.x, b.y + 20 * K.PX, 1.4f);
            yield return Wait(1f);
            foreach (var a in actors) if (a is Enemy e && e.state != "die") e.Hurt(99, 1, this);
            foreach (var pr in projs) pr.remove = true;
            yield return Comic("THE HOLLOW HEART BANGKIT", new[] {
                new ComicPanel { bg = "hollow_citadel", tint = new Color(60 / 255f, 0, 24 / 255f, 0.55f), chars = new[] { new ComicChar { anim = "boss_reaper", an = "hurt", x = 0.62f, s = 2.2f, flip = true }, new ComicChar { anim = "hero", an = "idle", x = 0.25f, s = 1.1f } }, say = "Hehehe... kau pikir ini akhirnya?", sayX = 0.62f, text = "Sang Penuai jatuh berlutut. Tapi tawanya menggema di seluruh ruangan." },
                new ComicPanel { bg = "hollow_citadel", tint = new Color(70 / 255f, 10 / 255f, 120 / 255f, 0.6f), fx = "void", fxs = 1.8f, chars = new[] { new ComicChar { anim = "boss_reaper", an = "die", x = 0.5f, s = 2.2f, flip = true } }, text = "Jubahnya hancur menjadi abu. Seluruh sisa Dark Bloom tersedot masuk ke dalam tubuhnya." },
                new ComicPanel { bg = "hollow_citadel", tint = new Color(16 / 255f, 0, 40 / 255f, 0.7f), fx = "enrage", fxs = 1.6f, chars = new[] { new ComicChar { anim = "boss_nightborne", an = "idle", x = 0.5f, s = 2.6f, flip = true } }, say = "AKU ADALAH KEGELAPAN ITU SENDIRI!", sayX = 0.5f, text = "Wujud sejatinya terbangun: NIGHTBORNE, ksatria malam dengan pedang kehampaan." },
            });
            float bx = b.x, byy = b.y; b.Kill();
            var nb = new Boss(b.d.next, bx, byy) { face = b.face }; boss = nb;
            yield return FadeIn(0.4f);
            Shake(0.8f, 5); AudioHub.I.Play("boom"); FX.Add("roar", nb.x, nb.y + 30 * K.PX, 1.4f); FX.Add("shburst", nb.x, nb.y + 30 * K.PX, 1.2f);
            ui.banner = "FASE 2"; ui.bannerT = 0; ui.bannerSub = nb.d.name;
            P.frozen = false;
        }
        public IEnumerator Defend(DefenseCfg cfg)
        {
            defense = new Defense(this, cfg); LockCamera(defense.x0, defense.x1);
            if (cfg.boss != null) { boss = new Boss(cfg.boss, cfg.bossX, level.SurfaceY(cfg.bossX)); AudioHub.I.Music(boss.d.music); }
            if (cfg.tutorial) Objective("MODE BERTAHAN: tekan 1/2/3 (atau klik tombol) untuk memanggil pasukan, 4 untuk menaikkan energi. Lindungi barikade!");
            else Objective(cfg.boss != null ? "Lindungi mekanisme pemurnian & serang The Hollow Heart!" : "Pertahankan desa! Panggil pasukan dengan 1/2/3");
            while (!defense.done) yield return null;
            Objective(""); defense.Clear(); defense = null; camLock = null;
            if (boss != null) { boss.Kill(); boss = null; }
            AudioHub.I.Music(stage.music); AudioHub.I.Play("clear");
            ui.popups.Add(new GameUI.Popup { text = "BERTAHAN BERHASIL!" });
            yield return Wait(1f);
        }
        public IEnumerator CompleteStage()
        {
            player.frozen = true; Objective(""); ui.banner = "STAGE CLEAR!"; ui.bannerT = 0; AudioHub.I.Play("clear");
            yield return Wait(2.2f);
            // panel cerita bergambar sebelum stage berikutnya
            if (stage.outro != null) { yield return FadeOut(0.5f); ui.banner = null; yield return Comic(stage.title + " SELESAI", stage.outro); }
            yield return FadeOut(0.8f);
            int next = stageIdx + 1;
            if (postGame) { WriteSave(0, true); LoadStage(Story.Hub, false); while (true) yield return null; }  // sudah tamat: kembali ke desa
            if (stageIdx >= 0 && next < Story.Stages.Count)
            {
                WriteSave(next);
                // pilihan: lanjut, atau pulang dulu ke desa untuk belanja & menempa senjata (prolog & stage 4 sudah di desa)
                choiceResult = 0;
                if (stageIdx != 0 && stageIdx != 4)
                {
                    var N = Story.Stages[next];
                    yield return Choose("Ke mana selanjutnya?", new[] { ("Lanjutkan petualangan", N.title + " · " + N.subtitle, "compass"), ("Kembali ke Desa Luma", "Belanja, tempa senjata, pulihkan tenaga", "iron") });
                }
                if (choiceResult == 1) { hubNext = next; LoadStage(Story.Hub, false); } else LoadStage(Story.Stages[next], false);
            }
            while (true) yield return null;
        }
        // ---- arena: kunci kamera, monster datang dari kiri & kanan, lanjut setelah semua dikalahkan
        public IEnumerator Arena(int x0, int x1, Wave[] waves)
        {
            LockCamera(x0, x1 + 1); var sp = new List<(float t, string type)>();
            foreach (var w in waves) for (int i = 0; i < w.n; i++) sp.Add((w.at + i * w.gap, w.type));
            sp.Sort((a, b) => a.t.CompareTo(b.t));
            int idx = 0; float t = 0; var mine = new List<Enemy>(); AudioHub.I.Play("rumble");
            while (true)
            {
                t += K.STEP;
                while (idx < sp.Count && sp[idx].t <= t)
                {
                    bool left = idx % 2 == 0; var s = sp[idx++]; bool fl = Story.Enemies[s.type].ai == "flyer";
                    float x = left ? x0 + 1.5f : x1 - 0.5f, sy = level.SurfaceY(Mathf.FloorToInt(x));
                    var e = new Enemy(s.type, x, fl ? sy + (50 + UnityEngine.Random.value * 30) * K.PX : sy) { face = left ? 1 : -1, hunt = true };
                    actors.Add(e); mine.Add(e); Particles.Burst(x, sy + 1, 10, U.Hex("#c060ff"), 60, 0.4f);
                }
                int alive = 0; foreach (var e in mine) if (e.state != "die" && !e.remove) alive++;
                Objective("Kalahkan semua monster! (tersisa " + (alive + sp.Count - idx) + ")");
                if (idx >= sp.Count && alive == 0) break;
                yield return null;
            }
            camLock = null; Objective(""); AudioHub.I.Play("clear"); ui.popups.Add(new GameUI.Popup { text = "AREA AMAN!" });
            yield return Wait(0.8f);
        }
        // ---- menu pilihan layar penuh
        [NonSerialized] public int choiceResult; (string, string, string)[] choiceOpts; string choiceTitle; int choiceSel; float choiceT;
        readonly List<(Rect r, int i)> choiceRects = new List<(Rect, int)>();
        public IEnumerator Choose(string title, (string, string, string)[] opts)
        {
            choiceTitle = title; choiceOpts = opts; choiceSel = 0; choiceT = 0; state = "choice"; AudioHub.I.Play("select");
            while (state == "choice") yield return null;
            choiceResult = choiceSel;
        }
        void UpdateChoice(float dt)
        {
            int n = choiceOpts.Length; choiceT += dt;
            if (InputHub.Hit(Act.Down) || InputHub.Hit(Act.Right)) { choiceSel = (choiceSel + 1) % n; AudioHub.I.Play("select"); }
            if (InputHub.Hit(Act.Up) || InputHub.Hit(Act.Left)) { choiceSel = (choiceSel + n - 1) % n; AudioHub.I.Play("select"); }
            bool ok = (InputHub.Hit(Act.Ok) || InputHub.Hit(Act.Jump) || InputHub.Hit(Act.Attack)) && choiceT > 0.3f;
            if (InputHub.Clicked) { InputHub.Clicked = false; foreach (var r in choiceRects) if (Gfx.Inside(r.r, mouseUI)) { if (choiceSel == r.i) ok = true; else { choiceSel = r.i; AudioHub.I.Play("select"); } break; } }
            if (ok) { AudioHub.I.Play("ok"); state = "play"; }
        }
        void DrawChoice()
        {
            float VW = Gfx.VW, VH = Gfx.VH; choiceRects.Clear();
            Gfx.Fill(0, 0, VW, VH, new Color(14 / 255f, 10 / 255f, 24 / 255f, 0.92f));
            bool many = choiceOpts.Length > 3;  // banyak pilihan (jelajah ulang): baris ringkas
            Gfx.Text(choiceTitle, VW / 2, many ? 30 : 52, 12, Gfx.Gold, 0);
            float w = 300, h = many ? 22 : 40;
            for (int i = 0; i < choiceOpts.Length; i++)
            {
                var o = choiceOpts[i]; bool sel = i == choiceSel; float x = VW / 2 - w / 2, y = (many ? 52 : 88) + i * (h + (many ? 4 : 12)), b = sel ? Mathf.Sin(time * 6) * 1.5f : 0;
                Gfx.Panel(x, y, w, h, sel ? new Color(232 / 255f, 216 / 255f, 168 / 255f, 0.2f) : new Color(10 / 255f, 10 / 255f, 20 / 255f, 0.75f), sel ? Gfx.Gold : U.Hex("#6a6050"));
                if (sel) Gfx.Text("▶", x - 12 + b, y + h / 2 - 4, 8, Gfx.Gold);
                if (many)
                {
                    Gfx.ItemIcon(o.Item3, x + 13, y + 11, 1f); Gfx.Text(o.Item1, x + 28, y + 7, 8, sel ? Color.white : U.Hex("#d8d0c0"));
                    Gfx.Text(o.Item2, x + w - 8, y + 8, 6, U.Hex("#c8c0a0"), 1, true, false);
                }
                else
                {
                    Gfx.Fill(x + 8, y + 6, 28, 28, new Color(0, 0, 0, 0.35f)); Gfx.ItemIcon(o.Item3, x + 22, y + 20, 1.6f);
                    Gfx.Text(o.Item1, x + 46, y + 9, 9, sel ? Color.white : U.Hex("#d8d0c0"));
                    Gfx.Text(o.Item2, x + 46, y + 23, 6, U.Hex("#c8c0a0"), -1, true, false);
                }
                choiceRects.Add((new Rect(x, y, w, h), i));
            }
            Gfx.Text("↑ ↓ pilih  ·  Z / klik konfirmasi", VW / 2, VH - 26, 6, U.Hex("#a8a090"), 0, true, false);
        }
        // ---- komik: halaman berisi panel bergambar (latar + tokoh + keterangan), muncul satu per satu
        ComicPanel[] comicPanels; string comicTitle; int comicI; float comicT, comicShown;
        public IEnumerator Comic(string title, ComicPanel[] panels)
        {
            comicTitle = title; comicPanels = panels; comicI = 0; comicT = 0; comicShown = 0; ui.fadeTarget = 0; ui.fade = 0; AudioHub.I.Play("select");
            while (comicI < panels.Length)
            {
                comicT += K.STEP; comicShown += K.STEP;
                if (GameUI.AdvancePressed() && comicShown > 0.35f) { comicI++; comicShown = 0; AudioHub.I.Play(comicI < panels.Length ? "select" : "ok"); }
                yield return null;
            }
            yield return FadeOut(0.5f); comicPanels = null;
        }
        void DrawComic()
        {
            float VW = Gfx.VW, VH = Gfx.VH; int n = comicPanels.Length;
            Gfx.Fill(0, 0, VW, VH, U.Hex("#14101e"));
            Gfx.Text("— " + comicTitle + " —", VW / 2, 6, 8, Gfx.Gold, 0);
            float gap = 10, pw = Mathf.Floor((VW - 24 - gap * (n - 1)) / n), ph = VH - 46;
            for (int k = 0; k < n && k <= comicI; k++)
            {
                float age = k == comicI ? comicShown : 9, a = Mathf.Min(1, age / 0.35f), x = 12 + k * (pw + gap), y = 20 + (1 - a) * 12;
                var old = GUI.color; GUI.color = new Color(1, 1, 1, a); DrawPanel(comicPanels[k], x, Mathf.Round(y), pw, ph, comicT); GUI.color = old;
            }
            bool blink = Mathf.FloorToInt(comicT * 2.5f) % 2 == 0;
            Gfx.Text(comicI < n - 1 ? "Z / klik: panel berikutnya ▶" : "Z / klik: lanjutkan ▶", VW - 12, VH - 14, 6, blink ? Gfx.Gold : U.Hex("#a89870"), 1, true, false);
            for (int k = 0; k < n; k++) Gfx.Fill(12 + k * 8, VH - 12, 5, 5, k <= comicI ? Gfx.Gold : U.Hex("#4a4460"));
        }
        void DrawPanel(ComicPanel P, float x, float y, float w, float h, float t)
        {
            var lines = Gfx.Wrap(P.text, w - 12, 6); float ch = lines.Count * 8 + 6;
            Gfx.Fill(x - 3, y - 3, w + 6, h + 6, Color.black); Gfx.Fill(x - 1, y - 1, w + 2, h + 2, U.Hex("#f4ead0"));
            GUI.BeginGroup(Gfx.R(x, y, w, h));
            var B = Res.Bg(P.bg); float bh = h * 1.12f, bw = 1620f * bh / 270f, pan = (t * 4) % 40;
            if (B != null) for (int i = 0; i < 3 && i < B.layers.Length; i++)
            {
                var sp = Res.BgLayer(B.layers[i]); if (sp == null) continue;
                float off = P.pan * (bw - w) + pan * (i + 1) * 0.3f; Gfx.Tex(sp.texture, -off, -h * 0.08f, bw, bh);
            }
            if (P.tint.a > 0) Gfx.Fill(0, 0, w, h, P.tint);
            float gy = h - ch - 14; Gfx.Fill(0, gy, w, h - gy, new Color(0, 0, 0, 0.35f));
            var pfx = Res.FxClip(P.fx); if (pfx != null) { Gfx.DrawSprite(pfx.At(t), w / 2, gy - 34, P.fxs); if (Mathf.FloorToInt(t * 8) % 7 == 0) Gfx.Fill(0, 0, w, h, new Color(1, 1, 1, 0.08f)); }
            foreach (var c in P.chars)
            {
                float cx = c.x * w, cy = gy + 6;
                Gfx.Fill(cx - 12, cy - 2, 24, 3, new Color(0, 0, 0, 0.35f));
                if (c.img != null) { var sp = Res.Image(c.img); if (sp != null) Gfx.DrawSprite(sp, cx, cy + 4, 0.9f * 0.5f); continue; }
                Gfx.Anim(c.anim, c.an, t, cx, cy, c.flip, c.s);
            }
            if (P.item != null)
            {
                float ix = P.itemX * w, iy = h * 0.38f + Mathf.Sin(t * 3) * 3;
                Gfx.Fill(ix - 12, iy - 12, 24, 24, new Color(1, 0.94f, 0.67f, 0.25f + Mathf.Sin(t * 5) * 0.08f));
                for (int r = 0; r < 8; r++) { float an = r / 8f * 6.283f + t; Gfx.Fill(ix + Mathf.Cos(an) * 19 - 1, iy + Mathf.Sin(an) * 19 - 1, 2, 2, new Color(1, 0.97f, 0.78f, 0.5f)); }
                Gfx.ItemIcon(P.item, ix, iy, 2);
            }
            if (P.say != null)
            {
                var sl = Gfx.Wrap(P.say, w * 0.6f, 7); float sw = 0; foreach (var l in sl) sw = Mathf.Max(sw, Gfx.Measure(l, 7)); sw += 10; float sh = sl.Count * 9 + 6;
                float bx = Mathf.Clamp(P.sayX * w - sw / 2, 4, w - sw - 4), by = 30;
                Gfx.Fill(bx - 1, by - 1, sw + 2, sh + 2, Color.black); Gfx.Fill(bx, by, sw, sh, Color.white);
                float tx = P.sayX * w; for (int k = 0; k < 7; k++) Gfx.Fill(tx - 4 + k * 0.6f, by + sh + k, 8 - k * 1.2f, 1, Color.white);
                for (int k = 0; k < sl.Count; k++) Gfx.Text(sl[k], bx + 5, by + 4 + k * 9, 7, U.Hex("#1a1420"), -1, false);
            }
            GUI.EndGroup();
            float cy2 = y + h - ch - 3;
            Gfx.Fill(x + 3, cy2 - 1, w - 6, ch + 2, Color.black); Gfx.Fill(x + 4, cy2, w - 8, ch, U.Hex("#f8e8b0"));
            for (int k = 0; k < lines.Count; k++) Gfx.Text(lines[k], x + 8, cy2 + 3 + k * 8, 6, U.Hex("#2a1e10"), -1, false, false);
        }
        // ---- serangan lantai boss: lantai arena berbahaya, pijakan muncul -> pemain harus parkour
        public class Hazard { public float x0, x1, t, warn = 1.1f, dur = 3.2f, sp; public int dmg = 1, row; public bool cracked; public Color color; public string name, style = "earth"; public Transform root; public List<SpriteRenderer> bars = new List<SpriteRenderer>(); public SpriteRenderer glow; }
        [NonSerialized] public Hazard hazard;
        public void FloorHazard(string name, Color color, float dur, int plats, float[] rows, bool moving = false, bool jitter = false, string style = "earth")
        {
            if (hazard != null && hazard.root != null) Destroy(hazard.root.gameObject);
            var lk = camLock ?? new Vector2(camX, camX + viewW); float x0 = lk.x + 0.5f, x1 = lk.y - 0.5f;
            var H = hazard = new Hazard { x0 = x0, x1 = x1, dur = dur, color = color, name = name, style = style };
            float span = x1 - x0, wT = 3;
            for (int i = 0; i < plats; i++)
            {
                float px = x0 + span * (i + 1) / (plats + 1) - wT / 2 + (jitter ? (UnityEngine.Random.value - 0.5f) * 2.5f : 0);
                float py = level.rows - rows[i % rows.Length];
                cur.movers.Add(new RisePlat(level, cur.root, px, py, 3, H.warn + H.dur + 0.3f, moving ? (18 + i * 6) * K.PX : 0, 2.4f + i * 0.5f));
            }
            H.root = new GameObject("Hazard").transform; H.root.SetParent(cur.root, false);
            float fy = level.rows - 13;
            H.glow = Level.Quad(H.root, new Vector2((x0 + x1) / 2, fy + 0.15f), new Vector2(x1 - x0, 0.3f), new Color(color.r, color.g, color.b, 0.3f), 8);
            // duri kanvas lama dihapus: lantai berbahaya tampil lewat efek sprite (PVFX)
            AudioHub.I.Play("rumble"); Shake(0.4f, 2);
            if (!flags.Contains("hz_" + name)) { flags.Add("hz_" + name); ui.popups.Add(new GameUI.Popup { text = "LOMPAT KE PIJAKAN!" }); }
        }
        void UpdateHazard(float dt)
        {
            var H = hazard; if (H == null) return; H.t += dt;
            if (H.t > H.warn + H.dur) { if (H.root != null) Destroy(H.root.gameObject); hazard = null; return; }
            float fy = level.rows - 13;
            const float P = K.PX; bool mist = H.style == "mist";
            if (H.t < H.warn)
            {
                float a = 0.10f + 0.12f * Mathf.Abs(Mathf.Sin(H.t * 12)); H.glow.color = new Color(H.color.r, H.color.g, H.color.b, a);
                if (!H.cracked) { H.cracked = true; for (float x = H.x0 + 10 * P; x < H.x1 - 40 * P; x += 70 * P) { if (mist) FX.Add("void", x + 30 * P, fy + 4 * P, 0.35f); else FX.Add("fissure", x, fy, 0.6f, false, 0, null, 0, H.warn, floor: true); } }
            }
            else
            {
                float k = Mathf.Min(1, (H.t - H.warn) / 0.25f) * Mathf.Min(1, (H.warn + H.dur - H.t) / 0.3f);
                H.glow.color = new Color(H.color.r, H.color.g, H.color.b, 0.18f * k);
                H.glow.transform.localScale = new Vector3(H.x1 - H.x0, (8 * k + 2) * P, 1); H.glow.transform.localPosition = new Vector3((H.x0 + H.x1) / 2, fy + (8 * k + 2) * P / 2, 0);
                H.sp -= dt;
                if (H.sp <= 0 && H.warn + H.dur - H.t > 0.5f)
                {
                    H.sp = mist ? 0.9f : 0.55f; H.row++; float off = H.row % 2 == 1 ? 0 : 22 * P;
                    if (mist)
                    {
                        if (H.row == 1) for (float x = H.x0 - 10 * P; x < H.x1; x += 70 * P) FX.Add("darkmist", x, fy - P, 0.7f, false, 0, null, 0, H.warn + H.dur - H.t - 0.2f, 1, 0.9f, floor: true);
                        for (float x = H.x0 + 20 * P + off; x < H.x1; x += 60 * P) FX.Add("shspikes", x, fy, 0.42f, UnityEngine.Random.value < 0.5f, floor: true);
                    }
                    else for (float x = H.x0 + 14 * P + off; x < H.x1; x += 44 * P) FX.Add("earth", x, fy, 0.42f, UnityEngine.Random.value < 0.5f, floor: true);
                }
                if (player != null && !player.dead && player.x > H.x0 && player.x < H.x1 && player.onMover == null && player.y <= fy + 3 * K.PX && player.y >= fy - 4 * K.PX)
                { HurtPlayer(H.dmg, 0, false); if (player.invT > 1.1f) player.vy = 260 * K.PX; }
                if (companion != null && !companion.down && companion.x > H.x0 && companion.x < H.x1 && companion.y <= fy + 3 * K.PX && companion.y >= fy - 4 * K.PX) companion.Hurt(H.dmg, 0, this);
                if (UnityEngine.Random.value < dt * 30) Particles.Burst(H.x0 + UnityEngine.Random.value * (H.x1 - H.x0), fy + K.PX, 1, H.color, 40, 0.5f, 60);
            }
        }
        // ---- letusan bertanda: tanda di lantai -> efek sprite meletus -> kena bila Aren berdiri di atasnya
        public class Erupt { public float x, fy = float.NaN, t, warn = 0.8f, fs = 0.5f, fs2 = 0.5f, w = 26, h = 34; public int dmg = 1; public string fx = "earth", fx2, sfx = "thud"; public bool fall, fell, boom, hit, hitN; public Color color = new Color(1, 0.47f, 0.24f); public SpriteRenderer mark; public HashSet<object> hs = new HashSet<object>(); }
        readonly List<Erupt> erupts = new List<Erupt>();
        public void AddErupt(Erupt e, float delay = 0) { e.t = -delay; erupts.Add(e); }
        void UpdateErupts(float dt)
        {
            const float P = K.PX; var Pl = player;
            for (int i = erupts.Count - 1; i >= 0; i--)
            {
                var e = erupts[i]; e.t += dt;
                if (float.IsNaN(e.fy)) e.fy = level.SurfaceY(Mathf.FloorToInt(e.x));
                if (e.mark == null && cur != null) e.mark = Level.Quad(cur.root, new Vector2(e.x, e.fy + P), new Vector2(e.w * P, 3 * P), new Color(e.color.r, e.color.g, e.color.b, 0), 8);
                if (e.mark != null)
                {
                    float k = Mathf.Clamp01(e.t / e.warn), p = 0.5f + 0.5f * Mathf.Abs(Mathf.Sin(e.t * 16));
                    e.mark.color = new Color(e.color.r, e.color.g, e.color.b, e.t < 0 || e.t >= e.warn ? 0 : 0.25f + 0.35f * k * p);
                    e.mark.transform.localScale = new Vector3(e.w * P * (0.6f + 0.4f * k), 3 * P, 1);
                }
                if (e.fall && !e.fell && e.t > e.warn - 0.35f) { e.fell = true; FX.Add("fireball", e.x, e.fy + 182 * P, 0.7f, false, Mathf.PI / 2, vy: -520 * P); }
                if (e.t >= e.warn && !e.boom)
                {
                    e.boom = true; FX.Add(e.fx, e.x, e.fy, e.fs, UnityEngine.Random.value < 0.5f, floor: true); if (e.fx2 != null) FX.Add(e.fx2, e.x, e.fy, e.fs2, floor: true);
                    Shake(0.15f, 2); if (e.sfx != null) AudioHub.I.Play(e.sfx);
                }
                bool live = e.boom && e.t < e.warn + 0.35f;
                if (live && !e.hit && Pl != null && !Pl.dead && Mathf.Abs(Pl.x - e.x) < (e.w / 2 + 5) * P && Pl.y < e.fy + e.h * P && Pl.y >= e.fy - 4 * P) { e.hit = true; HurtPlayer(e.dmg, U.Sign(Pl.x - e.x) != 0 ? U.Sign(Pl.x - e.x) : 1, false); }
                if (live && !e.hitN && companion != null && Mathf.Abs(companion.x - e.x) < (e.w / 2 + 5) * P && companion.y < e.fy + e.h * P && companion.y >= e.fy - 4 * P) { e.hitN = true; companion.Hurt(e.dmg, U.Sign(companion.x - e.x) != 0 ? U.Sign(companion.x - e.x) : 1, this); }
                if (live && defense != null) foreach (var a in defense.allies) if (!a.dead && !e.hs.Contains(a) && Mathf.Abs(a.x - e.x) < e.w / 2 * P) { e.hs.Add(a); a.Damage(e.dmg); }
                if (e.t > e.warn + 0.6f) { if (e.mark != null) Destroy(e.mark.gameObject); erupts.RemoveAt(i); }
            }
        }
        void ClearErupts() { foreach (var e in erupts) if (e.mark != null) Destroy(e.mark.gameObject); erupts.Clear(); }
        // ---- Tombak Petir: petir melompat ke 1 musuh lain di dekat sasaran
        public void ChainShock(Enemy src, int dmg)
        {
            Enemy best = null; float bd = 90 * K.PX;
            foreach (var a in actors) if (a != src && a is Enemy e && e.state != "die") { float d = Vector2.Distance(new Vector2(e.x, e.y), new Vector2(src.x, src.y)); if (d < bd) { bd = d; best = e; } }
            FX.Add("static", src.x, src.CY, 0.5f);
            if (best == null) { Particles.Burst(src.x, src.CY, 6, U.Hex("#fff6a0"), 90, 0.25f); return; }
            FX.Add("static", best.x, best.CY, 0.55f, false, 0, null, 0.05f); FX.Add("arcimp", best.x, best.CY, 0.45f, false, 0, null, 0.05f);
            for (int i = 0; i <= 6; i++) { float k = i / 6f; Particles.Burst(Mathf.Lerp(src.x, best.x, k), Mathf.Lerp(src.CY, best.CY, k) + (UnityEngine.Random.value - 0.5f) * 0.4f, 1, U.Hex("#fff6a0"), 10, 0.25f); }
            best.Hurt(Mathf.Max(1, dmg - 1), U.Sign(best.x - src.x), this);
        }
        public float SkillCd(int i) => Story.Skills[i].cd * (1 - 0.15f * perkCd);

        // ---- dipanggil entitas
        public void SpawnEnemy(string type, float x, float y) { var e = new Enemy(type, x, y) { homeY = y }; actors.Add(e); Particles.Burst(x, y, 10, U.Hex("#c060ff"), 60, 0.4f); FX.Add("summon", x, y, 0.6f, floor: true); }
        public void AddProj(Proj p) { projs.Add(p); }
        public void Shoot(float x, float y, float tx, float ty, string kind, bool fromAlly)
        {
            float spd = 140; Color c = Color.white;
            string fxn = null, imp = null; float fs = 0.45f;
            if (kind == "spore") { spd = 120; c = U.Hex("#d0ff80"); } else if (kind == "seed") { spd = 140; c = U.Hex("#ffe060"); } else if (kind == "arrow" || kind == "bolt") { spd = kind == "bolt" ? 260 : 280; c = U.Hex("#e8d8a8"); kind = "arrow"; }
            else if (kind == "magic") { spd = 240; c = U.Hex("#9fe0ff"); fxn = "arcbolt"; imp = "arcimp"; fs = 0.4f; }
            else if (kind == "fire") { spd = 150; c = U.Hex("#ff8040"); fxn = "fireball"; imp = "fireimp"; }
            else if (kind == "dark") { spd = 140; c = U.Hex("#c060ff"); fxn = "shadowbolt"; imp = "shadowimp"; }
            float dx = tx - x, dy = ty - y, len = Mathf.Max(0.001f, Mathf.Sqrt(dx * dx + dy * dy));
            projs.Add(new Proj(x, y, dx / len * spd * K.PX, dy / len * spd * K.PX, c, !fromAlly, kind == "arrow" ? 2 : 3, kind == "arrow") { life = 2.5f, fxn = fxn, imp = imp, fs = fs, rotFx = fxn != null });
            AudioHub.I.Play("shoot");
        }
        public void DropLoot(float x, float y, int n)
        {
            for (int i = 0; i < n; i++) actors.Add(new Pickup("coin", x, y, (140 + UnityEngine.Random.value * 90) * K.PX));
            // jarahan: hati, ramuan, dan kalau hoki, senjata
            float r = UnityEngine.Random.value; int tier = Mathf.Max(0, stageIdx);
            if (r < 0.10f) actors.Add(new Pickup("heart", x, y, 180 * K.PX));
            else if (r < 0.17f) DropItem("potion", x, y);
            else if (r < 0.205f)
            {
                int mt = tier <= 1 ? 1 : tier <= 2 ? 2 : tier <= 3 ? 3 : 4; var pool = new List<string>();
                foreach (var kv in Story.WeaponPrice) { int wt = Story.Items[kv.Key].tier; if (wt <= mt && wt >= mt - 2) pool.Add(kv.Key); }
                DropItem(pool[UnityEngine.Random.Range(0, pool.Count)], x, y); ui.popups.Add(new GameUI.Popup { text = "Hoki! Monster menjatuhkan senjata!" });
            }
        }
        // ======================================================= 5 skill: C/V/F/R/G, Tab/scroll pilih (gamepad LT pakai yang dipilih)
        public void SkillInput()
        {
            bool any = InputHub.Hit(Act.Skill) || InputHub.Hit(Act.Sk2) || InputHub.Hit(Act.Sk3) || InputHub.Hit(Act.Sk4) || InputHub.Hit(Act.Sk5);
            if (skillLv <= 0) { if (any || clickSkill) AudioHub.I.Play("clink"); clickSkill = false; return; }
            if (InputHub.Hit(Act.SkSel) || InputHub.Wheel != 0) { skillSel = (skillSel + (InputHub.Wheel < 0 ? skillLv - 1 : 1)) % skillLv; InputHub.Wheel = 0; AudioHub.I.Play("select"); }
            if (InputHub.Hit(Act.Skill)) CastSkill(0); if (InputHub.Hit(Act.Sk2)) CastSkill(1); if (InputHub.Hit(Act.Sk3)) CastSkill(2); if (InputHub.Hit(Act.Sk4)) CastSkill(3); if (InputHub.Hit(Act.Sk5)) CastSkill(4);
            if (clickSkill) { clickSkill = false; CastSkill(skillSel); }
        }
        public void CastSkill(int i)
        {
            if (!Can("skill")) { Denied("Skill"); return; }
            var P = player; var S = Story.Skills[i]; float px = K.PX;
            if (i >= skillLv) { AudioHub.I.Play("clink"); ui.popups.Add(new GameUI.Popup { text = S.name + " belum terbuka" }); return; }
            if (skillCds[i] > 0) { AudioHub.I.Play("clink"); return; }
            skillCds[i] = SkillCd(i); skillSel = i; skTip = 1.4f;
            // kilatan pembuka setiap skill
            FX.Add("flash", P.x, P.y + 18 * px, 0.75f, false, 0, null, 0, 0, 1, 0.9f, center: true);
            if (S.id == "flurry")
            {
                P.StartFlurry(); AudioHub.I.Play("dash");
                FX.Add("glint", P.x + P.face * 6 * px, P.y + 22 * px, 0.9f);
                FX.Add("flurry", P.x + P.face * 22 * px, P.y + 18 * px, 1.25f, P.face < 0, 0, null, 0.05f);
                FX.Add("dashfx", P.x, P.y + 18 * px, 0.7f, P.face < 0); Particles.Burst(P.x, P.y + 20 * px, 12, S.color, 90, 0.3f, 0);
            }
            else if (S.id == "wind")
            {
                P.atkT = 0.3f; P.SetAnim("atk"); P.animT = 0; AudioHub.I.Play("swing"); AudioHub.I.Play("shoot");
                FX.Add("airburst", P.x + P.face * 6 * px, P.y + 16 * px, 0.8f, P.face < 0);
                projs.Add(new Proj(P.x + P.face * 16 * px, P.y + 18 * px, P.face * 300 * px, 0, S.color, false, 9) { dmg = S.dmg, wind = true, pierce = true, ghost = true, life = 0.85f, fxn = "windblade", fs = 1.8f, imp = "sonic", impS = 0.55f, hitFx = "clash" });
                projs.Add(new Proj(P.x + P.face * 10 * px, P.y + 18 * px, P.face * 250 * px, 0, S.color, false, 0) { dmg = 0, wind = true, pierce = true, ghost = true, life = 0.7f, fxn = "windwave", fs = 0.75f, deco = true });
                Particles.Burst(P.x + P.face * 14 * px, P.y + 18 * px, 10, S.color, 100, 0.35f);
            }
            else if (S.id == "quake")
            {
                AudioHub.I.Play("rumble"); Shake(0.5f, 4); P.SetAnim("combo3"); P.animT = 0; P.atkT = 0.3f;
                for (int d = -1; d <= 1; d += 2) projs.Add(new Proj(P.x + d * 8 * px, P.y + 6 * px, d * 210 * px, 0, S.color, false, 9) { dmg = S.dmg, quake = true, pierce = true, ghost = true, life = 0.65f, hitFx = "rockshat" });
                FX.Add("crater", P.x, P.y, 1f, floor: true); FX.Add("shockring", P.x, P.y, 1.3f, floor: true); FX.Add("slam", P.x, P.y, 1f, floor: true);
                Particles.Burst(P.x, P.y + 2 * px, 24, U.Hex("#c8a070"), 140, 0.6f, 300);
                for (int k = 1; k <= 4; k++) for (int d = -1; d <= 1; d += 2) { FX.Add("earth", P.x + d * k * 30 * px, P.y, 0.75f + k * 0.05f, d < 0, 0, null, k * 0.09f, floor: true); FX.Add("dust", P.x + d * k * 30 * px, P.y, 0.7f, false, 0, null, k * 0.09f + 0.05f, floor: true); }
            }
            else if (S.id == "shield")
            {
                shieldT = S.dur; shieldOn = true; AudioHub.I.Play("ok");
                FX.Add("aegis", P.x, P.y + 18 * px, 1f, center: true); FX.Add("radiant", P.x, P.y + 18 * px, 0.8f, center: true);
                FX.Add("shieldfx", P.x, P.y + 18 * px, 0.75f, false, 0, P, 0, S.dur, 1, 0.9f, center: true); Particles.Burst(P.x, P.y + 18 * px, 20, S.color, 110, 0.6f, 0);
            }
            else if (S.id == "bolt")
            {
                var tg = new List<Enemy>();
                foreach (var a in actors) if (a is Enemy e && e.state != "die" && !e.remove && Mathf.Abs(e.x - P.x) < 220 * px && Mathf.Abs(e.y - P.y) < 140 * px) tg.Add(e);
                tg.Sort((a, b) => Mathf.Abs(a.x - P.x).CompareTo(Mathf.Abs(b.x - P.x)));
                int n = Mathf.Min(5, tg.Count); Shake(0.35f, 3); AudioHub.I.Play("boom");
                FX.Add("lcast", P.x, P.y + 18 * px, 0.9f, center: true); FX.Add("tcloud", P.x, P.y + 64 * px, 1.4f, false, 0, null, 0, 0, 1, 0.95f);
                for (int k = 0; k < n; k++) { var e = tg[k]; Strike(e.x, e.CY, k); e.Hurt(S.dmg, U.Sign(e.x - P.x) != 0 ? U.Sign(e.x - P.x) : 1, this); }
                if (boss != null && !boss.dead && Mathf.Abs(boss.x - P.x) < 260 * px && n < 5) { Strike(boss.x, boss.CY, n); boss.Hurt(S.dmg, this); n++; }
                if (n == 0) Strike(P.x + P.face * 60 * px, P.y + 10 * px, 0);
            }
        }
        // petir dari efek sprite (garis zig-zag lama dihapus)
        void Strike(float x, float y, int k)
        {
            float px = K.PX, d = k * 0.07f;
            FX.Add("lightning", x, y + 30 * px, 1.25f, false, 0, null, d); FX.Add("lexpl", x, y, 0.6f, false, 0, null, d + 0.05f); FX.Add("tcloud", x, y + 72 * px, 1f, false, 0, null, d, 0, 1, 0.85f);
            Particles.Burst(x, y, 10, U.Hex("#c8b0ff"), 90, 0.4f);
        }
        bool shieldOn;
        // efek visual skill: perisai (lingkaran) & petir (garis zig-zag dari atas layar)
        SpriteRenderer shieldSR; static Sprite ringSprite;
        readonly List<(LineRenderer lr, SpriteRenderer glow, float t)> bolts = new List<(LineRenderer, SpriteRenderer, float)>();
        static Sprite Ring()
        {
            if (ringSprite != null) return ringSprite;
            int N = 48; var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var px = new Color32[N * N]; float c = (N - 1) / 2f;
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                px[y * N + x] = d > c ? new Color32(0, 0, 0, 0) : d > c - 2.5f ? new Color32(255, 240, 160, 255) : new Color32(255, 244, 192, 64);
            }
            tex.SetPixels32(px); tex.Apply(); ringSprite = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 32); return ringSprite;
        }
        void SpawnBolt(float x, float y)
        {
            var go = new GameObject("Bolt"); go.transform.SetParent(area, false);
            var lr = go.AddComponent<LineRenderer>(); lr.useWorldSpace = true; lr.widthMultiplier = 3 * K.PX; lr.sortingOrder = 40;
            lr.material = new Material(Shader.Find("Sprites/Default")); lr.startColor = lr.endColor = U.Hex("#e8d8ff");
            var pts = new List<Vector3>(); float top = viewH + 0.5f, yy = top; int k = 0;
            while (yy > y) { pts.Add(new Vector3(x + ((k++ % 2 == 0) ? 6 : -6) * K.PX * (yy - y) / Mathf.Max(0.1f, top - y), yy, 0)); yy -= 14 * K.PX; }
            pts.Add(new Vector3(x, y, 0)); lr.positionCount = pts.Count; lr.SetPositions(pts.ToArray());
            var gg = new GameObject("Glow"); gg.transform.SetParent(go.transform, false); var sr = Res.SR(gg); sr.sprite = Ring(); sr.sortingOrder = 39; sr.color = new Color(0.86f, 0.78f, 1f, 0.6f);
            gg.transform.position = new Vector3(x, y, 0);
            bolts.Add((lr, sr, 0)); Particles.Burst(x, y, 10, U.Hex("#c8b0ff"), 90, 0.4f);
        }
        void TickSkillFx(float dt)
        {
            for (int i = bolts.Count - 1; i >= 0; i--)
            {
                var b = bolts[i]; b.t += dt; float a = 1 - b.t / 0.35f;
                if (a <= 0) { Destroy(b.lr.gameObject); bolts.RemoveAt(i); continue; }
                var c = U.Hex("#e8d8ff"); c.a = a; b.lr.startColor = b.lr.endColor = c; b.glow.color = new Color(0.86f, 0.78f, 1f, a * 0.5f);
                float sc = (12 * a + 4) / 24f; b.glow.transform.localScale = new Vector3(sc, sc, 1); bolts[i] = b;
            }
            if (player == null) return;
            // lingkaran perisai lama dihapus; perisai = efek sprite shieldfx. Saat habis: pecah
            if (shieldOn && shieldT <= 0) { shieldOn = false; FX.Add("shbreak", player.x, player.y + 18 * K.PX, 0.8f, center: true); AudioHub.I.Play("clink"); }
        }
        void ClearSkillFx() { shieldOn = false; foreach (var b in bolts) if (b.lr != null) Destroy(b.lr.gameObject); bolts.Clear(); if (shieldSR != null) shieldSR.enabled = false; }

        public void HurtPlayer(int dmg, float dir, bool pit)
        {
            var P = player; if (P == null || P.dead) return;
            if (!pit && (P.invT > 0 || ui.DialogActive || P.frozen || P.Dashing || shieldT > 0)) return;
            P.hp -= dmg; P.invT = 1.2f; P.hurtT = pit ? 0 : 0.25f; AudioHub.I.Play("hurt"); Shake(0.2f, 2);
            if (pit) { P.x = P.safe.x; P.y = P.safe.y; P.vx = P.vy = 0; }
            else { P.vx = dir * 130 * K.PX; P.vy = 170 * K.PX; }
            Particles.Burst(P.x, P.y + 18 * K.PX, 8, U.Hex("#ff6070"), 80, 0.4f);
            if (P.hp <= 0) { P.dead = true; deathT = 1.4f; deathMsg = "Aren tumbang..."; }
        }
        public void LeverHit()
        {
            leversOn++; int n = level.B.levers.Count;
            if (leversOn >= n)
            {
                level.OpenGate(); Shake(0.6f, 3); AudioHub.I.Play("rumble"); Objective("Gerbang terbuka! Lanjutkan →");
                Particles.Burst(143.5f, level.rows - 9, 30, U.Hex("#8fe3ff"), 100, 0.8f);
            }
            else Objective("Pukul 3 tuas kuno untuk membuka gerbang (" + leversOn + "/" + n + ")");
        }
        public Vector2 WorldToUI(float wx, float wy) => new Vector2((wx - camX) * 16f, (viewH - wy) * 16f);

        // ======================================================= loop utama: logika tetap 120 Hz, render ikut layar
        void Update()
        {
            float dt = Mathf.Min(0.1f, Time.unscaledDeltaTime);
            viewW = viewH * Screen.width / Mathf.Max(1f, Screen.height);
            EnsureRT();
            InputHub.Poll();
            float s = Screen.height / 270f; mouseUI = new Vector2(InputHub.Mouse.x / s, (Screen.height - InputHub.Mouse.y) / s);
            acc += dt; int steps = 0;
            while (acc >= K.STEP && steps < 12) { Step(K.STEP); acc -= K.STEP; steps++; if (steps == 1) InputHub.ConsumeAll(); }
            if (steps >= 12) acc = 0;
            RenderWorld();
            fpsN++; fpsT += dt; if (fpsT >= 0.5f) { fps = Mathf.RoundToInt(fpsN / fpsT); fpsN = 0; fpsT = 0; }
        }

        void Step(float dt)
        {
            time += dt;
            ui.fade = U.Approach(ui.fade, ui.fadeTarget, ui.fadeSpeed * dt);
            if (state == "menu")
            {
                menuX += dt * 30;
                if (InputHub.Hit(Act.Opt) && menu.back == null) { InputHub.ConsumeAll(); AudioHub.I.Play("select"); menu = OptionMenu(() => { menu = MainMenu(); menu.sel = 1; }); return; }  // ESC = Setting
                menu.Update(mouseUI); return;
            }
            if (state == "pause" || state == "gameover") { menu.Update(mouseUI); return; }
            if (state == "bag") { UpdateBag(); return; }
            if (state == "shop") { UpdateShop(); return; }
            if (state == "choice") { UpdateChoice(dt); return; }
            if (state == "credits")
            {
                creditT += dt;
                if (creditT > 3 && (InputHub.Hit(Act.Ok) || InputHub.Hit(Act.Jump) || InputHub.Hit(Act.Pause) || creditT > 30)) ToMenu();
                return;
            }
            if (state != "play" || level == null) return;
            if (InputHub.Hit(Act.Pause) && !ui.NarrActive) { InputHub.ConsumeAll(); state = "pause"; menu = PauseMenu(); return; }
            if (InputHub.Hit(Act.Opt) && !ui.NarrActive) { InputHub.ConsumeAll(); AudioHub.I.Play("select"); state = "pause"; menu = OptionMenu(() => state = "play"); return; }  // ESC = Setting
            if (InputHub.Hit(Act.Bag) && !ui.DialogActive && !ui.NarrActive && scripts.Count == 0) { InputHub.ConsumeAll(); OpenBag(); return; }
            for (int i = 0; i < 5; i++) skillCds[i] = Mathf.Max(0, skillCds[i] - dt); shieldT -= dt; msgT -= dt; TickSkillFx(dt);
            for (int i = blockPops.Count - 1; i >= 0; i--)
            {
                var bp = blockPops[i]; bp.t += dt; float k = bp.t / 0.6f;
                bp.sr.transform.position = new Vector3(bp.x, bp.y + 0.5f + Mathf.Sin(k * Mathf.PI) * 18 * K.PX, 0);
                if (bp.t >= 0.6f) { Destroy(bp.sr.gameObject); blockPops.RemoveAt(i); }
            }

            ui.Update(dt);
            // skrip cerita
            for (int i = 0; i < scripts.Count; i++) { var r = scripts[i]; r.Step(); if (state != "play") return; }
            scripts.RemoveAll(r => r.Done);
            if (level == null) return;
            if (comicPanels != null) return;   // dunia berhenti saat panel komik tampil
            var P = player; var L = level;

            // pemicu & NPC
            if (scripts.Count == 0 && !P.dead && room == null)
                for (int i = 0; i < triggers.Count; i++)
                    if (!triggers[i].fired && P.x > triggers[i].trig.x) { var t = triggers[i]; triggers[i] = (t.trig, true); Run(t.trig.fn(this)); break; }
            nearNpc = null; nearDoor = null;
            // NPC yang ikut berbicara (pembicara di dialog atau yang diajak bicara) menoleh ke Aren
            dialogNpcs.Clear();
            if (ui.DialogActive)
            {
                var who = ui.DialogSpeakers();
                foreach (var n in npcs) if (n.visible && n.walker == null && (who.Contains(n.id) || who.Contains(n.id.Split('_')[0]))) dialogNpcs.Add(n);
                if (talkNpc != null && !dialogNpcs.Contains(talkNpc)) dialogNpcs.Add(talkNpc);
            }
            foreach (var n in npcs) { n.Tick(dt, this); if (n.visible && n.talk != null && Mathf.Abs(n.DrawX - P.x) < 26 * K.PX) nearNpc = n; }
            // pintu didahulukan: warga yang lewat tidak menghalangi pintu
            if (defense == null) foreach (var d in cur.doors) if (Mathf.Abs(d.x + 0.5f - P.x) < 12 * K.PX && P.onGround) { nearDoor = d; nearNpc = null; }
            bool talkP = scripts.Count == 0 && !ui.DialogActive && (InputHub.Hit(Act.Talk) || InputHub.Hit(Act.Up));
            if (talkP && (nearNpc != null || nearDoor != null) && !Can("talk")) Denied("Bicara & masuk rumah");
            else if (talkP)
            {
                if (nearNpc != null) { var n = nearNpc; P.vx = 0; P.face = U.Sign(n.DrawX - P.x) != 0 ? U.Sign(n.DrawX - P.x) : 1; Run(TalkWrap(n)); }
                else if (nearDoor != null) Run(UseDoor(nearDoor));
            }
            // klik kiri = serang, klik kanan = dash (kecuali mengenai tombol HUD / tombol pasukan)
            clickAttack = false; clickSkill = false; clickDash = false;
            if (InputHub.Clicked && !ui.DialogActive && !ui.NarrActive)
            {
                bool onDef = false; if (defense != null) foreach (var r in defense.rects) if (Gfx.Inside(r, mouseUI)) onDef = true;
                Action hb = null; foreach (var h in hudRects) if (Gfx.Inside(h.r, mouseUI)) hb = h.fn;
                if (hb != null) { InputHub.Clicked = false; hb(); if (state != "play") return; }
                else if (!onDef) { clickAttack = true; InputHub.Clicked = false; }
            }
            if (InputHub.RightClicked) { clickDash = !ui.DialogActive && !ui.NarrActive; InputHub.RightClicked = false; } // klik kanan = dash
            if (InputHub.Hit(Act.SkCast)) clickSkill = true; // gamepad LT: skill terpilih
            if (InputHub.Hit(Act.Potion)) QuickPotion();
            // pijakan bergerak membawa Aren
            var carry = P.onMover; P.standMover = carry;
            foreach (var m in cur.movers) { m.Tick(dt); if (carry == m) { P.x += m.mx; P.y = m.Top; } }
            for (int i = cur.movers.Count - 1; i >= 0; i--) if (cur.movers[i].gone) { if (P.onMover == cur.movers[i]) P.onMover = null; Destroy(cur.movers[i].tr.gameObject); cur.movers.RemoveAt(i); }
            if (P.standMover != null && P.standMover.gone) P.standMover = null;
            UpdateHazard(dt); UpdateErupts(dt);

            // pemain
            if (!P.dead) P.Tick(dt, this);
            else { P.Tick(dt, this); deathT -= dt; if (deathT <= 0 && state == "play") { GameOver(); return; } }
            if (level == null) return;
            if (P.bumped && level.At(P.bumpX, P.bumpY) == 'B') HitBlock(P.bumpX, P.bumpY);

            // serangan Aren
            var box = P.AttackBox(); var wd = P.Weapon;
            if (box.HasValue)
            {
                for (int i = 0; i < actors.Count; i++)
                {
                    var a = actors[i];
                    if (a.Hittable && a.lastHit != P.atkId && Phys.Hit(box.Value, a))
                    {
                        // arah pental mengikuti sisi musuh (putaran badai mengenai depan & belakang)
                        float side = a.x >= P.x ? 1 : -1; a.lastHit = P.atkId; a.Hurt(P.AttackDmg, side, this);
                        FX.Add(wd.burn ? "fireimp" : wd.frost ? "iceshatter" : wd.shock ? "static" : "hit", a.x, a.CY, wd.burn || wd.frost || wd.shock ? 0.45f : 0.5f, a.x < P.x);
                        if (a is Enemy en) { if (wd.burn) en.burnT = 2; if (wd.frost) en.slowT = 2.5f; if (wd.shock) ChainShock(en, P.AttackDmg); if (en.state == "hurt") en.vx = side * 60 * K.PX * P.AttackKb; }
                        if (wd.leech) { leechN++; if (leechN >= 8) { leechN = 0; if (P.hp < P.maxHp) { P.hp++; FX.Add("heal", P.x, P.y + 30 * K.PX, 0.5f, false, 0, P); AudioHub.I.Play("ok"); } } }
                        Particles.Burst(a.x, a.CY, 4, U.Hex("#fff4c0"), 120, 0.2f, 0);
                        if (P.AttackKb >= 2) Shake(0.12f, 2);
                    }
                }
                if (boss != null && boss.Hittable && boss.lastHit != P.atkId && Phys.Hit(box.Value, boss)) { boss.lastHit = P.atkId; boss.Hurt(P.AttackDmg, this); FX.Add(wd.burn ? "fireimp" : wd.frost ? "iceshatter" : wd.shock ? "static" : P.AttackKb >= 2 ? "crit" : "hit", (P.x + boss.x) / 2 + P.face * 6 * K.PX, P.y + 20 * K.PX, 0.6f, P.face < 0); }
            }
            float cx = camX + viewW / 2, act = viewW / 2 + 220 * K.PX;
            for (int i = 0; i < actors.Count; i++) { var a = actors[i]; if ((a is Enemy en && en.defense) || Mathf.Abs(a.x - cx) < act) a.Tick(dt, this); }
            for (int i = actors.Count - 1; i >= 0; i--) if (actors[i].remove) { actors[i].Kill(); actors.RemoveAt(i); }
            if (boss != null) boss.Tick(dt, this);
            if (boss != null && boss.transformReady && !boss.transforming) { boss.transforming = true; Run(BossPhase2(boss)); }
            if (defense != null) defense.Update(dt);
            if (companion != null && room == null) companion.Tick(dt, this);
            for (int i = 0; i < projs.Count; i++) projs[i].Tick(dt, this);
            for (int i = projs.Count - 1; i >= 0; i--) if (projs[i].remove) { projs[i].Kill(); projs.RemoveAt(i); }
            Particles.Tick(dt); FX.Tick(dt);

            // kamera
            float tx = P.x - viewW / 2 + P.face * 26 * K.PX, lo = 0, hi = L.W;
            if (camLock.HasValue) { lo = camLock.Value.x; hi = camLock.Value.y; }
            if (hi - lo <= viewW) tx = (lo + hi) / 2 - viewW / 2; else tx = Mathf.Clamp(tx, lo, hi - viewW);
            if (!camLock.HasValue) tx = L.W <= viewW ? (L.W - viewW) / 2 : Mathf.Clamp(tx, 0, L.W - viewW);
            camX += (tx - camX) * Mathf.Min(1, dt * 5);
            shakeT -= dt;
        }
        IEnumerator TalkWrap(Npc n) { player.frozen = true; talkNpc = n; yield return n.talk(this); talkNpc = null; if (player != null) player.frozen = false; }
        // arah hadap pembicara (1 = kanan, -1 = kiri): Aren ikut arah hadapnya, NPC menghadap Aren
        public float SpeakerFace(string who)
        {
            var P = player; if (P == null) return who == "aren" ? 1 : -1;
            if (who == "aren") return P.face;
            Npc n = talkNpc != null && (talkNpc.id == who || talkNpc.id.Split('_')[0] == who) ? talkNpc : null;
            if (n == null) foreach (var m in dialogNpcs) if (m.id == who || m.id.Split('_')[0] == who) { n = m; break; }
            if (n != null) { float s = U.Sign(P.x - n.DrawX); return s != 0 ? s : 1; }
            if (who == "nara" && companion != null) { float s = U.Sign(P.x - companion.x); return s != 0 ? s : 1; }
            if (talkNpc != null) { float s = U.Sign(P.x - talkNpc.DrawX); return s != 0 ? s : 1; }
            return 1;
        }

        void RenderWorld()
        {
            float left = camX, bottom = 0;
            if (state == "menu") left = menuX * 4 / 16f;
            else if (state == "credits") left = creditT * 20 / 16f;
            float sx = 0, sy = 0;
            if (shakeT > 0 && (state == "play" || state == "pause")) { sx = (UnityEngine.Random.value - 0.5f) * shakeM * 2 * K.PX; sy = (UnityEngine.Random.value - 0.5f) * shakeM * 2 * K.PX; }
            float snap = 16f * Mathf.Max(1, rt != null ? rt.height / 270f : 1f);
            float camLeft = Mathf.Round((left + sx) * snap) / snap, camBottom = Mathf.Round((bottom + sy) * snap) / snap;
            cam.orthographicSize = viewH / 2f;
            cam.transform.position = new Vector3(camLeft + viewW / 2, camBottom + viewH / 2, -10);
            string hk = state != "menu" && state != "credits" && stage != null && room == null && level != null ? stage.hall : null;
            if (hall == null) hall = new HallBg(parallax.Root);
            hall.Set(hk); parallax.Hide(hk != null);
            parallax.Update(camLeft, camBottom, viewH);
            if (hk != null) hall.Update(camLeft, camBottom, viewW, viewH, time);
            if (level == null || state == "menu" || state == "credits") return;
            level.UpdateChunks(camLeft, viewW, time);
            float x0 = camLeft - 9, x1 = camLeft + viewW + 9;
            foreach (var a in actors) { bool vis = a.x > x0 && a.x < x1; if (a.go.activeSelf != vis) a.go.SetActive(vis); if (vis) a.Render(); }
            foreach (var n in npcs) { if (n.x + n.wx > x0 && n.x + n.wx < x1) n.Render(); else if (n.go.activeSelf) n.go.SetActive(false); }  // NPC di luar layar tidak digambar
            foreach (var m in cur.movers) m.Render();
            foreach (var p in projs) p.Render();
            if (boss != null) boss.Render();
            if (companion != null && room == null) companion.Render();
            if (defense != null) defense.Render(time);
            if (player != null) player.Render();
        }

        // ======================================================= UI (IMGUI)
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            Gfx.Begin(); float VW = Gfx.VW, VH = Gfx.VH;
            // dunia (RenderTexture) + filter 2-bit opsional
            if (rt != null)
            {
                var full = new Rect(0, 0, Screen.width, Screen.height);
                if (Settings.TwoBit && twoBitMat != null) Graphics.DrawTexture(full, rt, twoBitMat);
                else GUI.DrawTexture(full, rt, ScaleMode.StretchToFill, false);
            }
            if (state == "menu") { DrawMenu(); DrawFps(); return; }
            if (state == "credits") { DrawCredits(); DrawFps(); return; }
            if (level == null) { Gfx.Text("Memuat...", VW / 2, VH / 2 - 4, 9, Gfx.Border, 0); return; }
            ui.DrawNpcPrompt(this);
            if (nearDoor != null && !ui.DialogActive && scripts.Count == 0)
            {
                var dp = WorldToUI(nearDoor.x + 0.5f, player.y); float bb = Mathf.Sin(time * 5) * 1.5f;
                Gfx.Panel(dp.x - 18, dp.y - 50 + bb, 36, 11); Gfx.Text(nearDoor.exit ? "▲ Keluar" : "▲ Masuk", dp.x, dp.y - 48 + bb, 6, Gfx.Gold, 0, false);
            }
            hudRects.Clear();
            ui.DrawHud(this);
            if (state == "play") { hudRects.Add((ui.bagButton, OpenBag)); hudRects.Add((ui.potButton, () => QuickPotion())); }
            if (defense != null) ui.DrawDefense(defense);
            ui.DrawDialog(time);
            ui.DrawCard();
            ui.DrawFade();
            ui.DrawNarr(time);
            if (state == "pause" || state == "gameover") { Gfx.Fill(0, 0, VW, VH, new Color(0, 0, 0, 0.55f)); menu.Draw(VW / 2, VH / 2 - 50, 230); }
            if (state == "bag") DrawBag();
            if (state == "shop") DrawShop();
            if (comicPanels != null) DrawComic();
            if (state == "choice") DrawChoice();
            DrawFps();
        }
        // ======================================================= TAS (inventori)
        void OpenBag() { if (!Can("bag")) { Denied("Tas"); return; } state = "bag"; bagSel = Mathf.Clamp(bagSel, 0, Mathf.Max(0, BagStacks().Count - 1)); AudioHub.I.Play("select"); }
        // tas: Pakai/Minum (Z), Jual (X), Buang (Del/Backspace) — jual & buang perlu ditekan dua kali
        string bagConfirm; int bagConfirmSel = -1; string bagNote; float bagNoteT;
        void BagNote(string t) { bagNote = t; bagNoteT = 2f; }
        int PriceOf(string id) => Story.SellPrice.TryGetValue(id, out var v) ? v : 2;
        void BagAction(string act)
        {
            var st = BagStacks(); if (bagSel >= st.Count) { AudioHub.I.Play("clink"); return; }
            int bi = st[bagSel].idx; var id = bag[bi]; var it = Story.Items[id];
            if (act == "use") { bagConfirm = null; UseBagItem(bi); return; }
            if (bagConfirm != act || bagConfirmSel != bagSel)
            {
                bagConfirm = act; bagConfirmSel = bagSel; AudioHub.I.Play("select");
                BagNote(act == "sell" ? "Tekan lagi untuk menjual " + it.name + " (+" + PriceOf(id) + " koin)" : "Tekan lagi untuk membuang " + it.name);
                return;
            }
            bag.RemoveAt(bi); bagConfirm = null; bagSel = Mathf.Clamp(bagSel, 0, Mathf.Max(0, BagStacks().Count - 1));
            if (act == "sell") { int c = PriceOf(id); coins += c; AudioHub.I.Play("coin"); BagNote(it.name + " terjual: +" + c + " koin"); }
            else { AudioHub.I.Play("thud"); BagNote(it.name + " dibuang"); }
        }
        // ======================================================= TOKO: beli ramuan & senjata dengan koin
        string shopTitle, shopMsg; List<ShopEntry> shopStock; int shopSel; float shopMsgT; Func<List<ShopEntry>> shopRefresh;
        readonly List<(Rect r, int i)> shopRects = new List<(Rect, int)>();
        public IEnumerator Shop(string title, List<(string id, int price)> stock)
        {
            var l = new List<ShopEntry>(); foreach (var s in stock) l.Add(new ShopEntry { id = s.id, price = s.price });
            return Shop(title, l, null);
        }
        // entri toko umum: barang biasa, atau layanan (tempa senjata, peningkatan) dengan fungsi buy
        public IEnumerator Shop(string title, List<ShopEntry> stock, Func<List<ShopEntry>> refresh)
        {
            shopTitle = title; shopStock = stock; shopRefresh = refresh; shopSel = 0; shopMsg = null; state = "shop"; AudioHub.I.Play("select");
            while (state == "shop") yield return null;
        }
        void ShopNote(string t) { shopMsg = t; shopMsgT = 2.4f; }
        void UpdateShop()
        {
            int n = shopStock.Count; shopMsgT -= K.STEP;
            if (InputHub.Hit(Act.Down)) { shopSel = (shopSel + 1) % (n + 1); AudioHub.I.Play("select"); }
            if (InputHub.Hit(Act.Up)) { shopSel = (shopSel + n) % (n + 1); AudioHub.I.Play("select"); }
            bool buy = InputHub.Hit(Act.Ok) || InputHub.Hit(Act.Jump) || InputHub.Hit(Act.Attack);
            if (InputHub.Clicked)
            {
                InputHub.Clicked = false;
                foreach (var r in shopRects) if (Gfx.Inside(r.r, mouseUI)) { if (shopSel == r.i) buy = true; else { shopSel = r.i; AudioHub.I.Play("select"); } break; }
            }
            if (buy)
            {
                if (shopSel >= n) { state = "play"; AudioHub.I.Play("select"); return; }
                var it = shopStock[shopSel]; var I = Story.Items[it.id];
                if (it.maxed) { AudioHub.I.Play("clink"); ShopNote("Sudah maksimal!"); }
                else if (coins < it.price) { AudioHub.I.Play("clink"); ShopNote("Koinmu kurang. Kalahkan monster untuk dapat koin!"); }
                else if (it.buy != null) { var r = it.buy(this); if (r != null) { coins -= it.price; AudioHub.I.Play("coin"); AudioHub.I.Play("ok"); ShopNote(r); if (shopRefresh != null) shopStock = shopRefresh(); } }
                else if (BagFull(it.id)) { AudioHub.I.Play("clink"); ShopNote("Tas penuh! Jual atau buang barang dulu (tombol B)."); }
                else { coins -= it.price; bag.Add(it.id); AudioHub.I.Play("coin"); ShopNote("Membeli " + I.name + "! (-" + it.price + " koin)"); }
            }
            if (InputHub.Hit(Act.Pause) || InputHub.Hit(Act.Bag) || InputHub.Hit(Act.Back)) { state = "play"; AudioHub.I.Play("select"); }
        }
        void DrawShop()
        {
            float VW = Gfx.VW, VH = Gfx.VH; Gfx.Fill(0, 0, VW, VH, new Color(0, 0, 0, 0.55f));
            int n = shopStock.Count; float w = 280, h = 64 + (n + 1) * 18 + 22, x = Mathf.Round(VW / 2 - w / 2), y = Mathf.Round(VH / 2 - h / 2); shopRects.Clear();
            Gfx.Panel(x, y, w, h, new Color(24 / 255f, 18 / 255f, 36 / 255f, 0.96f));
            Gfx.Text(shopTitle, x + w / 2, y + 6, 10, Gfx.Gold, 0);
            Gfx.Text("Koin: " + coins + "   ·   Tas: " + BagStacks().Count + "/" + Story.BagSize, x + w / 2, y + 20, 6, U.Hex("#e8d8a8"), 0, true, false);
            for (int i = 0; i <= n; i++)
            {
                float ry = y + 34 + i * 18; bool sel = i == shopSel;
                Gfx.Panel(x + 10, ry, w - 20, 16, sel ? new Color(232 / 255f, 216 / 255f, 168 / 255f, 0.22f) : new Color(10 / 255f, 10 / 255f, 20 / 255f, 0.6f), sel ? Gfx.Gold : U.Hex("#6a6050"));
                shopRects.Add((new Rect(x + 10, ry, w - 20, 16), i));
                if (i == n) { Gfx.Text("Keluar", x + w / 2, ry + 4, 7, Color.white, 0); continue; }
                var it = shopStock[i]; var I = Story.Items[it.id];
                Gfx.ItemIcon(it.icon ?? it.id, x + 22, ry + 8, 0.9f);
                Gfx.Text(it.label ?? I.name, x + 34, ry + 4, 7, I.color);
                if (I.isWeapon && it.label == null) Gfx.Text(Story.WeaponTypeName[I.type] + " · ATK " + I.dmg, x + w - 70, ry + 5, 6, U.Hex("#a8b8c8"), 1, true, false);
                Gfx.Text(it.maxed ? "MAKS" : it.price + " koin", x + w - 18, ry + 4, 7, it.maxed ? U.Hex("#80ffa0") : coins >= it.price ? Gfx.Gold : U.Hex("#ff8070"), 1);
            }
            if (shopSel < n) Gfx.Text(shopStock[shopSel].desc ?? Story.Items[shopStock[shopSel].id].desc, x + w / 2, y + h - 34, 6, U.Hex("#c8c0b0"), 0, true, false);
            if (shopMsgT > 0 && shopMsg != null) Gfx.Text(shopMsg, x + w / 2, y + h - 24, 6, Gfx.Gold, 0, true, false);
            Gfx.Text("↑ ↓ pilih  ·  Z / klik beli  ·  P / Backspace keluar", x + w / 2, y + h - 12, 6, U.Hex("#a8a090"), 0, true, false);
        }
        void UpdateBag()
        {
            int n = Story.BagSize, cols = 6; int prev = bagSel; bagNoteT -= K.STEP;
            if (InputHub.Hit(Act.Right)) { bagSel = (bagSel + 1) % n; AudioHub.I.Play("select"); }
            if (InputHub.Hit(Act.Left)) { bagSel = (bagSel + n - 1) % n; AudioHub.I.Play("select"); }
            if (InputHub.Hit(Act.Down) || InputHub.Hit(Act.Up)) { bagSel = (bagSel + cols) % n; AudioHub.I.Play("select"); }
            if (InputHub.Hit(Act.Bag) || InputHub.Hit(Act.Pause)) { state = "play"; bagConfirm = null; AudioHub.I.Play("select"); return; }
            if (InputHub.Hit(Act.Ok) || InputHub.Hit(Act.Jump)) BagAction("use");
            else if (InputHub.Hit(Act.Attack)) BagAction("sell");
            else if (InputHub.Hit(Act.Del) || InputHub.Hit(Act.Back)) BagAction("discard");
            if (InputHub.Clicked)
            {
                InputHub.Clicked = false;
                foreach (var r in bagRects) if (Gfx.Inside(r.r, mouseUI))
                {
                    if (r.i == -1) { state = "play"; bagConfirm = null; return; }
                    if (r.i == -2) BagAction("use"); else if (r.i == -3) BagAction("sell"); else if (r.i == -4) BagAction("discard");
                    else if (bagSel == r.i) BagAction("use"); else { bagSel = r.i; AudioHub.I.Play("select"); }
                    break;
                }
            }
            if (bagSel != prev) bagConfirm = null;
        }
        void DrawBag()
        {
            float VW = Gfx.VW, VH = Gfx.VH; Gfx.Fill(0, 0, VW, VH, new Color(0, 0, 0, 0.55f));
            float w = 300, h = 196, x = VW / 2 - w / 2, y = VH / 2 - h / 2; bagRects.Clear();
            var dk = new Color(10 / 255f, 10 / 255f, 20 / 255f, 0.6f);
            Gfx.Panel(x, y, w, h, new Color(24 / 255f, 18 / 255f, 36 / 255f, 0.96f));
            Gfx.Text("TAS PETUALANG", x + w / 2, y + 6, 10, Gfx.Gold, 0);
            var W = Story.Items[weapon];
            Gfx.Panel(x + 10, y + 22, 132, 22, dk, W.color); Gfx.ItemIcon(weapon, x + 22, y + 33, 1);
            Gfx.Text("Senjata: " + W.name, x + 34, y + 26, 6, Color.white); Gfx.Text("Serangan " + W.dmg + (W.reach > 0 ? " · jangkauan +" + W.reach : ""), x + 34, y + 34, 6, U.Hex("#c8c0b0"), -1, true, false);
            Gfx.Panel(x + 148, y + 22, 142, 22, dk, skillLv > 0 ? U.Hex("#8fe3ff") : U.Hex("#555555"));
            Gfx.Text("Skill terbuka: " + skillLv + "/5", x + 154, y + 26, 6, skillLv > 0 ? U.Hex("#bff4ff") : U.Hex("#999999"));
            Gfx.Text(skillLv > 0 ? "Tombol C · V · F · R · G" : "Skill terkunci", x + 154, y + 34, 6, U.Hex("#c8c0b0"), -1, true, false);
            var stacks = BagStacks();
            for (int i = 0; i < Story.BagSize; i++)
            {
                float cx = x + 14 + (i % 6) * 30, cy = y + 52 + (i / 6) * 30; bool sel = i == bagSel;
                Gfx.Panel(cx, cy, 26, 26, sel ? new Color(232 / 255f, 216 / 255f, 168 / 255f, 0.25f) : new Color(10 / 255f, 10 / 255f, 20 / 255f, 0.7f), sel ? Gfx.Gold : U.Hex("#6a6050"));
                if (i < stacks.Count) { Gfx.ItemIcon(stacks[i].id, cx + 13, cy + 13, 1.2f); if (stacks[i].n > 1) Gfx.Text("x" + stacks[i].n, cx + 24, cy + 17, 6, Color.white, 1); }
                bagRects.Add((new Rect(cx, cy, 26, 26), i));
            }
            float px = x + 196, pw = 94;
            Gfx.Panel(px, y + 52, pw, 86, dk, U.Hex("#6a6050"));
            if (bagSel < stacks.Count)
            {
                var id = stacks[bagSel].id; var I = Story.Items[id]; Gfx.Text(I.name + (stacks[bagSel].n > 1 ? " x" + stacks[bagSel].n : ""), px + 5, y + 56, 6, I.color);
                var lines = Gfx.Wrap(I.desc, pw - 10, 6); for (int k = 0; k < Mathf.Min(3, lines.Count); k++) Gfx.Text(lines[k], px + 5, y + 66 + k * 8, 6, U.Hex("#dddddd"), -1, true, false);
                string[] lab = { I.isWeapon ? "Pakai [Z]" : "Minum [Z]", "Jual +" + PriceOf(id) + " [X]", "Buang [Del]" }; int[] code = { -2, -3, -4 };
                string[] acts = { "use", "sell", "discard" };
                for (int k = 0; k < 3; k++)
                {
                    float by = y + 94 + k * 14; bool cf = bagConfirm == acts[k] && bagConfirmSel == bagSel;
                    Gfx.Panel(px + 5, by, pw - 10, 12, cf ? U.Hex("#6a3a2a") : new Color(40 / 255f, 34 / 255f, 56 / 255f, 0.9f), cf ? Gfx.Gold : U.Hex("#8a7a5a"));
                    Gfx.Text(cf ? "Yakin? tekan lagi" : lab[k], px + pw / 2, by + 3, 6, k == 2 ? U.Hex("#ffb0a0") : Color.white, 0, true, false);
                    bagRects.Add((new Rect(px + 5, by, pw - 10, 12), code[k]));
                }
            }
            else Gfx.Text("(kosong)", px + pw / 2, y + 88, 6, U.Hex("#888888"), 0, true, false);
            Gfx.Text("Koin: " + coins, x + w - 12, y + 142, 6, Gfx.Gold, 1, true, false);
            Gfx.Text(stacks.Count + "/" + Story.BagSize + " slot", x + 14, y + 142, 6, stacks.Count >= Story.BagSize ? U.Hex("#ff9080") : U.Hex("#c8c0b0"), -1, true, false);
            if (stacks.Count >= Story.BagSize) Gfx.Text("Tas penuh! Jual atau buang barang.", x + 60, y + 142, 6, U.Hex("#ff9080"), -1, true, false);
            if (bagNoteT > 0 && bagNote != null) Gfx.Text(bagNote, x + w / 2, y + 154, 6, Gfx.Gold, 0, true, false);
            Gfx.Text("← → ↑ ↓ pilih  ·  Z pakai  ·  X jual  ·  Del buang", x + w / 2, y + h - 26, 6, U.Hex("#c8c0b0"), 0, true, false);
            Gfx.Text("B / P tutup  ·  jual & buang: tekan 2x", x + w / 2, y + h - 16, 6, U.Hex("#c8c0b0"), 0, true, false);
            Gfx.Panel(x + w - 22, y + 4, 16, 12, U.Hex("#4a2a2a")); Gfx.Text("X", x + w - 14, y + 6, 7, Color.white, 0, false);
            bagRects.Add((new Rect(x + w - 22, y + 4, 16, 12), -1));
        }

        static readonly (string, float)[] MenuTown = { ("house", 0), ("lamp", 150), ("smith", 230), ("well", 380), ("cottage", 470), ("chapel", 650), ("hay", 790), ("fountain", 880), ("cart", 1010), ("lamp", 1110) };
        readonly Dictionary<string, Texture2D> menuTufts = new Dictionary<string, Texture2D>();
        void DrawMenu()
        {
            float VW = Gfx.VW, VH = Gfx.VH;
            Gfx.Fill(0, 0, VW, VH, new Color(10 / 255f, 8 / 255f, 24 / 255f, 0.35f));
            // tanah + rumah desa yang ikut bergulir, karakter berlari di atasnya (menyatu dengan latar)
            float gy = VH - 64, camXp = menuX * 4, loop = 1200; // tanah lebih tinggi: latar langsung menyatu dengan pijakan
            foreach (var mt in MenuTown)
            {
                string name = mt.Item1; float px = mt.Item2;
                var sz = Res.ImageSize("prop/" + name); float w = sz.x / 2, h = sz.y / 2;
                float x = ((px - camXp) % loop + loop) % loop - 120; if (x > VW + 40) continue;
                var tex = Res.Tex(Res.ImageFile("prop/" + name)); if (tex != null) Gfx.Tex(tex, Mathf.Round(x), gy - h + (h > 60 ? 4 : 2), w, h);
            }
            var tb = Res.Bg("village_pagi"); var tt = tb != null ? Res.Tex(tb.tiles) : null;
            if (tt != null)
            {
                float off = -(camXp % 32), tw = tt.width, th = tt.height;
                for (float x = off; x < VW; x += 16)
                {
                    int v = Mathf.FloorToInt((x - off + camXp) / 16) & 3;
                    GUI.DrawTextureWithTexCoords(Gfx.R(x, gy, 16, 16), tt, new Rect(v * 32 / tw, 32 / th, 32 / tw, 32 / th));
                    for (float y = gy + 16; y < VH; y += 16) GUI.DrawTextureWithTexCoords(Gfx.R(x, y, 16, 16), tt, new Rect(v * 32 / tw, 0, 32 / tw, 32 / th));
                }
            }
            foreach (var mt in MenuTown)
            {
                string name = mt.Item1; float px = mt.Item2;
                var sz = Res.ImageSize("prop/" + name); float w = sz.x / 2;
                float x = ((px - camXp) % loop + loop) % loop - 120; if (x > VW + 40) continue;
                Gfx.Fill(Mathf.Round(x + 2), gy, Mathf.Round(w - 4), 3, new Color(0, 0, 0, 0.22f));
                if (!menuTufts.TryGetValue(name, out var ts)) { ts = TuftSprite(Mathf.RoundToInt(w) + 4, px).texture; menuTufts[name] = ts; }
                Gfx.Tex(ts, x - 2, gy + 1 - 8, ts.width, 8);
            }
            float ax = VW * 0.3f, bob = Mathf.Abs(Mathf.Sin(time * 10)) * 2;
            Gfx.Anim("slime", "walk", time, ax - 110, gy, true, 1.1f);
            Gfx.Anim("npc_hunter", "run", time, ax - 44, gy, false, Npc.SCALE * 1.2f);
            Gfx.Anim("hero", "run", time, ax, gy, false, 1.2f);
            Gfx.Text("LAND OF THE BLOOM", VW / 2, 34, 22, Gfx.Gold, 0);
            Gfx.Text("Sebuah petualangan pixel", VW / 2, 60, 8, U.Hex("#f4e8d0"), 0, true, false);
            menu.Draw(VW / 2, 84, menu.title != null ? 250 : 160);
            Gfx.Fill(0, VH - 16, VW, 16, new Color(0, 0, 0, 0.45f));
            Gfx.Text("Prototipe · karakter utama: Ozzbit Games (Male Hero, non-komersial)", VW / 2, VH - 11, 6, new Color(1, 1, 1, 0.8f), 0, true, false);
            ui.DrawFade();
        }
        void DrawCredits()
        {
            float VW = Gfx.VW, VH = Gfx.VH;
            Gfx.Fill(0, 0, VW, VH, new Color(0, 0, 0, 0.55f));
            float y0 = VH - creditT * 22;
            // pita gelap di tengah agar teks selalu terbaca; tanpa karakter
            float bw = Mathf.Min(340, VW - 40);
            for (int k = 0; k < 12; k++) { float a = 0.5f * (1 - Mathf.Abs(k - 5.5f) / 6f); Gfx.Fill(VW / 2 - bw / 2 - 24 + k * 2, 0, bw + 48 - k * 4, VH, new Color(0, 0, 0, a * 0.18f)); }
            for (int i = 0; i < Story.Credits.Length; i++) Gfx.Text(Story.Credits[i], VW / 2, y0 + i * 16, i == 0 ? 16 : 8, i == 0 ? Gfx.Gold : U.Hex("#f0e8d8"), 0);
        }
        void DrawFps() { if (Settings.ShowFps) Gfx.Text(fps + " FPS", Gfx.VW - 6, Gfx.VH - 12, 7, U.Hex("#80ff80"), 1); }

        void OnDestroy() { if (rt != null) { rt.Release(); Destroy(rt); } if (I == this) I = null; }
    }
}
