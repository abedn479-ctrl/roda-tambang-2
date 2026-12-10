using System.Collections.Generic;
using UnityEngine;

public class KatrolIkutLine : MonoBehaviour
{
    public enum ModeGerak { SekaliJalan, Ulang, BolakBalik }
    public enum RuangOffset { Dunia, LokalAwal }

    [Header("Garis yang Diikuti")]
    public LineRenderer garis;

    [Header("Katrol")]
    [Tooltip("Bagian visual katrol yang diputar. Kosongkan = objek ini sendiri")]
    public Transform modelKatrol;
    [Tooltip("Jari-jari katrol (satuan Unity). Menentukan seberapa cepat katrol berputar per jarak")]
    public float radius = 0.3f;
    public Vector3 sumbuPutar = Vector3.forward;
    public bool balikArahPutar = false;

    [Header("Objek yang Tidak Ikut Berputar")]
    [Tooltip("Pengait / cart yang TIDAK boleh ikut berputar walau katrol berputar. Isi Pengait saja kalau cart adalah anak Pengait")]
    public Transform[] tidakIkutBerputar;
    [Tooltip("Geser pengait / cart. X = kanan-kiri, Y = atas-bawah, Z = depan-belakang. Bisa diubah saat Play")]
    public Vector3 offsetTidakBerputar = Vector3.zero;
    [Tooltip("Dunia = sumbu X, Y, Z scene. LokalAwal = sumbu mengikuti arah katrol saat Play dimulai")]
    public RuangOffset ruangOffsetTidakBerputar = RuangOffset.Dunia;

    [Header("Pipih untuk Objek Tidak Ikut Berputar")]
    [Tooltip("Pengait / cart bergerak lurus (I) walau katrol tetap mengikuti jalur O")]
    public bool pipihkanTidakIkutBerputar = false;
    [Tooltip("Sumbu yang dipipihkan untuk pengait / cart. 0,1,0 = cart tidak naik-turun, hanya kanan-kiri")]
    public Vector3 sumbuPipihObjek = Vector3.up;
    [Tooltip("0 = pipih penuh (lurus), 1 = ikut gerakan katrol sepenuhnya. Bisa diubah saat Play")]
    [Range(0f, 1f)] public float ketebalanObjek = 0f;

    [Header("Batang Penghubung (katrol ke pengait)")]
    [Tooltip("Batang yang memanjang-memendek supaya katrol dan pengait selalu terhubung. Sumbu panjangnya = Y lokal (seperti Cube/Cylinder bawaan). Jangan jadikan anak model katrol")]
    public Transform batangPenghubung;
    [Tooltip("Titik atas batang. Kosongkan = pusat katrol. Jangan jadikan anak model katrol yang berputar")]
    public Transform ujungAtas;
    [Tooltip("Titik bawah batang, misalnya empty di atas pengait (anak pengait). Kosongkan = pengait pertama")]
    public Transform ujungBawah;

    [Header("Posisi Awal")]
    [Tooltip("Posisi Transform dari editor dipertahankan. Katrol hanya bergerak relatif dari posisi itu")]
    public bool pertahankanPosisiEditor = true;
    [Tooltip("Mulai dari titik garis yang paling dekat dengan katrol. Kalau mati, mulai dari ujung awal garis")]
    public bool mulaiDariTitikTerdekat = true;

    [Header("Pipihkan Jalur (O menjadi I)")]
    [Tooltip("Jalur O dipipihkan sehingga cart bergerak lurus bolak-balik, tapi gerakannya tetap berasal dari putaran O")]
    public bool pipihkanJalur = false;
    [Tooltip("Sumbu yang dipipihkan = arah sisi PENDEK oval. Oval lebar ke kanan-kiri dan tipis atas-bawah = 0,1,0")]
    public Vector3 sumbuPipih = Vector3.up;
    [Tooltip("0 = pipih penuh (garis lurus I), 1 = bentuk O asli. Atur sebelum Play")]
    [Range(0f, 1f)] public float ketebalan = 0f;

    [Header("Offset Posisi (geser jalur katrol)")]
    [Tooltip("X = kanan-kiri, Y = atas-bawah, Z = depan-belakang. Bisa diubah saat Play")]
    public Vector3 offsetPosisi = Vector3.zero;
    [Tooltip("Dunia = sumbu X, Y, Z scene. LokalAwal = sumbu mengikuti arah objek ini saat Play dimulai")]
    public RuangOffset ruangOffset = RuangOffset.Dunia;

    [Header("Gerak (mengikuti gir yang diklik)")]
    [Tooltip("Untuk garis O (loop) pakai Ulang")]
    public ModeGerak mode = ModeGerak.Ulang;
    [Tooltip("Sampai 10 gir. Gir mana pun yang diputar akan menggerakkan katrol. Kosongkan semua = dicari otomatis")]
    public GearSpinner[] gearSpinners = new GearSpinner[10];
    [Tooltip("Jarak di garis (satuan Unity) per 1 derajat putaran gir. Besarkan kalau katrol terlalu lambat")]
    public float jarakPerDerajat = 0.01f;
    [Tooltip("Pengali tambahan untuk kecepatan katrol")]
    public float pengali = 1f;

    [Header("Orientasi")]
    [Tooltip("Katrol ikut berbelok mengikuti garis, hanya di sekitar Sumbu Orientasi. Matikan kalau jalur dipipihkan")]
    public bool hadapiArahGaris = false;
    [Tooltip("Katrol hanya berputar mengelilingi sumbu ini")]
    public Vector3 sumbuOrientasi = Vector3.up;
    [Tooltip("Kehalusan belokan. Makin besar makin cepat mengikuti garis")]
    public float kehalusanBelok = 12f;
    [Tooltip("Batasi belokan maksimum dari arah awal (derajat). 180 = tanpa batas")]
    [Range(0f, 180f)] public float batasBelok = 180f;

    readonly List<Vector3> titik = new List<Vector3>();        // titik garis asli (O)
    readonly List<Vector3> titikPipih = new List<Vector3>();   // titik setelah dipipihkan
    readonly List<float> panjangKumulatif = new List<float>(); // panjang kumulatif garis asli
    float jarakTempuh = 0f;
    int arah = 1;
    float[] gearSebelumnya;

    // data pemipihan
    Vector3 axPipih = Vector3.up;
    float minPipih, maxPipih;

    bool sudahAcuan = false;
    Vector3 posisiAwalKatrol;
    Quaternion rotasiAwalKatrol;
    Vector3 posisiAwalModel;
    Vector3 offsetModelLokal;
    Vector3 titikAwalDiGaris;
    Vector3 arahAcuan;
    float sudutOrientasi = 0f;

    // data objek yang tidak ikut berputar (pengait / cart)
    Vector3[] offsetObjek;
    Quaternion[] rotasiObjek;

    // data batang penghubung
    float panjangAwalBatang;
    Vector3 skalaAwalBatang;
    Quaternion rotasiAwalBatang;
    Vector3 arahAwalBatang;

    void Start()
    {
        if (modelKatrol == null) modelKatrol = transform;
        // kalau semua slot kosong, cari semua GearSpinner di scene
        bool adaGir = false;
        if (gearSpinners != null)
            foreach (var g in gearSpinners) if (g != null) { adaGir = true; break; }
        if (!adaGir) gearSpinners = FindObjectsByType<GearSpinner>(FindObjectsSortMode.None);

        // simpan kondisi dari editor sebelum apa pun bergerak
        posisiAwalKatrol = transform.position;
        rotasiAwalKatrol = transform.rotation;
        posisiAwalModel = modelKatrol.position;
        offsetModelLokal = Quaternion.Inverse(transform.rotation) * (modelKatrol.position - transform.position);

        // simpan posisi & rotasi pengait / cart relatif terhadap katrol (tanpa putaran)
        int n = tidakIkutBerputar != null ? tidakIkutBerputar.Length : 0;
        offsetObjek = new Vector3[n];
        rotasiObjek = new Quaternion[n];
        for (int i = 0; i < n; i++)
        {
            if (tidakIkutBerputar[i] == null) continue;
            offsetObjek[i] = Quaternion.Inverse(rotasiAwalKatrol) * (tidakIkutBerputar[i].position - modelKatrol.position);
            rotasiObjek[i] = Quaternion.Inverse(rotasiAwalKatrol) * tidakIkutBerputar[i].rotation;
        }

        // simpan kondisi awal batang penghubung
        if (batangPenghubung != null)
        {
            if (ujungBawah == null && n > 0) ujungBawah = tidakIkutBerputar[0];
            if (ujungBawah != null)
            {
                Vector3 d = TitikAtas() - ujungBawah.position;
                panjangAwalBatang = Mathf.Max(0.0001f, d.magnitude);
                arahAwalBatang = d.sqrMagnitude > 0.000001f ? d.normalized : Vector3.up;
                skalaAwalBatang = batangPenghubung.localScale;
                rotasiAwalBatang = batangPenghubung.rotation;
            }
        }

        if (gearSpinners == null || gearSpinners.Length == 0)
        {
            Debug.LogError("KatrolIkutLine: GearSpinner tidak ditemukan. Isi kolom Gear Spinners.");
            enabled = false;
            return;
        }
        gearSebelumnya = new float[gearSpinners.Length];
        for (int i = 0; i < gearSpinners.Length; i++)
            if (gearSpinners[i] != null) gearSebelumnya[i] = gearSpinners[i].TotalSudut;
    }

    // offset dalam ruang dunia (bisa berubah saat Play)
    Vector3 OffsetDunia()
    {
        return ruangOffset == RuangOffset.LokalAwal ? rotasiAwalKatrol * offsetPosisi : offsetPosisi;
    }

    // ---------- Pemipihan: O -> I ----------
    Vector3 Pipih(Vector3 p)
    {
        if (!pipihkanJalur) return p;
        float d = Vector3.Dot(p, axPipih);
        float tengah = (minPipih + maxPipih) * 0.5f;
        return p - axPipih * ((d - tengah) * (1f - ketebalan));
    }

    Vector3 ArahPipih(Vector3 dir)
    {
        if (!pipihkanJalur) return dir;
        return dir - axPipih * (Vector3.Dot(dir, axPipih) * (1f - ketebalan));
    }

    void Update()
    {
        if (garis == null || gearSpinners == null || gearSebelumnya == null) return;

        // jumlah putaran semua gir sejak frame lalu (0 sebelum klik pertama)
        float s = 0f;
        for (int i = 0; i < gearSpinners.Length && i < gearSebelumnya.Length; i++)
        {
            if (gearSpinners[i] == null) continue;
            float delta = gearSpinners[i].TotalSudut - gearSebelumnya[i];
            gearSebelumnya[i] = gearSpinners[i].TotalSudut;
            if (delta > 0f) s += delta;
        }

        // jarak gerak frame ini mengikuti putaran gir
        float gerak = s * jarakPerDerajat * pengali;
        if (gerak <= 0f) return;

        BacaGaris();
        if (titik.Count < 2) return;

        float total = panjangKumulatif[panjangKumulatif.Count - 1];
        if (total <= 0.0001f) return;

        Vector3 sumbu = sumbuOrientasi.sqrMagnitude > 0.0001f ? sumbuOrientasi.normalized : Vector3.up;

        // acuan awal (sekali saja)
        if (!sudahAcuan)
        {
            sudahAcuan = true;
            if (mulaiDariTitikTerdekat)
                jarakTempuh = Proyeksi(posisiAwalKatrol);
            else jarakTempuh = 0f;

            Vector3 arahAwal;
            titikAwalDiGaris = Pipih(Sampel(jarakTempuh, out arahAwal));
            arahAwal = ArahPipih(arahAwal);

            Vector3 proj = Vector3.ProjectOnPlane(arahAwal * arah, sumbu);
            arahAcuan = proj.sqrMagnitude > 0.000001f ? proj.normalized : Vector3.ProjectOnPlane(Vector3.right, sumbu).normalized;
        }

        float sebelum = jarakTempuh;
        jarakTempuh += gerak * arah;

        switch (mode)
        {
            case ModeGerak.SekaliJalan:
                jarakTempuh = Mathf.Clamp(jarakTempuh, 0f, total);
                break;
            case ModeGerak.Ulang:
                jarakTempuh = Mathf.Repeat(jarakTempuh, total);
                break;
            case ModeGerak.BolakBalik:
                if (jarakTempuh > total) { jarakTempuh = 2f * total - jarakTempuh; arah = -1; }
                else if (jarakTempuh < 0f) { jarakTempuh = -jarakTempuh; arah = 1; }
                break;
        }

        Vector3 arahGaris;
        Vector3 titikAsli = Sampel(jarakTempuh, out arahGaris);
        Vector3 titikSekarang = Pipih(titikAsli);
        arahGaris = ArahPipih(arahGaris);
        Vector3 perpindahan = titikSekarang - titikAwalDiGaris;

        // rotasi: hanya belok di sekitar sumbu orientasi, tanpa mendongak
        Quaternion rotasi = rotasiAwalKatrol;
        if (hadapiArahGaris)
        {
            Vector3 proj = Vector3.ProjectOnPlane(arahGaris * arah, sumbu);
            if (proj.sqrMagnitude > 0.000001f)
            {
                float target = Vector3.SignedAngle(arahAcuan, proj.normalized, sumbu);
                target = Mathf.Clamp(target, -batasBelok, batasBelok);
                sudutOrientasi = Mathf.LerpAngle(sudutOrientasi, target,
                                                 1f - Mathf.Exp(-kehalusanBelok * Time.deltaTime));
            }
            rotasi = Quaternion.AngleAxis(sudutOrientasi, sumbu) * rotasiAwalKatrol;
        }

        // posisi model di jalurnya + offset, lalu Transform disesuaikan supaya model tidak berayun
        Vector3 posisiModelTarget = pertahankanPosisiEditor ? posisiAwalModel + perpindahan : titikSekarang;
        posisiModelTarget += OffsetDunia();

        transform.rotation = rotasi;
        transform.position = posisiModelTarget - rotasi * offsetModelLokal;

        // putar sesuai jarak: sudut = jarak / radius (radian)
        float selisih = jarakTempuh - sebelum;
        if (mode == ModeGerak.Ulang && Mathf.Abs(selisih) > total * 0.5f) selisih = gerak * arah;
        float derajat = selisih / Mathf.Max(0.0001f, radius) * Mathf.Rad2Deg;
        if (balikArahPutar) derajat = -derajat;

        // hanya model visual yang berputar, jadi tali tidak ikut berputar
        modelKatrol.Rotate(sumbuPutar, derajat, Space.Self);

        // pengait / cart: ikut bergerak, tidak ikut berputar, dan bisa dipipihkan sendiri
        if (offsetObjek != null)
        {
            // bagian gerakan katrol di sepanjang sumbu pipih objek yang dihilangkan
            Vector3 koreksiPipih = Vector3.zero;
            if (pipihkanTidakIkutBerputar)
            {
                Vector3 axObj = sumbuPipihObjek.sqrMagnitude > 0.0001f ? sumbuPipihObjek.normalized : Vector3.up;
                float geserSumbu = Vector3.Dot(perpindahan, axObj);
                koreksiPipih = axObj * (geserSumbu * (1f - ketebalanObjek));
            }

            // offset tambahan khusus pengait / cart
            Vector3 offsetObj = ruangOffsetTidakBerputar == RuangOffset.LokalAwal
                ? rotasiAwalKatrol * offsetTidakBerputar
                : offsetTidakBerputar;

            for (int i = 0; i < offsetObjek.Length; i++)
            {
                if (tidakIkutBerputar[i] == null) continue;
                tidakIkutBerputar[i].SetPositionAndRotation(
                    modelKatrol.position + rotasiAwalKatrol * offsetObjek[i] - koreksiPipih + offsetObj,
                    rotasiAwalKatrol * rotasiObjek[i]);
            }
        }

        // batang penghubung selalu menyambung katrol dan pengait
        UpdateBatang();
    }

    Vector3 TitikAtas()
    {
        return ujungAtas != null ? ujungAtas.position : modelKatrol.position;
    }

    void UpdateBatang()
    {
        if (batangPenghubung == null || ujungBawah == null) return;

        Vector3 atas = TitikAtas();
        Vector3 bawah = ujungBawah.position;
        Vector3 d = atas - bawah;
        float panjang = d.magnitude;
        if (panjang < 0.0001f) return;

        // arahkan batang dari pengait ke katrol, lalu panjangkan sesuai jarak
        batangPenghubung.rotation = Quaternion.FromToRotation(arahAwalBatang, d / panjang) * rotasiAwalBatang;
        batangPenghubung.position = (atas + bawah) * 0.5f;
        Vector3 skala = skalaAwalBatang;
        skala.y *= panjang / panjangAwalBatang;
        batangPenghubung.localScale = skala;
    }

    void BacaGaris()
    {
        titik.Clear();
        titikPipih.Clear();
        panjangKumulatif.Clear();

        int n = garis.positionCount;
        float acc = 0f;
        for (int i = 0; i < n; i++)
        {
            Vector3 p = garis.GetPosition(i);
            if (!garis.useWorldSpace) p = garis.transform.TransformPoint(p);
            if (i > 0) acc += Vector3.Distance(titik[i - 1], p);
            titik.Add(p);
            panjangKumulatif.Add(acc);
        }

        // garis loop: sambungan titik terakhir ke titik pertama ikut dihitung
        if (garis.loop && n >= 2)
        {
            acc += Vector3.Distance(titik[n - 1], titik[0]);
            titik.Add(titik[0]);
            panjangKumulatif.Add(acc);
        }

        // data pemipihan: rentang O sepanjang sumbu pipih
        axPipih = sumbuPipih.sqrMagnitude > 0.0001f ? sumbuPipih.normalized : Vector3.up;
        minPipih = float.MaxValue;
        maxPipih = float.MinValue;
        foreach (var p in titik)
        {
            float d = Vector3.Dot(p, axPipih);
            if (d < minPipih) minPipih = d;
            if (d > maxPipih) maxPipih = d;
        }

        foreach (var p in titik) titikPipih.Add(Pipih(p));
    }

    // titik di jalur (setelah dipipihkan) yang paling dekat dengan posisi tertentu,
    // dikembalikan sebagai jarak sepanjang garis asli
    float Proyeksi(Vector3 posisi)
    {
        float terbaik = float.MaxValue;
        float jarakTerbaik = 0f;

        for (int i = 1; i < titikPipih.Count; i++)
        {
            Vector3 ab = titikPipih[i] - titikPipih[i - 1];
            float panjang2 = ab.sqrMagnitude;
            float t = panjang2 > 0.000001f ? Mathf.Clamp01(Vector3.Dot(posisi - titikPipih[i - 1], ab) / panjang2) : 0f;
            Vector3 p = titikPipih[i - 1] + ab * t;
            float d = (posisi - p).sqrMagnitude;
            if (d < terbaik)
            {
                terbaik = d;
                float panjangAsli = panjangKumulatif[i] - panjangKumulatif[i - 1];
                jarakTerbaik = panjangKumulatif[i - 1] + panjangAsli * t;
            }
        }
        return jarakTerbaik;
    }

    // titik di garis ASLI pada jarak tertentu (pemipihan diterapkan sesudahnya)
    Vector3 Sampel(float jarak, out Vector3 arahGaris)
    {
        for (int i = 1; i < titik.Count; i++)
        {
            if (jarak <= panjangKumulatif[i] || i == titik.Count - 1)
            {
                float seg = panjangKumulatif[i] - panjangKumulatif[i - 1];
                float t = seg > 0.00001f ? (jarak - panjangKumulatif[i - 1]) / seg : 0f;
                arahGaris = (titik[i] - titik[i - 1]).normalized * arah;
                return Vector3.Lerp(titik[i - 1], titik[i], Mathf.Clamp01(t));
            }
        }
        arahGaris = Vector3.forward;
        return titik[0];
    }
}