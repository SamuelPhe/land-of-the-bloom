// =====================================================================
// LAND OF THE BLOOM — data stage, musuh, boss, pasukan, dan seluruh alur cerita
// Edit teks dialog di sini. Skrip cerita memakai coroutine: yield return g.Say(...)
// =====================================================================
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LandOfTheBloom
{
    public class Speaker { public string name, portrait; public bool right; }
    public class EnemyDef { public string anim, ai = "walker", proj; public int hp = 3, dmg = 1, coin = 1; public float speed = 40, w = 16, h = 30, range = 140, aggro = 140, cd = 1.4f, scale = 1; }
    public class BossDef { public string key, anim, name, music = "boss", next; public int hp, dmg = 2; public float scale, w, h, speed; }
    public class UnitDef { public string anim, label; public int cost, hp, dmg; public float speed, range, cd, scd = 4f, scale = 0.85f; public bool ranged; public Color tint = Color.white; }
    public class Wave { public float at, gap; public string type; public int n; public Wave(float at, string type, int n, float gap) { this.at = at; this.type = type; this.n = n; this.gap = gap; } }
    public class DefenseCfg { public int x0, x1, baseX, baseHp; public string[] units = { "soldier", "archer", "knight" }; public Wave[] waves; public bool tutorial, loopWaves, twoSided; public string boss; public int bossX; }
    public class StageDef
    {
        public string id, title, subtitle, bg, tiles, music, hall; public bool companion; public int start; public string[] extraBg = new string[0];
        public Func<Builder> build; public Func<GameManager, IEnumerator> script; public ComicPanel[] outro;
        public Dictionary<string, RoomDef> rooms = new Dictionary<string, RoomDef>(); // ruangan dalam rumah
        public Func<GameManager, IEnumerator> night; // adegan malam (prolog)
    }
    public class RoomDef { public string kind, title; public int entry = 2; public Func<Builder> build; }
    public class ItemDef
    {
        public string name, desc = "", type; public Color color; public bool isWeapon, burn, frost, shock, quake, wave, leech; public int dmg, reach, heal, tier;
        public ItemDef(string n, string c, string desc = "") { name = n; color = U.Hex(c); this.desc = desc; }
        public bool Consumable => heal > 0;
    }
    public class ShopEntry { public string id, label, icon, desc; public int price; public bool maxed; public Func<GameManager, string> buy; }
    // satu panel komik: latar, tokoh (sprite dunia), benda bersinar, gelembung bicara, keterangan
    public class ComicChar { public string anim, an = "idle", img; public float x, s = 1.6f; public bool flip; }
    public class ComicPanel { public string bg, item, say, text, fx; public float fxs = 1.5f; public float pan = 0.3f, itemX = 0.5f, sayX = 0.5f; public Color tint = Color.clear; public ComicChar[] chars = new ComicChar[0]; }
    public class SkillDef { public string id, name, desc, key; public float cd, dur; public int dmg; public Color color; }

    public static class Story
    {
        public static readonly Dictionary<string, Speaker> Speakers = new Dictionary<string, Speaker>
        {
            { "aren",   new Speaker { name = "Aren",       portrait = "aren", right = true } },
            { "darian", new Speaker { name = "Darian",     portrait = "blacksmith" } },
            { "mira",   new Speaker { name = "Tabib Mira", portrait = "healer" } },
            { "bram",   new Speaker { name = "Pak Bram",   portrait = "guard" } },
            { "nara",   new Speaker { name = "Nara",       portrait = "hunter" } },
            { "gorm",   new Speaker { name = "Gorm",       portrait = "farmer" } },
            { "veyr",   new Speaker { name = "Veyr",       portrait = "veyr" } },
            { "elder",  new Speaker { name = "Tetua Desa", portrait = "elder" } },
            { "lila",   new Speaker { name = "Lila",       portrait = "girl" } },
            // warga baru (ronde 4)
            { "doro", new Speaker { name = "Paman Doro (Toko)", portrait = "merchant" } },
            { "sari", new Speaker { name = "Bu Sari", portrait = "innkeeper" } },
            { "bard", new Speaker { name = "Pemusik Kelana", portrait = "bard" } },
            { "bimo", new Speaker { name = "Pak Tani Bimo", portrait = "farmer" } },
            { "nenek", new Speaker { name = "Nenek Lila", portrait = "grandmother" } },
            { "tio", new Speaker { name = "Tio", portrait = "boy" } },
            { "ujang", new Speaker { name = "Pak Ujang", portrait = "fisherman" } },
            { "elsa", new Speaker { name = "Nyonya Elsa", portrait = "noble_lady" } },
            { "wren", new Speaker { name = "Wren si Pedagang Keliling", portrait = "merchant" } },
            { "orin", new Speaker { name = "Penyihir Orin", portrait = "wizard" } },
            // warga yang berjalan-jalan (ronde 11, MEMORIA)
            { "v1", new Speaker { name = "Bu Hana", portrait = "v1" } }, { "v2", new Speaker { name = "Mas Reno", portrait = "v2" } }, { "v3", new Speaker { name = "Kak Wira", portrait = "v3" } },
            { "v4", new Speaker { name = "Mbak Jeni", portrait = "v4" } }, { "v5", new Speaker { name = "Mbak Ayu", portrait = "v5" } }, { "v6", new Speaker { name = "Kak Dara", portrait = "v6" } },
        };
        // warga desa yang berjalan dan bisa diajak bicara
        static readonly Dictionary<string, string[]> VillTalk = new Dictionary<string, string[]> {
            { "v1", new[] { "Pagi yang cerah! Sayang sekali hutan di timur makin gelap.", "Kalau kamu ke hutan, hati-hati dengan jamur berbintik hitam." } },
            { "v2", new[] { "Aku sedang mencari kucingku. Kamu lihat kucing oranye?", "Ah, mungkin dia tidur lagi di atap kandang ayam." } },
            { "v3", new[] { "Roti di penginapan Bu Sari selalu habis sebelum siang!", "Kalau terluka, mampirlah ke Tabib Mira, ya." } },
            { "v4", new[] { "Aku baru pulang dari pasar kota. Jalannya makin berbahaya.", "Katanya ada golem lava di Gunung Abu. Seram!" } },
            { "v5", new[] { "Bunga-bunga di desa mulai layu. Semoga kekuatan Bloom kembali.", "Ayahmu orang baik, Aren. Kami semua berdoa untuknya." } },
            { "v6", new[] { "Dulu aku juga penjelajah, sampai lututku kena panah.", "Lompat ganda dan tebasan beruntun itu, latih terus!" } },
        };
        static void Villager(Builder B, string id, int x, float range = 56)
        {
            var lines = new List<(string, string)>(); foreach (var t in VillTalk[id]) lines.Add((id, t)); var arr = lines.ToArray();
            B.Npc(id, "npc_" + id, x, g => Talk(g, arr), true, range);
        }

        public static readonly Dictionary<string, EnemyDef> Enemies = new Dictionary<string, EnemyDef>
        {
            { "mushroom", new EnemyDef { anim = "mushroom", hp = 3, speed = 28, w = 18, h = 30, ai = "shooter", range = 150, cd = 2.4f, proj = "spore", coin = 2 } },
            { "goblin",   new EnemyDef { anim = "goblin",   hp = 3, speed = 55, w = 16, h = 32, aggro = 140, coin = 2 } },
            { "skeleton", new EnemyDef { anim = "skeleton", hp = 5, speed = 30, w = 18, h = 40, aggro = 130, coin = 3 } },
            { "eye",      new EnemyDef { anim = "eye",      hp = 2, speed = 45, w = 18, h = 16, ai = "flyer", aggro = 160, coin = 2 } },
            { "bat",      new EnemyDef { anim = "bat",      hp = 2, speed = 60, w = 18, h = 14, ai = "flyer", aggro = 150, coin = 1 } },
            { "rat",      new EnemyDef { anim = "rat",      hp = 2, speed = 80, w = 22, h = 12, aggro = 160, coin = 1 } },
            { "slime",    new EnemyDef { anim = "slime",    hp = 4, speed = 22, w = 26, h = 18, ai = "hopper", aggro = 140, coin = 2 } },
            { "minotaur", new EnemyDef { anim = "minotaur", hp = 8, speed = 40, w = 26, h = 40, dmg = 2, ai = "charger", aggro = 170, coin = 5 } },
            { "wisp",     new EnemyDef { anim = "wisp",     hp = 1, speed = 50, w = 14, h = 14, ai = "flyer", aggro = 150, coin = 1, scale = 1.3f } },
            { "imp",      new EnemyDef { anim = "imp",      hp = 2, speed = 50, w = 14, h = 18, aggro = 140, coin = 1, scale = 1.5f } },
            { "plant",    new EnemyDef { anim = "plant",    hp = 3, speed = 0,  w = 18, h = 24, ai = "shooter", range = 140, cd = 2f, proj = "seed", coin = 2, scale = 1.5f } },
            { "lancer",   new EnemyDef { anim = "lancer",   hp = 4, speed = 45, w = 16, h = 30, aggro = 150, coin = 3, scale = 1.5f } },
            { "worm",     new EnemyDef { anim = "worm",     hp = 3, speed = 25, w = 14, h = 30, aggro = 120, coin = 2, scale = 1.5f } },
            // pasukan iblis Ashen Mountain (Tiny RPG Pack 02: Demon_A beranimasi asli, sisanya dipotong dari pratinjau)
            { "demon_a",   new EnemyDef { anim = "demon_a",   hp = 3, speed = 55, w = 16, h = 26, aggro = 150, coin = 2, scale = 1.35f } },
            { "d_spear",   new EnemyDef { anim = "d_spear",   hp = 4, speed = 48, w = 14, h = 30, aggro = 150, coin = 3, scale = 1.3f } },
            { "d_glaive",  new EnemyDef { anim = "d_glaive",  hp = 5, speed = 42, w = 20, h = 28, aggro = 150, coin = 3, scale = 1.3f } },
            { "d_cross",   new EnemyDef { anim = "d_cross",   hp = 3, speed = 26, w = 16, h = 24, ai = "shooter", range = 170, cd = 2.2f, proj = "bolt", coin = 3, scale = 1.3f } },
            { "d_cult",    new EnemyDef { anim = "d_cult",    hp = 3, speed = 20, w = 16, h = 30, ai = "shooter", range = 160, cd = 2.6f, proj = "fire", coin = 3, scale = 1.3f } },
            { "d_trident", new EnemyDef { anim = "d_trident", hp = 4, speed = 50, w = 20, h = 30, ai = "walker", aggro = 170, coin = 2, scale = 1.25f } },
            { "d_flame",   new EnemyDef { anim = "d_flame",   hp = 3, speed = 50, w = 18, h = 28, ai = "walker", aggro = 170, coin = 2, scale = 1.25f } },
            { "d_skull",   new EnemyDef { anim = "d_skull",   hp = 2, speed = 72, w = 14, h = 14, ai = "flyer", aggro = 180, coin = 1, scale = 1.2f } },
            { "d_bat",     new EnemyDef { anim = "d_bat",     hp = 2, speed = 66, w = 18, h = 12, ai = "flyer", aggro = 170, coin = 1, scale = 1.2f } },
            { "d_viking",  new EnemyDef { anim = "d_viking",  hp = 7, speed = 40, w = 22, h = 30, dmg = 2, ai = "charger", aggro = 170, coin = 5, scale = 1.3f } },
            { "d_brute",   new EnemyDef { anim = "d_brute",   hp = 10, speed = 34, w = 26, h = 38, dmg = 2, ai = "charger", aggro = 170, coin = 6, scale = 1.3f } },
        };

        public static readonly Dictionary<string, BossDef> Bosses = new Dictionary<string, BossDef>
        {
            { "guardian", new BossDef { key = "guardian", anim = "boss_guardian", name = "FOREST GUARDIAN",  hp = 40, scale = 2.6f,  w = 44, h = 70, speed = 50, dmg = 1 } },
            { "behemoth", new BossDef { key = "behemoth", anim = "boss_magma",    name = "MAGMA GOLEM",   hp = 55, scale = 2.1f,  w = 52, h = 72, speed = 60 } },
            { "sentinel", new BossDef { key = "sentinel", anim = "boss_sentinel", name = "ANCIENT SENTINEL", hp = 40, scale = 1.9f,  w = 36, h = 90, speed = 45 } },
            { "veyr",     new BossDef { key = "veyr",     anim = "boss_veyr",     name = "VEYR, THE CORRUPTED EXPLORER", hp = 70, scale = 1.0f, w = 16, h = 38, speed = 110 } },
            { "heart",    new BossDef { key = "heart",    anim = "boss_reaper",   name = "THE HOLLOW HEART · SANG PENUAI", hp = 60, scale = 2.0f,  w = 30, h = 62, speed = 60, music = "final", next = "nightborne" } },
            { "nightborne", new BossDef { key = "nightborne", anim = "boss_nightborne", name = "NIGHTBORNE · WUJUD SEJATI THE HOLLOW HEART", hp = 70, scale = 1.8f, w = 24, h = 60, speed = 95, music = "final" } },
        };

        public static readonly Dictionary<string, UnitDef> Units = new Dictionary<string, UnitDef>
        {
            { "soldier", new UnitDef { anim = "tiny_soldier", label = "Prajurit",  cost = 30, scd = 4f, hp = 6,  dmg = 1, speed = 38, range = 22,  cd = 0.9f, scale = 1.5f } },
            { "archer",  new UnitDef { anim = "tiny_soldier", label = "Pemanah",   cost = 45, scd = 7f, hp = 4,  dmg = 1, speed = 32, range = 120, cd = 1.3f, ranged = true, scale = 1.5f, tint = new Color(0.7f, 1f, 0.75f) } },
            { "knight",  new UnitDef { anim = "unit_cavalry", label = "Kavaleri",  cost = 70, hp = 16, dmg = 3, speed = 46, range = 30,  cd = 1.1f, scale = 1.05f, scd = 14f } },
        };

        public static readonly Dictionary<string, ItemDef> Items = new Dictionary<string, ItemDef>
        {
            { "compass", new ItemDef("Kompas Tua Darian", "#e8c060") }, { "flower", new ItemDef("Moonlight Flower", "#b8d8ff") },
            { "crystal", new ItemDef("Ember Crystal", "#ff7040") },     { "water",  new ItemDef("Pure Water Essence", "#60d0ff") },
            { "emblem",  new ItemDef("Lambang Ekspedisi", "#d0a0ff") }, { "seed",   new ItemDef("Dawn Seed", "#fff8c0") },
            // ---- senjata (dipakai dari tas)
            // type = gaya serangan: sword (kombo tebasan), dagger (sangat cepat), heavy (lambat, kuat, menghantam tanah),
            // spear (tusukan jauh), bow (panah), staff (bola sihir). Efek: burn, frost (melambatkan), shock (petir berantai), quake, wave
            { "wood",    new ItemDef("Pedang Kayu",     "#c8a070", "Pedang latihan dari Pak Bram.") { isWeapon = true, type = "sword", dmg = 1, reach = 0, tier = 0 } },
            { "iron",    new ItemDef("Pedang Besi",     "#d8e0f0", "Tebasan seimbang. Serangan 2.") { isWeapon = true, type = "sword", dmg = 2, reach = 4, tier = 1 } },
            { "dagger",  new ItemDef("Belati Kembar",   "#e8f0ff", "Serangan super cepat, 4 tusukan beruntun.") { isWeapon = true, type = "dagger", dmg = 1, reach = -6, tier = 1 } },
            { "axe",     new ItemDef("Kapak Penebang",  "#d0a070", "Lambat tapi kuat, pukulan ketiga menghantam tanah.") { isWeapon = true, type = "heavy", dmg = 3, reach = 6, tier = 1 } },
            { "bow",     new ItemDef("Busur Angin",     "#a0f0a0", "Menembak panah dari jauh. Kombo 3: tiga panah.") { isWeapon = true, type = "bow", dmg = 2, reach = 0, tier = 2 } },
            { "spear",   new ItemDef("Tombak Pemburu",  "#a0e0ff", "Tusukan jauh, kombo 3 menerjang ke depan.") { isWeapon = true, type = "spear", dmg = 2, reach = 20, tier = 2 } },
            { "flame",   new ItemDef("Pedang Bara",     "#ff7040", "Membakar musuh. Serangan 2 + api.") { isWeapon = true, type = "sword", dmg = 2, reach = 6, burn = true, tier = 2 } },
            { "frost",   new ItemDef("Pedang Es",       "#90e8ff", "Membekukan, musuh jadi lambat.") { isWeapon = true, type = "sword", dmg = 2, reach = 6, frost = true, tier = 3 } },
            { "staff",   new ItemDef("Tongkat Kristal", "#ff90e0", "Bola sihir menembus musuh. Kombo 3: ledakan.") { isWeapon = true, type = "staff", dmg = 2, reach = 0, tier = 3 } },
            { "hammer",  new ItemDef("Palu Gempa",      "#ffd070", "Sangat berat. Gempa ke dua arah.") { isWeapon = true, type = "heavy", dmg = 4, reach = 8, quake = true, tier = 4 } },
            { "thunder", new ItemDef("Tombak Petir",    "#ffe860", "Petir menyambar ke musuh di dekatnya.") { isWeapon = true, type = "spear", dmg = 3, reach = 22, shock = true, tier = 4 } },
            { "moon",    new ItemDef("Pedang Bulan",    "#c8b0ff", "Legendaris. Kombo 3 melepas gelombang bulan.") { isWeapon = true, type = "sword", dmg = 3, reach = 10, wave = true, tier = 5 } },
            // senjata baru (ikon dari Icon Pack & Kyrise RPG Icon Pack)
            { "gale",    new ItemDef("Busur Kristal",   "#a0d8ff", "Panah es yang memperlambat musuh.") { isWeapon = true, type = "bow", dmg = 3, reach = 0, frost = true, tier = 3 } },
            { "sage",    new ItemDef("Tongkat Resi",    "#fff0a0", "Bola sihir petir, menyambar musuh di dekatnya.") { isWeapon = true, type = "staff", dmg = 3, reach = 0, shock = true, tier = 4 } },
            { "verdant", new ItemDef("Pedang Rimba",    "#90ff90", "Setiap 8 serangan kena memulihkan 1 hati.") { isWeapon = true, type = "sword", dmg = 3, reach = 6, leech = true, tier = 3 } },
            { "glacier", new ItemDef("Pedang Salju Abadi", "#c0f8ff", "Membekukan lebih lama. Serangan 4.") { isWeapon = true, type = "sword", dmg = 4, reach = 8, frost = true, tier = 4 } },
            { "phoenix", new ItemDef("Pedang Phoenix",  "#ffb040", "Api abadi. Kombo 3 melepas gelombang api.") { isWeapon = true, type = "sword", dmg = 4, reach = 10, burn = true, wave = true, tier = 5 } },
            { "voidblade", new ItemDef("Belati Kehampaan", "#c080ff", "Belati kembar kegelapan, petir ungu berantai.") { isWeapon = true, type = "dagger", dmg = 3, reach = -2, shock = true, tier = 5 } },
            // ---- peningkatan (hanya ikon toko Orin)
            { "heartgem", new ItemDef("Kristal Hati", "#ff7090", "Menambah 1 hati maksimal.") },
            { "focus",    new ItemDef("Batu Fokus",   "#a0e0ff", "Jeda skill berkurang 15%.") },
            // ---- ramuan
            { "potion", new ItemDef("Ramuan Kecil", "#ff5070", "Memulihkan 2 hati. (Q untuk pakai cepat)") { heal = 2 } },
        };
        public const int BagSize = 12;
        // 5 skill: Tebasan Beruntun terbuka sejak awal, sisanya setelah boss Guardian, Behemoth, Sentinel, Veyr (skillLv = jumlah yang terbuka)
        public static readonly SkillDef[] Skills = {
            new SkillDef { id = "flurry", name = "Tebasan Beruntun", key = "C", cd = 4f,  color = U.Hex("#ffe8a0"), desc = "6 tebasan kilat beruntun ke depan. Terbuka sejak awal." },
            new SkillDef { id = "wind",   name = "Tebasan Angin",  key = "V", cd = 2.5f,  dmg = 2, color = U.Hex("#bff4ff"), desc = "Gelombang angin menembus musuh di depan." },
            new SkillDef { id = "quake",  name = "Hentakan Bumi",  key = "F", cd = 5f,    dmg = 3, color = U.Hex("#e0b070"), desc = "Gelombang kejut tanah ke dua arah." },
            new SkillDef { id = "shield", name = "Perisai Cahaya", key = "R", cd = 12f,   dur = 3, color = U.Hex("#fff0a0"), desc = "Kebal 3 detik dan menghancurkan peluru musuh." },
            new SkillDef { id = "bolt",   name = "Kilat Bloom",    key = "G", cd = 10f,   dmg = 4, color = U.Hex("#c8a0ff"), desc = "Petir menyambar hingga 5 musuh terdekat." },
        };
        public static readonly Dictionary<string, int> WeaponPrice = new Dictionary<string, int> {
            { "iron", 45 }, { "dagger", 55 }, { "axe", 70 }, { "bow", 90 }, { "spear", 90 }, { "flame", 110 }, { "frost", 140 }, { "staff", 150 }, { "gale", 160 }, { "verdant", 170 }, { "hammer", 190 }, { "thunder", 210 }, { "sage", 220 }, { "glacier", 230 }, { "moon", 260 }, { "phoenix", 300 }, { "voidblade", 300 } };
        public static readonly Dictionary<string, string> WeaponTypeName = new Dictionary<string, string> { { "sword", "Pedang" }, { "dagger", "Belati" }, { "heavy", "Berat" }, { "spear", "Tombak" }, { "bow", "Busur" }, { "staff", "Tongkat" } };
        public static readonly Dictionary<string, int> SellPrice = MakeSellPrice();
        static Dictionary<string, int> MakeSellPrice()
        {
            var d = new Dictionary<string, int> { { "potion", 5 }, { "wood", 3 } };
            foreach (var kv in WeaponPrice) d[kv.Key] = Mathf.RoundToInt(kv.Value * 0.3f); return d;
        }
        // damage senjata + level tempa (maks +3)
        public static int WeaponDmg(string id)
        {
            var W = Items.TryGetValue(id, out var it) && it.isWeapon ? it : Items["wood"]; int lv = 0;
            if (GameManager.I != null && GameManager.I.wlv.TryGetValue(id, out var v)) lv = v; return W.dmg + lv;
        }
        public static readonly Dictionary<string, string> BossDrops = new Dictionary<string, string> { { "guardian", "iron" }, { "behemoth", "flame" }, { "sentinel", "spear" }, { "veyr", "moon" } };
        public static readonly Dictionary<string, int> BossSkill = new Dictionary<string, int> { { "guardian", 2 }, { "behemoth", 3 }, { "sentinel", 4 }, { "veyr", 5 } };

        public static readonly string[] Credits = {
            "LAND OF THE BLOOM", "", "Cerita & Desain: Ellie", "Prototipe: dibuat bersama Claude", "",
            "Karakter utama: \"Male Hero\" oleh Ozzbit Games", "Monster: Monsters Creatures Fantasy",
            "Minotaur, Kingdom Pixels, Gino Character, Enemy Sprites", "Latar & props: paket bioma, desa 4 waktu",
            "Veyr & warga desa yang berjalan: MEMORIA character sprites", "Last boss fase 2: NightBorne (Creativekind)",
            "Pasukan & iblis: Tiny RPG Character Pack 01 & 02 (Zerie)", "Nara: FREE Knight 2D Pixel Art",
            "Efek: PVFX Foundry (CC0) & Super Pixel Effects Gigapack - Will Tice / unTied Games", "Ikon: Icon Pack & Kyrise's 16x16 RPG Icon Pack",
             "Font: BoldPixels oleh YukiPixels (CC BY-SA 4.0)", "Animasi tambahan Aren & Veyr: diracik dari frame asli", "", "Terima kasih sudah bermain!",
        };

        static (string, string) L(string who, string text) => (who, text);

        // ---- TOKO: isi & harga (senjata lebih kuat muncul di stage selanjutnya)
        public static List<(string id, int price)> ShopStock(int stageIdx, bool wandering)
        {
            var st = new List<(string, int)> { ("potion", 10) };
            // makin jauh petualangan, makin banyak senjata yang dijual (tier <= kemajuan)
            int maxTier = stageIdx <= 0 ? 1 : stageIdx <= 1 ? 2 : stageIdx <= 2 ? 3 : stageIdx <= 4 ? 4 : 5;
            var all = new List<string>(); foreach (var kv in WeaponPrice) if (Items[kv.Key].tier <= maxTier) all.Add(kv.Key);
            int from = wandering ? 0 : Mathf.Max(0, all.Count - 5);
            for (int i = from; i < all.Count; i++) st.Add((all[i], WeaponPrice[all[i]]));
            return st;
        }
        static IEnumerator ShopTalk(GameManager g, string who, string title, bool wandering, params string[] lines)
        {
            var ls = new (string, string)[lines.Length]; for (int i = 0; i < lines.Length; i++) ls[i] = (who, lines[i]);
            yield return g.Say(ls);
            yield return g.Shop(title, ShopStock(g.stageIdx >= 0 ? g.stageIdx : g.hubNext, wandering));
            yield return g.Say(L(who, "Terima kasih! Datang lagi, ya."));
        }
        static Func<GameManager, IEnumerator> Wren => g => ShopTalk(g, "wren", "LAPAK WREN", true, "Aku pedagang keliling. Ramuanku dijamin manjur!", "Sebelum masuk lebih jauh, siapkan perbekalan dulu.");

        // =================================================================== STAGE
        public static readonly List<StageDef> Stages = new List<StageDef>
        {
            new StageDef { id = "prolog", title = "PROLOG", subtitle = "Desa Luma", bg = "village_pagi", tiles = "village_pagi", music = "village", start = 4,
                extraBg = new[] { "village_malam" }, build = BuildProlog, script = PrologScript, night = PrologNight,
                rooms = new Dictionary<string, RoomDef> { { "workshop", RoomWorkshop }, { "clinic", RoomClinic }, { "shop", RoomShop }, { "tavern", RoomTavern }, { "lila", RoomLila }, { "neighbor", RoomNeighbor } } },
            new StageDef { id = "forest", title = "STAGE 1", subtitle = "Whispering Forest", bg = "whispering_forest", tiles = "whispering_forest", music = "forest", start = 3,
                build = BuildForest, script = g => Intro(g, "Cari Moonlight Flower di bagian terdalam hutan →") },
            new StageDef { id = "mountain", title = "STAGE 2", subtitle = "Ashen Mountain", bg = "ashen_mountain", tiles = "ashen_mountain", music = "mountain", start = 3, companion = true,
                build = BuildMountain, script = g => Intro(g, "Cari Ember Crystal di dalam gunung →") },
            new StageDef { id = "ruins", hall = "ruins", title = "STAGE 3", subtitle = "Forgotten Ruins", bg = "forgotten_ruins", tiles = "forgotten_ruins", music = "ruins", start = 3, companion = true,
                build = BuildRuins, script = g => Intro(g, "Jelajahi reruntuhan →") },
            new StageDef { id = "luma", title = "STAGE 4", subtitle = "Pertahanan Desa Luma", bg = "village_pagi", tiles = "village_pagi", music = "village", start = 27,
                extraBg = new[] { "village_malam" }, build = BuildLuma, script = LumaScript, rooms = new Dictionary<string, RoomDef> { { "clinic", RoomClinic }, { "shop", RoomShop } } },
            new StageDef { id = "citadel", hall = "citadel", title = "STAGE 5", subtitle = "Hollow Citadel", bg = "hollow_citadel", tiles = "hollow_citadel", music = "citadel", start = 3, companion = true,
                build = BuildCitadel, script = g => Intro(g, "Temukan Veyr di ruang utama benteng →") },
            new StageDef { id = "final", hall = "final", title = "STAGE FINAL", subtitle = "The Hollow Heart", bg = "hollow_citadel", tiles = "hollow_citadel", music = "final", start = 10,
                build = BuildFinal, script = FinalScript },
        };
        // =================================================================== DESA LUMA (markas di antara stage)
        // pulang untuk belanja, menempa senjata (Pak Bram), peningkatan permanen (Orin) dan memulihkan tenaga (Mira)
        public static readonly StageDef Hub = new StageDef { id = "hub", title = "DESA LUMA", subtitle = "Istirahat & Persiapan", bg = "village_pagi", tiles = "village_pagi", music = "village", start = 6,
            build = BuildHub, script = HubScript, rooms = new Dictionary<string, RoomDef> { { "shop", RoomShop } } };
        static List<string> OwnedWeapons(GameManager g) { var o = new List<string> { g.weapon }; foreach (var id in g.bag) if (Items[id].isWeapon && !o.Contains(id)) o.Add(id); return o; }
        public static List<ShopEntry> ForgeStock(GameManager g)
        {
            var l = new List<ShopEntry>();
            foreach (var id in OwnedWeapons(g))
            {
                var W = Items[id]; int lv = g.wlv.TryGetValue(id, out var v) ? v : 0, price = 25 + W.tier * 20 + lv * 35; string wid = id;
                l.Add(new ShopEntry { id = id, label = "Tempa " + W.name + " +" + lv + (lv < 3 ? " → +" + (lv + 1) : ""), price = price, maxed = lv >= 3,
                    desc = lv < 3 ? "Serangan " + (W.dmg + lv) + " → " + (W.dmg + lv + 1) + ". Maksimal +3." : "Senjata ini sudah ditempa sempurna.",
                    buy = gm => { gm.wlv[wid] = lv + 1; return W.name + " sekarang +" + (lv + 1) + "!"; } });
            }
            return l;
        }
        public static List<ShopEntry> PerkStock(GameManager g)
        {
            int[] hpP = { 80, 130, 190 }, cdP = { 100, 170 };
            return new List<ShopEntry> {
                new ShopEntry { id = "heartgem", icon = "potion", label = "Kristal Hati (" + g.perkHp + "/3)", price = g.perkHp < 3 ? hpP[g.perkHp] : 0, maxed = g.perkHp >= 3, desc = "Menambah 1 hati maksimal secara permanen.",
                    buy = gm => { gm.perkHp++; gm.player.maxHp = 5 + gm.perkHp; gm.player.hp = gm.player.maxHp; return "Hati maksimal bertambah!"; } },
                new ShopEntry { id = "focus", icon = "seed", label = "Batu Fokus (" + g.perkCd + "/2)", price = g.perkCd < 2 ? cdP[g.perkCd] : 0, maxed = g.perkCd >= 2, desc = "Jeda semua skill berkurang 15% secara permanen.",
                    buy = gm => { gm.perkCd++; return "Skill bisa dipakai lebih sering!"; } },
            };
        }
        static Builder BuildHub()
        {
            // desa yang sama persis dengan prolog (tile 76-171)
            var B = new Builder(96);
            B.Ground(0, 95);
            B.P("smith", 3).P("anvil", 12).P("firewood", 15).P("fountain", 20).P("chapel", 27).P("bench", 33).P("tavern", 39)
             .P("lamp", 46).P("shop", 52).P("sacks", 58).P("towerhouse", 63).P("windmill", 72).P("coop", 79).P("wheelbarrow", 82)
             .P("sign", 86).P("gate", 90).P("lamp", 93);
            B.Npc("bram", "npc_guard", 13, HubBram).Npc("mira", "npc_healer", 26, HubMira).Npc("orin", "npc_wizard", 64, HubOrin);
            B.Npc("doro", "npc_merchant", 55, g => ShopTalk(g, "doro", "TOKO PAMAN DORO", false, "Selamat datang kembali, pahlawan kecil! Ada senjata baru yang datang."));
            B.Npc("elder", "npc_elder", 89, HubElder).Npc("lila", "npc_girl", 31, g => Talk(g, L("lila", "Kak Aren keren! Nanti ceritakan petualanganmu, ya!")));
            B.Door(52, "shop");
            B.Walker("w1", "tiny_soldier", 2, 18, 1.5f);
            Villager(B, "v2", 18, 40); Villager(B, "v4", 44, 40); Villager(B, "v5", 33, 30); Villager(B, "v1", 70, 40); Villager(B, "v6", 80, 36);
            return B;
        }
        static IEnumerator HubScript(GameManager g) { yield return g.StageCard(); g.Objective(g.postGame ? "Petualangan tamat! Bicara dengan Tetua untuk menjelajah lagi →" : "Bersiaplah, lalu bicara dengan Tetua di gerbang →"); }
        static IEnumerator HubBram(GameManager g)
        {
            yield return g.Say(L("bram", "Aren! Bawa ke sini senjatamu. Akan kutempa supaya makin tajam."));
            yield return g.Shop("TEMPA SENJATA · PAK BRAM", ForgeStock(g), () => ForgeStock(g));
            yield return g.Say(L("bram", "Jaga senjatamu baik-baik. Senjata yang terawat tak akan mengkhianatimu."));
        }
        static IEnumerator HubMira(GameManager g)
        {
            g.player.hp = g.player.maxHp; g.Sfx("ok"); Particles.Burst(g.player.x, g.player.y + 1.2f, 14, U.Hex("#ff8090"), 60, 0.6f, -60);
            yield return g.Say(L("mira", "Duduklah sebentar. ...Nah, lukamu sudah kuobati. Tenagamu pulih sepenuhnya."), L("mira", "Ayahmu juga sedang beristirahat. Jangan khawatir."));
        }
        static IEnumerator HubOrin(GameManager g)
        {
            yield return g.Say(L("orin", "Hmm, energi Bloom dalam dirimu makin kuat. Aku bisa membantumu membangkitkannya... dengan bayaran, tentu."));
            yield return g.Shop("MENARA ORIN · PENINGKATAN", PerkStock(g), () => PerkStock(g));
        }
        static IEnumerator HubElder(GameManager g)
        {
            if (g.postGame)
            {   // sudah tamat: pilih stage untuk dijelajahi ulang
                yield return g.Say(L("elder", "Desa Luma damai berkat dirimu, Aren. Mau menjelajah lagi? Aku akan mengantarmu."));
                string[] icons = { "seed", "flower", "crystal", "compass", "iron", "emblem", "water" };
                var opts = new List<(string, string, string)>(); var idx = new List<int>();
                for (int i = 1; i < Stages.Count; i++) { opts.Add((Stages[i].title, Stages[i].subtitle, icons[Mathf.Min(i, icons.Length - 1)])); idx.Add(i); }
                opts.Add(("Nanti dulu", "Tetap di desa", "potion")); idx.Add(-1);
                yield return g.Choose("Jelajahi ulang", opts.ToArray());
                int st = idx[Mathf.Clamp(g.choiceResult, 0, idx.Count - 1)];
                if (st > 0) { g.player.frozen = true; yield return g.FadeOut(0.8f); g.LoadStage(Stages[st], false); while (true) yield return null; }
                yield break;
            }
            var N = Stages[g.hubNext];
            yield return g.Choose("Berangkat sekarang?", new[] { ("Berangkat!", N.title + " · " + N.subtitle, "compass"), ("Nanti dulu", "Masih ingin bersiap di desa", "potion") });
            if (g.choiceResult == 0)
            {
                yield return g.Say(L("elder", "Hati-hati di jalan, Nak. Seluruh desa mendoakanmu."));
                g.player.frozen = true; yield return g.FadeOut(0.8f); g.LoadStage(Stages[g.hubNext], false);
                while (true) yield return null;
            }
        }

        // =================================================================== PANEL KOMIK setiap stage selesai
        static ComicChar Hc(float x, string an = "idle", bool flip = false) => new ComicChar { anim = "hero", an = an, x = x, flip = flip };
        static ComicChar Nc(string a, float x, bool flip = false, string an = "side") => new ComicChar { anim = a, an = Res.HasSet(a, an) ? an : "idle", x = x, flip = flip, s = 0.8f };
        public static void AttachOutros()
        {
            var O = new Dictionary<string, ComicPanel[]> {
                { "prolog", new[] {
                    new ComicPanel { bg = "village_malam", chars = new[] { new ComicChar { img = "prop/bed_sleep", x = 0.38f }, Nc("npc_healer", 0.7f, true) }, say = "Bertahanlah, Darian...", sayX = 0.7f,
                        text = "Malam itu Dark Bloom membuat Ayah jatuh sakit. Hanya ramuan dari tiga bahan langka yang bisa menolongnya." },
                    new ComicPanel { bg = "whispering_forest", pan = 0.1f, chars = new[] { Hc(0.42f, "walk") }, item = "compass", itemX = 0.62f,
                        text = "Berbekal kompas tua Ayah, Aren melangkah ke Whispering Forest untuk mencari Moonlight Flower." } } },
                { "forest", new[] {
                    new ComicPanel { bg = "whispering_forest", pan = 0.7f, chars = new[] { Hc(0.32f), Nc("npc_hunter", 0.68f, true) }, item = "flower", itemX = 0.5f, say = "Aku ikut denganmu!", sayX = 0.68f,
                        text = "Moonlight Flower berhasil didapat. Nara si ksatria muda memutuskan ikut berpetualang bersama Aren." },
                    new ComicPanel { bg = "ashen_mountain", pan = 0.2f, chars = new[] { Nc("npc_hunter", 0.28f, false, "run"), Hc(0.5f, "run") },
                        text = "Bahan berikutnya: Ember Crystal, tersimpan jauh di perut Ashen Mountain." } } },
                { "mountain", new[] {
                    new ComicPanel { bg = "ashen_mountain", pan = 0.8f, chars = new[] { Hc(0.35f), Nc("npc_hunter", 0.68f, true) }, item = "crystal", itemX = 0.52f,
                        text = "Dari perut gunung berapi, Ember Crystal kini ada di tangan Aren." },
                    new ComicPanel { bg = "forgotten_ruins", pan = 0.3f, chars = new[] { Hc(0.4f, "walk"), Nc("npc_hunter", 0.22f, false, "run") }, item = "compass", itemX = 0.68f, say = "Kompasnya bergetar!", sayX = 0.4f,
                        text = "Jarum kompas Ayah menunjuk ke reruntuhan kuno di barat daya: Forgotten Ruins." } } },
                { "ruins", new[] {
                    new ComicPanel { bg = "forgotten_ruins", pan = 0.7f, chars = new[] { Hc(0.33f), Nc("npc_hunter", 0.7f, true) }, item = "water", itemX = 0.52f, say = "Lengkap!", sayX = 0.33f,
                        text = "Pure Water Essence didapat. Ketiga bahan akhirnya lengkap!" },
                    new ComicPanel { bg = "village_sore", pan = 0.4f, chars = new[] { Nc("npc_hunter", 0.3f, false, "run"), Hc(0.52f, "run") },
                        text = "Tanpa membuang waktu, mereka bergegas pulang ke Desa Luma." } } },
                { "luma", new[] {
                    new ComicPanel { bg = "village_malam", pan = 0.5f, chars = new[] { Nc("npc_blacksmith", 0.34f), Hc(0.66f, "idle", true) }, item = "emblem", itemX = 0.5f, say = "Pulanglah dengan selamat.", sayX = 0.34f,
                        text = "Desa selamat. Ayah menitipkan lambang ekspedisi, kunci segel Heart of Bloom." },
                    new ComicPanel { bg = "hollow_citadel", pan = 0.2f, chars = new[] { Hc(0.45f, "walk"), Nc("npc_hunter", 0.27f, false, "run") }, tint = new Color(60 / 255f, 0, 80 / 255f, 0.25f),
                        text = "Perjalanan terakhir dimulai: Hollow Citadel, tempat Veyr menunggu." } } },
                { "citadel", new[] {
                    new ComicPanel { bg = "hollow_citadel", pan = 0.6f, chars = new[] { new ComicChar { anim = "boss_veyr", an = "hurt", x = 0.3f, s = 1.6f }, Hc(0.68f, "idle", true) }, tint = new Color(120 / 255f, 20 / 255f, 60 / 255f, 0.25f), say = "Aku... salah?", sayX = 0.3f,
                        text = "Veyr tumbang, tetapi Heart of Bloom kehilangan kendali dan seluruh benteng bergetar." },
                    new ComicPanel { bg = "hollow_citadel", pan = 0.9f, chars = new[] { Hc(0.5f, "run") }, tint = new Color(160 / 255f, 30 / 255f, 40 / 255f, 0.3f),
                        text = "Aren harus turun ke inti benteng dan memurnikannya, apa pun yang terjadi." } } },
            };
            foreach (var st in Stages) if (O.TryGetValue(st.id, out var p)) st.outro = p;
        }

        public static readonly StageDef Epilogue = new StageDef { id = "epilog", title = "EPILOG", subtitle = "Jalan Pulang", bg = "village_pagi", tiles = "village_pagi", music = "ending", start = 2, build = BuildEpilog, script = EpilogScript };

        static IEnumerator Intro(GameManager g, string obj) { yield return g.StageCard(); g.Objective(obj); }

        // =================================================================== PROLOG
        // ruangan dalam rumah (dipakai prolog & stage 4)
        static RoomDef RoomWorkshop => new RoomDef { kind = "workshop", title = "Rumah & Bengkel Darian", entry = 2, build = () =>
        {
            var B = new Builder(26);
            B.Ground(0, 25).Block(0, 0, 1, 13).Block(25, 0, 1, 13);
            B.P("anvil", 7).P("barrel", 11).P("crates", 14).P("bookshelf", 18).P("bed", 22).P("chest", 4);
            B.Npc("darian", "npc_blacksmith", 8);
            B.CoinRow(16, 19, 11); // koin di lantai (pijakan di atas rak dihapus)
            return B;
        } };
        static RoomDef RoomClinic => new RoomDef { kind = "clinic", title = "Rumah Tabib Mira", entry = 2, build = () =>
        {
            var B = new Builder(26);
            B.Ground(0, 25).Block(0, 0, 1, 13).Block(25, 0, 1, 13);
            B.P("alchemy", 6).P("bookshelf", 10).P("bed", 17).P("barrel", 22);
            B.Npc("mira", "npc_healer", 13, g => Talk(g, L("mira", "Jangan khawatir, aku akan menjaga ayahmu. Pergilah dan kembali dengan selamat.")));
            B.Npc("darian", "npc_blacksmith", 17, null, false);
            return B;
        } };

        static RoomDef RoomShop => new RoomDef { kind = "shop", title = "Toko Paman Doro", entry = 2, build = () =>
        {
            var B = new Builder(26);
            B.Ground(0, 25).Block(0, 0, 1, 13).Block(25, 0, 1, 13);
            B.P("kitchenshelf", 5).P("sacks", 8).P("weaponrack", 18).P("cupboard", 21).P("barrel", 23).P("smallchest", 10);
            B.Npc("doro", "npc_merchant", 13, g => ShopTalk(g, "doro", "TOKO PAMAN DORO", false, "Selamat datang! Ramuan segar, senjata tajam, semua ada.", "Koin dari monster bisa kamu pakai di sini."));
            return B;
        } };
        static RoomDef RoomTavern => new RoomDef { kind = "tavern", title = "Penginapan Kuali Hangat", entry = 2, build = () =>
        {
            var B = new Builder(28);
            B.Ground(0, 27).Block(0, 0, 1, 13).Block(27, 0, 1, 13);
            B.P("fireplace", 5).P("diningtable", 11).P("diningtable", 17).P("cookpot", 22).P("kitchenshelf", 24).P("barrel", 8);
            B.Npc("sari", "npc_innkeeper", 9, InnTalk);
            B.Npc("bard", "npc_bard", 15, g => { g.Sfx("item"); return Talk(g, L("bard", "♪ Di ujung timur ada hutan berbisik, di sana bunga bulan bersinar... ♪"), L("bard", "Lagu lama tentang ekspedisi ayahmu, Nak. Dulu semua orang di desa hafal.")); });
            B.Npc("bimo", "npc_farmer", 21, g => Talk(g, L("bimo", "Aku baru mengantar sayur dan jamur untuk dapur Bu Sari."), L("bimo", "Belakangan jamur di hutan berubah hitam. Aku tidak berani memetiknya lagi.")));
            return B;
        } };
        static IEnumerator InnTalk(GameManager g)
        {
            var P = g.player;
            if (P.hp < P.maxHp)
            {
                yield return g.Say(L("sari", "Kamu kelihatan lelah. Duduklah sebentar, sup hangat ini gratis untukmu."));
                P.hp = P.maxHp; g.Sfx("ok"); Particles.Burst(P.x, P.y + 1.2f, 14, U.Hex("#ff8090"), 60, 0.6f, -60);
            }
            else yield return g.Say(L("sari", "Selamat datang di Kuali Hangat! Kalau terluka, mampirlah. Sup kami bisa memulihkan tenaga."));
        }
        static RoomDef RoomLila => new RoomDef { kind = "lila", title = "Rumah Lila", entry = 2, build = () =>
        {
            var B = new Builder(26);
            B.Ground(0, 25).Block(0, 0, 1, 13).Block(25, 0, 1, 13);
            B.P("spinning", 6).P("armchair", 10).P("plant", 14).P("dresser", 18).P("bed", 22);
            B.Npc("nenek", "npc_grandmother", 11, NenekTalk);
            return B;
        } };
        static IEnumerator NenekTalk(GameManager g)
        {
            if (!g.flags.Contains("nenekGift"))
            {
                g.flags.Add("nenekGift");
                yield return g.Say(L("nenek", "Aren, cucuku Lila selalu bercerita tentangmu."), L("nenek", "Bawalah ramuan ini. Nenek buat sendiri dari bunga di kebun belakang."));
                if (!g.AddToBag("potion")) g.DropItem("potion", g.player.x, g.player.y + 1);
            }
            else yield return g.Say(L("nenek", "Hati-hati di jalan ya, Nak. Jangan lupa makan."));
        }
        static RoomDef RoomNeighbor => new RoomDef { kind = "neighbor", title = "Rumah Keluarga Tio", entry = 2, build = () =>
        {
            var B = new Builder(26);
            B.Ground(0, 25).Block(0, 0, 1, 13).Block(25, 0, 1, 13);
            B.P("fireplace", 5).P("diningtable", 11).P("cradle", 15).P("bookshelf", 19).P("bed", 22);
            B.Npc("tio", "npc_boy", 9, g => Talk(g, L("tio", "Kak Aren! Ajari aku lompat ganda dong!"), L("tio", "Kata Pak Bram, kalau aku rajin latihan, aku boleh jadi penjaga desa.")));
            return B;
        } };

        static Builder BuildProlog()
        {
            var B = new Builder(172);
            B.Ground(0, 171).Gap(40, 42).Ground(40, 42, 15).Water(40, 42, 13, 14); // parit berair (tidak mematikan)
            // deretan bangunan desa (rata dengan tanah, tidak ada balok yang menghalangi)
            B.P("house", 2).P("lamp", 12).P("oaktree", 17).P("wildflowers", 15).P("wildflowers", 16).P("wildflowers", 17).P("wildflowers", 18).P("wildflowers", 19).P("appletree", 22).P("laundry", 28).P("well", 34).P("trough", 37);
            B.P("hay", 48).P("pumpkins", 56).P("cottage", 60).P("flowerpots", 65).P("board", 70).P("smith", 79).P("anvil", 88).P("firewood", 91)
             .P("fountain", 96).P("chapel", 103).P("bench", 109).P("tavern", 115).P("lamp", 122).P("shop", 128).P("sacks", 134)
             .P("towerhouse", 139).P("windmill", 148).P("coop", 155).P("wheelbarrow", 158).P("sign", 162).P("gate", 166).P("lamp", 169);
            B.CoinRow(57, 63, 11);
            B.Q(90, 9, "coin").Q(91, 9, "potion").Q(92, 9, "coin");
            B.CoinRow(140, 146, 12);
            B.Npc("bram", "npc_guard", 9);
            B.Npc("lila", "npc_girl", 66, g => Talk(g, L("lila", "Kak Aren mau jadi penjelajah kayak di cerita Paman Darian ya? Hati-hati sama monster!"), L("lila", "Nenekku ada di rumah, mampir saja!")));
            B.Npc("elder", "npc_elder", 99, g => Talk(g, L("elder", "Desa ini damai berkat orang-orang seperti ayahmu, Aren.")));
            B.Npc("ujang", "npc_fisherman", 45, g => Talk(g, L("ujang", "Dulu parit ini penuh ikan. Sekarang cuma ada kecebong."), L("ujang", "Kalau tercebur, jangan panik. Berenang ke tepi lalu lompat!")));
            B.Npc("elsa", "npc_noble_lady", 108, g => Talk(g, L("elsa", "Penginapan Bu Sari punya sup terenak di seluruh lembah."), L("elsa", "Toko Paman Doro di sebelahnya menjual ramuan. Jangan pergi bertualang tanpa ramuan!")));
            B.Npc("doro_out", "npc_merchant", 132, g => ShopTalk(g, "doro", "TOKO PAMAN DORO", false, "Lagi menata barang dagangan! Mau beli langsung di sini juga boleh."));
            B.Npc("orin", "npc_wizard", 143, g => Talk(g, L("orin", "Menara ini milikku. Aku meneliti cahaya Bloom yang mulai redup."), L("orin", "Kalau kamu menemukan kekuatan baru, tekan V, F, R, atau G untuk memakainya.")));
            // warga yang berjalan-jalan agar desa terasa hidup
            // prajurit & pemanah desa yang berpatroli
            var arch = new Color(0.7f, 1f, 0.75f);
            B.Walker("w1", "tiny_soldier", 12, 24, 1.5f).Walker("w2", "tiny_soldier", 62, 78, 1.5f, arch).Walker("w3", "tiny_soldier", 84, 100, 1.5f).Walker("w4", "tiny_soldier", 110, 136, 1.5f, arch).Walker("w5", "tiny_soldier", 138, 160, 1.5f);
            Villager(B, "v1", 30); Villager(B, "v2", 56); Villager(B, "v3", 86, 36); Villager(B, "v4", 94); Villager(B, "v5", 119); Villager(B, "v6", 157);
            // pintu rumah (↑ / E di depan pintu): semua bisa dimasuki
            B.Door(2, "neighbor");
            B.Door(61, "lila");
            B.Door(81, "workshop");
            B.Door(103, "clinic", "Rumah Tabib Mira. Sedang tutup.");
            B.Door(115, "tavern");
            B.Door(128, "shop");
            // ronde 13: kampung baru di tengah desa (rumah-rumah warga)
            B.Widen(72, 64);
            B.P("lamp", 73).P("stonehouse", 78).P("garden", 84).P("mailbox", 86).P("bakery", 91).P("barrel", 96).P("crates", 97)
             .P("cabin", 103).P("birchtree", 108).P("house", 113).P("cart", 120).P("wildflowers", 123).P("wildflowers", 124)
             .P("cottage", 129).P("flowerpots", 134).P("lamp", 135);
            B.Door(78, "neighbor", "Rumah Bu Hana. Pintunya terkunci.").Door(91, "neighbor", "Toko roti. Rotinya sudah habis hari ini!")
             .Door(103, "neighbor", "Rumah Kak Wira. Tidak ada orang.").Door(113, "neighbor", "Rumah Mas Reno. Pintunya terkunci.")
             .Door(129, "neighbor", "Rumah Mbak Jeni. Sedang menjemur pakaian di belakang.");
            B.Npc("bimo", "npc_farmer", 85, g => Talk(g, L("bimo", "Kebun kecilku ini hasilnya lumayan. Tomatnya merah-merah!"), L("bimo", "Tapi sejak hutan gelap, hujan jarang turun...")), true, 30);
            B.Npc("tio", "npc_boy", 118, g => Talk(g, L("tio", "Kak Aren! Aku juga mau jadi penjelajah kayak Kakak!"), L("tio", "Nanti ajari aku lompat ganda, ya!")), true, 50);
            B.Npc("sari_out", "npc_innkeeper", 95, g => Talk(g, L("sari", "Roti hangat baru keluar dari oven. Hmm, harumnya!")), true, 36);
            B.Walker("w6", "tiny_soldier", 88, 126, 1.5f);
            return B;
        }
        static IEnumerator Talk(GameManager g, params (string, string)[] lines) { yield return g.Say(lines); }

        static IEnumerator PrologScript(GameManager g)
        {
            var p = g.player; p.frozen = true;
            yield return g.FadeIn(0.8f);
            yield return g.Say(L("bram", "Aren! Pagi-pagi sudah melamun lagi. Mimpi jadi penjelajah seperti di cerita ayahmu, ya?"),
                L("aren", "Hehe... suatu hari aku pasti menjelajahi dunia, Pak Bram!"),
                L("bram", "Kalau begitu, latihan dulu. Penjelajah yang tidak bisa bergerak dengan benar tidak akan pulang dengan selamat."));
            // tutorial bertahap: kemampuan dibuka satu per satu, sesuai latihan yang sedang berjalan
            g.tutLock = new HashSet<string> { "move" }; const int T = 8;
            p.frozen = false; float sx = p.x;
            g.Tut(1, T, "Bergerak", new[] { "←", "→", "atau", "A", "D" }, "Jalan ke kanan atau ke kiri.");
            yield return g.Until(() => Mathf.Abs(g.player.x - sx) > 60 * K.PX); yield return g.TutDone();
            yield return g.Say(L("bram", "Bagus! Sekarang coba melompat."));
            g.Allow("jump");
            g.Tut(2, T, "Lompat", new[] { "Z", "atau", "Spasi" }, "Tahan tombolnya lebih lama untuk lompat lebih tinggi.");
            yield return g.Until(() => !g.player.onGround); yield return g.Until(() => g.player.onGround); yield return g.TutDone();
            yield return g.Say(L("bram", "Hebat! Saat masih di udara, tekan lompat sekali lagi. Itu lompat ganda!"));
            g.Allow("djump"); g.player.doubleJumps = 0;
            g.Tut(3, T, "Lompat Ganda", new[] { "Z", "+", "Z" }, "Tekan lompat sekali lagi saat masih di udara.");
            yield return g.Until(() => g.player.doubleJumps > 0 || g.player.x > 44); yield return g.TutDone();
            g.Tut(4, T, "Seberangi Parit", new string[0], "Lompati parit berair di depan. Kalau tercebur, berenang lalu lompat keluar.");
            yield return g.Until(() => g.player.x > 44); yield return g.TutDone();
            yield return g.Say(L("bram", "Tahan SHIFT untuk berlari. Klik kanan untuk melesat sekejap. Itu dash, kamu kebal selama melesat!"),
                L("bram", "Saat dash, serangan musuh tidak bisa menyentuhmu. Pakai untuk menghindar."));
            g.Allow("run", "dash"); g.player.runTime = 0; g.player.dashes = 0;
            g.Tut(5, T, "Lari & Dash", new[] { "tahan", "Shift", "+", "→", "lalu", "RMB" }, "Berlarilah sebentar, lalu klik kanan untuk dash.");
            yield return g.Until(() => g.player.dashes > 0 && g.player.runTime > 0.4f); yield return g.TutDone();
            // latihan serang: monster kecil yang kabur dari hutan
            float ex = Mathf.Min(g.player.x + 150 * K.PX, 70);
            g.SpawnEnemy("goblin", ex, g.level.SurfaceY(Mathf.FloorToInt(ex))); g.SpawnEnemy("goblin", ex + 36 * K.PX, g.level.SurfaceY(Mathf.FloorToInt(ex + 36 * K.PX)));
            g.Shake(0.3f, 2); g.Sfx("rumble");
            yield return g.Say(L("bram", "Awas! Goblin dari hutan menyusup ke desa! Hajar mereka!"),
                L("bram", "Klik kiri berturut-turut untuk kombo: tebasan mendatar, tebasan naik, lalu putaran badai!"));
            g.Allow("attack");
            g.Tut(6, T, "Serang", new[] { "LMB", "atau", "X", "J" }, "Kalahkan 2 goblin. Tekan 3x beruntun untuk kombo penuh.");
            yield return g.Until(() => !g.Has<Enemy>()); yield return g.TutDone();
            yield return g.Say(L("bram", "Mantap! Sekarang jurus pertamamu: Tebasan Beruntun. Enam tebasan kilat sekaligus!"));
            g.Allow("skill");
            g.Tut(7, T, "Skill", new[] { "C" }, "Tekan C untuk Tebasan Beruntun. Ada jeda sebelum bisa dipakai lagi.");
            yield return g.Until(() => g.skillCds[0] > 0); yield return g.Wait(0.7f); yield return g.TutDone();
            yield return g.Say(L("bram", "Hebat! Ambil koin-koin itu juga. Koin bisa dipakai untuk memanggil bantuan dan belanja di toko."),
                L("bram", "Monster kadang menjatuhkan barang, bahkan senjata. Semua masuk ke tas: buka dengan tombol B. Ramuan diminum dengan Q."),
                L("bram", "Lihat balok \"?\" di dekat air mancur? Pukul dari bawah dengan kepalamu, ada hadiahnya!"),
                L("bram", "Oh ya, tempel ke dinding saat jatuh untuk merosot, lalu lompat untuk memantul. Tekan ↓ + SHIFT saat berlari untuk meluncur."));
            g.Allow("slide", "wall", "bag");
            g.Tut(8, T, "Koin & Tas", new[] { "B", "tas", "Q", "ramuan" }, "Kumpulkan 5 koin di depan.");
            yield return g.Until(() => g.coins >= 5 || g.player.x > 66); yield return g.TutDone();
            g.tutLock = null; // latihan selesai: semua kemampuan terbuka
            yield return g.Say(L("bram", "Latihan selesai! Satu lagi: tekan E atau ↑ di dekat seseorang untuk berbicara, atau di depan pintu untuk masuk rumah."),
                L("bram", "Hampir semua rumah di desa bisa kamu masuki. Toko Paman Doro menjual ramuan dan senjata, jadi kumpulkan koin!"),
                L("bram", "Sekarang pulanglah. Ayahmu menunggu di bengkel."));
            g.Objective("Pulang ke bengkel Ayah: tekan ↑ / E di depan pintunya");
            g.RoomNpc("workshop", "darian").talk = DarianDay;
        }
        static IEnumerator DarianDay(GameManager g)
        {
            g.NpcById("darian").talk = null; g.Objective("");
            yield return g.Say(L("darian", "Sudah pulang, Aren? Pak Bram melatihmu lagi, ya?"),
                L("aren", "Ayah, ceritakan lagi tentang monster raksasa di gunung api itu!"),
                L("darian", "Hahaha. Itu cerita lama. Sekarang Ayah hanya pengrajin biasa yang memperbaiki cangkul dan pintu."),
                L("aren", "Suatu hari aku akan pergi ke tempat-tempat itu. Seperti Ayah!"),
                L("darian", "...Dunia luar itu indah, Aren. Tapi juga berbahaya. Jangan terburu-buru."));
            yield return g.stage.night(g);
        }
        // malam hari: Darian jatuh DI DALAM bengkel, lalu dibawa ke rumah Tabib Mira
        static IEnumerator PrologNight(GameManager g)
        {
            var p = g.player;
            yield return g.FadeOut(1f);
            g.SetNight(true);
            yield return g.Narrate("Malam itu, desa Luma tertidur lelap.", "Aren terbangun karena suara rintihan dari ranjang ayahnya.");
            var d = g.NpcById("darian"); d.lying = true; d.x = 22.5f;
            p.x = 4.5f; p.face = 1; g.CamSnap();
            yield return g.FadeIn(0.8f);
            g.Sfx("thud"); g.Shake(0.2f, 2);
            yield return g.Say(L("aren:shock", "Suara apa itu...? Ayah?"));
            p.frozen = true;
            yield return g.WalkTo(20.75f);
            yield return g.Say(L("aren:shock", "AYAH! Ayah, bangun! Badan Ayah panas sekali..."), L("aren:sad", "Tanda hitam apa ini... seperti akar? Napas Ayah lemah sekali..."), L("aren:sad", "TOLONG! SIAPA PUN, TOLONG!"));
            yield return g.FadeOut(1f);
            yield return g.Narrate("Penduduk desa membawa Darian ke rumah tabib tua bernama Mira.");
            d.visible = false;
            g.SwapToRoom("clinic", 14);
            var d2 = g.NpcById("darian"); d2.visible = true; d2.lying = true; d2.x = 17.5f;
            g.NpcById("mira").x = 12.5f; p.face = 1; g.CamSnap();
            yield return g.FadeIn(0.8f);
            yield return g.Say(L("mira:worried", "Ini... Dark Bloom. Penyakit yang sangat langka."),
                L("aren:sad", "Bisa disembuhkan, kan, Nek Mira? Tolong katakan bisa!"),
                L("mira:worried", "Tidak ada obat biasa yang mampu menyembuhkannya. Tapi aku tahu cara memperlambatnya."),
                L("mira:worried", "Dibutuhkan tiga bahan langka. Moonlight Flower dari Whispering Forest..."),
                L("mira:worried", "Ember Crystal dari Ashen Mountain... dan Pure Water Essence dari Forgotten Ruins."),
                L("aren:angry", "Aku yang akan mencarinya."),
                L("mira:worried", "Aren, perjalanan itu sangat berbahaya! Monster di luar sana bukan orang-orangan sawah."),
                L("aren:angry", "Aku tidak peduli. Ayah sudah menjagaku seumur hidupku. Sekarang giliranku."));
            yield return g.Wait(0.4f);
            yield return g.Say(L("darian:sick", "A...ren..."), L("darian:sick", "Bawa ini... kompas tua Ayah."));
            g.GiveItem("compass"); yield return g.Wait(1.2f);
            yield return g.Say(L("darian:sick", "Ayah pernah tersesat berkali-kali ketika masih berpetualang. Tapi ingat, Aren..."),
                L("darian:sick", "...jangan pernah melupakan jalan untuk pulang."), L("aren:sad", "Aku janji, Ayah."));
            yield return g.FadeOut(1f);
            g.SetNight(false);
            yield return g.Narrate("Keesokan paginya, Aren meninggalkan desa dengan satu tujuan:", "menyelamatkan ayahnya.");
            g.SwapToOutside(103);
            g.DoorOf("clinic").locked = null;
            var bram = g.NpcById("bram"); bram.x = g.Tx(161) + 0.5f;
            bram.talk = gg => Talk(gg, L("bram", "Hati-hati, Aren. Hutan sudah dipenuhi monster aneh. Desa ini akan menunggumu pulang."));
            g.CamSnap();
            yield return g.FadeIn(0.8f);
            p.frozen = false;
            g.Objective("Pergi ke timur → menuju Whispering Forest");
            g.AddTrigger(g.Tx(169), gg => gg.CompleteStage());
        }

        // =================================================================== STAGE 1
        static Builder BuildForest()
        {
            var B = new Builder(240);
            B.Ground(0, 30).Gap(31, 33, '~').Ground(34, 52).Ground(53, 60, 11).Ground(61, 75)
             .Gap(76, 80, '~').Plat(77, 10, 3).Ground(81, 100).Ground(101, 104, 12).Ground(105, 140)
             .Gap(141, 146, '~').Plat(142, 10, 2).Plat(145, 8, 2).Ground(147, 170).Spikes(160, 163, 12)
             .Plat(158, 9, 7).Gap(171, 174, '~').Ground(175, 239);
            B.Block(0, 0, 1, 13).Block(239, 0, 1, 13);
            B.Plat(40, 9, 4).Plat(88, 9, 5).Plat(120, 9, 4).Plat(126, 6, 4);
            // area lompat-lompat
            B.Q(17, 9, "coin").Q(18, 9, "potion").Q(19, 9, "coin").Block(38, 12, 1, 1).Plat(84, 10, 2).Q(90, 5, "coin")
             .Block(156, 12, 1, 1).Block(118, 12, 1, 1).Gap(182, 186, '~').Mover(182, 10, 2, 3, 0, 4).Q(188, 9, "coin");
            B.E("mushroom", 22).E("bat", 38, 7).E("goblin", 47).E("wisp", 58, 8).E("goblin", 67).E("plant", 90, 8)
             .E("goblin", 96).E("mushroom", 112).E("bat", 118, 6).E("wisp", 132, 7).E("goblin", 152).E("plant", 160, 8)
             .E("mushroom", 168).E("goblin", 180).E("bat", 185, 6);
            B.CoinRow(40, 43, 8).CoinRow(88, 92, 8).CoinRow(126, 129, 5).CoinRow(158, 164, 8).CoinRow(77, 79, 9);
            B.P("glowshroom", 12).P("rootarch", 26).P("glowshroom", 63).P("totem", 84).P("watchtower", 106)
             .P("tent", 113).P("glowshroom", 150).P("rootarch", 190).P("glowshroom", 205).P("totem", 228);
            // PARKOUR 1: tiang-tiang di atas sungai + pijakan bergerak + dinding tinggi (lompat ganda)
            B.Carve(61, 80).Pillar(61, 11, 2).Pillar(65, 10).Pillar(68, 8).Mover(70, 9, 2, 3, 0, 3)
             .Pillar(76, 11, 2).Pillar(79, 7).E("bat", 72, 6).E("wisp", 66, 5).CoinRow(65, 65, 9).CoinRow(68, 68, 7).CoinRow(79, 79, 6);
            // PARKOUR 2: lantai duri dengan pijakan kecil
            B.RemoveEnts(129, 139).Spikes(129, 139, 12).Plat(130, 10, 2).Plat(133, 8, 1).Mover(135, 10, 2, 2, 0, 2.4f).Plat(139, 8, 1).CoinRow(133, 133, 7).E("bat", 134, 5);
            B.Trigger(56, g => Cp(g, 56));
            B.Npc("nara", "npc_hunter", 110);
            B.Trigger(70, g => Cp(g, 70)).Trigger(104, ForestNara).Trigger(170, g => Cp(g, 176)).Trigger(200, ForestBoss);
            B.Npc("wren", "npc_merchant", 7, Wren); // peramu keliling: toko ramuan
            B.Stretch(176, 147, 24); B.Stretch(106, 34, 19);   // ronde 13: area diperluas
            return B;
        }
        static IEnumerator Cp(GameManager g, int x) { g.Checkpoint(g.Tx(x)); yield break; }
        static IEnumerator ForestNara(GameManager g)
        {
            g.player.frozen = true; g.player.vx = 0;
            yield return g.Say(L("aren", "Pos pengamatan... sudah lama ditinggalkan."),
                L("nara:shock", "Berhenti di situ! ...Oh. Kamu bukan monster."),
                L("aren", "Aku Aren dari desa Luma. Aku mencari Moonlight Flower untuk ayahku."),
                L("nara:sad", "Aku Nara. Kakakku hilang saat meneliti hutan ini. Sejak itu monster-monster bermunculan."),
                L("nara", "Moonlight Flower tumbuh di bagian terdalam hutan. Aku tahu jalannya."),
                L("aren", "Kalau begitu, kita pergi bersama?"), L("nara", "Baiklah. Tapi jangan memperlambatku!"));
            g.JoinCompanion("nara", g.Tx(110) + 0.5f); g.player.frozen = false;
            g.Objective("Masuk ke bagian terdalam hutan"); g.Checkpoint(g.Tx(108));
        }
        static IEnumerator ForestBoss(GameManager g)
        {
            g.Objective(""); g.LockCamera(g.Tx(194), g.Tx(239)); g.player.frozen = true; g.player.vx = 0;
            yield return g.Say(L("nara", "Itu dia! Bunga yang bercahaya di tengah sana!"), L("aren", "Moonlight Flower..."));
            g.Shake(1.5f, 4); g.Sfx("rumble"); yield return g.Wait(1f);
            yield return g.Say(L("nara:shock", "Tanahnya bergetar! Ada sesuatu yang besar di sini!"));
            g.player.frozen = false;
            yield return g.BossFight("guardian", g.Tx(230), "flower");
            yield return g.Wait(1f); g.player.frozen = true;
            yield return g.Say(L("aren", "Moonlight Flower... dapat!"),
                L("nara", "Aku ikut denganmu, Aren. Aku ingin tahu kenapa monster-monster ini muncul."),
                L("nara", "Tunggu... lihat simbol di reruntuhan ini."), L("aren:shock", "Ini... sama dengan lambang di kompas ayahku!"),
                L("nara", "Apa artinya?"), L("aren", "Aku tidak tahu. Ayah tidak pernah bercerita soal ini."));
            yield return g.CompleteStage();
        }

        // =================================================================== STAGE 2
        static Builder BuildMountain()
        {
            var B = new Builder(270);
            B.Ground(0, 24).Gap(25, 28, '~').Ground(29, 45).Ground(46, 50, 11).Ground(51, 58, 9).Gap(59, 63, '~')
             .Plat(60, 8, 3).Ground(64, 88).Ground(89, 130)
             .Gap(131, 135, '~').Plat(132, 10, 3).Ground(136, 160).Spikes(148, 151, 12).Plat(146, 9, 7)
             .Gap(161, 166, '~').Plat(162, 9, 2).Plat(165, 7, 2).Ground(167, 200).Gap(201, 204, '~').Ground(205, 269);
            B.Block(0, 0, 1, 13).Block(269, 0, 1, 13);
            B.Plat(36, 9, 4).Plat(72, 9, 5).Plat(176, 9, 4).Plat(186, 6, 4);
            B.Q(11, 9, "coin").Q(12, 9, "potion").Block(34, 12, 1, 1).Block(70, 12, 1, 1).Block(144, 12, 1, 1)
             .Mover(161, 10, 2, 4, 0, 4).Block(174, 12, 1, 1).Block(184, 12, 1, 1).Q(196, 9, "coin");
            B.E("demon_a", 18).E("d_spear", 34).E("d_bat", 42, 6).E("d_cross", 55).E("d_glaive", 70).E("demon_a", 80)
             .E("d_cult", 140).E("d_viking", 155).E("d_skull", 170, 5).E("d_spear", 182).E("d_trident", 192).E("d_brute", 214).E("d_flame", 224).E("d_cross", 230);
            B.CoinRow(36, 39, 8).CoinRow(72, 76, 8).CoinRow(146, 152, 8).CoinRow(186, 189, 5);
            B.P("cave", 4).P("crates", 30).P("watchtower", 92).P("tent", 100).P("crates", 104).P("barrel", 108)
             .P("totem", 170).P("cave", 208).P("alchemy", 240);
            // PARKOUR 1: kolam magma dengan tiang batu & pijakan bergerak
            B.Carve(64, 86).Pillar(64, 11, 2).Pillar(68, 9).Pillar(71, 11, 2).Mover(74, 10, 2, 4, 0, 3.2f)
             .Pillar(81, 8).Pillar(84, 10, 2).E("d_bat", 77, 5).E("d_skull", 83, 4).CoinRow(68, 68, 8).CoinRow(81, 81, 7);
            B.Trigger(56, g => Cp(g, 56));
            // PARKOUR 2: lorong duri
            B.RemoveEnts(177, 183).Spikes(177, 183, 12).Plat(180, 10, 2).E("d_glaive", 192);
            B.Trigger(96, MountainDefense).Trigger(205, g => Cp(g, 206)).Trigger(236, MountainBoss);
            B.Npc("wren", "npc_merchant", 7, Wren); // peramu keliling: toko ramuan
            B.Stretch(206, 137, 40);   // ronde 13: area diperluas
            return B;
        }
        static IEnumerator MountainDefense(GameManager g)
        {
            // perkemahan penambang yang ditinggalkan: arena, semua monster harus dikalahkan dulu
            g.player.frozen = true; g.player.vx = 0;
            yield return g.Say(L("nara", "Perkemahan penambang... tapi kosong. Sepertinya mereka sudah mengungsi."),
                L("aren:shock", "Tunggu. Ada yang bergerak di balik batu-batu itu."),
                L("nara:shock", "Monster! Mereka datang dari dua arah. Kita terkepung, Aren!"),
                L("aren:angry", "Kalau begitu kita kalahkan semuanya. Jangan sampai ada yang lolos!"));
            g.player.frozen = false;
            yield return g.Arena(g.Tx(89), g.Tx(120), new[] { new Wave(1, "demon_a", 4, 1.6f), new Wave(7, "d_spear", 3, 1.8f), new Wave(12, "d_cross", 2, 2f), new Wave(16, "d_skull", 4, 0.9f), new Wave(21, "d_glaive", 2, 2f), new Wave(25, "d_trident", 2, 1.5f), new Wave(29, "d_cult", 2, 2f), new Wave(33, "d_viking", 1, 1), new Wave(36, "d_flame", 2, 1.2f), new Wave(40, "d_brute", 1, 1) });
            yield return g.Say(L("nara", "Fiuh... semuanya sudah kalah."),
                L("aren", "Untuk pertama kalinya... aku sadar aku tidak harus menghadapi semuanya sendirian."));
            g.Checkpoint(g.Tx(128)); g.Objective("Masuk ke ruang inti gunung →");
        }
        static IEnumerator MountainBoss(GameManager g)
        {
            g.player.frozen = true; g.player.vx = 0;
            yield return g.Say(L("nara", "Mesin apa ini? Sepertinya dipakai untuk menyerap energi kristal."),
                L("nara", "Ada catatan... \"Ekspedisi dipimpin oleh Veyr.\""), L("aren:shock", "Veyr...? Siapa dia?"));
            g.LockCamera(g.Tx(238), g.Tx(269)); g.Shake(1.2f, 4); g.Sfx("rumble");
            yield return g.Say(L("nara:shock", "Awas! Sesuatu keluar dari lava!"));
            g.player.frozen = false;
            yield return g.BossFight("behemoth", g.Tx(262), "crystal");
            yield return g.Wait(1f); g.player.frozen = true;
            yield return g.Say(L("aren", "Ember Crystal! Tinggal satu bahan lagi."), L("aren:shock", "Eh... kompas Ayah bergetar!"),
                L("nara", "Jarumnya tidak menunjuk ke utara. Ia menunjuk ke... reruntuhan kuno di barat daya."),
                L("aren", "Forgotten Ruins. Ke sanalah kita pergi."));
            yield return g.CompleteStage();
        }

        // =================================================================== STAGE 3
        static Builder BuildRuins()
        {
            var B = new Builder(250);
            B.Ground(0, 26).Gap(27, 31, '~').Plat(28, 10, 3).Ground(32, 60).Ground(61, 66, 10).Ground(67, 78)
             .Gap(79, 83, '~').Ground(84, 150).Block(96, 10, 4, 3).Block(112, 7, 3, 1).Block(124, 9, 3, 1)
             .Gate(143, 0, 12).Ground(151, 180).Gap(181, 186, '~').Plat(182, 9, 2).Plat(185, 7, 2).Ground(187, 249);
            B.Block(0, 0, 1, 13).Block(249, 0, 1, 13);
            B.Plat(40, 9, 4).Plat(104, 8, 3).Plat(118, 5, 3).Plat(132, 8, 4);
            B.Q(13, 9, "coin").Q(14, 9, "potion").Block(38, 12, 1, 1).Block(179, 12, 1, 1).Mover(181, 11, 2, 4, 0, 4)
             .Mover(195, 12, 2, 0, -4, 4).Plat(199, 8, 3).Q(200, 4, "coin");
            B.Lever(98, 9).Lever(119, 4).Lever(134, 7);
            B.E("slime", 20).E("worm", 38).E("skeleton", 52).E("eye", 70, 6).E("slime", 90).E("lancer", 108)
             .E("worm", 128).E("eye", 138, 5).E("skeleton", 160).E("lancer", 172).E("slime", 192).E("eye", 198, 6);
            B.CoinRow(40, 43, 8).CoinRow(104, 106, 7).CoinRow(118, 120, 4).CoinRow(132, 135, 7);
            // PARKOUR: lubang duri dengan tiang & pijakan bergerak
            B.Carve(33, 59, '^').Pillar(33, 11, 2).Pillar(37, 9).Pillar(40, 11, 2).Mover(43, 10, 2, 4, 0, 3)
             .Pillar(50, 7).Pillar(53, 10, 2).Pillar(57, 9).E("eye", 46, 5).CoinRow(37, 37, 8).CoinRow(50, 50, 6);
            B.P("totem", 10).P("rootarch", 20).P("torch", 88, 2.5f).P("bookshelf", 158).P("bookshelf", 162).P("bookshelf", 166)
             .P("chest", 170).P("rootarch", 200).P("torch", 220, 2.5f);
            B.Trigger(26, g => Cp(g, 26)).Trigger(86, RuinsGate).Trigger(154, RuinsLibrary).Trigger(214, RuinsBoss);
            B.Npc("wren", "npc_merchant", 7, Wren); // peramu keliling: toko ramuan
            B.Stretch(175, 120, 40);   // ronde 13: area diperluas
            return B;
        }
        static IEnumerator RuinsGate(GameManager g)
        {
            g.Checkpoint(g.Tx(86));
            yield return g.Say(L("nara", "Gerbang di depan tertutup. Ada tiga tuas kuno di sekitar sini."), L("aren", "Kita harus memukul ketiganya untuk membukanya."));
            g.Objective("Pukul 3 tuas kuno untuk membuka gerbang (0/3)");
        }
        static IEnumerator RuinsLibrary(GameManager g)
        {
            g.Checkpoint(g.Tx(154)); g.player.frozen = true; g.player.vx = 0;
            yield return g.Say(L("nara", "Perpustakaan tua... catatan perjalanan para penjelajah masa lalu."), L("aren:shock", "Buku ini... ada nama Ayah di sampulnya. \"Darian\"."));
            yield return g.Narrate(
                "Bertahun-tahun lalu, Darian adalah anggota ekspedisi yang mencari sumber energi bernama Heart of Bloom.",
                "Energi itu mampu menghidupkan tanah tandus dan menumbuhkan apa saja.",
                "Tapi jika digunakan berlebihan, ia menjadi tidak stabil dan menyebarkan Dark Bloom.",
                "Pemimpin ekspedisi, Veyr, ingin memakainya untuk menciptakan dunia yang \"sempurna\".",
                "Darian menentangnya. Ia menyegel Heart of Bloom, dan tubuhnya terpapar energi gelap demi melindungi yang lain.",
                "Veyr menghilang setelah kejadian itu.");
            yield return g.Say(L("aren:sad", "Jadi penyakit Ayah... adalah energi yang dulu ia tahan di tubuhnya."),
                L("nara", "Dan sekarang segelnya melemah. Itu sebabnya Dark Bloom kembali."), L("aren", "Ayo, Nara. Kita ambil Pure Water Essence."));
            g.player.frozen = false; g.Objective("Cari Pure Water Essence →");
        }
        static IEnumerator RuinsBoss(GameManager g)
        {
            g.LockCamera(g.Tx(206), g.Tx(249)); g.player.frozen = true; g.player.vx = 0;
            yield return g.Say(L("nara:shock", "Patung itu... bergerak!"));
            g.player.frozen = false;
            yield return g.BossFight("sentinel", g.Tx(240), "water");
            yield return g.Wait(1f); g.player.frozen = true;
            yield return g.Say(L("aren", "Pure Water Essence! Ketiga bahan sudah lengkap!"), L("nara", "Ayo kembali ke Luma secepatnya!"));
            yield return g.CompleteStage();
        }

        // =================================================================== STAGE 4
        static Builder BuildLuma()
        {
            var B = new Builder(60);
            B.Ground(0, 59);   // tanpa dinding penutup: monster datang dari kiri dan kanan
            // potongan desa yang sama dengan prolog (tile 76-135): bengkel Ayah, air mancur, klinik, penginapan, toko. Tanah rata agar pasukan tidak tersangkut.
            B.P("smith", 3).P("anvil", 12).P("firewood", 15).P("fountain", 20).P("chapel", 27).P("bench", 33).P("tavern", 39)
             .P("lamp", 46).P("shop", 52).P("sacks", 58);
            B.Npc("darian", "npc_blacksmith", 10, null, false);
            B.Npc("doro", "npc_merchant", 56, g => ShopTalk(g, "doro", "TOKO PAMAN DORO", false, "Monster datang! Ambil ramuan sebanyak yang kamu bisa!"));
            B.Door(5, "workshop", "Bengkel Ayah. Lindungi desa dulu!");
            B.Door(27, "clinic");
            B.Door(39, "tavern", "Penginapan dikunci, warga berlindung di dalam.");
            B.Door(52, "shop");
            return B;
        }
        static IEnumerator LumaScript(GameManager g)
        {
            g.player.frozen = true;
            g.SwapToRoom("clinic", 14);
            var d = g.NpcById("darian"); d.visible = true; d.lying = true; d.x = 17.5f;
            g.NpcById("mira").x = 12.5f; g.CamSnap();
            yield return g.StageCard();
            yield return g.Say(L("mira", "Kalian berhasil! Moonlight Flower, Ember Crystal, Pure Water Essence..."), L("mira", "Akan kuracik ramuannya sekarang."));
            yield return g.FadeOut(0.8f); yield return g.Wait(0.6f); d.lying = false; yield return g.FadeIn(0.8f);
            yield return g.Say(L("darian:sick", "...Aren?"), L("aren", "AYAH!"),
                L("mira:worried", "Ramuan ini hanya memperlambat penyakitnya. Sumber Dark Bloom masih hidup."),
                L("darian:sick", "Aren... sudah saatnya kau tahu yang sebenarnya. Veyr masih hidup."),
                L("darian:sick", "Ia pasti sedang berusaha merebut kembali Heart of Bloom di Hollow Citadel."),
                L("aren:angry", "Kalau begitu aku akan menghentikannya."),
                L("darian:sick", "Tidak. Ayah tidak ingin kau bernasib sama seperti Ayah."),
                L("aren", "Ayah sudah menghabiskan hidup untuk melindungiku. Sekarang, biarkan aku melakukan sesuatu untuk Ayah."),
                L("darian:sick", "..."), L("darian:sick", "Kau sudah bukan anak kecil yang dulu selalu mengikutiku ke mana-mana, ya."),
                L("darian:sick", "Ambillah. Lambang ekspedisi ini adalah bagian dari segel Heart of Bloom."));
            g.GiveItem("emblem"); yield return g.Wait(1f);
            yield return g.Say(L("darian:sick", "Dengan ini, kau bisa membuka sekaligus memurnikan sumber energi itu."));
            g.Shake(1f, 3); g.Sfx("rumble");
            yield return g.FadeOut(0.6f);
            g.SwapToOutside(27); /* latar tetap desa pagi seperti tutorial (permintaan Ellie) */ g.DoorOf("clinic").locked = "Lindungi desa dulu!";
            yield return g.FadeIn(0.6f);
            yield return g.Say(L("nara:shock", "Aren! Pasukan monster datang dari timur dan barat! Mereka dikendalikan Veyr!"), L("aren:angry", "Semua warga, pertahankan desa! Lindungi klinik tempat Ayah dirawat!"),
                L("nara", "Prajurit desa siap membantu. Pakai energi untuk memanggil mereka ke garis depan!"));
            g.player.frozen = false;
            yield return g.Defend(new DefenseCfg { x0 = 0, x1 = 59, baseX = 24, baseHp = 40, twoSided = true, tutorial = true, waves = new[] {
                new Wave(2, "goblin", 5, 1.6f), new Wave(12, "bat", 4, 1.2f), new Wave(20, "skeleton", 3, 2.2f), new Wave(30, "rat", 8, 0.7f),
                new Wave(40, "minotaur", 2, 4), new Wave(48, "lancer", 4, 1.5f), new Wave(58, "goblin", 6, 0.9f), new Wave(62, "minotaur", 1, 1) } });
            var dd = g.NpcById("darian"); dd.visible = true; dd.lying = false; dd.x = 26f;
            yield return g.Say(L("nara", "Kita berhasil mempertahankan desa!"), L("darian:sick", "Pergilah, Aren. Hentikan Veyr. Dan... pulanglah."), L("aren:sad", "Aku janji, Ayah."));
            yield return g.CompleteStage();
        }

        // =================================================================== STAGE 5
        static Builder BuildCitadel()
        {
            var B = new Builder(260);
            B.Ground(0, 22).Gap(23, 28, '^').Plat(24, 10, 4).Ground(29, 44).Ground(45, 48, 11).Ground(49, 52, 9)
             .Ground(53, 70).Spikes(60, 64, 12).Plat(59, 9, 7).Gap(71, 77, '~').Plat(72, 10, 2).Plat(75, 8, 2)
             .Ground(78, 110).Block(88, 9, 3, 4).Ground(111, 140).Gap(141, 147, '~').Plat(142, 9, 2).Plat(145, 7, 2)
             .Ground(148, 180).Spikes(160, 166, 12).Plat(159, 8, 8).Gap(181, 185, '^').Ground(186, 259);
            B.Block(0, 0, 1, 13).Block(259, 0, 1, 13);
            B.Plat(36, 9, 4).Plat(100, 8, 4).Plat(120, 9, 4).Plat(128, 6, 4).Plat(170, 9, 4);
            B.Q(13, 9, "coin").Q(14, 9, "potion").Block(34, 12, 1, 1).Block(57, 12, 1, 1).Mover(141, 10, 2, 5, 0, 4)
             .Block(157, 11, 1, 2).Block(168, 12, 1, 1).Block(118, 12, 1, 1).Q(196, 9, "potion");
            B.E("skeleton", 18).E("eye", 34, 6).E("lancer", 40).E("worm", 66).E("minotaur", 85).E("eye", 100, 5)
             .E("skeleton", 116).E("lancer", 134).E("eye", 150, 6).E("minotaur", 175).E("skeleton", 195).E("lancer", 205).E("eye", 212, 6);
            B.CoinRow(36, 39, 8).CoinRow(100, 103, 7).CoinRow(128, 131, 5).CoinRow(159, 166, 7);
            B.P("torch", 8, 2.5f).P("totem", 30).P("torch", 60, 2.5f).P("rootarch", 95).P("torch", 130, 2.5f).P("totem", 190).P("torch", 225, 2.5f);
            // PARKOUR: jembatan runtuh di atas jurang duri sebelum ruang Veyr
            B.Carve(188, 212, '^').Pillar(189, 11, 2).Pillar(193, 9).Mover(195, 10, 2, 3, 0, 2.6f).Pillar(201, 7)
             .Q(201, 3, "coin").Pillar(204, 10).Pillar(207, 8).Mover(209, 9, 2, 2, 0, 2.2f)
             .E("eye", 198, 5).E("eye", 206, 4).CoinRow(193, 193, 8).CoinRow(207, 207, 7);
            B.Trigger(78, g => Cp(g, 78)).Trigger(148, g => Cp(g, 148)).Trigger(187, g => Cp(g, 187)).Trigger(222, CitadelBoss);
            B.Npc("wren", "npc_merchant", 7, Wren); // peramu keliling: toko ramuan
            B.Stretch(130, 60, 30);   // ronde 13: area diperluas
            return B;
        }
        static IEnumerator CitadelBoss(GameManager g)
        {
            g.LockCamera(g.Tx(216), g.Tx(259)); g.player.frozen = true; g.player.vx = 0;
            yield return g.Say(L("veyr:angry", "Jadi kau anak Darian. Matamu sama keras kepalanya dengan dia."),
                L("aren:angry", "Veyr! Hentikan semua ini!"),
                L("veyr:angry", "Heart of Bloom adalah satu-satunya cara mengembalikan kejayaan peradaban yang telah hancur."),
                L("veyr:angry", "Ayahmu melakukan kesalahan besar dengan menyegelnya. Dunia kehilangan kesempatannya."),
                L("veyr:angry", "Aku tawarkan satu hal: serahkan kompas dan lambang itu, dan aku akan menyembuhkan Darian."),
                L("aren", "..."), L("aren:angry", "Tidak. Aku tidak akan menyelamatkan Ayah dengan mengorbankan seluruh dunia."),
                L("veyr:angry", "Kalau begitu, rasakan kekuatan Heart of Bloom!"));
            g.player.frozen = false;
            yield return g.BossFight("veyr", g.Tx(250));
            g.player.frozen = true; g.Shake(2f, 5); g.Sfx("rumble");
            yield return g.Say(L("nara:shock", "Veyr kalah... tapi seluruh benteng bergetar!"),
                L("aren:shock", "Heart of Bloom jadi tidak stabil! Mengalahkan Veyr saja tidak cukup."), L("aren:angry", "Aku harus memurnikannya!"));
            yield return g.CompleteStage();
        }

        // =================================================================== STAGE FINAL
        static Builder BuildFinal()
        {
            var B = new Builder(50);
            B.Ground(0, 49).Block(0, 0, 1, 13).Block(49, 0, 1, 13).Plat(18, 9, 4).Plat(30, 7, 4).Plat(40, 9, 4);
            B.P("totem", 3).P("torch", 12, 2.5f).P("torch", 36, 2.5f);
            return B;
        }
        static IEnumerator FinalScript(GameManager g)
        {
            g.player.frozen = true;
            yield return g.StageCard();
            yield return g.Say(L("aren", "Kristal raksasa... inilah Heart of Bloom."), L("aren", "Kompas dan lambang Ayah... mekanisme pemurniannya aktif!"));
            yield return g.Narrate("Moonlight Flower untuk menyerap energi Dark Bloom.", "Ember Crystal untuk memberikan energi pemurnian.",
                "Pure Water Essence untuk menetralkan energi yang tercemar.", "Ketiganya menyatu menjadi kristal kecil bercahaya: Dawn Seed.");
            g.GiveItem("seed"); yield return g.Wait(1f);
            g.Shake(1.5f, 5); g.Sfx("rumble");
            yield return g.Say(L("nara:shock", "Sisa energi gelap berkumpul... membentuk sosok berjubah hitam!"), L("aren", "Jadi itu wujud asli The Hollow Heart..."), L("nara", "Aren, lindungi mekanisme pemurnian!"), L("aren:angry", "Nara, panggil semua bantuan! Aku akan menyerang titik lemahnya!"));
            g.player.frozen = false;
            yield return g.Defend(new DefenseCfg { x0 = 0, x1 = 49, baseX = 4, baseHp = 50, boss = "heart", bossX = 40, loopWaves = true, waves = new[] {
                new Wave(4, "wisp", 6, 1.6f), new Wave(16, "skeleton", 3, 2.5f), new Wave(28, "eye", 5, 1.4f), new Wave(40, "lancer", 4, 1.8f),
                new Wave(52, "minotaur", 2, 4), new Wave(64, "wisp", 8, 1f), new Wave(76, "skeleton", 4, 2) } });
            // ---- ending
            g.player.frozen = true;
            yield return g.Narrate("Dawn Seed mulai bersinar.", "Cahaya putih menyebar ke seluruh ruangan, perlahan menghapus energi Dark Bloom.",
                "Untuk pertama kalinya setelah bertahun-tahun, Heart of Bloom kembali memancarkan energi yang murni.");
            yield return g.Say(L("veyr:sad", "...Aku salah. Kekuatan ini tidak boleh digunakan untuk memaksakan kehendak seseorang."),
                L("veyr:sad", "Biar aku bantu menghentikan mesin-mesin itu."), L("aren", "...Terima kasih, Veyr."));
            yield return g.Narrate("Benteng yang dipenuhi kegelapan kembali mendapatkan cahaya.", "Tapi hal pertama yang terlintas di pikiran Aren bukanlah kemenangan.",
                "Ia teringat ayahnya.", "Beberapa hari kemudian, Dark Bloom menghilang dari seluruh wilayah.", "Hutan tumbuh kembali. Gunung tenang. Air di reruntuhan kembali jernih.");
            yield return g.FadeOut(1f);
            if (g.postGame) { g.LoadStage(Hub, false); yield break; }  // sudah tamat: kembali ke desa
            g.LoadStage(Epilogue, false);
        }

        // =================================================================== EPILOG
        static Builder BuildEpilog()
        {
            var B = new Builder(50);
            B.Ground(0, 49);
            B.P("house", 4).P("smith", 14).P("lamp", 26).P("anvil", 22).P("fountain", 34).P("tavern", 43).P("flowerpots", 30);
            B.Npc("bard", "npc_bard", 27).Npc("tio", "npc_boy", 32).Npc("sari", "npc_innkeeper", 45).Npc("doro", "npc_merchant", 8);
            B.Npc("darian", "npc_blacksmith", 21).Npc("nara", "npc_hunter", 30).Npc("mira", "npc_healer", 36).Npc("lila", "npc_girl", 39);
            B.Walker("w1", "tiny_soldier", 2, 12, 1.5f).Walker("w2", "tiny_soldier", 40, 48, 1.5f, new Color(0.7f, 1f, 0.75f));
            return B;
        }
        static IEnumerator EpilogScript(GameManager g)
        {
            g.player.frozen = true;
            yield return g.FadeIn(1f);
            yield return g.WalkTo(18.5f);
            yield return g.Say(L("darian", "Kau akhirnya pulang."), L("aren", "Aku berhasil, Ayah. Semuanya sudah selesai."), L("darian", "Ayah tahu kau pasti bisa."),
                L("aren", "Ini kompas Ayah. Lihat, jarumnya menunjuk ke desa Luma sekarang."),
                L("darian", "Ternyata, yang paling penting dari sebuah perjalanan bukanlah seberapa jauh kita pergi."),
                L("darian", "Melainkan apakah kita masih memiliki tempat untuk pulang."));
            yield return g.Say(L("nara", "Aku akan tinggal di sini sebentar sebelum melanjutkan penelitianku. Desamu menyenangkan!"), L("lila", "Pesta! Pesta untuk Kak Aren!"));
            yield return g.FadeOut(1.2f); yield return g.FadeIn(1f);
            yield return g.Say(L("aren", "Ayah... apa masih banyak tempat yang belum pernah kukunjungi?"),
                L("darian", "Hahaha. Masih banyak. Bahkan jauh lebih banyak daripada yang bisa Ayah ceritakan."));
            yield return g.Narrate("Aren memandang kompas di tangannya.", "Kali ini, ia tidak berpetualang untuk mencari obat.",
                "Ia ingin menjelajahi dunia karena memang ingin tahu apa yang ada di luar sana.", "THE END");
            g.ShowCredits();
        }
    }
}
