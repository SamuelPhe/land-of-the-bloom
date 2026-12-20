// =====================================================================
// LAND OF THE BLOOM — dunia: data level, chunk Tilemap, parallax, fisika
// Koordinat: 1 unit = 1 tile (16 px). y ke atas, dasar level di y = 0.
// =====================================================================
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace LandOfTheBloom
{
    // ------------------------------------------------------------ pembangun level (sama dengan versi web)
    // '#' tanah, '=' pijakan satu arah, '^' duri, '~' lava/air, 'G' gerbang. Baris 0 = paling atas.
    public class Builder
    {
        public int cols; public readonly int rows; public char[][] grid;
        public readonly List<(int at, int n)> stretches = new List<(int, int)>();
        public struct Ent { public string type; public int x; public int y; } // y = -1 -> di atas tanah
        public struct Pt { public int x, y; }
        public class Prop { public string name; public int x; public float yOff; }
        public class NpcDef { public string id, anim; public int x; public bool visible = true; public int[] walker; public float scale = 0.8f, range = 44; public Color tint = Color.white; public Func<GameManager, System.Collections.IEnumerator> talk; }
        public class MoverDef { public int x, y, w; public float dx, dy, period; }
        public class DoorDef { public int x; public string room, locked; public bool exit; }
        public class Trig { public int x; public Func<GameManager, System.Collections.IEnumerator> fn; }
        public readonly List<Ent> ents = new List<Ent>(); public readonly List<Pt> coins = new List<Pt>(), levers = new List<Pt>();
        public readonly List<Prop> props = new List<Prop>(); public readonly List<NpcDef> npcs = new List<NpcDef>(); public readonly List<Trig> triggers = new List<Trig>();
        public readonly Dictionary<int, string> bonus = new Dictionary<int, string>(); // isi balok "?" (kunci = x * 100 + baris)
        public readonly List<MoverDef> movers = new List<MoverDef>(); public readonly List<DoorDef> doors = new List<DoorDef>();

        public Builder(int cols, int rows = K.ROWS)
        {
            this.cols = cols; this.rows = rows; grid = new char[rows][];
            for (int y = 0; y < rows; y++) { grid[y] = new char[cols]; for (int x = 0; x < cols; x++) grid[y][x] = '.'; }
        }
        public Builder Ground(int x0, int x1, int top = 13) { for (int x = x0; x <= x1; x++) for (int y = top; y < rows; y++) grid[y][x] = '#'; return this; }
        public Builder Gap(int x0, int x1, char fill = '\0')
        {
            for (int x = x0; x <= x1; x++) for (int y = 0; y < rows; y++) grid[y][x] = '.';
            if (fill != '\0') for (int x = x0; x <= x1; x++) { grid[rows - 2][x] = fill; grid[rows - 1][x] = fill; }
            return this;
        }
        public Builder Block(int x, int y, int w, int h) { for (int i = 0; i < w; i++) for (int j = 0; j < h; j++) grid[y + j][x + i] = '#'; return this; }
        public Builder Plat(int x, int y, int w) { for (int i = 0; i < w; i++) grid[y][x + i] = '='; return this; }
        public Builder Spikes(int x0, int x1, int y) { for (int x = x0; x <= x1; x++) grid[y][x] = '^'; return this; }
        public Builder Gate(int x, int y0, int y1) { for (int y = y0; y <= y1; y++) grid[y][x] = 'G'; return this; }
        public Builder E(string type, int x, int y = -1) { ents.Add(new Ent { type = type, x = x, y = y }); return this; }
        public Builder CoinRow(int x0, int x1, int y) { for (int x = x0; x <= x1; x++) coins.Add(new Pt { x = x, y = y }); return this; }
        public Builder P(string name, int x, float yOff = 0) { props.Add(new Prop { name = name, x = x, yOff = yOff }); return this; }
        public Builder Npc(string id, string anim, int x, Func<GameManager, System.Collections.IEnumerator> talk = null, bool visible = true, float range = 44) { npcs.Add(new NpcDef { id = id, anim = anim, x = x, talk = talk, visible = visible, range = range }); return this; }
        // balok "?" dipukul dari bawah. isi: "coin" | "heart" | "potion" | "elixir" | id senjata
        public Builder Q(int x, int y, string what = "coin") { grid[y][x] = 'B'; bonus[x * 100 + y] = what; return this; }
        // pijakan bergerak: dx / dy = jarak tempuh dalam tile (dy positif = ke bawah, seperti baris grid), period = detik per bolak-balik
        public Builder Mover(int x, int y, int w, float dx, float dy, float period = 4) { movers.Add(new MoverDef { x = x, y = y, w = w, dx = dx, dy = dy, period = period }); return this; }
        // pintu rumah: room = id ruangan di StageDef.rooms (null = tidak bisa dimasuki), locked = teks bila terkunci
        public Builder Door(int x, string room, string locked = null) { doors.Add(new DoorDef { x = x, room = room, locked = locked }); return this; }
        public Builder Trigger(int x, Func<GameManager, System.Collections.IEnumerator> fn) { triggers.Add(new Trig { x = x, fn = fn }); return this; }
        public Builder Lever(int x, int y) { levers.Add(new Pt { x = x, y = y }); return this; }
        // warga yang berjalan-jalan di antara kolom x0..x1
        public Builder Walker(string id, string anim, int x0, int x1, float scale = 0.8f, Color? tint = null) { npcs.Add(new NpcDef { id = id, anim = anim, x = x0 + 1, walker = new[] { x0, x1 }, scale = scale, tint = tint ?? Color.white }); return this; }
        // air dangkal (tidak mematikan) di kolom x0..x1, baris y0..y1
        public Builder Water(int x0, int x1, int y0, int y1) { for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) grid[y][x] = 'w'; return this; }
        // kosongkan area untuk jalur parkour (hapus musuh, koin, props, pijakan & balok ? di area itu)
        public Builder Carve(int x0, int x1, char fill = '~')
        {
            Gap(x0, x1, fill);
            ents.RemoveAll(e => e.x >= x0 && e.x <= x1); coins.RemoveAll(c => c.x >= x0 && c.x <= x1);
            props.RemoveAll(p => p.x >= x0 && p.x <= x1); movers.RemoveAll(m => m.x >= x0 && m.x <= x1);
            var ks = new List<int>(bonus.Keys); foreach (var k in ks) { int bx = k / 100; if (bx >= x0 && bx <= x1) bonus.Remove(k); }
            return this;
        }
        // tiang batu dari dasar sampai baris top
        public Builder Pillar(int x, int top, int w = 1) => Block(x, top, w, rows - top);
        public Builder RemoveEnts(int x0, int x1) { ents.RemoveAll(e => e.x >= x0 && e.x <= x1); return this; }
        // ronde 13: perluas area. Stretch = salin isi kolom [from, from+n) lalu sisipkan di 'at'; Widen = sisipkan n kolom polos.
        void InsertCols(int at, int n, int from)
        {
            for (int y = 0; y < rows; y++)
            {
                var row = new char[cols + n];
                Array.Copy(grid[y], 0, row, 0, at);
                for (int i = 0; i < n; i++) row[at + i] = from >= 0 ? grid[y][from + i] : grid[y][at - 1];
                Array.Copy(grid[y], at, row, at + n, cols - at); grid[y] = row;
            }
            cols += n;
        }
        void ShiftAll(int at, int n)
        {
            for (int i = 0; i < ents.Count; i++) { var e = ents[i]; if (e.x >= at) { e.x += n; ents[i] = e; } }
            for (int i = 0; i < coins.Count; i++) { var c = coins[i]; if (c.x >= at) { c.x += n; coins[i] = c; } }
            for (int i = 0; i < levers.Count; i++) { var c = levers[i]; if (c.x >= at) { c.x += n; levers[i] = c; } }
            foreach (var p in props) if (p.x >= at) p.x += n;
            foreach (var d in npcs) { if (d.x >= at) d.x += n; if (d.walker != null) for (int k = 0; k < d.walker.Length; k++) if (d.walker[k] >= at) d.walker[k] += n; }
            foreach (var t in triggers) if (t.x >= at) t.x += n;
            foreach (var m in movers) if (m.x >= at) m.x += n;
            foreach (var d in doors) if (d.x >= at) d.x += n;
            var nb = new Dictionary<int, string>(); foreach (var kv in bonus) { int bx = kv.Key / 100, by = kv.Key % 100; nb[(bx >= at ? bx + n : bx) * 100 + by] = kv.Value; }
            bonus.Clear(); foreach (var kv in nb) bonus[kv.Key] = kv.Value;
            stretches.Add((at, n));
        }
        public Builder Stretch(int at, int from, int n)
        {
            var e2 = ents.FindAll(e => e.x >= from && e.x < from + n); var c2 = coins.FindAll(c => c.x >= from && c.x < from + n);
            var p2 = props.FindAll(p => p.x >= from && p.x < from + n); var m2 = movers.FindAll(m => m.x >= from && m.x < from + n);
            var b2 = new Dictionary<int, string>(); foreach (var kv in bonus) { int bx = kv.Key / 100; if (bx >= from && bx < from + n) b2[(bx - from + at) * 100 + kv.Key % 100] = kv.Value; }
            InsertCols(at, n, from); ShiftAll(at, n);
            foreach (var e in e2) ents.Add(new Ent { type = e.type, x = e.x - from + at, y = e.y });
            foreach (var c in c2) coins.Add(new Pt { x = c.x - from + at, y = c.y });
            foreach (var p in p2) props.Add(new Prop { name = p.name, x = p.x - from + at, yOff = p.yOff });
            foreach (var m in m2) movers.Add(new MoverDef { x = m.x - from + at, y = m.y, w = m.w, dx = m.dx, dy = m.dy, period = m.period });
            foreach (var kv in b2) bonus[kv.Key] = kv.Value;
            return this;
        }
        public Builder Widen(int at, int n) { InsertCols(at, n, -1); ShiftAll(at, n); return this; }
    }

    // ------------------------------------------------------------ level + chunk Tilemap
    public class Level
    {
        public readonly Builder B; public readonly int cols, rows; public bool gateOpen;
        public string interior, roomTitle; // diisi untuk ruangan dalam rumah ("workshop" / "clinic")
        public readonly Transform Root;
        readonly Dictionary<int, Tilemap> maps = new Dictionary<int, Tilemap>(); Tile blockQ, blockUsed; Tile[] woodTop, woodFill;
        public float W => cols; public float H => rows;
        readonly Transform root; readonly Grid grid; readonly Dictionary<int, GameObject> chunks = new Dictionary<int, GameObject>();
        readonly LinkedList<int> lru = new LinkedList<int>();
        // objek dekorasi (bangunan, bayangan, rumput) ikut di-cull per chunk: hanya yang terlihat di layar pemain yang aktif
        readonly List<(GameObject go, float x0, float x1)> culls = new List<(GameObject, float, float)>(); int cullC0 = -1, cullC1 = -1;
        public void AddCull(GameObject go, float x0, float x1) { culls.Add((go, x0, x1)); cullC0 = cullC1 = -1; }
        readonly Tile[] top = new Tile[4], fill = new Tile[4], one = new Tile[4]; Tile spike;
        readonly List<SpriteRenderer> gates = new List<SpriteRenderer>();
        readonly List<(SpriteRenderer sr, SpriteRenderer hi, int x)> liquids = new List<(SpriteRenderer, SpriteRenderer, int)>();

        public Level(Builder b, string tilesKey, string biome, Transform parent, string interiorKind = null)
        {
            B = b; cols = b.cols; rows = b.rows; interior = interiorKind;
            root = new GameObject("Level").transform; root.SetParent(parent, false); Root = root;
            grid = new GameObject("Grid").AddComponent<Grid>(); grid.transform.SetParent(root, false);
            var bg = Res.Bg(tilesKey); var tex = Res.Tex(bg.tiles);
            for (int v = 0; v < 4; v++)
            {
                top[v] = MakeTile(Sprite.Create(tex, new Rect(v * 32, 32, 32, 32), new Vector2(0.5f, 0.5f), 32f));
                fill[v] = MakeTile(Sprite.Create(tex, new Rect(v * 32, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f));
                one[v] = MakeTile(Sprite.Create(tex, new Rect(v * 32, 44, 32, 20), new Vector2(0.5f, 0.2f), 32f));
            }
            blockQ = MakeTile(BlockSprite(false)); blockUsed = MakeTile(BlockSprite(true));
            if (interior != null) { woodTop = new Tile[4]; woodFill = new Tile[4]; for (int v = 0; v < 4; v++) { woodTop[v] = MakeTile(WoodSprite(v, true)); woodFill[v] = MakeTile(WoodSprite(v, false)); } BuildInteriorWall(); }
            spike = MakeTile(Res.Pattern(new[] {
                "................", "...1.......1....", "...1...1...1...1", "..121..1..121..1", "..121.121.121.12", ".12221121.12221.",
                ".12221222.12221.", "1222221222122222", "2222222222222222" }, U.Hex("#c9ccd6"), U.Hex("#6d7080"), 16f, 0.889f));
            // warna lava / air per bioma
            Color c0 = U.Hex("#3b6fa8"), c1 = U.Hex("#86c1ff");
            if (biome == "ashen_mountain") { c0 = U.Hex("#c8401a"); c1 = U.Hex("#ffb040"); }
            else if (biome == "forgotten_ruins") { c0 = U.Hex("#2f7fa0"); c1 = U.Hex("#8fe3ff"); }
            else if (biome == "hollow_citadel") { c0 = U.Hex("#5a2a8a"); c1 = U.Hex("#c080ff"); }
            for (int r = 0; r < rows; r++) for (int x = 0; x < cols; x++)
            {
                char c = b.grid[r][x]; float uy = rows - 1 - r;
                if (c == '~')
                {
                    bool surf = r == 0 || b.grid[r - 1][x] != '~';
                    var sr = Quad(root, new Vector2(x + 0.5f, uy + (surf ? 0.375f : 0.5f)), new Vector2(1f, surf ? 0.75f : 1f), c0, 1);
                    SpriteRenderer hi = surf ? Quad(root, new Vector2(x + 0.5f, uy + 0.75f), new Vector2(1f, 0.12f), c1, 2) : null;
                    liquids.Add((sr, hi, x));
                }
                else if (c == 'w') // air jernih di parit tutorial: bisa direnangi, tidak mematikan
                {
                    bool surf = r == 0 || b.grid[r - 1][x] != 'w';
                    var sr = Quad(root, new Vector2(x + 0.5f, uy + (surf ? 0.4f : 0.5f)), new Vector2(1f, surf ? 0.8f : 1f), new Color(60 / 255f, 140 / 255f, 210 / 255f, 0.55f), 25);
                    SpriteRenderer hi = surf ? Quad(root, new Vector2(x + 0.5f, uy + 0.75f), new Vector2(1f, 0.1f), new Color(190 / 255f, 235 / 255f, 1f, 0.85f), 26) : null;
                    liquids.Add((sr, hi, x));
                }
                else if (c == 'G') gates.Add(Quad(root, new Vector2(x + 0.5f, uy + 0.5f), new Vector2(0.75f, 1f), U.Hex("#4a5064"), 2));
            }
        }
        // ---- balok "?" dan balok terpakai (digambar dengan kode, 16x16)
        static Sprite BlockSprite(bool used)
        {
            var t = new Texture2D(16, 16) { filterMode = FilterMode.Point };
            Color edge = used ? U.Hex("#4a3a2a") : U.Hex("#7a4a10"), face = used ? U.Hex("#8a7058") : U.Hex("#e8a020"), hi = used ? U.Hex("#a08870") : U.Hex("#ffd060"), mark = U.Hex("#fff4c0");
            string[] q = { "..1111..", ".11..11.", "......11", "....111.", "...11...", "...11...", "........", "...11..." };
            for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++)
            {
                int ry = 15 - y; Color c = face;
                if (x == 0 || ry == 0 || x == 15 || ry == 15) c = edge; else if (x == 1 || ry == 1) c = hi;
                if (!used && x >= 4 && x < 12 && ry >= 4 && ry < 12 && q[ry - 4][x - 4] == '1') c = mark;
                if ((x == 2 || x == 13) && (ry == 2 || ry == 13)) c = edge;
                t.SetPixel(x, y, c);
            }
            t.Apply(); return Sprite.Create(t, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
        }
        // ---- lantai kayu untuk ruangan dalam rumah
        static Sprite WoodSprite(int v, bool top)
        {
            var t = new Texture2D(16, 16) { filterMode = FilterMode.Point };
            Color a = U.Hex("#8a5a34"), b = U.Hex("#6e4628"), line = U.Hex("#4a2e1a"), hi = U.Hex("#b07a48");
            for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++)
            {
                int ry = 15 - y; Color c = ((ry / 4) % 2 == 0) ? a : b;
                if (ry % 4 == 3) c = line; if (((x + v * 5 + (ry / 4) * 7) % 16) == 0) c = line;
                if (top && ry == 0) c = hi; if (!top) c = Color.Lerp(c, Color.black, 0.25f);
                t.SetPixel(x, y, c);
            }
            t.Apply(); return Sprite.Create(t, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
        }
        // ---- dinding ruangan (kayu + jendela), menutupi latar parallax
        void BuildInteriorWall()
        {
            float wallTop = rows, floorY = rows - 13; bool clinic = interior == "clinic" || interior == "lila" || interior == "neighbor";
            Quad(root, new Vector2(cols / 2f, rows / 2f), new Vector2(cols + 80, rows + 10), U.Hex("#0a0812"), -60);
            Quad(root, new Vector2(cols / 2f, (wallTop + floorY) / 2f), new Vector2(cols, wallTop - floorY), clinic ? U.Hex("#e8dcc0") : U.Hex("#a87850"), -50);
            for (int x = 0; x < cols; x += 2) Quad(root, new Vector2(x + 1f, (wallTop + floorY) / 2f), new Vector2(0.06f, wallTop - floorY), clinic ? U.Hex("#d0c0a0") : U.Hex("#8a5e3c"), -49);
            for (int x = 0; x <= cols; x += 8) Quad(root, new Vector2(x + 0.25f, (wallTop + floorY) / 2f), new Vector2(0.5f, wallTop - floorY), U.Hex("#5a3a22"), -48);
            Quad(root, new Vector2(cols / 2f, floorY + 8.5f), new Vector2(cols, 0.5f), U.Hex("#5a3a22"), -48);
            Quad(root, new Vector2(cols / 2f, wallTop - 0.75f), new Vector2(cols, 1.5f), U.Hex("#3a2414"), -48);
            for (int x = 5; x < cols - 2; x += 8)
            {
                Quad(root, new Vector2(x, floorY + 5f), new Vector2(3f, 3f), U.Hex("#5a3a22"), -47);
                windows.Add(Quad(root, new Vector2(x, floorY + 5f), new Vector2(2.5f, 2.5f), U.Hex("#9ad0ff"), -46));
                Quad(root, new Vector2(x, floorY + 5f), new Vector2(0.15f, 2.5f), U.Hex("#5a3a22"), -45);
                Quad(root, new Vector2(x, floorY + 5f), new Vector2(2.5f, 0.15f), U.Hex("#5a3a22"), -45);
            }
            nightShade = Quad(root, new Vector2(cols / 2f, rows / 2f), new Vector2(cols + 80, rows + 10), new Color(10 / 255f, 16 / 255f, 48 / 255f, 0.5f), 35);
            nightShade.enabled = false;
        }
        readonly List<SpriteRenderer> windows = new List<SpriteRenderer>(); SpriteRenderer nightShade;
        public void SetNight(bool night)
        {
            foreach (var w in windows) w.color = night ? U.Hex("#1a2850") : U.Hex("#9ad0ff");
            if (nightShade != null) nightShade.enabled = night;
        }
        static Tile MakeTile(Sprite s) { var t = ScriptableObject.CreateInstance<Tile>(); t.sprite = s; t.colliderType = Tile.ColliderType.None; return t; }
        public static SpriteRenderer Quad(Transform parent, Vector2 pos, Vector2 size, Color c, int order)
        {
            var go = new GameObject("q"); go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = new Vector3(size.x, size.y, 1);
            var sr = Res.SR(go); sr.sprite = Res.White; sr.color = c; sr.sortingOrder = order; return sr;
        }

        // ---- akses grid (tyU = baris dari bawah)
        public char At(int tx, int tyU)
        {
            if (tyU >= rows || tyU < 0) return '.';
            if (tx < 0 || tx >= cols) return '#';
            return B.grid[rows - 1 - tyU][tx];
        }
        public bool Solid(int tx, int tyU) { char c = At(tx, tyU); return c == '#' || c == 'B' || c == 'U' || (c == 'G' && !gateOpen); }
        public void SetTile(int tx, int tyU, char c)
        {
            B.grid[rows - 1 - tyU][tx] = c;
            if (maps.TryGetValue(tx / K.CHUNK, out var tm) && tm != null) tm.SetTile(new Vector3Int(tx, tyU, 0), TileFor(tx, rows - 1 - tyU));
        }
        public bool OneWay(int tx, int tyU) => At(tx, tyU) == '=';
        public float SurfaceY(int tx)
        {
            tx = Mathf.Clamp(tx, 0, cols - 1);
            for (int r = 0; r < rows; r++) if (B.grid[r][tx] == '#') return rows - r;
            return -4f;
        }
        public Sprite OneWaySprite(int v) => one[v & 3].sprite;
        public void OpenGate() { gateOpen = true; foreach (var g in gates) g.gameObject.SetActive(false); }

        // ---- chunk: dibangun saat kamera mendekat, dinonaktifkan saat jauh (maks 8 di memori)
        public void UpdateChunks(float camLeft, float viewW, float t)
        {
            int c0 = Mathf.Max(0, Mathf.FloorToInt((camLeft - 4) / K.CHUNK)), c1 = Mathf.FloorToInt((camLeft + viewW + 4) / K.CHUNK);
            foreach (var kv in chunks) kv.Value.SetActive(kv.Key >= c0 && kv.Key <= c1);
            if (c0 != cullC0 || c1 != cullC1)
            {
                cullC0 = c0; cullC1 = c1; float vx0 = c0 * K.CHUNK, vx1 = (c1 + 1) * K.CHUNK;
                foreach (var c in culls) if (c.go != null) { bool on = c.x1 >= vx0 && c.x0 <= vx1; if (c.go.activeSelf != on) c.go.SetActive(on); }
            }
            for (int ci = c0; ci <= c1; ci++) if (ci * K.CHUNK < cols && !chunks.ContainsKey(ci)) BuildChunk(ci);
            while (chunks.Count > 8)
            {
                int old = lru.First.Value; lru.RemoveFirst();
                if (old >= c0 && old <= c1) { lru.AddLast(old); continue; }
                UnityEngine.Object.Destroy(chunks[old]); chunks.Remove(old); maps.Remove(old);
            }
            // animasi permukaan lava/air
            foreach (var l in liquids)
                if (l.hi != null) { var p = l.hi.transform.localPosition; p.y = Mathf.Floor(p.y) + 0.75f + Mathf.Sin(t * 3 + l.x) * 0.08f; l.hi.transform.localPosition = p; }
        }
        Tile TileFor(int tx, int r)
        {
            char c = B.grid[r][tx]; int v = (tx * 7 + r * 3) & 3;
            if (c == '#') { bool f = r > 0 && B.grid[r - 1][tx] == '#'; return interior != null ? (f ? woodFill[v] : woodTop[v]) : (f ? fill[v] : top[v]); }
            if (c == '=') return one[v];
            if (c == '^') return spike;
            if (c == 'B') return blockQ;
            if (c == 'U') return blockUsed;
            return null;
        }
        void BuildChunk(int ci)
        {
            var go = new GameObject("Chunk_" + ci); go.transform.SetParent(grid.transform, false);
            var tm = go.AddComponent<Tilemap>(); var tr = go.AddComponent<TilemapRenderer>(); tr.sortingOrder = 0; if (Res.SpriteMat != null) tr.sharedMaterial = Res.SpriteMat;
            tr.mode = TilemapRenderer.Mode.Chunk; // batch per chunk = draw call minimal
            var pos = new List<Vector3Int>(); var tiles = new List<TileBase>();
            for (int lx = 0; lx < K.CHUNK; lx++)
            {
                int tx = ci * K.CHUNK + lx; if (tx >= cols) break;
                for (int r = 0; r < rows; r++)
                {
                    var t = TileFor(tx, r);
                    if (t != null) { pos.Add(new Vector3Int(tx, rows - 1 - r, 0)); tiles.Add(t); }
                }
            }
            tm.SetTiles(pos.ToArray(), tiles.ToArray());
            chunks[ci] = go; maps[ci] = tm; lru.AddLast(ci);
        }
        public void Destroy() { UnityEngine.Object.Destroy(root.gameObject); }
    }

    // ------------------------------------------------------------ latar parallax (4 lapis, tiap lapis 2 salinan)
    public class Parallax
    {
        readonly Transform root; readonly SpriteRenderer[,] srs = new SpriteRenderer[4, 2];
        static readonly float[] F = { 0.02f, 0.12f, 0.3f, 0.55f };
        const float LW = 3240f / 32f; // lebar lapis dalam unit
        string key;
        public Parallax(Transform parent)
        {
            root = new GameObject("Parallax").transform; root.SetParent(parent, false);
            for (int i = 0; i < 4; i++) for (int k = 0; k < 2; k++)
            {
                var go = new GameObject($"L{i}_{k}"); go.transform.SetParent(root, false);
                var sr = Res.SR(go); sr.sortingOrder = -100 + i; srs[i, k] = sr;
            }
        }
        public void SetVisible(bool v) { if (root.gameObject.activeSelf != v) root.gameObject.SetActive(v); }
        public Transform Root => root.parent;
        bool hidden; // aula dalam ruangan menggantikan lapisan langit/hutan
        public void Hide(bool h) { if (h == hidden) return; hidden = h; for (int i = 0; i < 4; i++) for (int k = 0; k < 2; k++) srs[i, k].enabled = !h; }
        public void Set(string bgKey)
        {
            if (key == bgKey) return; key = bgKey; var b = Res.Bg(bgKey); if (b == null) return;
            for (int i = 0; i < 4; i++) { var s = i < 3 && i < b.layers.Length ? Res.BgLayer(b.layers[i]) : null; /* lapis ke-4 (rumah melayang) dibuang */ srs[i, 0].sprite = s; srs[i, 1].sprite = s; }
        }
        public void Update(float camLeft, float camBottom, float viewH)
        {
            for (int i = 0; i < 4; i++)
            {
                float off = -((camLeft * F[i]) % LW); if (off > 0) off -= LW;
                float sy = 1f;
                if (i == 0 && viewH > 16.875f) sy = viewH / 16.875f; // langit menutup layar tinggi
                for (int k = 0; k < 2; k++) { srs[i, k].transform.position = new Vector3(camLeft + off + k * LW, camBottom, 0); srs[i, k].transform.localScale = new Vector3(1, sy, 1); }
            }
        }
    }

    // ------------------------------------------------------------ pijakan bergerak (Aren ikut terbawa saat berdiri di atasnya)
    public class Mover
    {
        public float x, x0, y0, w, dx, dy, period, t, mx, my, top; public Transform tr; public bool gone, temp;
        public float Top => top;
        protected Mover() { }
        public Mover(Builder.MoverDef d, Level L, Transform parent)
        {
            x0 = d.x; w = d.w; dx = d.dx; dy = -d.dy; period = d.period; y0 = L.rows - d.y; x = x0; top = y0;
            tr = new GameObject("Mover").transform; tr.SetParent(parent, false);
            for (int i = 0; i < d.w; i++)
            {
                var go = new GameObject("t"); go.transform.SetParent(tr, false); go.transform.localPosition = new Vector3(i + 0.5f, -0.5f, 0);
                var sr = Res.SR(go); sr.sprite = L.OneWaySprite(i); sr.sortingOrder = 1;
            }
            Level.Quad(tr, new Vector2(w / 2f, -0.66f), new Vector2(w, 2 * K.PX), new Color(0, 0, 0, 0.35f), 1);
            Level.Quad(tr, new Vector2(0.2f, -0.25f), new Vector2(2 * K.PX, 2 * K.PX), U.Hex("#e0c060"), 2);
            Level.Quad(tr, new Vector2(w - 0.2f, -0.25f), new Vector2(2 * K.PX, 2 * K.PX), U.Hex("#e0c060"), 2);
            tr.localPosition = new Vector3(x, top, 0);
        }
        public virtual void Tick(float dt)
        {
            t += dt; float k = (1 - Mathf.Cos(t / period * Mathf.PI * 2)) / 2;
            float nx = x0 + dx * k, ny = y0 + dy * k; mx = nx - x; my = ny - top; x = nx; top = ny;
        }
        public virtual void Render() { tr.localPosition = new Vector3(Mathf.Round(x * 16) / 16f, Mathf.Round(top * 16) / 16f, 0); }
    }

    // pijakan sementara yang muncul dari lantai saat boss memakai serangan lantai (parkour untuk menghindar)
    public class RisePlat : Mover
    {
        readonly float yTop, floor, life, dxp; float age; readonly SpriteRenderer warn;
        public RisePlat(Level L, Transform parent, float x, float yTop, int wTiles, float life, float dxp, float period)
        {
            temp = true; this.x = x0 = x; this.yTop = yTop; floor = L.rows - 13 - 0.4f; top = floor; w = wTiles; this.life = life; this.dxp = dxp; this.period = period;
            tr = new GameObject("RisePlat").transform; tr.SetParent(parent, false);
            for (int i = 0; i < wTiles; i++)
            {
                var go = new GameObject("t"); go.transform.SetParent(tr, false); go.transform.localPosition = new Vector3(i + 0.5f, -0.5f, 0);
                var sr = Res.SR(go); sr.sprite = L.OneWaySprite(i); sr.sortingOrder = 1;
            }
            Level.Quad(tr, new Vector2(w / 2f, -0.66f), new Vector2(w, 2 * K.PX), new Color(0, 0, 0, 0.35f), 1);
            warn = Level.Quad(tr, new Vector2(w / 2f, -0.3f), new Vector2(w, 10 * K.PX), new Color(1, 0.3f, 0.25f, 0.45f), 2); warn.enabled = false;
            tr.localPosition = new Vector3(x, top, 0);
        }
        public override void Tick(float dt)
        {
            age += dt; float ox = x, oy = top;
            float rise = Mathf.Min(1, age / 0.6f), sink = Mathf.Clamp01((age - life) / 0.6f), k = rise * (1 - sink);
            top = floor + (yTop - floor) * (k * k * (3 - 2 * k));
            x = x0 + (dxp != 0 ? Mathf.Sin(age * Mathf.PI * 2 / period) * dxp : 0);
            mx = x - ox; my = top - oy; if (age > life + 0.6f) gone = true;
            warn.enabled = age > life - 0.8f && Mathf.FloorToInt(age * 10) % 2 == 1;
        }
    }

    // ------------------------------------------------------------ fisika kinematik berbasis tile
    public class Body
    {
        public float x, y, w, h, vx, vy, gmul = 1f; public bool onGround, drop, rideMovers; public int hitWall;
        public bool bumped; public int bumpX, bumpY; public Mover onMover; // bumped = kepala membentur tile (untuk balok "?")
        public float Top => y + h; public float CY => y + h * 0.5f;
    }
    public struct Box { public float x0, y0, x1, y1; public Box(float a, float b, float c, float d) { x0 = a; y0 = b; x1 = c; y1 = d; } }

    public static class Phys
    {
        const float E = 0.001f;
        public static List<Mover> Movers = new List<Mover>(); // pijakan bergerak di area aktif
        public static void Move(Level L, Body b, float dt, bool gravity = true)
        {
            b.hitWall = 0; b.bumped = false; b.onMover = null;
            b.x += b.vx * dt;
            int ty0 = Mathf.FloorToInt(b.y + E), ty1 = Mathf.FloorToInt(b.y + b.h - E);
            if (b.vx > 0)
            {
                int tx = Mathf.FloorToInt(b.x + b.w / 2);
                for (int ty = ty0; ty <= ty1; ty++) if (L.Solid(tx, ty)) { b.x = tx - b.w / 2 - E; b.vx = 0; b.hitWall = 1; break; }
            }
            else if (b.vx < 0)
            {
                int tx = Mathf.FloorToInt(b.x - b.w / 2);
                for (int ty = ty0; ty <= ty1; ty++) if (L.Solid(tx, ty)) { b.x = tx + 1 + b.w / 2 + E; b.vx = 0; b.hitWall = -1; break; }
            }
            if (gravity) b.vy = Mathf.Max(b.vy - K.GRAV * b.gmul * dt, -430f * K.PX);
            float py = b.y; b.y += b.vy * dt; b.onGround = false;
            int tx0 = Mathf.FloorToInt(b.x - b.w / 2 + K.PX), tx1 = Mathf.FloorToInt(b.x + b.w / 2 - K.PX);
            if (b.vy <= 0)
            {
                int ty = Mathf.FloorToInt(b.y);
                for (int tx = tx0; tx <= tx1; tx++)
                    if (L.Solid(tx, ty) || (L.OneWay(tx, ty) && py >= ty + 1 - 0.03f && !b.drop)) { b.y = ty + 1; b.vy = 0; b.onGround = true; break; }
                if (!b.onGround && b.rideMovers && !b.drop)
                    foreach (var m in Movers)
                        if (py >= m.Top - 0.04f - Mathf.Max(0, -m.my) && b.y <= m.Top && b.x > m.x - 5 * K.PX && b.x < m.x + m.w + 5 * K.PX) { b.y = m.Top; b.vy = 0; b.onGround = true; b.onMover = m; break; }
            }
            else
            {
                int ty = Mathf.FloorToInt(b.y + b.h);
                int best = -1; float bd = 99;
                for (int tx = tx0; tx <= tx1; tx++) if (L.Solid(tx, ty)) { float d = Mathf.Abs(tx + 0.5f - b.x); if (d < bd) { bd = d; best = tx; } }
                if (best >= 0) { b.y = ty - b.h; b.vy = 0; b.bumped = true; b.bumpX = best; b.bumpY = ty; }
            }
        }
        public static bool Overlap(Body a, Body b) => Mathf.Abs(a.x - b.x) * 2 < a.w + b.w && a.y < b.Top && b.y < a.Top;
        public static bool Hit(Box box, Body b) => box.x0 < b.x + b.w / 2 && box.x1 > b.x - b.w / 2 && box.y0 < b.Top && box.y1 > b.y;
    }
}
