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

    [Header("Gerak (mengikuti gir yang diklik)")]
    public ModeGerak mode = ModeGerak.BolakBalik;
    [Tooltip("Kosongkan untuk dicari otomatis (GearSpinner di GameManager)")]
    public GearSpinner gearSpinner;
    [Tooltip("Jarak di garis (satuan Unity) per 1 derajat putaran gir. Besarkan kalau katrol terlalu lambat")]
    public float jarakPerDerajat = 0.01f;
    [Tooltip("Pengali tambahan untuk kecepatan katrol")]
    public float pengali = 1f;

    [Header("Orientasi")]
    [Tooltip("Centang kalau badan katrol harus menghadap arah garis")]
    public bool hadapiArahGaris = false;

    readonly List<Vector3> titik = new List<Vector3>();
    readonly List<float> panjangKumulatif = new List<float>();
    float jarakTempuh = 0f;
    int arah = 1;
    float gearSebelumnya;

    void Start()
    {
        if (modelKatrol == null) modelKatrol = transform;
        if (gearSpinner == null) gearSpinner = FindFirstObjectByType<GearSpinner>();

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
        transform.position = Sampel(jarakTempuh, out arahGaris);
        if (hadapiArahGaris && arahGaris.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(arahGaris);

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