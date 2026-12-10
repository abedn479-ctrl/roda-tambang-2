using UnityEngine;

public class EmasCart : MonoBehaviour
{
    [Header("Cart")]
    [Tooltip("Cart yang dipantau. Kosongkan = objek ini sendiri")]
    public Transform cart;

    [Header("Emas di Cart")]
    [Tooltip("Objek emas. Jadikan ANAK dari cart supaya ikut bergerak. Posisi emas di editor = posisi saat naik (penuh)")]
    public Transform[] emas;
    [Tooltip("Seberapa jauh emas turun dari posisi editor (ruang lokal induknya). Y negatif = ke bawah")]
    public Vector3 geserTurun = new Vector3(0f, -0.5f, 0f);
    [Tooltip("Lama emas naik atau turun (detik)")]
    public float durasi = 0.6f;
    [Tooltip("Emas disembunyikan saat sudah turun penuh (seolah masuk ke dalam cart)")]
    public bool sembunyikanSaatBawah = true;
    [Tooltip("Centang kalau emas sudah di atas (penuh) saat game mulai")]
    public bool mulaiPenuh = false;

    [Header("Ujung Jalur - cara 1: pakai dua penanda (paling pasti)")]
    [Tooltip("Objek kosong di ujung TAMBANG (tertutup, tempat mengambil emas)")]
    public Transform ujungTambang;
    [Tooltip("Objek kosong di ujung PENGUMPULAN (tempat emas dikumpulkan)")]
    public Transform ujungKumpul;

    [Header("Ujung Jalur - cara 2: otomatis dari garis (kalau penanda kosong)")]
    public LineRenderer garis;
    [Tooltip("Arah gerak cart. Cart bergerak kanan-kiri = 1,0,0")]
    public Vector3 sumbuJalur = Vector3.right;
    [Tooltip("Centang kalau ujung tambang ada di sisi NEGATIF sumbu (sisi kiri bila sumbu = X). Matikan kalau terbalik")]
    public bool tambangDiSisiNegatif = true;

    [Header("Deteksi Ujung")]
    [Tooltip("Seberapa dekat cart ke ujung (pecahan dari panjang jalur) sampai dianggap sudah di ujung")]
    [Range(0.01f, 0.5f)] public float zonaUjung = 0.08f;

    bool penuh;
    float isi;                  // 0 = emas di bawah, 1 = emas di atas
    Vector3[] posisiAtas;

    void Start()
    {
        if (cart == null) cart = transform;

        if (emas == null || emas.Length == 0)
            Debug.LogWarning("EmasCart: kolom Emas masih kosong.");
        else
        {
            posisiAtas = new Vector3[emas.Length];
            for (int i = 0; i < emas.Length; i++)
                if (emas[i] != null) posisiAtas[i] = emas[i].localPosition;
        }

        penuh = mulaiPenuh;
        isi = mulaiPenuh ? 1f : 0f;
        Terapkan();
    }

    void Update()
    {
        if (cart == null || emas == null || posisiAtas == null) return;

        Vector3 a, b;   // a = ujung tambang, b = ujung pengumpulan
        if (!AmbilUjung(out a, out b)) return;

        Vector3 d = b - a;
        float l2 = d.sqrMagnitude;
        if (l2 < 0.000001f) return;

        // posisi cart di jalur: 0 = ujung tambang, 1 = ujung pengumpulan
        float t = Mathf.Clamp01(Vector3.Dot(cart.position - a, d) / l2);

        if (!penuh && t <= zonaUjung) penuh = true;               // sampai di tambang: emas naik
        else if (penuh && t >= 1f - zonaUjung) penuh = false;     // sampai di pengumpulan: emas turun

        float target = penuh ? 1f : 0f;
        isi = Mathf.MoveTowards(isi, target, Time.deltaTime / Mathf.Max(0.01f, durasi));
        Terapkan();
    }

    void Terapkan()
    {
        if (emas == null || posisiAtas == null) return;

        float k = Mathf.SmoothStep(0f, 1f, isi);
        for (int i = 0; i < emas.Length; i++)
        {
            if (emas[i] == null) continue;

            Vector3 atas = posisiAtas[i];
            emas[i].localPosition = Vector3.Lerp(atas + geserTurun, atas, k);

            bool tampil = !sembunyikanSaatBawah || isi > 0.001f;
            if (emas[i].gameObject.activeSelf != tampil) emas[i].gameObject.SetActive(tampil);
        }
    }

    bool AmbilUjung(out Vector3 a, out Vector3 b)
    {
        a = b = Vector3.zero;

        // cara 1: dua penanda
        if (ujungTambang != null && ujungKumpul != null)
        {
            a = ujungTambang.position;
            b = ujungKumpul.position;
            return true;
        }

        // cara 2: ujung terjauh garis sepanjang sumbu jalur
        if (garis == null || garis.positionCount < 2) return false;

        Vector3 ax = sumbuJalur.sqrMagnitude > 0.0001f ? sumbuJalur.normalized : Vector3.right;
        float min = float.MaxValue, max = float.MinValue;
        Vector3 pMin = Vector3.zero, pMax = Vector3.zero;

        for (int i = 0; i < garis.positionCount; i++)
        {
            Vector3 p = garis.GetPosition(i);
            if (!garis.useWorldSpace) p = garis.transform.TransformPoint(p);
            float dp = Vector3.Dot(p, ax);
            if (dp < min) { min = dp; pMin = p; }
            if (dp > max) { max = dp; pMax = p; }
        }

        if (tambangDiSisiNegatif) { a = pMin; b = pMax; }
        else { a = pMax; b = pMin; }
        return true;
    }

    // panduan di Scene: hijau = ujung tambang, kuning = ujung pengumpulan
    void OnDrawGizmosSelected()
    {
        Vector3 a, b;
        if (!AmbilUjung(out a, out b)) return;

        float r = Mathf.Max(0.02f, Vector3.Distance(a, b) * 0.03f);
        Gizmos.color = Color.white;
        Gizmos.DrawLine(a, b);
        Gizmos.color = Color.green;
        Gizmos.DrawSphere(a, r);
        Gizmos.color = Color.yellow;
        Gizmos.DrawSphere(b, r);
    }
}