using UnityEngine;

public class KatrolIkutGir : MonoBehaviour
{
    public enum ArahKatrol { Searah, Berlawanan }

    [System.Serializable]
    public class ItemKatrol
    {
        public string nama = "Katrol";
        [Tooltip("Objek katrol yang diputar")]
        public Transform katrol;
        [Tooltip("Sumbu putar katrol (misal 0,0,1 untuk sumbu Z)")]
        public Vector3 sumbuPutar = Vector3.up;
        [Tooltip("1 = sama cepat dengan gir utama, 2 = dua kali lebih cepat, 0.5 = setengahnya, 0 = diam")]
        [Min(0f)] public float pengaliKecepatan = 1f;
        [Tooltip("Searah = sama dengan arah gir utama, Berlawanan = dibalik")]
        public ArahKatrol arah = ArahKatrol.Searah;
    }

    [Header("Gir Utama yang Diamati")]
    [Tooltip("Diisi supaya otomatis mengikuti gir utama yang sedang dipakai (berganti saat equip). Kosongkan untuk dicari otomatis")]
    public GearSpinner gearSpinner;
    [Tooltip("Opsional: pakai gir tertentu secara manual kalau Gear Spinner tidak diisi")]
    public Transform girManual;
    [Tooltip("Sumbu putar gir utama. Dipakai hanya kalau Gear Spinner tidak ada (default sumbu Y)")]
    public Vector3 sumbuGirManual = Vector3.up;

    [Header("Katrol")]
    [Tooltip("Kosongkan untuk memutar objek tempat script ini dipasang")]
    public ItemKatrol[] daftarKatrol;

    [Header("Pengaturan Umum")]
    [Tooltip("Pengali kecepatan untuk SEMUA katrol sekaligus")]
    [Min(0f)] public float pengaliSemua = 1f;

    Transform girTerakhir;
    Quaternion rotasiSebelumnya;

    void Reset()
    {
        // saat script baru dipasang, otomatis memutar objek ini
        daftarKatrol = new ItemKatrol[] { new ItemKatrol { nama = gameObject.name, katrol = transform } };
        gearSpinner = FindFirstObjectByType<GearSpinner>();
    }

    void Start()
    {
        if (gearSpinner == null) gearSpinner = FindFirstObjectByType<GearSpinner>();

        if (daftarKatrol == null || daftarKatrol.Length == 0)
            daftarKatrol = new ItemKatrol[] { new ItemKatrol { nama = gameObject.name, katrol = transform } };

        if (gearSpinner == null && girManual == null)
            Debug.LogWarning("KatrolIkutGir: tidak ada gir yang diamati. Isi Gear Spinner atau Gir Manual.");
    }

    void Update()
    {
        Transform gir = gearSpinner != null ? gearSpinner.gearUtama : girManual;
        Vector3 sumbuGir = gearSpinner != null ? gearSpinner.sumbuPutar : sumbuGirManual;

        // gir belum ada / sedang disembunyikan
        if (gir == null || !gir.gameObject.activeInHierarchy)
        {
            girTerakhir = null;
            return;
        }

        // gir utama berganti (misal setelah equip): mulai amati dari awal, tanpa lonjakan
        if (gir != girTerakhir)
        {
            girTerakhir = gir;
            rotasiSebelumnya = gir.localRotation;
            return;
        }

        // seberapa jauh dan ke arah mana gir berputar sejak frame lalu
        Quaternion selisih = Quaternion.Inverse(rotasiSebelumnya) * gir.localRotation;
        rotasiSebelumnya = gir.localRotation;

        float sudut;
        Vector3 sumbu;
        selisih.ToAngleAxis(out sudut, out sumbu);
        if (sudut > 180f) sudut -= 360f;
        if (Vector3.Dot(sumbu, sumbuGir.normalized) < 0f) sudut = -sudut;

        if (Mathf.Abs(sudut) < 0.0001f) return;

        foreach (var k in daftarKatrol)
        {
            if (k == null || k.katrol == null) continue;

            float arah = k.arah == ArahKatrol.Searah ? 1f : -1f;
            k.katrol.Rotate(k.sumbuPutar, sudut * arah * k.pengaliKecepatan * pengaliSemua, Space.Self);
        }
    }
}