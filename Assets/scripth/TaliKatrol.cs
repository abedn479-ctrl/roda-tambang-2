using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

[ExecuteAlways]
[RequireComponent(typeof(LineRenderer))]
public class TaliKatrol : MonoBehaviour
{
    public enum ModeTali { KurvaArah, Melengkung, Lurus, Sabuk }
    public enum BentukSabuk { Biasa, Silang8 }

    public enum ArahTitik
    {
        Otomatis,   // menghadap titik lawannya
        Atas,       // vertikal ke atas
        Bawah,      // vertikal ke bawah
        Kanan,      // horizontal ke kanan
        Kiri,       // horizontal ke kiri
        Depan,      // ke arah +Z
        Belakang,   // ke arah -Z
        Kustom      // isi sendiri di kolom Arah Kustom
    }

    [Header("Dua Titik (pusat katrol)")]
    [Tooltip("Objek di pusat katrol pertama")]
    public Transform titikA;
    [Tooltip("Objek di pusat katrol kedua")]
    public Transform titikB;
    [Tooltip("Geser titik tali relatif terhadap titik A / B (arah lokal titik)")]
    public Vector3 offsetA;
    public Vector3 offsetB;

    [Header("Bentuk Tali")]
    public ModeTali mode = ModeTali.KurvaArah;

    [Header("Sumbu Bidang Titik A (arah putar & bidang katrol A)")]
    [Tooltip("Tegak lurus bidang katrol A. Tampilan samping biasanya Z (0,0,1)")]
    [FormerlySerializedAs("sumbuBidang")]
    public Vector3 sumbuBidangA = Vector3.forward;
    [Tooltip("Centang kalau sumbu A ikut berputar bersama objek Titik A")]
    public bool sumbuALokal = false;

    [Header("Sumbu Bidang Titik B (arah putar & bidang katrol B)")]
    [Tooltip("Tegak lurus bidang katrol B. Boleh berbeda dari sumbu A")]
    public Vector3 sumbuBidangB = Vector3.forward;
    [Tooltip("Centang kalau sumbu B ikut berputar bersama objek Titik B")]
    public bool sumbuBLokal = false;

    [Header("Mode Kurva Arah - Titik A")]
    [Tooltip("Arah tali KELUAR dari titik A")]
    public ArahTitik arahA = ArahTitik.Bawah;
    [Tooltip("Putar arah A (derajat) mengelilingi Sumbu Bidang A")]
    [Range(-180f, 180f)] public float putarA = 0f;
    [Tooltip("Hanya dipakai kalau Arah A = Kustom")]
    public Vector3 arahKustomA = Vector3.down;
    [Tooltip("Centang kalau arah mengikuti rotasi objek Titik A, bukan arah dunia")]
    public bool arahALokal = false;
    [Tooltip("Seberapa kuat tali 'tertarik' searah arah A (pecahan dari jarak A ke B)")]
    [Range(0f, 2f)] public float kekuatanA = 0.5f;

    [Header("Mode Kurva Arah - Titik B")]
    [Tooltip("Arah tali KELUAR dari titik B")]
    public ArahTitik arahB = ArahTitik.Kiri;
    [Tooltip("Putar arah B (derajat) mengelilingi Sumbu Bidang B")]
    [Range(-180f, 180f)] public float putarB = 0f;
    public Vector3 arahKustomB = Vector3.left;
    public bool arahBLokal = false;
    [Range(0f, 2f)] public float kekuatanB = 0.5f;

    [Header("Mode Kurva Arah / Melengkung")]
    [Min(2)] public int jumlahTitik = 32;

    [Header("Mode Melengkung (kendur)")]
    [Tooltip("Seberapa dalam tali kendur di tengah (satuan Unity). 0 = lurus")]
    public float kendur = 0.5f;
    public Vector3 arahGravitasi = Vector3.down;

    [Header("Mode Sabuk")]
    [Tooltip("Biasa = melingkari kedua katrol. Silang8 = sabuk menyilang di tengah seperti angka 8")]
    public BentukSabuk bentukSabuk = BentukSabuk.Biasa;
    [Tooltip("Jari-jari kedua katrol (satuan Unity). Untuk Silang8, jarak A-B harus lebih besar dari radius A + radius B")]
    public float radiusA = 0.5f;
    public float radiusB = 0.5f;
    [Min(2)] public int segmenBusur = 16;

    [Header("Tampilan")]
    public float lebarTali = 0.05f;
    public Color warna = new Color(0.55f, 0.40f, 0.25f, 1f);
    [Tooltip("Opsional. Kosongkan untuk memakai warna polos")]
    public Material bahan;
    [Tooltip("Menggeser tekstur tali supaya terlihat bergerak saat Play (0 = diam). Butuh bahan bertekstur")]
    public float geserTekstur = 0f;

    LineRenderer lr;
    readonly List<Vector3> pts = new List<Vector3>();
    static Material bahanBawaan;

    // ---------- Setup ----------
    void Reset()
    {
        Siapkan();
    }

    void OnEnable()
    {
        Siapkan();
        Perbarui();
    }

    // dipanggil saat nilai di Inspector diubah (juga di Edit Mode)
    void OnValidate()
    {
        Siapkan();
        Perbarui();
    }

    void Siapkan()
    {
        if (lr == null) lr = GetComponent<LineRenderer>();
        if (lr == null) return;

        lr.useWorldSpace = true;
        lr.numCornerVertices = 4;
        lr.numCapVertices = 4;
        lr.textureMode = LineTextureMode.Tile;

        // pakai sharedMaterial supaya tidak membuat salinan material baru di Edit Mode
        if (bahan != null)
        {
            lr.sharedMaterial = bahan;
        }
        else
        {
            if (bahanBawaan == null)
            {
                bahanBawaan = new Material(Shader.Find("Sprites/Default"));
                bahanBawaan.hideFlags = HideFlags.HideAndDontSave;
            }
            lr.sharedMaterial = bahanBawaan;
        }
    }

    // ---------- Update (jalan di Edit Mode & Play Mode) ----------
    void LateUpdate()
    {
        Perbarui();

        // geser tekstur hanya saat Play (menghindari membuat salinan material di Edit Mode)
        if (Application.isPlaying && geserTekstur != 0f && lr != null)
        {
            Vector2 off = lr.material.mainTextureOffset;
            off.x += geserTekstur * Time.deltaTime;
            lr.material.mainTextureOffset = off;
        }
    }

    [ContextMenu("Perbarui Tali")]
    void Perbarui()
    {
        if (lr == null) lr = GetComponent<LineRenderer>();
        if (lr == null) return;

        if (titikA == null || titikB == null)
        {
            lr.positionCount = 0;
            return;
        }

        lr.startWidth = lr.endWidth = lebarTali;
        lr.startColor = lr.endColor = warna;

        Vector3 a = titikA.TransformPoint(offsetA);
        Vector3 b = titikB.TransformPoint(offsetB);

        switch (mode)
        {
            case ModeTali.KurvaArah: GambarKurvaArah(a, b); break;
            case ModeTali.Lurus: GambarLurus(a, b); break;
            case ModeTali.Melengkung: GambarMelengkung(a, b); break;
            case ModeTali.Sabuk: GambarSabuk(a, b); break;
        }
    }

    // ---------- Sumbu bidang ----------
    Vector3 AmbilSumbu(Vector3 s, Transform t, bool lokal)
    {
        if (s.sqrMagnitude < 0.000001f) s = Vector3.forward;
        if (lokal && t != null) s = t.TransformDirection(s);
        return s.normalized;
    }

    // basis (u, v) di bidang yang tegak lurus n; u searah proyeksi 'arah' ke bidang itu
    static void BuatBasis(Vector3 n, Vector3 arah, out Vector3 u, out Vector3 v)
    {
        u = arah - n * Vector3.Dot(arah, n);
        if (u.sqrMagnitude < 0.000001f)
        {
            u = Vector3.Cross(n, Vector3.up);
            if (u.sqrMagnitude < 0.000001f) u = Vector3.Cross(n, Vector3.right);
        }
        u.Normalize();
        v = Vector3.Cross(n, u);
    }

    // ---------- Arah keluar tali di tiap titik ----------
    Vector3 HitungArah(ArahTitik pilihan, Transform titik, bool lokal, Vector3 kustom, float putar,
                       Vector3 sumbu, Vector3 menujuLawan)
    {
        Vector3 d;
        switch (pilihan)
        {
            case ArahTitik.Atas: d = Vector3.up; break;
            case ArahTitik.Bawah: d = Vector3.down; break;
            case ArahTitik.Kanan: d = Vector3.right; break;
            case ArahTitik.Kiri: d = Vector3.left; break;
            case ArahTitik.Depan: d = Vector3.forward; break;
            case ArahTitik.Belakang: d = Vector3.back; break;
            case ArahTitik.Kustom: d = kustom; break;
            default: d = menujuLawan; break;
        }

        if (d.sqrMagnitude < 0.0001f) d = menujuLawan;

        // arah lokal mengikuti rotasi objek titik (kecuali Otomatis)
        if (lokal && pilihan != ArahTitik.Otomatis && titik != null)
            d = titik.TransformDirection(d);

        // putar arah mengelilingi sumbu bidang titik ini
        if (Mathf.Abs(putar) > 0.001f)
            d = Quaternion.AngleAxis(putar, sumbu) * d;

        return d.sqrMagnitude > 0f ? d.normalized : menujuLawan;
    }

    // ---------- Kurva dengan arah di kedua ujung ----------
    void GambarKurvaArah(Vector3 a, Vector3 b)
    {
        lr.loop = false;
        int n = Mathf.Max(2, jumlahTitik);
        lr.positionCount = n;

        float jarak = Vector3.Distance(a, b);
        Vector3 keB = (b - a).sqrMagnitude > 0.000001f ? (b - a).normalized : Vector3.right;

        Vector3 nA = AmbilSumbu(sumbuBidangA, titikA, sumbuALokal);
        Vector3 nB = AmbilSumbu(sumbuBidangB, titikB, sumbuBLokal);

        Vector3 dA = HitungArah(arahA, titikA, arahALokal, arahKustomA, putarA, nA, keB);
        Vector3 dB = HitungArah(arahB, titikB, arahBLokal, arahKustomB, putarB, nB, -keB);

        Vector3 p0 = a;
        Vector3 p1 = a + dA * (jarak * kekuatanA);
        Vector3 p2 = b + dB * (jarak * kekuatanB);
        Vector3 p3 = b;

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)(n - 1);
            float u = 1f - t;
            Vector3 p = u * u * u * p0
                      + 3f * u * u * t * p1
                      + 3f * u * t * t * p2
                      + t * t * t * p3;
            lr.SetPosition(i, p);
        }
    }

    // ---------- Lurus ----------
    void GambarLurus(Vector3 a, Vector3 b)
    {
        lr.loop = false;
        lr.positionCount = 2;
        lr.SetPosition(0, a);
        lr.SetPosition(1, b);
    }

    // ---------- Melengkung (kendur) ----------
    void GambarMelengkung(Vector3 a, Vector3 b)
    {
        lr.loop = false;
        int n = Mathf.Max(2, jumlahTitik);
        lr.positionCount = n;

        Vector3 g = arahGravitasi.sqrMagnitude > 0f ? arahGravitasi.normalized : Vector3.down;
        Vector3 kontrol = (a + b) * 0.5f + g * (kendur * 2f);

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)(n - 1);
            float u = 1f - t;
            Vector3 p = u * u * a + 2f * u * t * kontrol + t * t * b;
            lr.SetPosition(i, p);
        }
    }

    // ---------- Sabuk (membungkus dua katrol, tiap katrol punya bidang sendiri) ----------
    void GambarSabuk(Vector3 a, Vector3 b)
    {
        Vector3 d = b - a;
        float L = d.magnitude;
        if (L < 0.0001f) { lr.positionCount = 0; return; }

        Vector3 nA = AmbilSumbu(sumbuBidangA, titikA, sumbuALokal);
        Vector3 nB = AmbilSumbu(sumbuBidangB, titikB, sumbuBLokal);

        float rA = Mathf.Abs(radiusA);
        float rB = Mathf.Abs(radiusB);
        int seg = Mathf.Max(2, segmenBusur);
        bool silang = bentukSabuk == BentukSabuk.Silang8;

        // basis lingkaran A (u menuju B) dan lingkaran B (u menuju A)
        Vector3 uA, vA, uB, vB;
        BuatBasis(nA, d, out uA, out vA);
        BuatBasis(nB, -d, out uB, out vB);

        // dua sisi sabuk: Biasa = (+,-) dan (-,+), Silang8 = (+,+) dan (-,-)
        float tA1, tB1, tA2, tB2;
        HitungTangen(a, rA, uA, vA, b, rB, uB, vB, +1, silang ? +1 : -1, out tA1, out tB1);
        HitungTangen(a, rA, uA, vA, b, rB, uB, vB, -1, silang ? -1 : +1, out tA2, out tB2);

        pts.Clear();

        // sisi 1: garis dari A ke B
        pts.Add(TitikBulat(a, rA, uA, vA, tA1));
        pts.Add(TitikBulat(b, rB, uB, vB, tB1));

        // busur mengelilingi sisi jauh katrol B
        TambahBusur(b, rB, uB, vB, tB1, tB2, seg, seg);

        // sisi 2: garis dari B kembali ke A
        pts.Add(TitikBulat(a, rA, uA, vA, tA2));

        // busur mengelilingi sisi jauh katrol A (titik terakhir = titik awal, ditutup oleh loop)
        TambahBusur(a, rA, uA, vA, tA2, tA1, seg, seg - 1);

        lr.loop = true;
        lr.positionCount = pts.Count;
        lr.SetPositions(pts.ToArray());
    }

    // mencari titik singgung di kedua lingkaran (bisa beda bidang) dengan iterasi
    static void HitungTangen(Vector3 a, float rA, Vector3 uA, Vector3 vA,
                             Vector3 b, float rB, Vector3 uB, Vector3 vB,
                             int sA, int sB, out float thA, out float thB)
    {
        Vector3 pA = a;
        Vector3 pB = b;
        thA = 0f;
        thB = 0f;

        for (int i = 0; i < 12; i++)
        {
            // sudut singgung di A terhadap titik pB
            Vector3 w = pB - a;
            float wu = Vector3.Dot(w, uA);
            float wv = Vector3.Dot(w, vA);
            float lp = Mathf.Max(0.00001f, Mathf.Sqrt(wu * wu + wv * wv));
            thA = Mathf.Atan2(wv, wu) + sA * Mathf.Acos(Mathf.Clamp(rA / lp, 0f, 0.999f));
            pA = TitikBulat(a, rA, uA, vA, thA);

            // sudut singgung di B terhadap titik pA
            Vector3 z = pA - b;
            float zu = Vector3.Dot(z, uB);
            float zv = Vector3.Dot(z, vB);
            float lq = Mathf.Max(0.00001f, Mathf.Sqrt(zu * zu + zv * zv));
            thB = Mathf.Atan2(zv, zu) + sB * Mathf.Acos(Mathf.Clamp(rB / lq, 0f, 0.999f));
            pB = TitikBulat(b, rB, uB, vB, thB);
        }
    }

    static float Norm(float ang)
    {
        float t = 2f * Mathf.PI;
        return ((ang % t) + t) % t;
    }

    // busur melewati sisi jauh katrol (sudut PI = arah menjauhi katrol lawan)
    void TambahBusur(Vector3 c, float r, Vector3 u, Vector3 v, float dari, float ke, int seg, int jumlah)
    {
        float p = Norm(dari);
        float q = Norm(ke);
        float akhir;

        if (Mathf.Min(p, q) <= Mathf.PI && Mathf.Max(p, q) >= Mathf.PI) akhir = q;
        else if (p < Mathf.PI) akhir = q + 2f * Mathf.PI;
        else akhir = q - 2f * Mathf.PI;

        for (int i = 1; i <= jumlah; i++)
        {
            float ang = Mathf.Lerp(p, akhir, i / (float)seg);
            pts.Add(TitikBulat(c, r, u, v, ang));
        }
    }

    static Vector3 TitikBulat(Vector3 pusat, float r, Vector3 u, Vector3 v, float sudut)
    {
        return pusat + r * (u * Mathf.Cos(sudut) + v * Mathf.Sin(sudut));
    }

    // ---------- Panduan di Scene ----------
    void OnDrawGizmosSelected()
    {
        if (titikA == null || titikB == null) return;

        Vector3 a = titikA.TransformPoint(offsetA);
        Vector3 b = titikB.TransformPoint(offsetB);
        float jarak = Vector3.Distance(a, b);
        Vector3 nA = AmbilSumbu(sumbuBidangA, titikA, sumbuALokal);
        Vector3 nB = AmbilSumbu(sumbuBidangB, titikB, sumbuBLokal);

        // garis sumbu bidang: kuning = A, magenta = B
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(a, a + nA * (jarak * 0.25f));
        Gizmos.color = Color.magenta;
        Gizmos.DrawLine(b, b + nB * (jarak * 0.25f));

        if (mode == ModeTali.Sabuk)
        {
            // lingkaran katrol A dan B pada bidangnya masing-masing
            Gizmos.color = Color.yellow;
            GambarLingkaran(a, Mathf.Abs(radiusA), nA);
            Gizmos.color = Color.magenta;
            GambarLingkaran(b, Mathf.Abs(radiusB), nB);
        }

        if (mode == ModeTali.KurvaArah)
        {
            Vector3 keB = (b - a).sqrMagnitude > 0.000001f ? (b - a).normalized : Vector3.right;
            Vector3 dA = HitungArah(arahA, titikA, arahALokal, arahKustomA, putarA, nA, keB);
            Vector3 dB = HitungArah(arahB, titikB, arahBLokal, arahKustomB, putarB, nB, -keB);

            Gizmos.color = Color.green;
            Gizmos.DrawLine(a, a + dA * (jarak * kekuatanA));
            Gizmos.DrawSphere(a + dA * (jarak * kekuatanA), jarak * 0.02f);

            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(b, b + dB * (jarak * kekuatanB));
            Gizmos.DrawSphere(b + dB * (jarak * kekuatanB), jarak * 0.02f);
        }
    }

    void GambarLingkaran(Vector3 c, float r, Vector3 n)
    {
        Vector3 u, v;
        BuatBasis(n, Vector3.up, out u, out v);

        const int langkah = 48;
        Vector3 sebelum = c + r * u;
        for (int i = 1; i <= langkah; i++)
        {
            float ang = i / (float)langkah * 2f * Mathf.PI;
            Vector3 p = c + r * (u * Mathf.Cos(ang) + v * Mathf.Sin(ang));
            Gizmos.DrawLine(sebelum, p);
            sebelum = p;
        }
    }
}