# pasang ekspresi potret per baris dialog (web levels.js: elemen ke-3; Unity LotbStory.cs: "who:expr")
import re, sys
T = [  # (speaker, potongan teks unik, ekspresi)
 ('aren','Suara apa itu...? Ayah?','shock'),
 ('aren','AYAH! Ayah, bangun!','shock'),
 ('aren','Tanda hitam apa ini','sad'),
 ('aren','TOLONG! SIAPA PUN','sad'),
 ('mira','Ini... Dark Bloom.','worried'),
 ('aren','Bisa disembuhkan, kan','sad'),
 ('mira','Tidak ada obat biasa','worried'),
 ('mira','Dibutuhkan tiga bahan langka','worried'),
 ('mira','Ember Crystal dari Ashen Mountain...','worried'),
 ('aren','Aku yang akan mencarinya.','angry'),
 ('mira','perjalanan itu sangat berbahaya','worried'),
 ('aren','Aku tidak peduli. Ayah sudah menjagaku','angry'),
 ('darian',"A...ren...",'sick'),
 ('darian','Bawa ini... kompas tua Ayah.','sick'),
 ('darian','Ayah pernah tersesat berkali-kali','sick'),
 ('darian','...jangan pernah melupakan jalan untuk pulang.','sick'),
 ('aren','Aku janji, Ayah.','sad'),
 ('nara','Berhenti di situ!','shock'),
 ('nara','Kakakku hilang','sad'),
 ('nara','Tanahnya bergetar!','shock'),
 ('aren','sama dengan lambang di kompas','shock'),
 ('aren','Ada yang bergerak di balik batu','shock'),
 ('nara','Kita terkepung, Aren!','shock'),
 ('aren','Kalau begitu kita kalahkan semuanya','angry'),
 ('aren','Veyr...? Siapa dia?','shock'),
 ('nara','Awas! Sesuatu keluar dari lava!','shock'),
 ('aren','kompas Ayah bergetar!','shock'),
 ('aren','ada nama Ayah di sampulnya','shock'),
 ('aren','Jadi penyakit Ayah...','sad'),
 ('nara','Patung itu... bergerak!','shock'),
 ('darian','...Aren?','sick'),
 ('mira','Ramuan ini hanya memperlambat','worried'),
 ('darian','sudah saatnya kau tahu yang sebenarnya','sick'),
 ('darian','Ia pasti sedang berusaha merebut','sick'),
 ('aren','Kalau begitu aku akan menghentikannya.','angry'),
 ('darian','Ayah tidak ingin kau bernasib sama','sick'),
 ('darian',"['darian', '...']",'sick'),
 ('darian','Kau sudah bukan anak kecil','sick'),
 ('darian','Ambillah. Lambang ekspedisi','sick'),
 ('darian','Dengan ini, kau bisa membuka','sick'),
 ('nara','Pasukan monster datang dari timur','shock'),
 ('aren','Semua warga, pertahankan desa!','angry'),
 ('darian','Pergilah, Aren. Hentikan Veyr.','sick'),
 ('veyr','Matamu sama keras kepalanya','angry'),
 ('aren','Veyr! Hentikan semua ini!','angry'),
 ('veyr','Heart of Bloom adalah satu-satunya','angry'),
 ('veyr','Ayahmu melakukan kesalahan besar','angry'),
 ('veyr','Aku tawarkan satu hal','angry'),
 ('aren','Tidak. Aku tidak akan menyelamatkan','angry'),
 ('veyr','rasakan kekuatan Heart of Bloom','angry'),
 ('nara','seluruh benteng bergetar','shock'),
 ('aren','Heart of Bloom jadi tidak stabil','shock'),
 ('aren','Aku harus memurnikannya!','angry'),
 ('nara','membentuk sosok berjubah hitam','shock'),
 ('aren','Nara, panggil semua bantuan!','angry'),
 ('veyr','...Aku salah.','sad'),
 ('veyr','Biar aku bantu menghentikan','sad'),
]
def esc_js(t): return t.replace("'", "\\'")
def tag_web(s):
    n = 0
    for who, frag, ex in T:
        if frag.startswith('['):   # baris persis "['darian', '...']"
            pat = re.compile(r"\['darian', '\.\.\.'\](?!,\s*')")
            s, k = pat.subn(f"['darian', '...', '{ex}']", s); n += k; continue
        pat = re.compile(r"\['" + who + r"', '((?:[^'\\]|\\.)*" + re.escape(esc_js(frag)) + r"(?:[^'\\]|\\.)*)'\]")
        s, k = pat.subn(lambda m: f"['{who}', '{m.group(1)}', '{ex}']", s); n += k
    return s, n
def tag_cs(s):
    n = 0
    for who, frag, ex in T:
        if frag.startswith('['):
            s, k = re.subn(r'L\("darian", "\.\.\."\)', f'L("darian:{ex}", "...")', s); n += k; continue
        pat = re.compile(r'L\("' + who + r'", "((?:[^"\\]|\\.)*' + re.escape(frag) + r'(?:[^"\\]|\\.)*)"\)')
        s, k = pat.subn(lambda m: f'L("{who}:{ex}", "{m.group(1)}")', s); n += k
    return s, n
w = sys.argv[1]; c = sys.argv[2]
s, n = tag_web(open(w).read()); open(w, 'w').write(s); print('web', n)
s, n = tag_cs(open(c).read()); open(c, 'w').write(s); print('cs', n)
