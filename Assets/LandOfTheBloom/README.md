# Land of the Bloom — Paket Unity (C#)

Isi paket ini sama dengan demo web: menu Play/Option/Exit, tutorial lewat Pak Bram, dialog dengan portrait besar, 7 stage (Prolog sampai Final), epilog, dan kredit. Semua aset diambil dari ZIP milikmu.

## Syarat
- **Unity 6** (6000.0 atau lebih baru). Unity 2022.3 LTS kemungkinan juga bisa.
- Template proyek **Universal 2D** (URP). Template 2D (Built-in) juga bisa.
- Tidak butuh package tambahan. Input System baru dan Input Manager lama keduanya didukung.

## Cara pasang (5 langkah)
1. Buka Unity Hub, lalu buat proyek baru dengan template **Universal 2D**. Proyekmu yang sudah ada juga boleh.
2. Ekstrak ZIP ini, lalu **seret folder `LandOfTheBloom`** ke jendela *Project*, ke dalam `Assets`. Tunggu impornya selesai, karena asetnya sekitar 43 MB.
3. Klik menu **Tools > Land of the Bloom > 1. Impor Ulang Aset (piksel tajam)**. Langkah ini memastikan semua gambar memakai filter Point, tanpa kompresi, dan tanpa diubah ukurannya.
4. Klik menu **Tools > Land of the Bloom > 2. Buat Scene Game**. Scene `LandOfTheBloom.unity` akan dibuat dan dimasukkan ke Build Settings.
5. Tekan **Play**.

Untuk langsung mengetes stage tertentu, pilih objek `GameManager` di scene, lalu isi **Debug Start Stage** di Inspector (0 = Prolog, 1 = Forest, dan seterusnya sampai 6 = Final). Isi -1 untuk mulai dari menu utama.

## Kontrol
| Aksi | Keyboard | Gamepad |
|---|---|---|
| Gerak | ← → / A D | Stik kiri / D-pad |
| Lompat, **lompat ganda** di udara | Z / Spasi / K | A |
| Serang (tekan beruntun = **kombo 3 gaya**) | **Klik kiri** / X / J | X |
| **Dash** (kebal sesaat) | **Klik kanan** | LB |
| Lari | Tahan Shift | RB / RT |
| Meluncur | ↓ + Shift | |
| Wall jump | Tempel dinding di udara, lalu lompat | A |
| Skill 1–5 (Tebasan Beruntun, Angin, Gempa, Perisai, Petir) | C / V / F / R / G | |
| Pilih skill / pakai skill terpilih | Tab atau scroll | RS / LT |
| Tas (inventori) | **B** (atau I), atau klik tombol TAS | Select |
| Di dalam tas: pakai / jual / buang | Z / X / Del (jual & buang: tekan 2x) | |
| Minum ramuan cepat | Q | |
| Masuk / keluar rumah, bicara | ↑ / E | Y |
| Lanjut dialog | Z / Enter / klik | A |
| Pasukan (mode bertahan) | 1 / 2 / 3, naikkan energi 4 | (bisa diklik) |
| Jeda | Esc / P | Start |

Daftar kontrol juga ada di game: **Option → Kontrol**.

## Pembaruan: tutorial bertahap
- Kemampuan Aren dibuka **per tahap latihan**: awalnya hanya bisa berjalan, lalu lompat, lompat ganda, lari & dash, serang, skill, lalu tas/ramuan, meluncur, wall jump, dan bicara/masuk rumah. Menekan tombol yang belum diajarkan memunculkan pesan "belum bisa dipakai".
- **Kartu latihan baru** di atas layar: nomor tahap (LATIHAN 3/8), gambar tuts keyboard/mouse yang berkedip, petunjuk singkat, titik progres, dan tanda "✓ BERHASIL!" setiap tahap selesai.
- Latihan serang sekarang melawan **2 goblin** yang menyusup ke desa, bukan orang-orangan jerami.
- Kode: `GameManager.Can/Allow/Tut/TutDone` (`LotbGame.cs`), `GameUI.DrawTut` (`LotbUI.cs`), skrip prolog di `LotbStory.cs`.

## Pembaruan ronde 6
- Prajurit/pemanah patroli dan pasukan bertahan sekarang menapak tanah (titik pijak sprite Tiny RPG Soldier diperbaiki).
- Kebun sayur di awal desa diganti **petak bunga liar + pohon ek** (`prop_wildflowers`, `prop_oaktree`, dibuat oleh `tools/round3/gen_r6.py`).
- **Stage 4 (Pertahanan Desa Luma)** sekarang memakai potongan desa yang sama dengan prolog: bengkel Ayah, air mancur, klinik, penginapan, toko Paman Doro, dengan urutan dan jarak yang sama.
- Rumah Darian: pijakan tanah di atas rak buku dihapus, koinnya pindah ke lantai.
- **Boss menjatuhkan bahan cerita** (Moonlight Flower, Ember Crystal, Pure Water Essence). Aren harus mengambilnya dulu, baru cerita lanjut. Kalau bahan jatuh ke lava/jurang, ia muncul lagi di dekat Aren.
- **Tas bisa menumpuk**: barang sejenis jadi satu slot dengan angka (misal Ramuan x2). Senjata tetap satu slot per senjata. Data simpanan tidak berubah.

## Pembaruan: NPC menoleh saat berbicara
- Saat dialog berjalan, NPC yang ikut berbicara berganti ke **sprite menghadap samping** dan menoleh ke arah Aren. Setelah dialog selesai, NPC kembali ke sprite idle depan.
- **Potret di kotak dialog ikut arah hadap tokohnya**: NPC menghadap kanan berarti potretnya juga menghadap kanan, begitu juga sebaliknya. Potret Aren mengikuti arah hadap Aren.
- Sprite samping (`npc_*_side.png`) dibuat dari `paket_karakter/characters/npc` oleh script `tools/round3/gen_side.py`, dengan tinggi disamakan dengan sprite idle depan.

## Pembaruan: kombo baru + skill awal
- **Kombo 3 gaya**: (1) **Tebasan Mendatar** sambil maju, (2) **Tebasan Naik** dengan lompatan kecil dan jangkauan ke atas, (3) **Putaran Badai**: berputar mengenai depan dan belakang, +1 damage, pentalan kuat dan layar bergetar. Tiap tahap punya kilatan bulan sabit sendiri (warna mengikuti senjata). Data kombo ada di `Combo.T` (`LotbEntities.cs`).
- **Skill awal Tebasan Beruntun (C)**: terbuka sejak awal, 6 tebasan kilat beruntun ke depan dalam 0,6 detik, jeda 4 detik. Bram mengajarkannya setelah latihan orang-orangan sawah.
- **Tombol skill sekarang C / V / F / R / G** (Tebasan Beruntun, Tebasan Angin, Hentakan Bumi, Perisai Cahaya, Kilat Bloom). Skill 2-5 tetap terbuka setelah Guardian, Behemoth, Sentinel, Veyr. Simpanan lama otomatis disesuaikan.
- Perbaikan: jumlah tombol di `InputHub` sekarang mengikuti enum `Act`, sebelumnya kurang satu sehingga tombol Dash bisa membuat error.

## Fitur baru (perbaikan ronde 3)
- **Darian tidur di ranjang**: sprite baru `prop_bed_sleep.png` (ranjang + Darian berselimut), dipakai saat malam dan di klinik.
- **Gerakan baru Aren**: lompat ganda, dash dengan klik kanan (menembus serangan), meluncur, wall slide + wall jump, kombo 3 pukulan (pukulan ke-3 +1 damage), animasi menoleh, berhenti dari lari, terluka, dan mati.
- **Semua animasi hero** yang diminta: Idle, Idle Turn, Walk, Walk Turn, Dash, Run, Run Turn, Run to Idle, Slide, Jump, Fall, Fall Loop, Wall Slide, Wall Jump, Ledge Hang, Ledge Climb, Combo 1–3 + End, Hurt, Death. Male Hero versi gratis hanya punya 9 animasi; sisanya aku racik dari frame aslinya (script di `tools/round3/`). Versi resmi semua animasi ada di paket berbayar Ozzbit.
- **4 skill** (versi lama, lihat pembaruan kombo di atas untuk tombol terbaru): Tebasan Angin (C, setelah Forest Guardian), Gempa Bumi (V, setelah Magma Behemoth), Perisai Cahaya (F, 3 detik kebal + menghancurkan peluru, setelah Ancient Sentinel), Petir Berantai (R, menyambar 5 musuh, setelah Veyr). HUD menampilkan 4 slot dengan tombol, jeda, kunci, dan slot terpilih.
- **Tas**: dibuka dengan B, punya tombol **Pakai/Minum, Jual (dapat koin), Buang**. Barang bisa dijual atau dibuang walau tas penuh.
- **Air di parit tutorial** (bisa direnangi, tidak mematikan) dan sign tutorial baru sesuai gerakan baru.
- **Aula dalam ruangan** untuk Forgotten Ruins, Hollow Citadel, dan The Hollow Heart: dinding bata, jendela berlengkung, pilar, panji, dan obor berkedip (digambar dengan kode di `Scripts/LotbHall.cs`).
- **Boss terakhir Dark Assassin** (The Hollow Heart): berlari menebas, melempar tengkorak yang mengejar, melompat lalu menghantam tanah (gelombang ungu), hujan tengkorak, teleport, dan memanggil monster.
- **Pasukan summon** memakai Tiny RPG Soldier (Prajurit, Pemanah, Ksatria). Animasi serang bergantian, pemanah menembakkan panah.
- **Warga desa hidup**: NPC cerita bergeser, menoleh ke Aren, dan memunculkan emote.
- **Nara** punya animasi lari dan menembak panah.
- Menu utama: tanah dinaikkan agar menyatu dengan latar. Layar kredit tanpa karakter, dengan pita gelap supaya teks terbaca.

## Fitur baru (perbaikan ronde 2)
- **Serangan klik kiri** dan **skill Tebasan Angin** (klik kanan / C). Skill terbuka bertahap: Lv1 setelah Forest Guardian, Lv2 (menembus musuh) setelah Magma Behemoth, Lv3 (3 gelombang) setelah Ancient Sentinel.
- **Senjata dan tas**: Pedang Kayu, Pedang Besi, Pedang Bara (membakar), Tombak Pemburu (jangkauan jauh), Pedang Bulan. Boss menjatuhkan senjata, monster kadang menjatuhkan ramuan atau senjata (kalau hoki). Tas berisi 12 slot.
- **Area lompat-lompat** di setiap stage: balok "?" yang dipukul dari bawah, tumpukan peti, dan pijakan bergerak.
- **Masuk rumah**: bengkel Darian dan rumah Tabib Mira punya ruangan dalam. Darian jatuh di dalam bengkel pada malam hari.
- Rumah dan bangunan ditanam sedikit ke tanah, diberi bayangan dan rumput supaya menyatu.
- NPC sedikit lebih kecil dari Aren. Nara memakai sprite pemburu dan tidak muncul dobel saat mengulang stage.
- Tampilan awal: desa bergulir dengan tanah, Aren, Nara, dan slime.

Untuk menambah balok "?", pijakan bergerak, atau pintu di stage sendiri (di `LotbStory.cs`):
```csharp
B.Q(90, 9, "potion");              // balok "?" di kolom 90, baris 9 (isi: coin, heart, potion, elixir, atau id senjata)
B.Mover(182, 10, 2, 3, 0, 4);      // pijakan 2 tile, bergeser 3 tile ke kanan, 4 detik bolak-balik
B.Door(81, "workshop");            // pintu ke ruangan "workshop" (didaftarkan di StageDef.rooms)
```

## Struktur script (`Scripts/`)
| File | Isi |
|---|---|
| `LotbStory.cs` | **Semua cerita dan dialog**, layout setiap stage dan ruangan dalam rumah, data musuh, boss, pasukan, senjata, ramuan, dan skill. Kalau mau mengubah teks atau level, cukup edit file ini. |
| `LotbGame.cs` | GameManager: menu, loop 120 Hz, memuat stage dan ruangan, kamera, checkpoint, simpan data, tas, mode bertahan, API skrip (`Say`, `Narrate`, `Wait`, `BossFight`, `Defend`, dan lainnya). |
| `LotbEntities.cs` | Aren, musuh (walker, charger, hopper, flyer, shooter), 5 pola boss, pasukan, NPC, Nara, koin, dan partikel. |
| `LotbWorld.cs` | Grid level, Tilemap per chunk, parallax 4 lapis, fisika tile. |
| `LotbUI.cs` | Dialog box + portrait, narasi, HUD, tombol mode bertahan, menu. |
| `LotbCore.cs` | Pemuat aset dari `Resources/LOTB/manifest.json`, pengaturan, input. |
| `LotbAudio.cs` | Musik dan efek suara chiptune yang dibuat langsung oleh kode. Bisa diganti dengan file audio sendiri. |
| `Editor/LotbEditor.cs` | Pengaturan impor tekstur dan pembuat scene. |

Contoh menulis adegan baru di `LotbStory.cs`:
```csharp
yield return g.Say(L("aren", "Halo!"), L("nara", "Ayo jalan."));
g.Objective("Pergi ke timur →");
yield return g.Until(() => g.player.x > 120);
yield return g.BossFight("guardian", 230);
```

## Optimasi (target 60/120 FPS di resolusi HD)
- **Chunk**: level dipecah per 32 tile. Setiap chunk punya Tilemap sendiri dengan mode render *Chunk* (1 batch per chunk). Chunk hanya dibangun saat kamera mendekat, dan paling banyak 8 chunk disimpan di memori.
- **Culling**: musuh yang jauh dari kamera tidak diproses, dan GameObject di luar layar dimatikan.
- **Logika tetap 120 Hz**, terpisah dari render, jadi gerakan sama persis di layar 60, 120, atau 144 Hz. VSync mengikuti refresh layar. Batas FPS bisa diatur di Option.
- **Streaming latar**: tekstur latar dari stage lain dilepas dari memori saat pindah stage.
- **Tanpa alokasi saat main**: partikel memakai pool dan sprite di-cache.
- Option **Kualitas**: *HD* merender di resolusi penuh, *Performa* merender di setengah resolusi untuk perangkat lemah.
- Option **Warna 2-Bit** memakai shader `Resources/LOTB_TwoBit.shader` (4 warna hijau).

## Perbaikan setelah ronde 3
- Lapisan latar ke-4 (rumah dan sumur yang melayang) dibuang di semua stage, jadi tidak ada lagi celah antara latar dan tanah. Rumah yang bisa dimasuki tetap ada sebagai prop di atas tanah.
- Dash pindah ke **klik kanan** (gamepad LB) supaya tidak bentrok dengan lari (Shift).
- Fitur bergantung dan memanjat tepian dihapus. Wall jump tetap ada.

## Perbaikan ronde 4 (desa lebih hidup + toko)
- **Toko**: Toko Paman Doro (masuk lewat pintu toko di Prolog, atau bicara dengan Paman Doro di depan toko / saat Stage 4) menjual Ramuan Kecil, Elixir, dan senjata. Di awal Stage 1, 2, 3, dan 5 ada **Wren si Peramu** yang berjualan keliling. Isi toko diatur di `Story.ShopStock` (`LotbStory.cs`).
- **Rumah yang bisa dimasuki**: Rumah Keluarga Tio, Rumah Lila (Nenek memberi ramuan sekali), Bengkel Darian, Klinik Mira, Penginapan Kuali Hangat (Bu Sari memulihkan semua hati gratis), dan Toko.
- **Desa lebih ramai**: Prolog diperpanjang (172 tile) dengan penginapan, toko, menara bundar, kincir angin, kebun, pohon apel, jemuran, kandang ayam, dan lain-lain. Stage 4 dan Epilog juga diberi bangunan tambahan.
- **NPC baru** (semua bergaya sama seperti NPC paket lama): pemusik, anak kecil, nelayan, nenek, pemilik penginapan, bangsawan, penyihir, pedagang, dan petani. Semua punya dialog.
- **Penjaga yang berpatroli**: prajurit dan pemanah Tiny RPG berjalan bolak-balik di desa, menggantikan warga villager.
- **Mode bertahan tanpa Orc**: pasukan sekarang Prajurit, Pemanah, dan Ksatria (prajurit emas yang lebih kuat).
- **Balok lompat dan tumpukan peti di desa dihapus**. Tanah desa rata, dan pasukan summon sekarang otomatis melompati rintangan sehingga tidak tersangkut.

## Catatan penting
- **Aset tambahan dari Aset.zip**: Dark Assassin (boss terakhir) tidak boleh didistribusikan ulang, jadi jangan unggah file PNG-nya ke repositori publik. Tiny RPG Soldier: cek lisensi di folder asli masing-masing; kreditnya sudah ada di layar kredit.
- Script ini sudah dicompile dengan compiler C# (Mono) terhadap tiruan API Unity tanpa error, tapi **belum dijalankan langsung di Unity Editor** karena Unity tidak tersedia di mesinku. Kalau muncul error di Console saat impor, kirim teks errornya ke aku dan akan aku perbaiki.
- UI memakai IMGUI (dengan teks dirender di resolusi layar supaya tetap tajam), agar paket ini jalan tanpa setup Canvas. Nanti bisa dipindah ke uGUI atau UI Toolkit kalau kamu mau mendesain UI di editor.
- Tombol sentuh untuk HP ada di demo web, tapi belum ada di versi Unity.
- **Lisensi**: karakter "Male Hero" versi gratis dari Ozzbit Games hanya boleh untuk proyek **non-komersial** dan wajib mencantumkan kredit. Kredit sudah ada di layar kredit dan di menu utama. Untuk dijual, beli versi berbayarnya.

## Ronde 8 (2026-12-18)
- Stage 4: tanpa tembok, monster datang dari kiri & kanan (DefenseCfg.twoSided, pasukan dikirim ke arah musuh terdekat).
- Stage 2: bukan mode bertahan lagi, tapi arena "kalahkan semua monster" (GameManager.Arena).
- Panel komik setelah setiap stage selesai (StageDef.outro, Story.AttachOutros, GameManager.Comic).
- Epilog tanpa tembok penutup.
- Parkour di stage 1, 2, 3, 5 (Builder.Carve / Pillar, pijakan bergerak, lantai duri).
- Boss Sentinel, Veyr, Hollow Heart punya serangan lantai: lantai berbahaya + pijakan muncul (FloorHazard, RisePlat).
- Setelah stage: pilih lanjut atau pulang ke Desa Luma (Story.Hub): tempa senjata Pak Bram (+1..+3), toko Doro, peningkatan Orin (Kristal Hati, Batu Fokus), Mira memulihkan, Tetua di gerbang untuk berangkat.
- 12 senjata, 6 gaya serangan: pedang, belati, berat (kapak/palu), tombak, busur, tongkat. Efek api, es (melambat), petir berantai, gempa, gelombang bulan.
- HUD baru: ikon skill & bahan (ui_sk_*, ui_it_*; tools/round3/gen_icons.py), jeda skill + angka detik, baki "Bahan Pemurnian".

## Ronde 9 (2026-12-18)
- Elixir dihapus (save lama otomatis diubah jadi Ramuan Kecil).
- HUD: skill bar diperkecil (skala 0.76, `Gfx.HudScale`), tas + jumlah ramuan pindah ke bawah skill (bisa diklik), tidak tertutup bar HP boss.
- Stage 2: boss Magma Behemoth memakai golem magma; keroco = 11 jenis iblis (Tiny RPG 02 Demon_A + potongan screenshot).
- Defense: unit 3 = Kavaleri (prajurit berkuda, 70 energi). Energi awal 30, regen 5/detik, jeda global 1.2 detik, cooldown per unit, batas 5 pasukan hidup.
- Last boss: Reaper (fase 1) → panel komik dramatis → NightBorne (fase 2, `BossDef.next`).
- Veyr (stage 5) memakai sprite Dark Assassin; portrait Veyr dari sprite itu.
- Nara = penyihir baru dari Source.zip (idle/lari/cast + portrait).
- Ancient Sentinel HP 40.
- Sistem efek `FX` (pool SpriteRenderer) dengan 61 efek dari PVFX Foundry (CC0) & Super Pixel Effects Gigapack; 6 senjata baru dengan ikon dari Icon Pack & Kyrise.
- Catatan: golem, kavaleri, reaper dan iblis kotak merah dipotong dari screenshot (1 frame) lalu dianimasikan prosedural. Kalau paket Tiny RPG lengkap tersedia, ganti PNG di Resources/LOTB untuk animasi asli.
- Skrip aset: tools/round9 (extract.py, gen_r9.py, to_unity.py).

## Ronde 10 & 11 (2026-12-18)
- ESC = perbesar layar (layar penuh). Jeda pindah ke P; keluar dari toko/tas: P atau Backspace.
- Aren: frame serangan tanpa pedang bawaan (`hero_<anim>_nw`), senjata yang dipakai digambar di tangan (data `hands` + `wpn` di manifest, `Player.RenderWeapon`).
- Skill dirombak dengan efek PVFX (flash pembuka, windblade, kawah + duri tanah, aegis, awan petir); garis petir, lingkaran perisai & bulan sabit lama dihapus. `FX.Add(..., floor: true / center: true)` supaya efek menapak lantai atau pas di tengah.
- Nara = ksatria FREE Knight, jarak dekat (3 gaya tebasan).
- Iblis trident & api jadi pejalan kaki (menapak lantai). Berdiri di pijakan naik = pose berdiri.
- Stage 4 & epilog memakai latar desa pagi seperti tutorial. Setelah tamat: menu PLAY punya "Desa Luma (Tamat ✓)", Tetua menawarkan jelajah ulang stage 1–6.
- NPC: semua NPC desa sekarang berjalan-jalan dan bisa diajak bicara (sprite MEMORIA dari Source2), potret dialog badan penuh, + 6 warga baru (v1–v6).
- Veyr = karakter MEMORIA (MZ_Evil1_5) seukuran Aren. Lembar aslinya hanya punya animasi jalan; pose serang/lompat/kena/mati diracik dari frame itu.
- Boss: nama + bar HP di atas kepala boss (tidak lagi di tengah layar). Stage 2 = MAGMA GOLEM.
- Skill boss berbeda-beda: Guardian = Akar Bumi (duri tanah menjalar), Magma Golem = Letusan Lava, Sentinel = lantai duri batu (parkour), Veyr = Duri Bayangan mengejar Aren, Hollow Heart = kabut & duri gelap (parkour), NightBorne = Hujan Meteor. Sistem `GameManager.Erupt` (tanda di lantai → efek meletus).
- Font BoldPixels (YukiPixels, CC BY-SA 4.0) di Resources/LOTB/BoldPixels.ttf dipakai semua teks IMGUI.
- Skrip aset: tools/round10 (strip.py, gen_r10.py, to_unity10.py) dan tools/round11 (gen_r11.py).

## Ronde 12
- NPC desa: animasi jalan 8 frame buatan sendiri (tools/round12/walk.py); potret NPC dihaluskan dengan xBR (tools/round12/hd.py); Nara setinggi Aren.
- Layar judul: Nara ikut berlari di samping Aren.
- Veyr: animasi bersenjata pedang gelap (idle, jalan, serang + jejak tebasan, tusukan lari, lempar orb, lompat, mendarat) dibuat oleh tools/round12/veyr.py (jalankan setelah gen_r12.py); frame 128 px, ax 64.
- Performa: hanya chunk Tilemap yang terlihat kamera yang aktif (K.CHUNK = 32 tile, maksimal 8 chunk di memori); bangunan, bayangan, rumput, NPC, musuh dan koin di luar layar dinonaktifkan (Level.AddCull + cek x di GameManager), jadi yang dirender hanya yang tampak di layar pemain.
- Potret dialog: ilustrasi anime 2D buatan Figma AI (sumber 960x1280 di portraits_anime_src di folder proyek), dipotong oleh tools/round12/anime_cut.py; di Unity diimpor Bilinear + mipmap (bukan Point) agar halus.
- Hub Desa Luma, layar judul dan kredit memakai peta & latar prolog (village_pagi).
- ESC = buka/tutup Setting (di menu utama, saat main, dan di menu jeda). Layar penuh: Setting > Layar Penuh atau F11. Jeda tetap P.
- Nama warga disesuaikan dengan sprite: Bu Hana, Mas Reno, Kak Wira, Mbak Jeni, Mbak Ayu, Kak Dara.

## Ronde 13
- NPC desa hanya punya pose diam (bernapas) dan jalan; pose aneh dihapus (tools/round13/gen_r13.py, jalankan setelah anime_cut.py).
- Prolog diperlebar 64 tile: distrik baru berisi rumah batu, toko roti, kabin, rumah, pondok, kebun, NPC Bimo, Tio, Sari, dan patroli prajurit.
- Stage 1, 2, 3, 5 diperpanjang (Builder.Stretch menyalin potongan peta; GameManager.Tx memetakan posisi skrip lama ke posisi baru): hutan 283, gunung 310, reruntuhan 290, benteng 290 kolom.
- Nara = AI mandiri: menjelajah sendiri di sekitar Aren, memilih musuh sendiri, mundur saat lawan boss, damage 1. HP 12, bisa dipukul musuh/boss/proyektil/hazard sampai tumbang, bangkit lagi setelah 15 detik bila tidak ada boss.
- Animasi mati Aren menyentuh tanah (frame digeser ke bawah).
- Ekspresi potret per baris dialog: tulis pembicara sebagai "darian:sick" (web: elemen ke-3, mis. ['darian', '...', 'sick']). Potret dicari sebagai portrait_<potret>_<ekspresi>; kalau tidak ada, pakai potret biasa. Ekspresi yang ada: Darian sick, Aren sad/angry/shock, Nara sad/shock, Mira worried, Veyr angry/sad (sumber di portraits_anime_src/expr). Penanda baris dipasang oleh tools/round14/tag_expr.py.
- Warga tidak lagi berhenti di depan pintu rumah, dan tombol E di depan pintu selalu masuk rumah walau ada warga lewat.
- Peringatan UAL0010/UAL0013 (Unity 6.5+: "A type with static fields... AutoStaticsCleanup") tidak berbahaya; itu hanya relevan kalau "Enter Play Mode Options" mematikan Domain Reload. Skrip sekarang punya assembly sendiri (Scripts/LandOfTheBloom.asmdef) + Scripts/csc.rsp yang menyembunyikan dua peringatan itu. Biarkan Domain Reload menyala (default).
