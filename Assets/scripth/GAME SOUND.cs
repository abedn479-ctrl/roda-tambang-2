using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

public class GearSuara : MonoBehaviour
{
    [Header("Sumber Putaran (gir yang berputar)")]
    [Tooltip("Isi dengan gir-gir (1 ORI sampai 10 ORI). Kosongkan untuk dicari otomatis")]
    public Transform[] sumberGir;

    [Header("Suara")]
    [Tooltip("Suara gir berputar pelan (loop)")]
    public AudioClip suara1;
    [Tooltip("Suara gir berputar kencang (loop)")]
    public AudioClip suara2;
    [Range(0f, 1f)] public float volume1 = 0.6f;
    [Range(0f, 1f)] public float volume2 = 0.8f;

    [Header("Perpindahan Suara 1 -> Suara 2")]
    [Tooltip("Kecepatan gir (derajat/detik) untuk pindah ke Suara 2. Dihitung dari putaran gir yang terlihat, jadi pengali di GearSpinner ikut berpengaruh")]
    public float ambangNaik = 100f;
    [Tooltip("Kecepatan untuk kembali ke Suara 1. Harus lebih kecil dari Ambang Naik")]
    public float ambangTurun = 70f;
    [Tooltip("Seberapa cepat suara berganti (crossfade). Makin besar makin cepat")]
    public float kecepatanCrossfade = 6f;
    [Tooltip("Di bawah kecepatan ini gir dianggap diam (tanpa suara)")]
    public float batasDiam = 1f;
    [Tooltip("Kehalusan pembacaan kecepatan. Makin besar makin responsif")]
    public float kehalusan = 15f;

    [Header("Pitch (opsional)")]
    public bool pitchIkutKecepatan = true;
    public float pitch1Min = 0.9f;
    public float pitch1Max = 1.1f;
    public float pitch2Min = 1.0f;
    public float pitch2Max = 1.3f;
    [Tooltip("Kecepatan gir maksimum untuk menghitung pitch Suara 2")]
    public float kecepatanMaks = 600f;

    [Header("Shop")]
    [Tooltip("Centang kalau suara gir harus diam saat shop terbuka")]
    public bool diamSaatShop = false;
    [Tooltip("Dipakai hanya untuk mengetahui shop terbuka atau tidak. Kosongkan untuk dicari otomatis")]
    public GearSpinner gearSpinner;

    AudioSource src1, src2;
    Quaternion[] rotasiSebelumnya;
    float kecepatanHalus;
    bool cepat;

    void Start()
    {
        // kalau daftar kosong, cari semua gir bernama "1 ORI", "2 ORI", ... (termasuk yang nonaktif)
        if (sumberGir == null || sumberGir.Length == 0)
        {
            var hasil = new List<Transform>();
            var semua = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var t in semua)
            {
                if (Regex.IsMatch(t.name, @"^\s*\d+\s*ORI\s*$", RegexOptions.IgnoreCase))
                    hasil.Add(t);
            }
            sumberGir = hasil.ToArray();
        }

        // buang slot kosong
        var daftar = new List<Transform>();
        foreach (var s in sumberGir) if (s != null) daftar.Add(s);
        sumberGir = daftar.ToArray();

        rotasiSebelumnya = new Quaternion[sumberGir.Length];
        for (int i = 0; i < sumberGir.Length; i++)
            rotasiSebelumnya[i] = sumberGir[i].localRotation;

        if (gearSpinner == null) gearSpinner = FindFirstObjectByType<GearSpinner>();

        src1 = BuatSumber(suara1);
        src2 = BuatSumber(suara2);

        Debug.Log("GearSuara: " + sumberGir.Length + " gir dipakai sebagai sumber putaran.");
    }

    AudioSource BuatSumber(AudioClip clip)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.clip = clip;
        s.loop = true;
        s.playOnAwake = false;
        s.spatialBlend = 0f;   // suara 2D, terdengar sama dari kamera utama maupun kamera shop
        s.volume = 0f;
        if (clip != null) s.Play();
        return s;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f || sumberGir == null) return;

        // kecepatan putaran tercepat di antara semua gir yang aktif (derajat/detik)
        float kec = 0f;
        for (int i = 0; i < sumberGir.Length; i++)
        {
            var t = sumberGir[i];
            if (t == null) continue;

            Quaternion sekarang = t.localRotation;

            // gir yang sedang disembunyikan tidak dihitung
            if (!t.gameObject.activeInHierarchy)
            {
                rotasiSebelumnya[i] = sekarang;
                continue;
            }

            float d = Quaternion.Angle(rotasiSebelumnya[i], sekarang);
            rotasiSebelumnya[i] = sekarang;
            kec = Mathf.Max(kec, d / dt);
        }

        kecepatanHalus = Mathf.Lerp(kecepatanHalus, kec, 1f - Mathf.Exp(-kehalusan * dt));

        bool berputar = kecepatanHalus > batasDiam;

        // pindah suara dengan histeresis
        if (!cepat && kecepatanHalus >= ambangNaik) cepat = true;
        else if (cepat && kecepatanHalus <= ambangTurun) cepat = false;

        bool senyap = diamSaatShop && gearSpinner != null && !gearSpinner.terimaKlik;

        float target1 = (berputar && !cepat && !senyap) ? volume1 : 0f;
        float target2 = (berputar && cepat && !senyap) ? volume2 : 0f;

        float langkah = kecepatanCrossfade * dt;
        src1.volume = Mathf.MoveTowards(src1.volume, target1, langkah);
        src2.volume = Mathf.MoveTowards(src2.volume, target2, langkah);

        if (pitchIkutKecepatan)
        {
            float t1 = Mathf.InverseLerp(0f, Mathf.Max(1f, ambangNaik), kecepatanHalus);
            float t2 = Mathf.InverseLerp(ambangNaik, Mathf.Max(ambangNaik + 1f, kecepatanMaks), kecepatanHalus);
            src1.pitch = Mathf.Lerp(pitch1Min, pitch1Max, t1);
            src2.pitch = Mathf.Lerp(pitch2Min, pitch2Max, t2);
        }
    }
}