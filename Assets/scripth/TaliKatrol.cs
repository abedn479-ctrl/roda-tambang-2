using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class TaliKatrol : MonoBehaviour
{
    public enum ModeTali { Melengkung, Lurus, Sabuk }

    [Header("Dua Titik (pusat katrol)")]
    [Tooltip("Objek di pusat katrol pertama")]
    public Transform titikA;
    [Tooltip("Objek di pusat katrol kedua")]
    public Transform titikB;
    [Tooltip("Geser titik tali relatif terhadap titik A / B (arah lokal titik)")]
    public Vector3 offsetA;
    public Vector3 offsetB;

    [Header("Bentuk Tali")]
    public ModeTali mode = ModeTali.Melengkung;

    [Header("Mode Melengkung")]
    [Tooltip("Seberapa dalam tali kendur di tengah (satuan Unity). 0 = lurus")]
    public float kendur = 0.5f;
    public Vector3 arahGravitasi = Vector3.down;
    [Min(2)] public int jumlahTitik = 24;

    [Header("Mode Sabuk")]
    [Tooltip("Jari-jari kedua katrol (satuan Unity)")]
    public float radiusA = 0.5f;
    public float radiusB = 0.5f;
    [Tooltip("Arah tegak lurus bidang katrol (sumbu putar katrol). Biasanya Z (0,0,1)")]
    public Vector3 sumbuBidang = Vector3.forward;
    [Min(2)] public int segmenBusur = 16;

    [Header("Tampilan")]
    public float lebarTali = 0.05f;
    public Color warna = new Color(0.55f, 0.40f, 0.25f, 1f);
    [Tooltip("Opsional. Kosongkan untuk memakai warna polos")]
    public Material bahan;
    [Tooltip("Menggeser tekstur tali supaya terlihat bergerak (0 = diam). Butuh bahan bertekstur")]
    public float geserTekstur = 0f;

    LineRenderer lr;
    readonly List<Vector3> pts = new List<Vector3>();

    void Reset()
    {
        lr = GetComponent<LineRenderer>();
        lr.useWorldSpace = true;
    }

    void Awake()
    {
        lr = GetComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.numCornerVertices = 4;
        lr.numCapVertices = 4;
        lr.textureMode = LineTextureMode.Tile;
        lr.startWidth = lr.endWidth = lebarTali;
        lr.startColor = lr.endColor = warna;

        if (bahan != null) lr.material = bahan;
        else lr.material = new Material(Shader.Find("Sprites/Default"));
    }

    void LateUpdate()
    {
        if (titikA == null || titikB == null)
        {
            lr.positionCount = 0;
            return;
        }

        // ikuti perubahan pengaturan saat Play
        lr.startWidth = lr.endWidth = lebarTali;
        lr.startColor = lr.endColor = warna;

        Vector3 a = titikA.TransformPoint(offsetA);
        Vector3 b = titikB.TransformPoint(offsetB);

        switch (mode)
        {
            case ModeTali.Lurus: GambarLurus(a, b); break;
            case ModeTali.Melengkung: GambarMelengkung(a, b); break;
            case ModeTali.Sabuk: GambarSabuk(a, b); break;
        }

        if (geserTekstur != 0f)
        {
            Vector2 off = lr.material.mainTextureOffset;
            off.x += geserTekstur * Time.deltaTime;
            lr.material.mainTextureOffset = off;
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

    // ---------- Sabuk (membungkus dua katrol) ----------
    void GambarSabuk(Vector3 a, Vector3 b)
    {
        Vector3 d = b - a;
        float L = d.magnitude;
        if (L < 0.0001f) { lr.positionCount = 0; return; }

        Vector3 u = d / L;
        Vector3 n = sumbuBidang.sqrMagnitude > 0f ? sumbuBidang.normalized : Vector3.forward;
        Vector3 v = Vector3.Cross(n, u);
        if (v.sqrMagnitude < 0.0001f)
        {
            n = Vector3.up;
            v = Vector3.Cross(n, u);
        }
        v.Normalize();

        float rA = Mathf.Abs(radiusA);
        float rB = Mathf.Abs(radiusB);
        float k = Mathf.Clamp((rA - rB) / L, -0.999f, 0.999f);
        float alfa = Mathf.Atan2(Mathf.Sqrt(1f - k * k), k);
        int seg = Mathf.Max(2, segmenBusur);

        pts.Clear();

        // garis singgung sisi pertama
        pts.Add(TitikBulat(a, rA, u, v, alfa));
        pts.Add(TitikBulat(b, rB, u, v, alfa));

        // busur mengelilingi katrol B (sisi jauh dari A)
        for (int i = 1; i <= seg; i++)
        {
            float ang = Mathf.Lerp(alfa, -alfa, i / (float)seg);
            pts.Add(TitikBulat(b, rB, u, v, ang));
        }

        // garis singgung sisi kedua
        pts.Add(TitikBulat(a, rA, u, v, -alfa));

        // busur mengelilingi katrol A (sisi jauh dari B)
        float akhir = alfa - 2f * Mathf.PI;
        for (int i = 1; i < seg; i++)
        {
            float ang = Mathf.Lerp(-alfa, akhir, i / (float)seg);
            pts.Add(TitikBulat(a, rA, u, v, ang));
        }

        lr.loop = true;
        lr.positionCount = pts.Count;
        lr.SetPositions(pts.ToArray());
    }

    Vector3 TitikBulat(Vector3 pusat, float r, Vector3 u, Vector3 v, float sudut)
    {
        return pusat + r * (u * Mathf.Cos(sudut) + v * Mathf.Sin(sudut));
    }
}