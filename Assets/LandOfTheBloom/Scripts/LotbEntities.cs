// =====================================================================
// LAND OF THE BLOOM — entitas: Aren, musuh, boss, pasukan, NPC, item, partikel
// Semua angka kecepatan/ukuran ditulis dalam piksel lalu dikali K.PX.
// =====================================================================
using System.Collections.Generic;
using UnityEngine;

namespace LandOfTheBloom
{
    public abstract class Actor : Body
    {
        protected const float P = K.PX;
        public GameObject go; public SpriteRenderer sr; public string animName, anim = "idle", state = "move";
        public float animT, face = 1, scale = 1, hitT; public bool remove; public int lastHit = -1;
        protected Actor(string name, string animName, int order)
        {
            this.animName = animName;
            go = new GameObject(name); go.transform.SetParent(GameManager.I.SpawnParent, false);
            sr = Res.SR(go); sr.sortingOrder = order;
        }
        public void SetAnim(string a) { if (anim != a) { anim = a; animT = 0; } }
        public float Dur(string a) { var c = Res.Clip(animName, a); return c != null ? c.Duration : 0.5f; }
        public virtual void Render()
        {
            var c = Res.Clip(animName, anim); if (c != null) sr.sprite = c.At(animT);
            sr.flipX = face < 0;
            go.transform.position = new Vector3(Mathf.Round(x * 16) / 16f, Mathf.Round(y * 16) / 16f, 0);
            go.transform.localScale = new Vector3(scale, scale, 1);
            sr.color = new Color(1, 1, 1, hitT > 0 ? 0.5f : 1f);
        }
        public virtual void Hurt(int dmg, float dir, GameManager g) { }
        public virtual bool Hittable => false;
        public abstract void Tick(float dt, GameManager g);
        public virtual void Kill() { if (go != null) Object.Destroy(go); }
    }

    // ------------------------------------------------------------ kombo
    // tiap tahap kombo punya gaya sendiri: tebasan mendatar, tebasan naik (+lompat kecil), putaran badai
    public struct ComboDef { public string name, an, cast; public float dur, hit0, hit1, lunge, reach, top, back, kb, fx; public int bonus, sk, shoot; public bool slam, charge; public bool Melee => hit1 > 0; }
    public static class Combo
    {
        public static readonly ComboDef[] T = {
            new ComboDef { name = "Tebasan Mendatar", dur = 0.32f, hit0 = 0.03f, hit1 = 0.15f, lunge = 90,  reach = 36, top = 36, back = 0,  bonus = 0, kb = 1f,   fx = 0.24f },
            new ComboDef { name = "Tebasan Naik",     dur = 0.36f, hit0 = 0.04f, hit1 = 0.18f, lunge = 130, reach = 34, top = 56, back = 4,  bonus = 0, kb = 1.4f, fx = 0.26f },
            new ComboDef { name = "Putaran Badai",    dur = 0.5f,  hit0 = 0.05f, hit1 = 0.3f,  lunge = 170, reach = 40, top = 46, back = 40, bonus = 1, kb = 2f,   fx = 0.4f },
        };
        // kombo per gaya senjata (sk = jenis kilatan, an = animasi Aren)
        static ComboDef M(float dur, float h0, float h1, float lunge, float reach, float top, float back, int bonus, float kb, float fx, int sk, string an) =>
            new ComboDef { dur = dur, hit0 = h0, hit1 = h1, lunge = lunge, reach = reach, top = top, back = back, bonus = bonus, kb = kb, fx = fx, sk = sk, an = an };
        static Dictionary<string, ComboDef[]> styles;
        public static ComboDef[] For(string weapon)
        {
            if (styles == null)
            {
                styles = new Dictionary<string, ComboDef[]>();
                var sw = new ComboDef[3]; for (int i = 0; i < 3; i++) { sw[i] = T[i]; sw[i].sk = i; sw[i].an = i == 0 ? "atk" : i == 1 ? "combo2" : "combo3"; }
                styles["sword"] = sw;
                styles["dagger"] = new[] { M(0.17f, 0.01f, 0.09f, 120, 28, 34, 0, 0, 0.5f, 0.14f, 6, "atk"), M(0.17f, 0.01f, 0.09f, 120, 28, 34, 0, 0, 0.5f, 0.14f, 6, "combo2"),
                    M(0.17f, 0.01f, 0.09f, 140, 30, 34, 0, 0, 0.6f, 0.14f, 6, "atk"), M(0.34f, 0.03f, 0.2f, 260, 34, 40, 10, 1, 1.6f, 0.3f, 2, "combo3") };
                var hv3 = M(0.75f, 0.3f, 0.48f, 30, 52, 60, 30, 2, 3.5f, 0.4f, 8, "combo3"); hv3.slam = true;
                styles["heavy"] = new[] { M(0.5f, 0.18f, 0.32f, 40, 44, 50, 6, 0, 2.4f, 0.34f, 7, "combo2"), M(0.55f, 0.2f, 0.36f, 60, 46, 56, 10, 0, 2.8f, 0.36f, 7, "atk"), hv3 };
                var sp3 = M(0.5f, 0.04f, 0.34f, 320, 52, 34, 0, 1, 2.2f, 0.34f, 5, "combo3"); sp3.charge = true;
                styles["spear"] = new[] { M(0.3f, 0.05f, 0.16f, 70, 46, 30, 0, 0, 1.2f, 0.2f, 5, "atk"), M(0.3f, 0.05f, 0.16f, 90, 48, 34, 0, 0, 1.2f, 0.2f, 5, "atk"), sp3 };
                styles["bow"] = new[] { new ComboDef { dur = 0.32f, shoot = 1, an = "atk", sk = -1 }, new ComboDef { dur = 0.32f, shoot = 1, an = "atk", sk = -1 }, new ComboDef { dur = 0.5f, shoot = 3, an = "combo2", sk = -1 } };
                styles["staff"] = new[] { new ComboDef { dur = 0.36f, cast = "orb", an = "atk", sk = -1 }, new ComboDef { dur = 0.36f, cast = "orb", an = "combo2", sk = -1 }, new ComboDef { dur = 0.6f, cast = "burst", an = "combo3", sk = -1 } };
            }
            var W = Story.Items.TryGetValue(weapon, out var it) && it.isWeapon ? it : Story.Items["wood"];
            return styles.TryGetValue(W.type ?? "sword", out var arr) ? arr : styles["sword"];
        }
        static Sprite crescO, crescI, streak;
        // bulan sabit meruncing di kedua ujung, menghadap kanan (sudut 0), jari-jari 30 px
        static Sprite Crescent(float wv)
        {
            int N = 64; var t = new Texture2D(N, N); t.filterMode = FilterMode.Point; float R = 30, c = 31.5f;
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float dx = x - c, dy = y - c; bool on = dx * dx + dy * dy < R * R && (dx + wv) * (dx + wv) + dy * dy > R * R && Mathf.Abs(Mathf.Atan2(dy, dx)) < 1.35f;
                t.SetPixel(x, y, on ? Color.white : Color.clear);
            }
            t.Apply(); return Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 16f);
        }
        static Sprite Streak()
        {
            int W = 46, H = 7; var t = new Texture2D(W, H); t.filterMode = FilterMode.Point;
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float u = Mathf.Abs(x - (W - 1) / 2f) / (W / 2f), v = Mathf.Abs(y - 3) / 3.5f;
                t.SetPixel(x, y, u + v < 1 ? (y == 3 && u < 0.7f ? Color.white : new Color(1, 1, 1, 0.99f)) : Color.clear);
            }
            t.Apply(); return Sprite.Create(t, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 16f);
        }
        public static Sprite Outer => crescO != null ? crescO : (crescO = Crescent(12));
        public static Sprite Inner => crescI != null ? crescI : (crescI = Crescent(6));
        public static Sprite StreakS => streak != null ? streak : (streak = Streak());
    }
    // satu kilatan tebasan: root (posisi + arah hadap) > pivot (geser/putar) > squash (pipih) > dua bulan sabit berputar
    public class SlashFx
    {
        public int k; public float t, life, face, ang, oy; public Color col;
        public Transform root, pivot, squash; public Transform[] spin = new Transform[2]; public SpriteRenderer[] o = new SpriteRenderer[2], i = new SpriteRenderer[2];
        public SlashFx(int k, float life, float face, Color col, float ang = 0, float oy = 0)
        {
            this.k = k; this.life = life; this.face = face; this.col = col; this.ang = ang; this.oy = oy;
            root = new GameObject("Slash").transform; root.SetParent(GameManager.I.SpawnParent, false);
            pivot = new GameObject("p").transform; pivot.SetParent(root, false);
            squash = new GameObject("s").transform; squash.SetParent(pivot, false);
            int n = k == 2 || k == 6 ? 2 : 1; bool streakK = k == 3 || k == 5 || k == 6;
            for (int j = 0; j < n; j++)
            {
                spin[j] = new GameObject("c").transform; spin[j].SetParent(squash, false);
                var a = new GameObject("o"); a.transform.SetParent(spin[j], false); o[j] = Res.SR(a); o[j].sortingOrder = 21;
                o[j].sprite = streakK ? Combo.StreakS : Combo.Outer;
                if (!streakK) { var b = new GameObject("i"); b.transform.SetParent(spin[j], false); i[j] = Res.SR(b); i[j].sprite = Combo.Inner; i[j].sortingOrder = 22; }
            }
        }
        // posisi di sekitar kaki pemain; ukuran mengikuti jangkauan senjata
        public void Update(float px, float py, float reach, bool vis)
        {
            const float P = K.PX; float q = t / life, a = Mathf.Max(0, 1 - q * q), R = 30 + reach * 0.7f, sc = R / 30f;
            root.position = new Vector3(px, py, 0); root.localScale = new Vector3(face, 1, 1);
            if (k == 0)
            {
                pivot.localPosition = new Vector3(6 * P, 18 * P, 0); pivot.localRotation = Quaternion.Euler(0, 0, -0.15f * Mathf.Rad2Deg);
                squash.localScale = new Vector3(sc, 0.5f * sc, 1);
                spin[0].localRotation = Quaternion.Euler(0, 0, (0.2f - 1.2f * q) * Mathf.Rad2Deg);
            }
            else if (k == 1)
            {
                pivot.localPosition = new Vector3(2 * P, 24 * P, 0); pivot.localRotation = Quaternion.Euler(0, 0, 0.9f * Mathf.Rad2Deg);
                squash.localScale = new Vector3(sc * 1.05f, 0.6f * sc, 1);
                spin[0].localRotation = Quaternion.Euler(0, 0, (-0.05f + 1.2f * q) * Mathf.Rad2Deg);
            }
            else if (k == 2)
            {
                float rs = (R + q * 12) / 30f, rot = q * Mathf.PI * 4;
                pivot.localPosition = new Vector3(0, 18 * P, 0); pivot.localRotation = Quaternion.identity;
                squash.localScale = new Vector3(1.15f * rs, 0.42f * rs, 1);
                for (int j = 0; j < 2; j++) spin[j].localRotation = Quaternion.Euler(0, 0, -(rot + j * Mathf.PI + 1.4f) * Mathf.Rad2Deg);
            }
            else if (k == 5)   // tusukan tombak: garis panjang yang menjulur
            {
                float L = (40 + reach * 0.9f) / 46f, ext = Mathf.Sin(Mathf.Min(1, q * 1.6f) * Mathf.PI);
                pivot.localPosition = new Vector3((6 + 23 * L * ext) * P, 18 * P, 0); pivot.localRotation = Quaternion.identity;
                squash.localScale = new Vector3(Mathf.Max(0.05f, L * ext), 0.9f, 1);
            }
            else if (k == 6)   // belati: dua goresan silang kecil
            {
                pivot.localPosition = new Vector3(22 * P, 20 * P, 0); pivot.localRotation = Quaternion.Euler(0, 0, -(ang + 0.6f) * Mathf.Rad2Deg);
                squash.localScale = new Vector3(0.6f * (1 - q * 0.4f), 0.6f, 1);
                if (spin[1] != null) spin[1].localRotation = Quaternion.Euler(0, 0, -80);
            }
            else if (k == 7 || k == 8)   // senjata berat: busur lebar dari atas ke bawah (8 = hantaman tanah)
            {
                pivot.localPosition = new Vector3((k == 8 ? 10 : 4) * P, (k == 8 ? 24 : 22) * P, 0); pivot.localRotation = Quaternion.identity;
                float sc2 = (R + (k == 8 ? 12 : 8)) / 30f; squash.localScale = new Vector3(sc2, 0.85f * sc2, 1);
                spin[0].localRotation = Quaternion.Euler(0, 0, (1.2f - (k == 8 ? Mathf.Min(1, q * 2) * 2.6f : q * 2.4f)) * Mathf.Rad2Deg);
            }
            else
            {
                pivot.localPosition = new Vector3(26 * P, (20 - oy) * P, 0); pivot.localRotation = Quaternion.Euler(0, 0, -ang * Mathf.Rad2Deg);
                squash.localScale = new Vector3(1 - q * 0.3f, 1, 1);
            }
            for (int j = 0; j < 2; j++)
            {
                if (o[j] != null) { var c = col; c.a = (k == 3 || k == 5 || k == 6 ? 1f : 0.85f) * a; o[j].color = c; o[j].enabled = vis; }
                if (i[j] != null) { i[j].color = new Color(1, 1, 1, 0.95f * a); i[j].enabled = vis; }
            }
        }
        public void Kill() { if (root != null) Object.Destroy(root.gameObject); }
    }

    // ------------------------------------------------------------ Aren
    // Gerakan: lari, double jump, dash (ketuk Shift), slide (↓ + Shift), wall slide / wall jump,
    // kombo 3 serangan. Animasi tambahan diracik dari frame Male Hero Free.
    public class Player : Actor
    {
        public int hp = 5, maxHp = 5, atkId, combo, airJumps = 1, airDash = 1, doubleJumps, dashes;
        public float spinT, flurryT, flurryTick; public int flurryN;
        public readonly List<SlashFx> slashes = new List<SlashFx>();
        public float atkT, invT, hurtT, coyote, jumpBuf, runTime, safeT, dashT, dashCd, dashDir = 1, slideT, wallLock, turnT, climbT, trailT;
        public Mover standMover; public bool frozen, dead, inWater, chainOk; public float? autoX; public Vector2 safe; public string weapon = "wood";
        public int wall; public Ledge hang;
        public struct Ledge { public bool on; public int tx, dir; public float top; }
        readonly List<SpriteRenderer> ghosts = new List<SpriteRenderer>(); readonly List<float> ghostLife = new List<float>();
        public Player(float x, float y) : base("Aren", "hero", 20)
        {
            this.x = x; this.y = y; w = 12 * P; h = 34 * P; safe = new Vector2(x, y); rideMovers = true;
            go.transform.SetParent(GameManager.I.world, false); // Aren tetap ada saat pindah ruangan
        }
        public ItemDef Weapon => Story.Items.TryGetValue(weapon, out var it) && it.isWeapon ? it : Story.Items["wood"];
        public bool Attacking => atkT > 0;
        public bool Dashing => dashT > 0;
        public ComboDef CurCombo { get { var a = Combo.For(weapon); return a[Mathf.Clamp(combo, 0, a.Length - 1)]; } }
        public Box? AttackBox()
        {
            if (flurryT > 0) { float rf = (40 + Mathf.Max(0, Weapon.reach) * 0.6f) * P; return new Box(face > 0 ? x - 6 * P : x - rf, y - 2 * P, face > 0 ? x + rf : x + 6 * P, y + 44 * P); }
            var C = CurCombo; if (!C.Melee) return null; float t = C.dur - atkT; if (atkT <= 0 || t < C.hit0 || t > C.hit1) return null;
            float r = (C.reach + Weapon.reach) * P, back = C.back * P;
            float x0 = face > 0 ? x - back : x - r, x1 = face > 0 ? x + r : x + back;
            return new Box(x0, y - 2 * P, x1, y + C.top * P);
        }
        public int AttackDmg => flurryT > 0 ? Mathf.Max(1, Story.WeaponDmg(weapon) - (Weapon.type == "heavy" ? 1 : 0)) : Story.WeaponDmg(weapon) + CurCombo.bonus;
        bool slamDone;
        public float AttackKb => flurryT > 0 ? 1f : CurCombo.kb;
        public void StartFlurry() { flurryT = 0.6f; flurryTick = 0; flurryN = 0; atkT = 0; dashT = 0; if (slideT > 0) EndSlide(); }
        bool SolidAt(Level L, float px, float py) => L.Solid(Mathf.FloorToInt(px), Mathf.FloorToInt(py));
        bool WallSide(Level L, int dir) { float wx = x + dir * (w / 2 + 1.5f * P); return SolidAt(L, wx, y + 8 * P) && SolidAt(L, wx, y + 26 * P); }
        // tepian untuk bergantung: tile padat di depan, ruang kosong di atasnya, sejajar tangan
        Ledge FindLedge(Level L, int dir)
        {
            int tx = Mathf.FloorToInt(x + dir * (w / 2 + 2 * P)); float hand = y + h - 2 * P;
            int r0 = Mathf.RoundToInt(hand) - 1;
            for (int r = r0; r >= r0 - 1; r--)
            {
                float top = r + 1;
                if (Mathf.Abs(top - hand) > 9 * P) continue;
                if (L.Solid(tx, r) && !L.Solid(tx, r + 1) && !L.Solid(tx, r + 2) && !SolidAt(L, x, top + 4 * P)) return new Ledge { on = true, tx = tx, dir = dir, top = top };
            }
            return default;
        }
        void Grab(Ledge l) { hang = l; climbT = 0; x = l.dir > 0 ? l.tx - w / 2 - 0.5f * P : l.tx + 1 + w / 2 + 0.5f * P; y = l.top - h + 2 * P; vx = vy = 0; face = l.dir; SetAnim("ledge_hang"); }
        void EndSlide() { slideT = 0; h = 34 * P; }
        public override void Tick(float dt, GameManager g)
        {
            var L = g.level;
            if (dead) { animT += dt; SetAnim("death"); vx = 0; Phys.Move(L, this, dt); return; }
            animT += dt; invT -= dt; hurtT -= dt; atkT -= dt; dashCd -= dt; wallLock -= dt; turnT -= dt;
            float mx = 0; bool run = false, jumpP = false, jumpH = false, atkP = false, dn = false, up = false, dashP = false, slideP = false;
            if (!frozen && hurtT <= 0 && !g.ui.DialogActive)
            {
                mx = (InputHub.Down(Act.Right) ? 1 : 0) - (InputHub.Down(Act.Left) ? 1 : 0);
                run = InputHub.Down(Act.Run); jumpP = InputHub.Hit(Act.Jump); jumpH = InputHub.Down(Act.Jump); atkP = InputHub.Hit(Act.Attack) || g.clickAttack;
                dn = InputHub.Down(Act.Down); up = InputHub.Down(Act.Up); dashP = InputHub.Hit(Act.Dash) || g.clickDash; // dash = klik kanan, Shift khusus lari
                slideP = dn && (dashP || InputHub.Hit(Act.Run));
                // tutorial bertahap: kemampuan yang belum diajarkan dikunci
                if (!g.Can("jump")) { if (jumpP) g.Denied("Lompat"); jumpP = jumpH = false; }
                if (!g.Can("run")) { if (run && mx != 0) g.Denied("Lari"); run = false; }
                if (!g.Can("dash") && dashP) { g.Denied("Dash"); dashP = false; }
                if (!g.Can("slide")) slideP = false;
                if (!g.Can("attack") && atkP) { g.Denied("Serangan"); atkP = false; }
                g.SkillInput();
            }
            if (autoX.HasValue) { float d = autoX.Value - x; mx = Mathf.Abs(d) < 3 * P ? 0 : U.Sign(d); if (mx == 0) autoX = null; run = false; dashP = false; }
            // ---- bergantung / memanjat
            if (hang.on)
            {
                vx = vy = 0;
                if (climbT > 0)
                {
                    climbT -= dt; SetAnim("ledge_climb");
                    if (climbT <= 0) { x = hang.tx + 0.5f - hang.dir * 2 * P; y = hang.top; hang = default; onGround = true; airJumps = 1; airDash = 1; SetAnim("idle"); }
                    return;
                }
                SetAnim("ledge_hang");
                if (jumpP || up) { climbT = 0.36f; animT = 0; AudioHub.I.Play("jump"); }
                else if (dn || mx == -hang.dir) { hang = default; wallLock = 0.25f; vy = -40 * P; }
                return;
            }
            // ---- dash
            if (dashP && !dn && dashCd <= 0 && (onGround || airDash > 0) && atkT <= 0 && flurryT <= 0)
            {
                dashT = 0.18f; dashCd = 0.5f; dashDir = mx != 0 ? mx : face; face = dashDir; dashes++;
                if (!onGround) airDash--;
                AudioHub.I.Play("dash"); Particles.Burst(x, y + 12 * P, 6, U.Hex("#bfefff"), 60, 0.3f, 0);
            }
            // ---- slide
            if (slideP && onGround && slideT <= 0) { slideT = 0.42f; vx = (mx != 0 ? mx : face) * 230 * P; face = U.Sign(vx); h = 18 * P; AudioHub.I.Play("swing"); }
            bool inW = inWater;
            if (dashT > 0)
            {
                dashT -= dt; vx = dashDir * 310 * P; vy = 0;
                trailT -= dt; if (trailT <= 0) { trailT = 0.035f; SpawnGhost(); }
                if (dashT <= 0) vx = dashDir * 150 * P;
            }
            else if (slideT > 0)
            {
                slideT -= dt; vx *= Mathf.Pow(0.18f, dt);
                if (Random.value < 0.5f) Particles.Burst(x - face * 6 * P, y + P, 1, U.Hex("#d8c8a8"), 30, 0.3f, 0);
                bool blocked = SolidAt(L, x - 5 * P, y + 30 * P) || SolidAt(L, x + 5 * P, y + 30 * P);
                if ((slideT <= 0 || !onGround) && !blocked) EndSlide(); else if (slideT <= 0 && blocked) slideT = 0.05f;
            }
            else
            {
                float maxS = (run ? 150 : 88) * P * (inW ? 0.55f : 1f), target = mx * maxS * (atkT > 0 && onGround ? 0.25f : 1f), acc = (onGround ? 900 : 600) * P;
                if (hurtT <= 0 && wallLock <= 0) vx = U.Approach(vx, target, acc * dt);
            }
            // arah hadap + animasi berbalik
            if (mx != 0 && atkT <= 0 && dashT <= 0 && slideT <= 0 && mx != face)
            {
                face = mx;
                if (onGround) { turnT = 0.16f; SetAnim(Mathf.Abs(vx) > 110 * P ? "run_turn" : Mathf.Abs(vx) > 8 * P ? "walk_turn" : "idle_turn"); animT = 0; }
            }
            if (run && mx != 0 && onGround) runTime += dt;
            // ---- wall slide + ledge
            wall = 0;
            int imx = (int)mx;
            if (!onGround && dashT <= 0 && imx != 0 && vy < 0 && g.Can("wall") && WallSide(L, imx) && !inW)
            {
                wall = imx; vy = Mathf.Max(vy, -70 * P); airJumps = 1; airDash = 1;
                if (Random.value < 0.3f) Particles.Burst(x + imx * 7 * P, y + 20 * P, 1, U.Hex("#e0d8c8"), 20, 0.3f, 60);
            }
            // ---- lompat (coyote, buffer, wall jump, double jump)
            coyote = onGround ? 0.1f : coyote - dt; jumpBuf = jumpP ? 0.12f : jumpBuf - dt; drop = false;
            if (onGround) { airJumps = 1; airDash = 1; }
            if (jumpBuf > 0)
            {
                if (coyote > 0 || (inW && vy < 60 * P))
                {
                    if (dn && L.OneWay(Mathf.FloorToInt(x), Mathf.FloorToInt(y - 0.01f))) { drop = true; y -= 2 * P; }
                    else { vy = (inW ? 250 : 330) * P; AudioHub.I.Play("jump"); Particles.Burst(x, y, 4, Color.white, 30, 0.3f, 0); if (slideT > 0) EndSlide(); }
                    jumpBuf = 0; coyote = 0;
                }
                else if (wall != 0)
                {
                    vy = 310 * P; vx = -wall * 190 * P; face = -wall; wallLock = 0.16f; jumpBuf = 0; SetAnim("wall_jump"); animT = 0;
                    AudioHub.I.Play("jump"); Particles.Burst(x + wall * 6 * P, y + 16 * P, 6, Color.white, 50, 0.3f, 0); wall = 0;
                }
                else if (airJumps > 0 && dashT <= 0 && g.Can("djump"))
                {
                    airJumps--; vy = 300 * P; jumpBuf = 0; doubleJumps++; SetAnim("jump"); animT = 0.15f;
                    AudioHub.I.Play("jump"); Particles.Burst(x, y + 2 * P, 10, U.Hex("#c8f0ff"), 70, 0.35f, 40);
                }
            }
            if (!jumpH && vy > 120 * P && wallLock <= 0) vy = 120 * P;
            // ---- serang (kombo 3 tahap)
            // tiap tahap punya gaya berbeda: 1 tebasan mendatar, 2 tebasan naik + lompat kecil, 3 putaran badai ke dua arah
            var SC = Combo.For(weapon); var Wp = Weapon; if (combo >= SC.Length) combo = 0;
            if (atkP && dashT <= 0 && flurryT <= 0 && (atkT <= 0 || atkT < SC[combo].dur * 0.45f))
            {
                bool chain = atkT > -0.3f && combo < SC.Length - 1 && atkId > 0 && chainOk;
                combo = chain ? combo + 1 : 0; var C = SC[combo]; bool last = combo == SC.Length - 1; atkT = C.dur; atkId++; chainOk = true; slamDone = false;
                if (slideT > 0) EndSlide();
                vx = face * C.lunge * P; int wd = Story.WeaponDmg(weapon);
                if (Wp.type == "sword" || Wp.type == null)
                {
                    if (combo == 1 && onGround) { vy = 150 * P; onGround = false; }
                    if (combo == 2) { if (!onGround) vy = Mathf.Max(vy, 140 * P); spinT = C.dur * 0.7f; for (int i = 0; i < 3; i++) SpawnGhost(-face * i * 6 * P); }
                    if (combo == 2 && Wp.wave) g.AddProj(new Proj(x + face * 16 * P, y + 20 * P, face * 260 * P, 0, Wp.color, false, 8) { dmg = wd, wind = true, pierce = true, ghost = true, life = 0.7f });
                }
                else if (Wp.type == "dagger" && last) { spinT = C.dur * 0.7f; for (int i = 0; i < 4; i++) SpawnGhost(-face * i * 7 * P); }
                else if (Wp.type == "spear" && C.charge) { for (int i = 0; i < 4; i++) SpawnGhost(-face * i * 8 * P); AudioHub.I.Play("dash"); }
                else if (Wp.type == "heavy" && combo == 0 && onGround) vy = 60 * P;
                else if (Wp.type == "bow")
                {
                    AudioHub.I.Play("shoot");
                    for (int i = 0; i < C.shoot; i++) g.AddProj(new Proj(x + face * 12 * P, y + 20 * P, face * 380 * P, -(i - (C.shoot - 1) / 2f) * 70 * P, Wp.color, false, 3, true) { dmg = wd, life = 0.9f, frost = Wp.frost, burn = Wp.burn, shockW = Wp.shock, imp = Wp.frost ? "iceshatter" : null, impS = 0.35f });
                }
                else if (Wp.type == "staff")
                {
                    AudioHub.I.Play("shoot");
                    if (C.cast == "orb") g.AddProj(new Proj(x + face * 14 * P, y + 22 * P, face * 230 * P, 0, Wp.color, false, 5) { dmg = wd, orb = true, pierce = true, ghost = true, life = 0.8f, shockW = Wp.shock, frost = Wp.frost, burn = Wp.burn, imp = "arcimp", impS = 0.35f });
                    else { for (int i = 0; i < 8; i++) { float a = i / 8f * Mathf.PI * 2; g.AddProj(new Proj(x, y + 20 * P, Mathf.Cos(a) * 170 * P, Mathf.Sin(a) * 170 * P, Wp.color, false, 5) { dmg = wd + 1, orb = true, pierce = true, ghost = true, life = 0.45f }); } g.Shake(0.15f, 2); }
                    Particles.Burst(x + face * 14 * P, y + 22 * P, 6, Wp.color, 60, 0.3f);
                }
                // kilatan tebasan lama (bulan sabit prosedural) dihapus: diganti efek sprite PVFX
                {
                    string fxn = C.sk == 0 || C.sk == 1 ? "slash" : C.sk == 2 ? "spin" : C.sk == 5 ? "thrust" : C.sk == 6 ? "dagger" : C.sk == 7 ? "cleave" : null;
                    if (fxn != null) FX.Add(Wp.burn && fxn == "slash" ? "emberx" : Wp.wave && C.sk == 2 ? "sweep" : fxn, x + face * (C.sk == 2 ? 0 : C.sk == 5 ? 30 : 20) * P, y + 20 * P, C.sk == 2 ? 0.75f : C.sk == 5 ? 0.7f : 0.6f, face < 0, 0, this, 0, 0, 1.3f);
                }
                SetAnim(C.an); animT = 0; AudioHub.I.Play(Wp.type == "heavy" ? "dash" : "swing"); if (last && Wp.type == "sword") AudioHub.I.Play("dash");
            }
            // senjata berat: pukulan ketiga menghantam tanah (Palu Gempa = gelombang ke dua arah)
            if (Wp.type == "heavy" && atkT > 0 && !slamDone && SC[combo].slam && SC[combo].dur - atkT > 0.3f)
            {
                slamDone = true; g.Shake(0.35f, 4); AudioHub.I.Play("thud"); FX.Add("smash", x + face * 30 * P, y + 14 * P, 0.8f, face < 0); FX.Add("slam", x + face * 30 * P, y + 6 * P, 0.7f); Particles.Burst(x + face * 30 * P, y + 2 * P, 16, U.Hex("#c8a070"), 110, 0.5f, 300);
                if (Wp.quake) for (int d = -1; d <= 1; d += 2) g.AddProj(new Proj(x + d * 10 * P, y + 6 * P, d * 210 * P, 0, Wp.color, false, 8) { dmg = Story.WeaponDmg(weapon), quake = true, pierce = true, ghost = true, life = 0.6f });
            }
            // skill Tebasan Beruntun: 6 tebasan kilat di depan
            if (flurryT > 0)
            {
                flurryT -= dt; flurryTick -= dt; vx = face * 45 * P; atkT = 0.12f;
                if (flurryTick <= 0)
                {
                    flurryTick = 0.09f; atkId++; combo = (flurryN++) % 3;
                    FX.Add("rapier", x + face * 10 * P, y + (22 + (Random.value - 0.5f) * 16) * P, 0.85f, face < 0, (Random.value - 0.5f) * 0.7f, null, 0, 0, 1.8f);
                    if (flurryN % 2 == 0) FX.Add("xslash", x + face * 30 * P, y + (20 + (Random.value - 0.5f) * 14) * P, 0.65f, face < 0, (Random.value - 0.5f) * 0.6f, null, 0, 0, 1.6f);
                    SetAnim(combo == 0 ? "atk" : combo == 1 ? "combo2" : "combo3"); animT = 0.05f; AudioHub.I.Play("swing");
                    Particles.Burst(x + face * 26 * P, y + (20 + (Random.value - 0.5f) * 20) * P, 3, U.Hex("#fff4c0"), 90, 0.2f, 0);
                }
                if (flurryT <= 0) { atkT = 0; vx = 0; combo = 0; }
            }
            spinT = Mathf.Max(0, spinT - dt);
            for (int i = slashes.Count - 1; i >= 0; i--) { slashes[i].t += dt; if (slashes[i].t >= slashes[i].life) { slashes[i].Kill(); slashes.RemoveAt(i); } }
            if (atkT < -0.3f) chainOk = false;
            gmul = inW ? 0.45f : 1f; if (inW) vy = Mathf.Max(vy, -110 * P);
            Phys.Move(L, this, dt, dashT <= 0);
            if (standMover != null && vy <= 0) { onGround = true; if (onMover == null) onMover = standMover; }  // berdiri di pijakan naik: pose menapak, bukan jatuh
            if (dashT > 0 && hitWall != 0) dashT = 0;
            // air
            bool nowW = L.At(Mathf.FloorToInt(x), Mathf.FloorToInt(y + 6 * P)) == 'w';
            if (nowW != inWater && Mathf.Abs(vy) > 40 * P) { AudioHub.I.Play("splash"); Particles.Burst(x, Mathf.Floor(y) + 1, 10, U.Hex("#9fe0ff"), 70, 0.5f, 260); }
            inWater = nowW;
            if (g.camLock.HasValue) x = Mathf.Clamp(x, g.camLock.Value.x + 0.5f, g.camLock.Value.y - 0.5f);
            x = Mathf.Clamp(x, 0.5f, L.W - 0.5f);
            int tx = Mathf.FloorToInt(x); char cF = L.At(tx, Mathf.FloorToInt(y + 2 * P)), cM = L.At(tx, Mathf.FloorToInt(y + 12 * P));
            if (cF == '~' || cM == '~' || y < -1.5f) { g.HurtPlayer(1, 0, true); return; }
            if ((cF == '^' || cM == '^') && invT <= 0 && dashT <= 0) { g.HurtPlayer(1, -face, false); vy = 260 * P; }
            safeT -= dt;
            if (onGround && !inWater && safeT <= 0 && L.Solid(Mathf.FloorToInt(x - 6 * P), Mathf.FloorToInt(y - 0.5f)) && L.Solid(Mathf.FloorToInt(x + 6 * P), Mathf.FloorToInt(y - 0.5f))) { safe = new Vector2(x, y); safeT = 0.4f; }
            // ---- animasi
            string prev = anim;
            if (hurtT > 0) SetAnim("hurt");
            else if (dashT > 0) SetAnim("dash");
            else if (slideT > 0) SetAnim("slide");
            else if (flurryT > 0) { }
            else if (atkT > 0) { var CC = CurCombo; string C = CC.an ?? "atk"; SetAnim(atkT > CC.dur * 0.45f ? C : (C == "atk" ? "atk_end" : C + "_end")); }
            else if (!onGround)
            {
                if (wall != 0) SetAnim("wall_slide");
                else if (anim == "wall_jump" && animT < Dur("wall_jump")) { }
                else if (vy > 0) SetAnim("jump");
                else if (anim != "fall" && anim != "fall_loop") SetAnim("fall");
                else if (anim == "fall" && animT > Dur("fall")) SetAnim("fall_loop");
            }
            else if (turnT > 0 && (anim == "idle_turn" || anim == "walk_turn" || anim == "run_turn")) { }
            else if (mx == 0 && (prev == "run" || (prev == "run_to_idle" && animT < Dur("run_to_idle"))) && Mathf.Abs(vx) < 120 * P) SetAnim("run_to_idle");
            else if (Mathf.Abs(vx) > 110 * P) SetAnim("run");
            else if (Mathf.Abs(vx) > 8 * P) SetAnim("walk");
            else SetAnim("idle");
        }
        // bayangan dash (afterimage)
        void SpawnGhost(float ox = 0)
        {
            var gg = new GameObject("DashGhost"); gg.transform.SetParent(GameManager.I.SpawnParent, false);
            var gs = Res.SR(gg); gs.sprite = sr.sprite; gs.flipX = face < 0; gs.sortingOrder = 19; gs.color = new Color(0.6f, 0.9f, 1f, 0.5f);
            gg.transform.position = go.transform.position + new Vector3(ox, 0, 0); ghosts.Add(gs); ghostLife.Add(0.22f);
        }
        public void TickGhosts(float dt)
        {
            for (int i = ghosts.Count - 1; i >= 0; i--)
            {
                ghostLife[i] -= dt;
                if (ghostLife[i] <= 0 || ghosts[i] == null) { if (ghosts[i] != null) Object.Destroy(ghosts[i].gameObject); ghosts.RemoveAt(i); ghostLife.RemoveAt(i); continue; }
                var c = ghosts[i].color; c.a = ghostLife[i] * 2.2f; ghosts[i].color = c;
            }
        }
        public override void Render()
        {
            TickGhosts(Time.deltaTime);
            if (hang.on && climbT > 0)
            {
                float k = 1 - climbT / 0.36f, ex = hang.tx + 0.5f - hang.dir * 2 * P, ey = hang.top;
                var c = Res.Clip(animName, "ledge_climb"); if (c != null) sr.sprite = c.At(animT);
                sr.flipX = face < 0; sr.enabled = true;
                go.transform.position = new Vector3(Mathf.Lerp(x, ex, Mathf.Min(1, k * 1.4f)), Mathf.Lerp(y, ey, Mathf.Min(1, k * 1.2f)), 0);
                return;
            }
            base.Render();
            sr.color = Color.white;
            sr.enabled = dead || dashT > 0 || !(invT > 0 && Mathf.FloorToInt(invT * 20) % 2 == 0);
            // putaran badai: sprite berbalik cepat
            if (spinT > 0 && Mathf.FloorToInt(spinT / 0.06f) % 2 == 1) sr.flipX = !sr.flipX;
            RenderWeapon();
        }
        // senjata yang sedang dipakai digambar di tangan Aren (frame serangan tanpa pedang bawaan: <anim>_nw)
        SpriteRenderer wsr;
        void RenderWeapon()
        {
            if (wsr == null) { var wgo = new GameObject("Senjata"); wgo.transform.SetParent(go.transform, false); wsr = wgo.AddComponent<SpriteRenderer>(); wsr.sortingOrder = sr.sortingOrder + 1; }
            var HS = Res.Hands(anim); var WP = Res.Wpn(weapon); var nw = HS != null ? Res.Clip(animName, anim + "_nw") : null;
            wsr.enabled = false;
            if (HS == null || WP == null || nw == null || !sr.enabled) return;
            sr.sprite = nw.At(animT);
            int n = nw.frames.Length, f = Mathf.FloorToInt(animT * nw.fps); f = nw.loop ? f % n : Mathf.Min(n - 1, f);
            if (f * 3 + 2 >= HS.v.Length || HS.v[f * 3] >= 998) return;
            bool flip = sr.flipX; float hx = HS.v[f * 3], hy = HS.v[f * 3 + 1], ang = HS.v[f * 3 + 2];
            if (WP.type == "bow") ang = -90; else if (WP.type == "staff") ang -= 35; else if (WP.type == "heavy") ang -= 15;
            wsr.sprite = Res.WpnSprite(WP); wsr.flipX = true; wsr.enabled = wsr.sprite != null; wsr.color = sr.color;
            var tr = wsr.transform; float sc = scale;
            // posisi tangan (piksel, y ke bawah dari titik pijak) -> lokal (y ke atas)
            tr.localPosition = new Vector3((flip ? -hx : hx) * P / sc, -hy * P / sc, 0);
            tr.localRotation = Quaternion.Euler(0, 0, flip ? (ang + 45) : -(ang + 45));
            tr.localScale = new Vector3((flip ? -WP.s : WP.s) / sc, WP.s / sc, 1);
        }
        public override void Kill() { foreach (var s in slashes) s.Kill(); slashes.Clear(); foreach (var gs in ghosts) if (gs != null) Object.Destroy(gs.gameObject); ghosts.Clear(); ghostLife.Clear(); base.Kill(); }
    }

    // ------------------------------------------------------------ musuh
    public class Enemy : Actor
    {
        public readonly EnemyDef d; public int hp; public float atkCd, homeX, homeY, t, retreat, charge, burnT, burnTick, slowT; public bool defense, fly, didHit, hunt;
        public Enemy(string type, float x, float y, bool defense = false) : base(type, Story.Enemies[type].anim, 10)
        {
            d = Story.Enemies[type]; this.x = x; this.y = y; w = d.w * P; h = d.h * P; hp = d.hp; face = -1; scale = d.scale;
            atkCd = 1 + Random.value; homeX = x; homeY = y; t = Random.value * 6; this.defense = defense; fly = d.ai == "flyer"; anim = "walk";
        }
        public override bool Hittable => state != "die";
        public override void Hurt(int dmg, float dir, GameManager g)
        {
            if (state == "die") return;
            hp -= dmg; hitT = 0.12f; AudioHub.I.Play("hit"); Particles.Burst(x, CY, 6, Color.white, 90, 0.3f);
            if (hp <= 0)
            {
                state = "die"; SetAnim("die"); vx = 0; AudioHub.I.Play("die"); FX.Add("poof", x, CY, 0.55f, false, 0, null, 0.15f);
                Particles.Burst(x, CY, 14, U.Hex("#b080ff"), 110, 0.6f); g.DropLoot(x, y + 0.6f, d.coin); return;
            }
            if (d.anim != "minotaur" && d.anim != "d_brute" && d.anim != "d_viking") { state = "hurt"; SetAnim("hurt"); vx = dir * 90 * P; if (!fly) vy = 100 * P; }
        }
        public override void Tick(float dt, GameManager g)
        {
            var L = g.level; var Pl = g.player;
            if (slowT > 0 && state != "die")   // dibekukan Pedang Es: semua gerakan melambat
            {
                slowT -= dt; dt *= 0.4f;
                if (Random.value < 0.25f) Particles.Burst(x + (Random.value - 0.5f) * w, y + Random.value * h, 1, U.Hex("#c0f4ff"), 20, 0.5f, 20);
            }
            animT += dt; atkCd -= dt; t += dt; hitT -= dt;
            if (burnT > 0 && state != "die")
            {
                burnT -= dt; burnTick += dt;
                if (Random.value < dt * 12) Particles.Burst(x + (Random.value - 0.5f) * w, y + Random.value * h, 1, U.Hex("#ff8040"), 30, 0.4f, -60);
                if (burnTick >= 1f) { burnTick = 0; Hurt(1, 0, g); }
            }
            if (state == "die")
            {
                if (animT > Dur("die") + 0.3f) remove = true;
                if (!fly) Phys.Move(L, this, dt); else { vy -= 300 * P * dt; y += vy * dt; }
                return;
            }
            if (state == "hurt")
            {
                if (animT > 0.3f) { state = "move"; SetAnim("walk"); }
                vx *= 0.9f; if (fly) x += vx * dt; else Phys.Move(L, this, dt); return;
            }
            // target: pemain atau (mode bertahan) pasukan/barikade terdekat
            object tgt = Pl; float tx = Pl.x, tyc = Pl.CY;
            float dist = Mathf.Abs(Pl.x - x), dy = Mathf.Abs(Pl.CY - CY);
            if (defense && g.defense != null)
            {
                var near = g.defense.NearestTarget(this);
                if (Mathf.Abs(near.X - x) < dist || dy > 50 * P || Pl.dead) { tgt = near; tx = near.X; tyc = near.Y + 1; dist = Mathf.Abs(near.X - x); dy = 0; }
            }
            bool isPlayer = tgt == (object)Pl;
            float aggro = defense || hunt ? 9999 : d.aggro * P;
            bool seen = dist < aggro && dy < 60 * P && !Pl.dead;
            if (state == "atk")
            {
                vx = 0; float dur = Dur("atk");
                if (!didHit && animT > dur * 0.5f)
                {
                    didHit = true;
                    if (d.ai == "shooter") g.Shoot(x + face * 10 * P, y + h * 0.6f, tx, tyc, d.proj, false);
                    else
                    {
                        var box = new Box(face > 0 ? x : x - w / 2 - 22 * P, y, face > 0 ? x + w / 2 + 22 * P : x, y + h);
                        if (g.companion != null && Phys.Hit(box, g.companion)) g.companion.Hurt(d.dmg, face, g);
                        if (isPlayer) { if (Phys.Hit(box, Pl)) g.HurtPlayer(d.dmg, face, false); }
                        else ((ITarget)tgt).Damage(d.dmg);
                    }
                }
                if (animT > dur) { state = "move"; SetAnim("walk"); atkCd = d.cd; }
                if (!fly) Phys.Move(L, this, dt);
                return;
            }
            switch (d.ai)
            {
                case "walker":
                case "charger":
                    {
                        if (seen)
                        {
                            face = U.Sign(tx - x) != 0 ? U.Sign(tx - x) : face;
                            float reach = w / 2 + (isPlayer ? 16 : 8) * P;
                            if (dist < reach && atkCd <= 0) { state = "atk"; SetAnim("atk"); didHit = false; break; }
                            float sp = dist < reach ? 0 : d.speed * P;
                            if (d.ai == "charger" && dist > 50 * P && dist < 160 * P && atkCd < -1.5f) { charge = 0.7f; atkCd = 0.5f; }
                            if (charge > 0) { charge -= dt; sp = d.speed * 3 * P; }
                            vx = face * sp;
                        }
                        else
                        {
                            vx = face * d.speed * 0.5f * P;
                            int ah = Mathf.FloorToInt(x + face * (w / 2 + 2 * P));
                            if (onGround && !defense && !L.Solid(ah, Mathf.FloorToInt(y - 0.5f)) && !L.OneWay(ah, Mathf.FloorToInt(y - 0.5f))) face = -face;
                        }
                        if (hitWall != 0) face = -hitWall;
                        int a2 = Mathf.FloorToInt(x + face * (w / 2 + 2 * P));
                        if (onGround && !defense && !L.Solid(a2, Mathf.FloorToInt(y - 0.5f)) && !L.OneWay(a2, Mathf.FloorToInt(y - 0.5f))) vx = 0;
                        Phys.Move(L, this, dt);
                        SetAnim(Mathf.Abs(vx) > P ? "walk" : "idle");
                        break;
                    }
                case "hopper":
                    {
                        if (onGround)
                        {
                            vx *= 0.8f;
                            if (atkCd <= 0) { face = seen ? (U.Sign(tx - x) != 0 ? U.Sign(tx - x) : 1) : (Random.value < 0.5f ? -1 : 1); vy = 230 * P; vx = face * 70 * P; atkCd = 1.2f + Random.value; }
                        }
                        Phys.Move(L, this, dt); SetAnim(onGround ? "idle" : "walk");
                        break;
                    }
                case "flyer":
                    {
                        float gx = homeX + Mathf.Sin(t * 0.8f) * 30 * P, gy = homeY + Mathf.Sin(t * 2) * 8 * P;
                        if (seen && atkCd <= 0) { gx = tx; gy = tyc; }
                        if (retreat > 0) { retreat -= dt; gy = homeY + 20 * P; gx = x - face * 40 * P; }
                        float ax = gx - x, ay = gy - y, len = Mathf.Max(0.001f, Mathf.Sqrt(ax * ax + ay * ay)), sp = d.speed * 1.4f * P, k = Mathf.Min(1, dt * 3);
                        vx += (ax / len * sp - vx) * k; vy += (ay / len * sp - vy) * k;
                        x += vx * dt; y += vy * dt; face = vx > 0 ? 1 : -1;
                        if (defense) homeX = x >= tx ? Mathf.Max(tx + 20 * P, homeX - 20 * P * dt) : Mathf.Min(tx - 20 * P, homeX + 20 * P * dt);
                        if (!isPlayer && Mathf.Abs(tx - x) < 16 * P && Mathf.Abs(tyc - y) < 24 * P && atkCd <= 0) { ((ITarget)tgt).Damage(d.dmg); atkCd = 1.6f; retreat = 0.8f; }
                        SetAnim("walk");
                        break;
                    }
                case "shooter":
                    {
                        if (seen && dist < d.range * P)
                        {
                            face = U.Sign(tx - x) != 0 ? U.Sign(tx - x) : face;
                            if (atkCd <= 0) { state = "atk"; SetAnim("atk"); didHit = false; }
                            vx = 0;
                        }
                        else if (d.speed > 0)
                        {
                            vx = face * d.speed * P; int ah = Mathf.FloorToInt(x + face * (w / 2 + 2 * P));
                            if (hitWall != 0 || (onGround && !defense && !L.Solid(ah, Mathf.FloorToInt(y - 0.5f)))) face = -face;
                        }
                        Phys.Move(L, this, dt); SetAnim(Mathf.Abs(vx) > P ? "walk" : "idle");
                        break;
                    }
            }
            if (state != "die" && d.ai != "shooter" && g.companion != null && Phys.Overlap(this, g.companion)) g.companion.Hurt(d.dmg, U.Sign(g.companion.x - x) != 0 ? U.Sign(g.companion.x - x) : 1, g);
            if (state != "die" && d.ai != "shooter" && Phys.Overlap(this, Pl)) { g.HurtPlayer(d.dmg, U.Sign(Pl.x - x) != 0 ? U.Sign(Pl.x - x) : 1, false); if (fly) { retreat = 0.8f; atkCd = 1.2f; } }
        }
    }

    // ------------------------------------------------------------ orang-orangan latihan & tuas
    public class Dummy : Actor
    {
        public int hp = 3; float shake;
        public Dummy(float x, float y) : base("Dummy", null, 9) { this.x = x; this.y = y; w = 16 * P; h = 40 * P; sr.sprite = Res.Image("prop/scarecrow"); }
        public override bool Hittable => true;
        public override void Hurt(int dmg, float dir, GameManager g)
        {
            hp -= dmg; shake = 0.3f; AudioHub.I.Play("hit"); Particles.Burst(x, y + 1.2f, 8, U.Hex("#e8c880"), 80, 0.4f);
            if (hp <= 0) { remove = true; Particles.Burst(x, y + 1.2f, 20, U.Hex("#c8a050"), 120, 0.8f); g.DropLoot(x, y + 0.6f, 3); }
        }
        public override void Tick(float dt, GameManager g) { shake -= dt; }
        public override void Render() { float o = shake > 0 ? Mathf.Sin(shake * 60) * 2 * P : 0; go.transform.position = new Vector3(x + o, y, 0); }
    }
    public class Lever : Actor
    {
        public bool on; readonly Transform handle; readonly SpriteRenderer knob;
        public Lever(float x, float y) : base("Lever", null, 9)
        {
            this.x = x; this.y = y; w = 12 * P; h = 16 * P; sr.sprite = Res.White; sr.color = U.Hex("#555a66");
            handle = new GameObject("LeverHandle").transform; handle.SetParent(GameManager.I.SpawnParent, false); handle.position = new Vector3(x, y + 4 * P, 0);
            Level.Quad(handle, new Vector2(0, 6 * P), new Vector2(2 * P, 12 * P), U.Hex("#9aa0b0"), 9);
            knob = Level.Quad(handle, new Vector2(0, 13 * P), new Vector2(6 * P, 4 * P), U.Hex("#ff6060"), 10);
            handle.rotation = Quaternion.Euler(0, 0, 35);
        }
        public override bool Hittable => !on;
        public override void Hurt(int dmg, float dir, GameManager g)
        {
            if (on) return; on = true; AudioHub.I.Play("lever"); Particles.Burst(x, y + 0.5f, 10, U.Hex("#8fe3ff"), 70, 0.5f);
            handle.rotation = Quaternion.Euler(0, 0, -35); knob.color = U.Hex("#60ffb0"); g.LeverHit();
        }
        public override void Tick(float dt, GameManager g) { }
        public override void Render() { go.transform.position = new Vector3(x, y + 2 * P, 0); go.transform.localScale = new Vector3(12 * P, 4 * P, 1); }
        public override void Kill() { base.Kill(); if (handle != null) Object.Destroy(handle.gameObject); }
    }

    // ------------------------------------------------------------ proyektil
    public class Proj : Actor
    {
        public float life = 4, grav, r = 3 * P, home; public int dmg = 1; public bool fromEnemy, ghost, arrow, wind, pierce, quake, skull, orb, frost, burn, shockW, rotFx; public Color color;
        public string fxn, imp, hitFx; public bool deco; public float fs = 0.5f, impS = 0.5f, age; bool boomed; float qx = float.NaN;  // hitFx: efek saat kena; deco: hanya hiasan
        readonly HashSet<object> hits = new HashSet<object>(); static Sprite windSprite, orbSprite;
        public Proj(float x, float y, float vx, float vy, Color c, bool fromEnemy, float r = 3, bool arrow = false) : base("Proj", null, 30)
        {
            this.x = x; this.y = y; this.vx = vx; this.vy = vy; color = c; this.fromEnemy = fromEnemy; this.r = r * P; this.arrow = arrow;
            sr.sprite = Res.White; sr.color = c;
        }
        void HitOther(object who) { hits.Add(who); if (!pierce) remove = true; }
        public override void Tick(float dt, GameManager g)
        {
            age += dt; TickInner(dt, g);
            if (remove && imp != null && !boomed && life > 0) { boomed = true; FX.Add(imp, x, y, impS, vx < 0); }
        }
        void TickInner(float dt, GameManager g)
        {
            life -= dt; if (life <= 0) { remove = true; return; }
            if (home > 0 && fromEnemy) { float dy = g.player.y + 18 * P - y; vy = Mathf.Clamp(vy + U.Sign(dy) * home * P * dt, -90 * P, 90 * P); }
            vy -= grav * dt; x += vx * dt; y += vy * dt;
            if (!ghost && g.level.Solid(Mathf.FloorToInt(x), Mathf.FloorToInt(y))) { remove = true; Particles.Burst(x, y, 4, color, 40, 0.3f); return; }
            if (quake && fxn == null && (float.IsNaN(qx) || Mathf.Abs(x - qx) > 14 * P))
            {   // gelombang tanah: jejak duri sprite yang menapak lantai
                qx = x; FX.Add(fromEnemy ? "shspikes" : "earth", x, y - 6 * P, fromEnemy ? 0.32f : 0.3f, vx < 0, floor: true);
            }
            if (deco) return;
            var box = new Box(x - r, y - r, x + r, y + r);
            if (fromEnemy)
            {
                if (g.shieldT > 0 && Vector2.Distance(new Vector2(x, y), new Vector2(g.player.x, g.player.y + 18 * P)) < 24 * P) { remove = true; Particles.Burst(x, y, 6, U.Hex("#fff4b0"), 60, 0.3f); AudioHub.I.Play("clink"); return; }
                if (Phys.Hit(box, g.player) && !g.player.Dashing) { g.HurtPlayer(dmg, U.Sign(vx), false); remove = true; return; }
                if (g.companion != null && !g.companion.down && Phys.Hit(box, g.companion)) { g.companion.Hurt(dmg, U.Sign(vx), g); remove = true; return; }
                if (g.defense != null)
                {
                    foreach (var a in g.defense.allies) if (!a.dead && Phys.Hit(box, a)) { a.Damage(dmg); remove = true; return; }
                    if (Phys.Hit(box, g.defense.baseBody)) { g.defense.Damage(dmg); remove = true; return; }
                }
            }
            else
            {
                for (int i = 0; i < g.actors.Count; i++)
                {
                    var a = g.actors[i];
                    if (a.Hittable && !(a is Lever) && !hits.Contains(a) && Phys.Hit(box, a)) { if (hitFx != null) FX.Add(hitFx, a.x, a.y + a.h / 2, 0.6f, false, (Random.value - 0.5f) * 0.8f); a.Hurt(dmg, U.Sign(vx), g); if (a is Enemy en) { if (frost) en.slowT = 2.5f; if (burn) en.burnT = 2; if (shockW) g.ChainShock(en, dmg); } HitOther(a); if (remove) return; }
                }
                if (g.boss != null && !g.boss.dead && !hits.Contains(g.boss) && Phys.Hit(box, g.boss)) { if (hitFx != null) FX.Add(hitFx, g.boss.x, g.boss.y + g.boss.h / 2, 0.8f); g.boss.Hurt(dmg, g); HitOther(g.boss); if (remove) return; }
                if (wind && Random.value < dt * 30) Particles.Burst(x, y, 1, color, 20, 0.25f, 0);
            }
            if (orb && Random.value < 0.4f) Particles.Burst(x, y, 1, color, 20, 0.3f, 0);
            if (skull && Random.value < 0.3f) Particles.Burst(x, y, 1, U.Hex("#8040c0"), 10, 0.4f, -20);
        }
        public override void Render()
        {
            go.transform.position = new Vector3(x, y, 0); go.transform.rotation = Quaternion.identity;
            var fc = Res.FxClip(fxn);
            if (fc != null)
            {   // proyektil bergambar dari paket efek
                sr.sprite = fc.At(age); var c0 = Color.white; c0.a = Mathf.Min(1, life * 4); sr.color = c0; sr.flipX = vx < 0;
                go.transform.localScale = new Vector3(fs, fs, 1);
                if (rotFx) go.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(vy, Mathf.Abs(vx)) * Mathf.Rad2Deg * (vx < 0 ? -1 : 1));
                return;
            }
            if (skull)
            {
                var c = Res.Clip("fx_skull", "idle"); if (c != null) sr.sprite = c.At(Time.time + x); sr.color = Color.white; sr.flipX = vx < 0;
                float k = 0.7f * r / (6 * P); go.transform.localScale = new Vector3(k, k, 1); return;
            }
            sr.enabled = true;
            if (quake || wind) { sr.enabled = false; return; }  // efek lama (kotak/bulan sabit prosedural) dihapus: tampil lewat efek sprite
            else if (arrow) { go.transform.localScale = new Vector3(10 * P, 1.5f * P, 1); go.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(vy, vx) * Mathf.Rad2Deg); }
            else if (orb)
            {   // bola sihir Tongkat Kristal: lingkaran berdenyut
                if (orbSprite == null) orbSprite = Res.Pattern(new[] { "..1111..", ".111111.", "11122111", "11222211", "11222211", "11122111", ".111111.", "..1111.." }, Color.white, new Color(1, 1, 1, 0.6f), 16f, 0.5f);
                sr.sprite = orbSprite; sr.color = color; float k = (0.8f + Mathf.Sin(Time.time * 20 + x) * 0.2f) * r / (4 * P); go.transform.localScale = new Vector3(k, k, 1);
            }
            else go.transform.localScale = new Vector3(r * 2, r * 2, 1);
        }
    }

    // ------------------------------------------------------------ koin & hati
    public class Pickup : Actor
    {
        public bool heart, grav; public float life = 1e9f, t; public string kind, itemId; float bagMsgT;
        static Sprite[] coinFrames; static Sprite heartSprite;
        // kind: "coin" | "heart" | "item" (itemId = id senjata / ramuan, masuk ke tas) | "key" (bahan cerita dari boss)
        public Pickup(string kind, float x, float y, float vy0 = 0, string itemId = null) : base("Pickup", null, 12)
        {
            this.kind = kind; this.itemId = itemId; heart = kind == "heart"; this.x = x; this.y = y; vx = (Random.value - 0.5f) * 60 * P; vy = vy0; w = h = 10 * P; grav = vy0 != 0; if (grav) life = kind == "item" ? 40 : 12; if (kind == "key") { life = 1e9f; vx = 0; } t = Random.value * 3;
            InitArt();
        }
        public static Sprite Coin0() { InitArt(); return coinFrames[0]; }
        static void InitArt()
        {
            if (coinFrames != null) return;
            var tex = Res.Tex(Res.ImageFile("ui/coin")); int n = tex.width / 16; coinFrames = new Sprite[n];
            for (int i = 0; i < n; i++) coinFrames[i] = Sprite.Create(tex, new Rect(i * 16, 0, 16, 16), new Vector2(0.5f, 0f), 25.6f);
            heartSprite = UIArt.Heart(true);
        }
        public override void Tick(float dt, GameManager g)
        {
            t += dt; life -= dt; if (life <= 0) remove = true;
            if (grav) Phys.Move(g.level, this, dt);
            // bahan cerita tidak boleh hilang: kalau jatuh ke lava/jurang atau terlalu lama jauh, muncul lagi di dekat Aren
            if (kind == "key")
            {
                char c = g.level.At(Mathf.FloorToInt(x), Mathf.FloorToInt(y + 2 * P));
                if (y < 0.5f || c == '~' || c == '^' || (t > 10 && Mathf.Abs(g.player.x - x) > 120 * P)) { x = g.player.x + g.player.face * 24 * P; y = g.player.y + 40 * P; vy = 120 * P; t = 0; }
            }
            var Pl = g.player; float dx = Pl.x - x, dy = (Pl.y + 1) - (y + 0.3f);
            if (grav && Mathf.Abs(dx) < 40 * P && Mathf.Abs(dy) < 40 * P) { x += dx * dt * 6; y += dy * dt * 6; }
            bagMsgT -= dt;
            if (Mathf.Abs(dx) < 12 * P && Mathf.Abs(dy) < 22 * P)
            {
                if (kind == "key") { remove = true; g.GiveItem(itemId); Particles.Burst(x, y + 0.3f, 10, Story.Items[itemId].color, 60, 0.5f, 0); return; }
                if (kind == "item")
                {
                    if (bagMsgT > 0) return;
                    if (g.AddToBag(itemId)) { remove = true; Particles.Burst(x, y + 0.3f, 8, Story.Items[itemId].color, 60, 0.4f, 0); }
                    else bagMsgT = 2f; // tas penuh: barang tetap di tanah
                    return;
                }
                remove = true;
                if (!heart) { g.coins++; AudioHub.I.Play("coin"); if (g.defense != null) g.defense.energy = Mathf.Min(g.defense.max, g.defense.energy + 3); }
                else { Pl.hp = Mathf.Min(Pl.maxHp, Pl.hp + 1); AudioHub.I.Play("ok"); }
                Particles.Burst(x, y + 0.3f, 5, heart ? U.Hex("#ff6070") : U.Hex("#ffd860"), 50, 0.3f, 0);
            }
        }
        public override void Render()
        {
            float bob = grav && kind != "key" ? 0 : Mathf.Sin(t * (kind == "key" ? 3 : 4)) * (kind == "key" ? 2f : 1.5f) * P;
            if (kind == "key")
            {
                sr.sprite = UIArt.ItemSprite(itemId); sr.color = Color.Lerp(Color.white, U.Hex("#fff0a0"), 0.3f + 0.3f * Mathf.Sin(t * 5)); sr.enabled = true;
                go.transform.position = new Vector3(x, y + 4 * P + bob, 0); go.transform.localScale = new Vector3(1.3f, 1.3f, 1);
                if (Random.value < 0.12f) Particles.Burst(x + (Random.value - 0.5f) * 14 * P, y + 0.6f, 1, Story.Items[itemId].color, 20, 0.5f, -40);
                return;
            }
            sr.sprite = kind == "item" ? UIArt.ItemSprite(itemId) : heart ? heartSprite : coinFrames[Mathf.FloorToInt(t * 12) % coinFrames.Length];
            if (kind == "item") sr.color = Color.Lerp(Color.white, Story.Items[itemId].color, 0.25f + 0.25f * Mathf.Sin(t * 6));
            sr.enabled = !(life < 2 && Mathf.FloorToInt(life * 10) % 2 == 1);
            go.transform.position = new Vector3(x, y + bob, 0); go.transform.localScale = Vector3.one;
        }
    }

    // ------------------------------------------------------------ NPC
    public class Npc : Actor
    {
        public string id; public System.Func<GameManager, System.Collections.IEnumerator> talk; public bool visible = true, lying; float t;
        public const float SCALE = 0.78f; // NPC sedikit lebih kecil dari Aren
        static readonly string[] EMOTES = { "♪", "!", "...", "♥", "?", "zz" };
        public bool talking; public readonly int[] walker; public float wx, wTarget, wTimer, emoteT, emoteCd, pause; public string emote; public bool moving; float walkDir = 1;
        readonly SpriteRenderer shadow; readonly Color tint; readonly float range;
        public Npc(Builder.NpcDef n, float y) : base("NPC_" + n.id, n.anim, 5)
        {
            id = n.id; talk = n.talk; visible = n.visible; walker = n.walker; x = n.x + 0.5f; this.y = y; w = 16 * P; h = 32 * P; t = Random.value * 3;
            scale = walker != null ? n.scale : SCALE; tint = n.tint; range = n.range; wTimer = 1 + Random.value * 3; emoteCd = 3 + Random.value * 10; pause = Random.value * 2;
            var sg = new GameObject("Shadow"); sg.transform.SetParent(go.transform, false); shadow = Res.SR(sg); shadow.sprite = Res.White; shadow.color = new Color(0, 0, 0, 0.2f); shadow.sortingOrder = 4;
        }
        public override void Tick(float dt, GameManager g)
        {
            t += dt; animT = t; emoteT -= dt; emoteCd -= dt; moving = false;
            if (!visible || lying) return;
            var Pl = g.player; bool busy = g.ui.DialogActive || (Pl != null && Pl.frozen);
            // saat berbicara: menghadap Aren dengan sprite samping
            talking = walker == null && g.ui.DialogActive && Pl != null && g.dialogNpcs.Contains(this) && Mathf.Abs(Pl.x - x) < 220 * P;
            if (talking) wTarget = wx;
            if (walker != null) // warga yang berjalan-jalan
            {
                if (pause > 0) { pause -= dt; if (pause <= 0) walkDir = Random.value < 0.5f ? -1 : 1; }
                else
                {
                    x += walkDir * 16 * P * dt; moving = true; face = walkDir;
                    if (x < walker[0] + 0.5f || x > walker[1] + 0.5f || Random.value < dt * 0.15f) { x = Mathf.Clamp(x, walker[0] + 0.5f, walker[1] + 0.5f); pause = 1 + Random.value * 3; walkDir = -walkDir; }
                    if (pause > 0 && g.OnDoor(x)) pause = 0;   // jangan diam di depan pintu
                }
                y = g.level.SurfaceY(Mathf.FloorToInt(x));
            }
            else // NPC cerita: berjalan-jalan di sekitar rumahnya, berhenti & menghadap Aren saat diajak bicara
            {
                wTimer -= dt;
                bool near = Pl != null && talk != null && Mathf.Abs(Pl.x - DrawX) < 34 * P && !g.OnDoor(DrawX);
                if (busy || talking || near) wTarget = wx;
                else if (wTimer <= 0)
                {
                    wTimer = 2.5f + Random.value * 4;   // jangan berhenti di depan pintu rumah
                    float tt = Random.value < 0.25f ? 0 : (Random.value * 2 - 1) * range * P;
                    for (int k = 0; k < 8 && g.OnDoor(x + tt); k++) tt = (Random.value * 2 - 1) * range * P;
                    wTarget = g.OnDoor(x + tt) ? wx : tt;
                }
                float d = wTarget - wx;
                if (Mathf.Abs(d) > 0.5f * P)
                {
                    float nx = wx + U.Sign(d) * Mathf.Min(Mathf.Abs(d), 18 * P * dt), px = x + nx + U.Sign(d) * 6 * P; var L = g.level;
                    bool bad = L != null && (px < 1.5f || px > L.W - 1.5f || Mathf.Abs(L.SurfaceY(Mathf.FloorToInt(px)) - y) > 3 * P);
                    if (bad) { wTarget = wx; wTimer = 1 + Random.value * 2; }
                    else { wx = nx; moving = true; face = U.Sign(d); }
                }
                if (Pl != null && (near || Mathf.Abs(Pl.x - x) < 60 * P) && !moving) { float sd = U.Sign(Pl.x - DrawX); if (sd != 0) face = sd; }
                if (talking) { float sd = U.Sign(Pl.x - DrawX); if (sd != 0) face = sd; }
            }
            if (emoteCd <= 0 && !busy) { emoteCd = 7 + Random.value * 10; emote = EMOTES[Random.Range(0, EMOTES.Length)]; emoteT = 1.8f; }
        }
        public bool ShowEmote(GameManager g) => emote != null && emoteT > 0 && visible && !lying && !talking && !(talk != null && g.nearNpc == this);
        public float DrawX => x + wx;
        public override void Render()
        {
            go.SetActive(visible); if (!visible) return;
            go.transform.rotation = Quaternion.identity;
            if (lying) // tidur di ranjang: sprite gabungan ranjang + kepala di bantal
            {
                var bed = Res.Image("prop/bed_sleep");
                if (bed != null) { sr.sprite = bed; sr.flipX = false; go.transform.position = new Vector3(x, y - 2 * P, 0); go.transform.localScale = Vector3.one; shadow.enabled = false; if (Random.value < 0.01f) Particles.Burst(x - 10 * P, y + 26 * P, 1, U.Hex("#b080ff"), 12, 0.8f, -18); return; }
                var c0 = Res.Clip(animName, "idle"); if (c0 != null) sr.sprite = c0.frames[0];
                go.transform.position = new Vector3(x, y + 6 * P, 0); go.transform.rotation = Quaternion.Euler(0, 0, 90); go.transform.localScale = new Vector3(scale, scale, 1); return;
            }
            shadow.enabled = true; shadow.transform.localPosition = new Vector3(0, 0, 0); shadow.transform.localScale = new Vector3(12 * P / scale, 2 * P / scale, 1);
            bool hasWalk = Res.HasSet(animName, "walk");
            string an = moving && (hasWalk || walker != null) ? "walk" : talking && Res.HasSet(animName, "talk") ? "talk" : talking && !hasWalk && Res.HasSet(animName, "side") ? "side" : "idle";
            var c = Res.Clip(animName, an); if (c != null) sr.sprite = c.At(t); sr.color = tint;
            sr.flipX = face < 0;
            // napas pelan saat diam (sprite MEMORIA hanya punya frame jalan)
            float br = !moving && c != null && c.frames.Length == 1 ? 1 + Mathf.Sin(t * 2.4f) * 0.015f : 1;
            go.transform.position = new Vector3(Mathf.Round(DrawX * 16) / 16f, Mathf.Round(y * 16) / 16f, 0);
            if (!hasWalk && walker == null && moving && !talking) go.transform.rotation = Quaternion.Euler(0, 0, -face * 3);
            go.transform.localScale = new Vector3(scale, scale * br, 1);
        }
    }

    // ------------------------------------------------------------ pendamping (Nara)
    public class Companion : Actor
    {
        // Nara: ksatria AI yang bergerak sendiri (menjelajah, memilih musuh sendiri), punya HP dan bisa tumbang (ronde 13)
        public int maxHp = 12, hp = 12; public bool down; public string mode = "roam";
        float cd = 1, atkT, invT, hurtT, thinkT, waitT = 1, retreat, goal; int combo;
        Body pendTgt; float pendT = -1; readonly SpriteRenderer hpBg, hpFg;
        public Companion(float x, float y) : base("Nara", "npc_hunter", 19)
        {
            this.x = x; this.y = y; goal = x; w = 12 * P; h = 28 * P; scale = Npc.SCALE; go.transform.SetParent(GameManager.I.world, false);
            hpBg = Level.Quad(go.transform, new Vector2(0, 44 * P), new Vector2(20 * P, 4 * P), new Color(0, 0, 0, 0.6f), 30);
            hpFg = Level.Quad(go.transform, new Vector2(0, 44 * P), new Vector2(18 * P, 2 * P), U.Hex("#70e070"), 31);
        }
        public override void Hurt(int dmg, float dir, GameManager g)
        {
            if (down || invT > 0) return;
            hp -= dmg; invT = 0.9f; hurtT = 0.3f; vx = dir * 120 * P; vy = 150 * P; pendTgt = null; pendT = -1; atkT = 0;
            Particles.Burst(x, y + 16 * P, 6, U.Hex("#ff9070"), 70, 0.4f, 0); AudioHub.I.Play("hurt");
            if (hp <= 0) { hp = 0; down = true; anim = "die"; animT = 0; vx = 0; g.ui.popups.Add(new GameUI.Popup { text = "Nara tumbang!" }); }
        }
        public override void Render()
        {
            var c = Res.Clip(animName, anim); if (c != null) sr.sprite = c.At(animT);
            sr.flipX = face < 0;
            go.transform.position = new Vector3(Mathf.Round(x * 16) / 16f, Mathf.Round(y * 16) / 16f, 0);
            go.transform.rotation = Quaternion.identity; go.transform.localScale = new Vector3(scale, scale, 1);
            float a = down ? Mathf.Max(0.35f, 1 - animT * 0.3f) : (invT > 0 && Mathf.FloorToInt(invT * 20) % 2 == 1 ? 0.25f : 1f);
            sr.color = new Color(1, 1, 1, a);
            bool bar = !down && hp < maxHp; hpBg.enabled = hpFg.enabled = bar;
            if (bar)
            {
                float k = (float)hp / maxHp; hpFg.color = k > 0.4f ? U.Hex("#70e070") : U.Hex("#ff7050");
                hpFg.transform.localScale = new Vector3(18 * P * k / scale, 2 * P / scale, 1); hpFg.transform.localPosition = new Vector3(-9 * P * (1 - k) / scale, 44 * P / scale, 0);
                hpBg.transform.localScale = new Vector3(20 * P / scale, 4 * P / scale, 1); hpBg.transform.localPosition = new Vector3(0, 44 * P / scale, 0);
            }
            if (anim == "run" && onGround && Random.value < 0.08f) Particles.Burst(x - face * 4 * P, y + P, 1, U.Hex("#d8c8a8"), 20, 0.3f, 0);
        }
        public override void Tick(float dt, GameManager g)
        {
            var Pl = g.player; var L = g.level; animT += dt; cd -= dt; atkT -= dt; invT -= dt; hurtT -= dt; thinkT -= dt;
            if (down)
            {
                vx *= 0.9f; Phys.Move(L, this, dt);
                // bangkit lagi setelah 15 detik bila tidak sedang melawan boss
                if (animT > 15 && !(g.boss != null && !g.boss.dead)) { down = false; hp = Mathf.CeilToInt(maxHp / 2f); invT = 1.5f; anim = "idle"; g.ui.popups.Add(new GameUI.Popup { text = "Nara bangkit lagi!" }); }
                return;
            }
            if (Mathf.Abs(Pl.x - x) > 420 * P || y < -1.5f || Mathf.Abs(Pl.y - y) > 200 * P) { x = Pl.x - Pl.face * 26 * P; y = Pl.y; vx = vy = 0; goal = x; }
            // pilih target sendiri: musuh terdekat dari posisi Nara
            Body best = null; float bd = 190 * P;
            if (!Pl.frozen)
            {
                foreach (var e in g.actors) if (e is Enemy en && en.state != "die") { float d = Mathf.Abs(en.x - x); if (d < bd && Mathf.Abs(en.y - y) < 60 * P) { bd = d; best = en; } }
                if (best == null && g.boss != null && !g.boss.dead && g.boss.state != "intro" && Mathf.Abs(g.boss.x - x) < 230 * P) best = g.boss;
            }
            float speed = -1;
            if (hurtT <= 0)
            {
                if (best != null)
                {
                    mode = "fight";
                    if (best == g.boss && thinkT <= 0) { thinkT = 1.5f + Random.value * 1.5f; retreat = Random.value < 0.35f ? 0.7f : 0; }
                    retreat = Mathf.Max(0, retreat - dt);
                    float side = U.Sign(x - best.x); if (side == 0) side = -1;
                    goal = retreat > 0 ? best.x + side * (best.w / 2 + 70 * P) : best.x + side * (best.w / 2 + 10 * P);
                    speed = retreat > 0 ? 120 : 95;
                }
                else
                {
                    mode = "roam";   // menjelajah sendiri di sekitar area Aren, bukan meniru gerakannya
                    bool far = Mathf.Abs(Pl.x - x) > 230 * P;
                    if (far) { goal = Pl.x + (Random.value < 0.5f ? -1 : 1) * (40 + Random.value * 60) * P; waitT = 0; }
                    else if (Mathf.Abs(goal - x) < 4 * P) { waitT -= dt; if (waitT <= 0) { goal = Pl.x + (Random.value * 2 - 1) * 170 * P; waitT = 0.8f + Random.value * 2.2f; } }
                    goal = Mathf.Clamp(goal, 0.5f, L.W - 0.5f);
                    speed = far ? 125 : 55;
                }
            }
            float dx = goal - x;
            if (speed >= 0) vx = atkT > 0 ? 0 : (Mathf.Abs(dx) > 3 * P ? U.Sign(dx) * speed * P : 0);
            // lompat sendiri bila terhalang dinding atau ada celah di depan
            if (onGround && vx != 0)
            {
                int dir = (int)U.Sign(vx), fx = Mathf.FloorToInt(x + dir * 10 * P), fy = Mathf.FloorToInt(y - 2 * P);
                bool wall = L.Solid(fx, Mathf.FloorToInt(y + 6 * P)), gap = !L.Solid(fx, fy) && !L.OneWay(fx, fy);
                if (wall || gap) vy = 300 * P;
            }
            Phys.Move(L, this, dt);
            if (best != null && cd <= 0 && atkT <= 0 && hurtT <= 0 && Mathf.Abs(best.x - x) < best.w / 2 + 22 * P && Mathf.Abs(best.y - y) < 40 * P)
            {
                face = U.Sign(best.x - x) != 0 ? U.Sign(best.x - x) : 1; combo = (combo + 1) % 3; cd = 1.4f; atkT = 0.5f; animT = 0; pendT = 0.22f; pendTgt = best; AudioHub.I.Play("swing");
            }
            else if (atkT <= 0 && hurtT <= 0) face = Mathf.Abs(vx) > 0.01f ? U.Sign(vx) : (best != null ? (U.Sign(best.x - x) != 0 ? U.Sign(best.x - x) : 1) : face);
            if (pendT > 0)
            {
                pendT -= dt;
                if (pendT <= 0 && pendTgt != null)
                {
                    var t = pendTgt; pendTgt = null;
                    bool alive = t is Enemy te ? te.state != "die" && !te.remove : !(t is Boss tb) || !tb.dead;
                    if (alive && Mathf.Abs(t.x - x) < t.w / 2 + 30 * P)
                    {
                        if (t is Enemy en2) en2.Hurt(1, face, g); else if (t is Boss b2) b2.Hurt(1, g);   // damage Nara dikurangi (1)
                        FX.Add(combo == 2 ? "cleave" : "slash", x + face * 16 * P, y + 14 * P, 0.55f, face < 0); FX.Add("hit", t.x, t.y + t.h / 2, 0.5f);
                    }
                }
            }
            string a = hurtT > 0 ? "hurt" : atkT > 0 ? (combo == 0 ? "shoot" : combo == 1 ? "atk2" : "atk3") : !onGround ? "run" : Mathf.Abs(vx) > 80 * P ? "run" : Mathf.Abs(vx) > 0.01f ? "walk" : "idle";
            if (a != anim) { anim = a; animT = 0; }
        }
    }

    // ------------------------------------------------------------ target mode bertahan (pasukan & barikade)
    public interface ITarget { float X { get; } float Y { get; } void Damage(int n); }

    public class Ally : Actor, ITarget
    {
        public override void Render() { base.Render(); var c = u.tint; c.a = hitT > 0 ? 0.5f : 1f; sr.color = c; }
        public readonly UnitDef u; public int hp, dir = 1; public bool dead; float cd, pendT = -1; Actor pendTgt;
        public float X => x; public float Y => y;
        public Ally(string key, float x, float y) : base("Ally_" + key, Story.Units[key].anim, 15) { u = Story.Units[key]; this.x = x; this.y = y; w = 12 * P; h = 28 * P; hp = u.hp; scale = u.scale; anim = "walk"; }
        bool swing, shotPending;
        public void Damage(int n) { if (dead) return; hp -= n; hitT = 0.15f; if (hp <= 0) { dead = true; anim = "die"; animT = 0; AudioHub.I.Play("die"); } }
        public override void Tick(float dt, GameManager g)
        {
            animT += dt; cd -= dt; hitT -= dt;
            if (dead) { if (animT > 1.2f) remove = true; Phys.Move(g.level, this, dt); return; }
            Actor best = null; float bd = 1e9f;
            foreach (var e in g.actors) if (e is Enemy en && en.state != "die") { float d = (en.x - x) * dir; if (d > -10 * P && d < bd) { bd = d; best = en; } }
            if (g.boss != null && !g.boss.dead && (g.boss.x - x) * dir < bd) { best = g.boss; bd = (g.boss.x - x) * dir - g.boss.w / 2; }
            if (best != null && bd < u.range * P)
            {
                vx = 0;
                if (cd <= 0)
                {
                    cd = u.cd; swing = !swing; anim = u.ranged ? "throw" : swing ? "atk" : "atk2"; animT = 0;
                    pendT = u.ranged ? 0.42f : 0.22f; pendTgt = best; shotPending = u.ranged;
                }
            }
            else { vx = u.speed * P * dir; if (animT > 0.5f || anim == "idle") anim = "walk"; }
            face = dir;
            if (pendT > 0)
            {
                pendT -= dt;
                if (pendT <= 0 && pendTgt != null)
                {
                    if (shotPending) { g.Shoot(x + 10 * P * dir, y + 14 * P, pendTgt.x, pendTgt.CY, "arrow", true); AudioHub.I.Play("shoot"); }
                    else if (pendTgt is Boss b) b.Hurt(u.dmg, g); else pendTgt.Hurt(u.dmg, 1, g);
                    pendTgt = null;
                }
            }
            if (anim != "walk" && animT > Dur(anim) + 0.05f) anim = "idle";
            Phys.Move(g.level, this, dt);
            if (hitWall != 0 && onGround && anim == "walk") { vy = 300 * P; onGround = false; } // melompati rintangan, tidak tersangkut
            if (g.defense != null) x = Mathf.Clamp(x, g.defense.x0 + 20 * P, g.defense.x1 - 20 * P);
        }
    }

    // ------------------------------------------------------------ BOSS
    public class Boss : Actor
    {
        public readonly BossDef d; public int hp, maxHp; public float t, homeY, homeX0; public bool dead, shield, isFly, transformReady, transforming; int cycle, nSp; bool didHit;
        public Boss(string type, float x, float y) : base("Boss_" + type, Story.Bosses[type].anim, 11)
        {
            d = Story.Bosses[type]; this.x = x; this.y = y; w = d.w * P; h = d.h * P; hp = maxHp = d.hp; face = -1; scale = d.scale; state = "intro";
            isFly = false; homeX0 = x; if (isFly) { this.y = y + 70 * P; } homeY = this.y;
        }
        public override bool Hittable => state != "die" && state != "intro" && state != "transform";
        public void Hurt(int dmg, GameManager g)
        {
            if (!Hittable) return;
            if (shield) { AudioHub.I.Play("clink"); Particles.Burst(x - face * 10 * P, CY, 4, U.Hex("#c0e0ff"), 60, 0.2f); return; }
            hp -= dmg; hitT = 0.1f; AudioHub.I.Play("hit"); Particles.Burst(x, CY, 6, Color.white, 100, 0.3f);
            if (hp <= 0 && d.next != null) { hp = 0; state = "transform"; t = 0; vx = 0; SetAnim("hurt"); AudioHub.I.Play("die"); g.Shake(1f, 5); FX.Add("shburst", x, CY, 1.2f); return; }
            if (hp <= 0) { state = "die"; SetAnim("die"); t = 0; AudioHub.I.Play("die"); g.Shake(1.2f, 4); FX.Add("boom", x, CY, 1.4f, false, 0, null, 0.3f); FX.Add("boom2", x - 14 * P, y + h * 0.7f, 1f, false, 0, null, 0.8f); FX.Add("boom2", x + 16 * P, y + h * 0.3f, 1f, false, 0, null, 1.2f); }
        }
        public override void Hurt(int dmg, float dir, GameManager g) { Hurt(dmg, g); }
        void Pick(GameManager g)
        {
            var Pl = g.player; float dist = Mathf.Abs(Pl.x - x); bool ph2 = hp < maxHp / 2;
            face = U.Sign(Pl.x - x) != 0 ? U.Sign(Pl.x - x) : face; t = 0; cycle++; didHit = false; float r = Random.value;
            switch (d.key)
            {
                case "guardian": state = cycle % 4 == 2 ? "roots" : dist < 50 * P ? "melee" : r < 0.35f ? "slam" : r < 0.6f ? "spores" : r < 0.8f ? "roots" : "walk"; break;
                case "behemoth": state = cycle % 4 == 2 ? "geyser" : dist < 55 * P ? "melee" : r < 0.4f ? "charge" : r < 0.65f ? "rocks" : r < 0.85f ? "geyser" : "walk"; break;
                case "sentinel": state = cycle % 4 == 2 ? "quake" : cycle % 3 == 0 ? "shield" : dist < 55 * P ? "melee" : r < 0.6f ? "wave" : "walk"; break;
                case "nightborne": state = cycle % 4 == 2 ? "meteor" : dist < 48 * P ? "melee" : r < 0.22f ? "skulls" : r < 0.42f ? "leap" : r < 0.6f ? "teleport" : r < 0.75f ? "dash" : "run"; break;
                case "veyr": state = cycle % 4 == 1 ? "abyss" : ph2 && cycle % 4 == 0 ? "summon" : r < 0.35f ? "dash" : r < 0.65f ? "orbs" : r < 0.85f ? "teleport" : "walk"; break;
                default: state = cycle % 4 == 2 ? "thorns" : ph2 && cycle % 5 == 0 ? "summon" : dist < 46 * P ? "melee" : r < 0.25f ? "skulls" : r < 0.45f ? "leap" : r < 0.6f ? "rain" : r < 0.75f ? "teleport" : "run"; break;
            }
        }
        void Ground(GameManager g, float dt) { if (!isFly) Phys.Move(g.level, this, dt); }
        public override void Tick(float dt, GameManager g)
        {
            var Pl = g.player; var L = g.level; bool ph2 = hp < maxHp / 2; float spd = ph2 ? 1.3f : 1f;
            t += dt; animT += dt; hitT -= dt;
            if (state == "die")
            {
                vx = 0; Ground(g, dt);
                if (Random.value < 0.3f) Particles.Burst(x + (Random.value - 0.5f) * w, y + Random.value * h, 3, U.Hex("#c080ff"), 80, 0.6f);
                if (t > 2f) dead = true; return;
            }
            if (state == "transform")
            {
                vx = 0; Ground(g, dt); SetAnim("hurt");
                if (Random.value < 0.5f) Particles.Burst(x + (Random.value - 0.5f) * 30 * P, y + Random.value * 60 * P, 2, U.Hex("#a040ff"), 60, 0.6f, -60);
                if (t > 1.3f) transformReady = true; return;
            }
            switch (state)
            {
                case "intro": SetAnim("idle"); Ground(g, dt); if (t > 1.2f) Pick(g); break;
                case "walk": face = U.Sign(Pl.x - x) != 0 ? U.Sign(Pl.x - x) : face; vx = face * d.speed * spd * P; SetAnim("walk"); Ground(g, dt); if (t > 1.4f) Pick(g); break;
                case "melee":
                    {
                        vx = 0; SetAnim("atk"); Ground(g, dt); float dur = Dur("atk");
                        if (t > dur * 0.5f && !didHit)
                        {
                            didHit = true; float reach = w / 2 + 34 * P;
                            string mfx = d.key == "heart" ? "scythe" : d.key == "nightborne" ? "voidx" : d.key == "behemoth" ? "smash" : d.key == "veyr" ? "claw" : "cleave";
                            FX.Add(mfx, x + face * (w / 2 + 14 * P), CY, mfx == "claw" ? 1f : 0.85f, face < 0);
                            var box = new Box(face > 0 ? x : x - reach, y, face > 0 ? x + reach : x, y + h);
                            if (Phys.Hit(box, Pl)) g.HurtPlayer(d.dmg, face, false); if (g.companion != null && Phys.Hit(box, g.companion)) g.companion.Hurt(d.dmg, face, g); g.Shake(0.2f, 2);
                        }
                        if (t > dur + 0.4f / spd) Pick(g); break;
                    }
                case "slam":
                    if (t < 0.05f) { vy = 400 * P; vx = (Pl.x - x) * 1.1f; }
                    SetAnim(onGround && t > 0.2f ? "idle" : "walk"); Ground(g, dt);
                    if (onGround && t > 0.2f && !didHit)
                    {
                        didHit = true; vx = 0; g.Shake(0.4f, 4); AudioHub.I.Play("thud");
                        for (int s = -1; s <= 1; s += 2) g.AddProj(new Proj(x + s * 20 * P, y + 5 * P, s * 150 * spd * P, 0, U.Hex("#80ff90"), true, 4) { life = 2.5f });
                    }
                    if (t > 1.6f) Pick(g); break;
                case "spores":
                    vx = 0; SetAnim("atk"); Ground(g, dt);
                    if (t > 0.5f && !didHit) { didHit = true; for (int i = 0; i < (ph2 ? 7 : 5); i++) g.AddProj(new Proj(x, y + h, face * (40 + i * 35) * P, (220 + Random.value * 60) * P, U.Hex("#d0ff80"), true) { grav = 400 * P, ghost = true }); }
                    if (t > 1.4f) Pick(g); break;
                case "charge":
                    if (t < 0.7f) { vx = 0; SetAnim("idle"); x += Mathf.Sin(t * 80) * 0.6f * P; }
                    else { vx = face * 270 * spd * P; SetAnim("walk"); if (Random.value < 0.4f) Particles.Burst(x - face * 20 * P, y + 4 * P, 2, U.Hex("#ff9040"), 40, 0.4f); if (Random.value < 0.15f) FX.Add("flames", x - face * 20 * P, y + 8 * P, 0.5f); }
                    Ground(g, dt);
                    if (hitWall != 0 || (g.camLock.HasValue && (x < g.camLock.Value.x + 30 * P || x > g.camLock.Value.y - 30 * P) && t > 0.8f)) { state = "stun"; t = 0; g.Shake(0.5f, 5); AudioHub.I.Play("thud"); vx = 0; }
                    if (t > 3) Pick(g); break;
                case "stun": SetAnim("hurt"); vx = 0; Ground(g, dt); if (t > 1.4f) Pick(g); break;
                case "rocks":
                    vx = 0; SetAnim("atk"); Ground(g, dt);
                    if (t > 0.4f && t < 2.2f && Random.value < dt * (ph2 ? 9 : 6)) g.AddProj(new Proj(Pl.x + (Random.value - 0.5f) * 140 * P, g.viewH - 0.3f, 0, -30 * P, U.Hex("#ff8040"), true, 4) { grav = 500 * P, ghost = true, life = 3, fxn = "fireball", fs = 0.4f, rotFx = true, imp = "lava" });
                    if (t > 2.6f) Pick(g); break;
                case "shield": shield = true; vx = 0; SetAnim("shield"); Ground(g, dt); if (t > 2.4f) { shield = false; Pick(g); } break;
                case "wave":
                    vx = 0; SetAnim("atk"); Ground(g, dt);
                    if (t > 0.5f && !didHit)
                    {
                        didHit = true; g.AddProj(new Proj(x + face * 20 * P, y + 8 * P, face * 190 * P, 0, U.Hex("#a0d0ff"), true, 5) { life = 3 });
                        if (ph2) g.AddProj(new Proj(x + face * 20 * P, y + 40 * P, face * 170 * P, 0, U.Hex("#a0d0ff"), true, 5) { life = 3 });
                    }
                    if (t > 1.3f) Pick(g); break;
                case "dash":
                    if (t < 0.35f) { vx = 0; SetAnim("idle"); } else { vx = face * 300 * P; SetAnim("atk"); if (Phys.Overlap(this, Pl)) g.HurtPlayer(d.dmg, face, false); if (g.companion != null && Phys.Overlap(this, g.companion)) g.companion.Hurt(d.dmg, face, g); }
                    Ground(g, dt); if (t > 0.9f || hitWall != 0) Pick(g); break;
                case "orbs":
                    vx = 0; SetAnim("throw"); Ground(g, dt);
                    if (t > 0.4f && !didHit) { didHit = true; for (int i = -1; i <= 1; i++) g.AddProj(new Proj(x, y + 24 * P, face * 130 * P, i * 50 * P, U.Hex("#c060ff"), true, 4) { ghost = true, life = 3, fxn = "shadowbolt", fs = 0.4f, rotFx = true }); }
                    if (t > 1.1f) Pick(g); break;
                case "teleport":
                    vx = 0; SetAnim("idle"); Ground(g, dt);
                    if (t > 0.5f && !didHit)
                    {
                        didHit = true; Particles.Burst(x, y + 1.2f, 16, U.Hex("#c060ff"), 90, 0.5f); FX.Add("shburst", x, y + 24 * P, 0.8f);
                        float lo = g.camLock.HasValue ? g.camLock.Value.x : 0, hi = g.camLock.HasValue ? g.camLock.Value.y : L.W;
                        x = Mathf.Clamp(Pl.x - Pl.face * 50 * P, lo + 30 * P, hi - 30 * P); Particles.Burst(x, y + 1.2f, 16, U.Hex("#c060ff"), 90, 0.5f); FX.Add("shburst", x, y + 24 * P, 0.8f);
                    }
                    if (t > 0.8f) { state = "dash"; t = 0.3f; face = U.Sign(Pl.x - x) != 0 ? U.Sign(Pl.x - x) : 1; } break;
                // ---- serangan lantai: harus melompat ke pijakan yang muncul untuk menghindar
                case "quake":   // Sentinel: Gelombang Kuno, lantai dialiri energi biru
                    vx = 0; SetAnim(t < 0.8f ? "atk" : "shield"); shield = t > 0.8f; Ground(g, dt);
                    if (!didHit && t > 0.4f) { didHit = true; FX.Add("warn", x, y + h + 14 * P, 0.6f); g.Shake(0.6f, 4); AudioHub.I.Play("thud"); g.FloorHazard("quake", U.Hex("#d0b080"), ph2 ? 3.6f : 3f, 3, new[] { 10f, 9f, 10f }, false, false, "earth"); }
                    if (t > 0.4f + (ph2 ? 4.9f : 4.3f)) { shield = false; Pick(g); } break;
                case "abyss":   // Veyr: Duri Bayangan — duri hitam muncul beruntun mengejar posisi Aren
                {
                    vx = 0; SetAnim(t < 0.5f ? "throw" : "idle"); Ground(g, dt);
                    if (!didHit && t > 0.35f) { didHit = true; nSp = 0; AudioHub.I.Play("shoot"); FX.Add("void", x, y + 22 * P, 0.6f); FX.Add("warn", x, y + h + 14 * P, 0.6f); }
                    float gap = ph2 ? 0.32f : 0.42f; int nMax = ph2 ? 7 : 5;
                    if (didHit && nSp < nMax && t > 0.5f + nSp * gap) { nSp++; g.AddErupt(new GameManager.Erupt { x = Pl.x + (Random.value - 0.5f) * 10 * P, warn = 0.6f, fx = "shspikes", fs = 0.62f, w = 30, h = 30, color = U.Hex("#aa46ff"), sfx = "hit" }); }
                    if (t > 0.9f + nMax * gap + 0.6f) Pick(g); break;
                }
                case "roots":   // Forest Guardian: Akar Bumi — retakan & duri tanah menjalar ke arah Aren
                {
                    vx = 0; SetAnim("atk"); Ground(g, dt);
                    if (!didHit && t > 0.45f)
                    {
                        didHit = true; g.Shake(0.3f, 3); AudioHub.I.Play("thud"); FX.Add("crater", x + face * 16 * P, y, 0.5f, floor: true);
                        int n = ph2 ? 9 : 7;
                        for (int i = 0; i < n; i++) g.AddErupt(new GameManager.Erupt { x = x + face * (34 + i * 26) * P, warn = 0.45f, fx = "earth", fs = 0.45f, fx2 = "dust", fs2 = 0.35f, w = 26, h = 28, color = U.Hex("#96e66e"), sfx = i % 2 == 1 ? "thud" : null }, i * 0.12f);
                        if (ph2) for (int i = 0; i < n; i++) g.AddErupt(new GameManager.Erupt { x = x - face * (34 + i * 26) * P, warn = 0.45f, fx = "earth", fs = 0.45f, w = 26, h = 28, color = U.Hex("#96e66e"), sfx = null }, 0.5f + i * 0.12f);
                    }
                    if (t > (ph2 ? 2.6f : 2f)) Pick(g); break;
                }
                case "geyser":  // Magma Golem: Letusan Lava — pilar api meletus di bawah Aren
                {
                    vx = 0; SetAnim(t < 0.6f ? "atk" : "idle"); Ground(g, dt);
                    if (!didHit && t > 0.5f)
                    {
                        didHit = true; g.Shake(0.5f, 4); AudioHub.I.Play("rumble"); FX.Add("slam", x, y, 0.6f, floor: true);
                        int n = ph2 ? 5 : 4; var lk = g.camLock ?? new Vector2(Pl.x - 10, Pl.x + 10);
                        for (int i = 0; i < n; i++)
                        {
                            float ex = i == 0 ? Pl.x : Mathf.Clamp(Pl.x + (i % 2 == 1 ? 1 : -1) * Mathf.Ceil(i / 2f) * 58 * P + (Random.value - 0.5f) * 16 * P, lk.x + 20 * P, lk.y - 20 * P);
                            g.AddErupt(new GameManager.Erupt { x = ex, warn = 0.85f, fx = "firepillar", fs = 0.75f, fx2 = "lava", fs2 = 0.6f, w = 26, h = 70, color = U.Hex("#ff6e1e"), sfx = "thud" }, i * 0.18f);
                        }
                    }
                    if (t > 2.4f) Pick(g); break;
                }
                case "meteor":  // NightBorne: Hujan Meteor — bola api jatuh ke titik bertanda
                {
                    vx = 0; SetAnim(t < 0.6f ? "throw" : "idle"); Ground(g, dt);
                    if (!didHit && t > 0.4f) { didHit = true; nSp = 0; AudioHub.I.Play("shoot"); FX.Add("cast", x, y + h * 0.8f, 0.8f); }
                    if (didHit && nSp < (ph2 ? 8 : 6) && t > 0.6f + nSp * 0.28f)
                    {
                        nSp++; var lk = g.camLock ?? new Vector2(Pl.x - 10, Pl.x + 10);
                        float ex = nSp % 2 == 1 ? Pl.x + (Random.value - 0.5f) * 20 * P : lk.x + 20 * P + Random.value * (lk.y - lk.x - 40 * P);
                        g.AddErupt(new GameManager.Erupt { x = ex, warn = 0.9f, fall = true, fx = "meteor", fs = 0.6f, w = 34, h = 40, color = U.Hex("#ff5a28"), sfx = "thud" });
                    }
                    if (t > 3.4f) Pick(g); break;
                }
                case "thorns":  // Hollow Heart: duri Dark Bloom menutupi lantai, pijakan acak
                    vx = 0; SetAnim(t < 0.6f ? "throw" : "idle"); Ground(g, dt);
                    if (!didHit && t > 0.4f) { didHit = true; FX.Add("warn", x, y + h + 14 * P, 0.6f); g.Shake(0.7f, 4); AudioHub.I.Play("rumble"); g.FloorHazard("thorns", U.Hex("#a040c0"), ph2 ? 4f : 3.4f, 3, new[] { 10f, 8f, 10f }, ph2, true, "mist"); }
                    if (didHit && ph2 && t > 1.8f && t < 4.2f && Random.value < dt * 4)
                        g.AddProj(new Proj(Pl.x + (Random.value - 0.5f) * 100 * P, g.viewH - 0.3f, 0, -40 * P, U.Hex("#c060ff"), true, 5) { grav = 300 * P, skull = true, ghost = true, life = 3 });
                    if (t > 0.4f + (ph2 ? 4.7f : 4.1f)) Pick(g); break;
                case "summon":
                    vx = 0; SetAnim("throw"); Ground(g, dt);
                    if (t > 0.5f && !didHit) { didHit = true; g.SpawnEnemy("wisp", x - 40 * P, y + 50 * P); g.SpawnEnemy("wisp", x + 40 * P, y + 50 * P); }
                    if (t > 1.2f) Pick(g); break;
                // ---- The Hollow Heart (Dark Assassin)
                case "run":
                    face = U.Sign(Pl.x - x) != 0 ? U.Sign(Pl.x - x) : face; vx = face * d.speed * 2.2f * spd * P; SetAnim("run"); Ground(g, dt);
                    if (Random.value < 0.25f) Particles.Burst(x - face * 8 * P, y + 4 * P, 1, U.Hex("#6a3a8a"), 30, 0.4f, -20);
                    if (Mathf.Abs(Pl.x - x) < 40 * P) { t = 0; state = "melee"; vx = 0; didHit = false; }
                    else if (t > 1.3f || hitWall != 0) Pick(g); break;
                case "skulls":
                    vx = 0; SetAnim("throw"); Ground(g, dt);
                    if (t > 0.45f && !didHit)
                    {
                        didHit = true; AudioHub.I.Play("shoot");
                        for (int i = 0; i < (ph2 ? 4 : 3); i++) g.AddProj(new Proj(x + face * 14 * P, y + (40 - i * 4) * P, face * (110 + i * 25) * P, -(i - 1) * 40 * P, U.Hex("#a060ff"), true, 6) { ghost = true, life = 3.2f, skull = d.key != "nightborne", home = 120, fxn = d.key == "nightborne" ? "shadowbolt" : null, fs = 0.5f, rotFx = true, imp = "shadowimp" });
                    }
                    if (t > 1.2f) Pick(g); break;
                case "leap":
                    if (t < 0.02f) { vy = 420 * P; vx = Mathf.Clamp((Pl.x - x) * 1.2f, -260 * P, 260 * P); onGround = false; }
                    Ground(g, dt); SetAnim(onGround && t > 0.15f ? "land" : "leap");
                    if (onGround && t > 0.15f && !didHit)
                    {
                        didHit = true; vx = 0; g.Shake(0.45f, 4); AudioHub.I.Play("thud");
                        for (int s = -1; s <= 1; s += 2) g.AddProj(new Proj(x + s * 16 * P, y + 6 * P, s * 170 * spd * P, 0, U.Hex("#a060ff"), true, 6) { life = 1.6f, ghost = true, quake = true });
                    }
                    if (t > 1.5f) Pick(g); break;
                case "descend":
                    {
                        float gy = L.SurfaceY(Mathf.FloorToInt(x)) + 6 * P, ty = t < 3.5f ? gy : homeY;
                        y += (ty - y) * Mathf.Min(1, dt * 3); SetAnim(t < 3.5f ? "idle" : "walk"); if (t > 4.5f) Pick(g); break;
                    }
                case "rain":
                    vx = 0; Ground(g, dt); SetAnim(t < 0.5f ? "throw" : "idle");
                    if (t > 0.3f && t < 2.4f && Random.value < dt * (ph2 ? 10 : 6))
                    {
                        float tx = Random.value < 0.5f || g.defense == null ? Pl.x : g.defense.baseBody.x;
                        g.AddProj(new Proj(tx + (Random.value - 0.5f) * 120 * P, g.viewH - 0.3f, 0, -40 * P, U.Hex("#c060ff"), true, 5) { grav = 300 * P, ghost = true, life = 3, skull = d.key == "heart" });
                    }
                    if (t > 2.8f) Pick(g); break;
                case "beam":
                    y += (homeY - 30 * P - y) * Mathf.Min(1, dt * 3); SetAnim("atk");
                    if (t > 0.8f && t < 2.2f && Mathf.FloorToInt(t * 6) != Mathf.FloorToInt((t - dt) * 6))
                        g.AddProj(new Proj(x - 30 * P, y, -170 * P, (Random.value - 0.7f) * 60 * P, U.Hex("#ff60c0"), true, 4) { ghost = true });
                    if (t > 2.6f) Pick(g); break;
            }
            if (isFly) { x += (Mathf.Sin(g.time * 0.5f) * 30 * P + homeX0 - x) * dt; face = -1; }
            if (g.camLock.HasValue) x = Mathf.Clamp(x, g.camLock.Value.x + 14 * P, g.camLock.Value.y - 14 * P);
            if ((d.key == "heart" || d.key == "nightborne") && Random.value < 0.2f) Particles.Burst(x + (Random.value - 0.5f) * 24 * P, y + Random.value * 60 * P, 1, U.Hex("#8040c0"), 15, 0.6f, -30);
            if (d.key == "behemoth" && Random.value < 0.25f) Particles.Burst(x + (Random.value - 0.5f) * w, y + Random.value * h, 1, U.Hex("#ff8030"), 20, 0.7f, -50);
            if (state != "intro" && Phys.Overlap(this, Pl)) g.HurtPlayer(d.dmg, U.Sign(Pl.x - x) != 0 ? U.Sign(Pl.x - x) : 1, false);
            if (state != "intro" && g.companion != null && Phys.Overlap(this, g.companion)) g.companion.Hurt(d.dmg, U.Sign(g.companion.x - x) != 0 ? U.Sign(g.companion.x - x) : 1, g);
        }
        public override void Render()
        {
            base.Render();
            sr.color = shield ? new Color(0.7f, 0.85f, 1f, 1f) : new Color(1, 1, 1, hitT > 0 ? 0.45f : 1f);
        }
    }

    // ------------------------------------------------------------ efek sprite (pool): FX.Add(nama, x, y, ...)
    public static class FX
    {
        class E { public SpriteRenderer sr; public AnimClip c; public float x, y, t, s, rot, hold, sp, ox, oy, a, vx, vy; public bool flip, on; public Actor follow; }
        static readonly List<E> pool = new List<E>(); static int next; static Transform root;
        public static void Init(Transform parent)
        {
            root = new GameObject("FX").transform; root.SetParent(parent, false); pool.Clear();
            for (int i = 0; i < 180; i++) { var go = new GameObject("fx"); go.transform.SetParent(root, false); var sr = Res.SR(go); sr.sortingOrder = 38; go.SetActive(false); pool.Add(new E { sr = sr }); }
        }
        // floor: y = garis lantai (dasar efek menapak lantai); center: x,y = pusat visual efek; vx/vy: gerak (unit/detik)
        public static void Add(string name, float x, float y, float s = 1, bool flip = false, float rot = 0, Actor follow = null, float delay = 0, float hold = 0, float sp = 1, float a = 1,
                               bool floor = false, bool center = false, float vx = 0, float vy = 0)
        {
            if (root == null) return; var c = Res.FxClip(name); if (c == null) return;
            var D = Res.Fx(name); const float P = 1f / 16f;
            if (D != null && floor) y += D.by * s * P;
            if (D != null && center) { x -= D.cx * s * P * (flip ? -1 : 1); y += D.cy * s * P; }
            var e = pool[next]; next = (next + 1) % pool.Count;
            e.c = c; e.x = x; e.y = y; e.t = -delay; e.s = s; e.flip = flip; e.rot = rot; e.hold = hold; e.sp = sp; e.a = a; e.follow = follow; e.on = true; e.vx = vx; e.vy = vy;
            if (follow != null) { e.ox = x - follow.x; e.oy = y - follow.y; }
            e.sr.gameObject.SetActive(false);
        }
        public static void Tick(float dt)
        {
            foreach (var e in pool)
            {
                if (!e.on) continue; e.t += dt * e.sp;
                if (e.follow != null) { e.x = e.follow.x + e.ox; e.y = e.follow.y + e.oy; } else if (e.t >= 0) { e.x += e.vx * dt; e.y += e.vy * dt; }
                float dur = e.c.Duration; if (e.t > dur + e.hold || (e.c.loop && e.t > Mathf.Max(dur, e.hold))) { e.on = false; e.sr.gameObject.SetActive(false); continue; }
                if (e.t < 0) continue;
                e.sr.gameObject.SetActive(true); e.sr.sprite = e.c.At(e.t); e.sr.color = new Color(1, 1, 1, e.a);
                var tr = e.sr.transform; tr.localPosition = new Vector3(e.x, e.y, 0); tr.localScale = new Vector3(e.flip ? -e.s : e.s, e.s, 1); tr.localRotation = Quaternion.Euler(0, 0, -e.rot * Mathf.Rad2Deg);
            }
        }
        public static void Clear() { foreach (var e in pool) { e.on = false; if (e.sr != null) e.sr.gameObject.SetActive(false); } }
    }

    // ------------------------------------------------------------ partikel (pool, tanpa alokasi saat main)
    public static class Particles
    {
        class Pt { public SpriteRenderer sr; public float x, y, vx, vy, life, grav; }
        static readonly List<Pt> pool = new List<Pt>(); static int next; static Transform root;
        public static void Init(Transform parent)
        {
            root = new GameObject("Particles").transform; root.SetParent(parent, false); pool.Clear();
            for (int i = 0; i < 300; i++)
            {
                var sr = Level.Quad(root, Vector2.zero, new Vector2(2 * K.PX, 2 * K.PX), Color.white, 40);
                sr.gameObject.SetActive(false); pool.Add(new Pt { sr = sr });
            }
        }
        public static void Burst(float x, float y, int n, Color c, float spd = 80, float life = 0.5f, float grav = 200)
        {
            if (root == null) return;
            for (int i = 0; i < n; i++)
            {
                var p = pool[next]; next = (next + 1) % pool.Count;
                float a = Random.value * Mathf.PI * 2, s = spd * (0.3f + Random.value) * K.PX;
                p.x = x; p.y = y; p.vx = Mathf.Cos(a) * s; p.vy = Mathf.Sin(a) * s + spd * 0.5f * K.PX; p.life = life * (0.6f + Random.value * 0.6f); p.grav = grav * K.PX;
                p.sr.color = c; p.sr.gameObject.SetActive(true);
            }
        }
        public static void Tick(float dt)
        {
            foreach (var p in pool)
            {
                if (p.life <= 0) continue;
                p.life -= dt; if (p.life <= 0) { p.sr.gameObject.SetActive(false); continue; }
                p.vy -= p.grav * dt; p.x += p.vx * dt; p.y += p.vy * dt; p.sr.transform.localPosition = new Vector3(p.x, p.y, 0);
            }
        }
        public static void Clear() { foreach (var p in pool) { p.life = 0; if (p.sr != null) p.sr.gameObject.SetActive(false); } }
    }
}
