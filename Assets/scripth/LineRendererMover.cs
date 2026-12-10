using System.Collections.Generic;
using UnityEngine;

public class KatrolIkutLine : MonoBehaviour
{
    public enum ModeGerak { SekaliJalan, Ulang, BolakBalik }

    [Header("Garis yang Diikuti")]
    public LineRenderer garis;

    [Header("Katrol")]
    [Tooltip("Bagian visual katrol yang diputar. Kosongkan = objek ini sendiri")]
    public Transform modelKatrol;
    [Tooltip("Jari-jari katrol (satuan Unity). Menentukan seberapa cepat katrol berputar per jarak")]
    public float radius = 0.3f;
    public Vector3 sumbuPutar = Vector3.forward;
    public bool balikArahPutar = false;

    [Header("Posisi Awal")]
    [Tooltip("Posisi Transform dari editor dipertahankan. Katrol hanya bergerak relatif dari posisi itu")]
    public bool pertahankanPosisiEditor = true;
    [Tooltip("Mulai dari titik garis yang paling dekat dengan katrol. Kalau mati, mulai dari ujung awal garis")]
    public bool mulaiDariTitikTerdekat = true;

    [Header("Gerak (mengikuti gir yang diklik)")]
    public ModeGerak mode = ModeGerak.BolakBalik;
    [Tooltip("Kosongkan untuk dicari otomatis (GearSpinner di GameManager)")]
    public GearSpinner gearSpinner;
    [Tooltip("Jarak di garis (satuan Unity) per 1 derajat putaran gir. Besarkan kalau katrol terlalu lambat")]
    public float jarakPerDerajat = 0.01f;
    [Tooltip("Pengali tambahan untuk kecepatan katrol")]
    public float pengali = 1f;

    [Header("Orientasi")]
    [Tooltip("Katrol ikut berbelok mengikuti garis, hanya di sekitar Sumbu Orientasi (tidak mendongak ke atas/bawah)")]
    public bool hadapiArahGaris = false;
    [Tooltip("Katrol hanya berputar mengelilingi sumbu ini. Garis mendatar (tampak atas) = 0,1,0. Garis di bidang tampak samping = 0,0,1")]
    public Vector3 sumbuOrientasi = Vector3.up;
    [Tooltip("Kehalusan belokan. Makin besar makin cepat mengikuti garis, makin kecil makin halus")]
    public float kehalusanBelok = 12f;
    [Tooltip("Batasi belokan maksimum dari arah awal (derajat). 180 = tanpa batas")]
    [Range(0f, 180f)] public float batasBelok = 180f;

    readonly List<Vector3> titik = new List<Vector3>();
    readonly List<float> panjangKumulatif = new List<float>();
    float jarakTempuh = 0f;
    int arah = 1;
    float gearSebelumnya;

    bool sudahAcuan = false;
    Vector3 posisiAwalKatrol;       // posisi Transform dari editor
    Quaternion rotasiAwalKatrol;    // rotasi Transform dari editor
    Vector3 posisiAwalModel;        // posisi dunia model dari editor
    Vector3 offsetModelLokal;       // posisi model relatif terhadap Transform ini
    Vector3 titikAwalDiGaris;
    Vector3 arahAcuan;              // arah garis awal (diproyeksikan ke bidang orientasi)
    float sudutOrientasi = 0f;      // belokan sekarang (derajat), dihaluskan

    void Start()
    {
        if (modelKatrol == null) modelKatrol = transform;
        if (gearSpinner == null) gearSpinner = FindFirstObjectByType<GearSpinner>();

        // simpan kondisi dari editor sebelum apa pun bergerak
        posisiAwalKatrol = transform.position;
        rotasiAwalKatrol = transform.rotation;
        posisiAwalModel = modelKatrol.position;
        offsetModelLokal = Quaternion.Inverse(transform.rotation) * (modelKatrol.position - transform.position);

        if (gearSpinner == null)
        {
            Debug.LogError("KatrolIkutLine: GearSpinner tidak ditemukan. Isi kolom Gear Spinner.");
            enabled = false;
            return;
        }
        gearSebelumnya = gearSpinner.TotalSudut;
    }

    void Update()
    {
        if (garis == null || gearSpinner == null) return;

        // seberapa jauh gir berputar sejak frame lalu (0 sebelum klik pertama)
        float s = gearSpinner.TotalSudut - gearSebelumnya;
        gearSebelumnya = gearSpinner.TotalSudut;
        if (s <= 0f) return;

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
            {
                Vector3 terdekat;
                jarakTempuh = Proyeksi(posisiAwalKatrol, out terdekat);
            }
            else jarakTempuh = 0f;

            Vector3 arahAwal;
            titikAwalDiGaris = Sampel(jarakTempuh, out arahAwal);

            Vector3 proj = Vector3.ProjectOnPlane(arahAwal * arah, sumbu);
            arahAcuan = proj.sqrMagnitude > 0.000001f ? proj.normalized : Vector3.ProjectOnPlane(Vector3.right, sumbu).normalized;
        }

        float gerak = s * jarakPerDerajat * pengali;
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
        Vector3 titikSekarang = Sampel(jarakTempuh, out arahGaris);
        Vector3 perpindahan = titikSekarang - titikAwalDiGaris;

        // rotasi: hanya belok di sekitar sumbu orientasi, tanpa mendongak
        Quaternion rotasi = rotasiAwalKatrol;
        if (hadapiArahGaris)
        {
            // arah garis sendiri (bukan arah gerak), jadi tidak berbalik 180 derajat di Bolak-Balik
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

        // posisi model dikunci di jalurnya, lalu Transform disesuaikan supaya model tidak berayun
        Vector3 posisiModelTarget = pertahankanPosisiEditor ? posisiAwalModel + perpindahan : titikSekarang;
        transform.rotation = rotasi;
        transform.position = posisiModelTarget - rotasi * offsetModelLokal;

        // putar sesuai jarak: sudut = jarak / radius (radian)
        float selisih = jarakTempuh - sebelum;
        if (mode == ModeGerak.Ulang && Mathf.Abs(selisih) > total * 0.5f) selisih = gerak * arah;
        float derajat = selisih / Mathf.Max(0.0001f, radius) * Mathf.Rad2Deg;
        if (balikArahPutar) derajat = -derajat;

        // hanya model visual yang berputar, jadi tali tidak ikut berputar
        modelKatrol.Rotate(sumbuPutar, derajat, Space.Self);
    }

    void BacaGaris()
    {
        titik.Clear();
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
    }

    // titik di garis yang paling dekat dengan posisi tertentu
    float Proyeksi(Vector3 posisi, out Vector3 titikTerdekat)
    {
        float terbaik = float.MaxValue;
        float jarakTerbaik = 0f;
        titikTerdekat = titik[0];

        for (int i = 1; i < titik.Count; i++)
        {
            Vector3 ab = titik[i] - titik[i - 1];
            float panjang2 = ab.sqrMagnitude;
            float t = panjang2 > 0.000001f ? Mathf.Clamp01(Vector3.Dot(posisi - titik[i - 1], ab) / panjang2) : 0f;
            Vector3 p = titik[i - 1] + ab * t;
            float d = (posisi - p).sqrMagnitude;
            if (d < terbaik)
            {
                terbaik = d;
                titikTerdekat = p;
                jarakTerbaik = panjangKumulatif[i - 1] + ab.magnitude * t;
            }
        }
        return jarakTerbaik;
    }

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