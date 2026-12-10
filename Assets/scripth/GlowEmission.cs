using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Membuat objek bercahaya (emission / glow).
/// Mendukung warna, kecerahan, animasi (steady / pulse / flicker), nyala-mati dengan fade,
/// efek kilat (flash), dan lampu titik opsional yang benar-benar menerangi sekitarnya.
/// Pasang di objek 3D yang materialnya URP/Lit, URP/Simple Lit, atau Standard.
/// </summary>
public class GlowEmission : MonoBehaviour
{
    public enum GlowMode { Steady, Pulse, Flicker }

    [Header("Target")]
    [Tooltip("Kosongkan untuk otomatis memakai semua Renderer di objek ini")]
    public List<Renderer> renderers = new List<Renderer>();
    [Tooltip("Ikut menyalakan Renderer milik anak-anak objek")]
    public bool includeChildren = true;
    [Tooltip("Nama property emission di shader. URP/Standard: _EmissionColor. HDRP Lit: _EmissiveColor")]
    public string emissionProperty = "_EmissionColor";

    [Header("Warna & Kecerahan")]
    public Color glowColor = new Color(1f, 0.75f, 0.2f);   // emas
    [Min(0f)]
    [Tooltip("Makin besar makin terang. Efek bersinar butuh Bloom (lihat catatan)")]
    public float intensity = 3f;

    [Header("Animasi")]
    public GlowMode mode = GlowMode.Pulse;
    [Tooltip("Kecepatan pulse / flicker")]
    public float speed = 1.5f;
    [Range(0f, 1f)]
    [Tooltip("Kecerahan terendah saat pulse/flicker, sebagai persen dari Intensity")]
    public float minBrightness = 0.3f;

    [Header("Nyala / Mati")]
    public bool startOn = true;
    [Tooltip("Lama transisi nyala atau mati (detik). 0 = langsung")]
    public float fadeDuration = 0.4f;

    [Header("Kilat (Flash)")]
    [Tooltip("Tambahan kecerahan saat Flash() dipanggil, lalu kembali normal")]
    public float flashBoost = 3f;
    public float flashDuration = 0.4f;

    [Header("Lampu Titik (opsional, menerangi sekitar)")]
    public bool addLight = false;
    public float lightRange = 4f;
    public float lightIntensity = 2f;
    public Vector3 lightOffset = Vector3.zero;

    private readonly List<Material> materials = new List<Material>();
    private Light glowLight;
    private int propertyId;
    private bool isOn;
    private float blend;           // 0 = mati, 1 = nyala penuh
    private float flashTimer;
    private float noiseSeed;

    // ---------------------------------------------------------------
    //  Siklus hidup
    // ---------------------------------------------------------------

    void Awake()
    {
        propertyId = Shader.PropertyToID(emissionProperty);
        noiseSeed = Random.value * 100f;

        CollectMaterials();

        if (addLight)
        {
            var go = new GameObject("GlowLight");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = lightOffset;
            glowLight = go.AddComponent<Light>();
            glowLight.type = LightType.Point;
            glowLight.shadows = LightShadows.None;
            glowLight.range = lightRange;
        }

        isOn = startOn;
        blend = startOn ? 1f : 0f;
        ApplyGlow(blend);
    }

    void Update()
    {
        // Transisi nyala / mati
        float target = isOn ? 1f : 0f;
        blend = fadeDuration <= 0f
            ? target
            : Mathf.MoveTowards(blend, target, Time.deltaTime / fadeDuration);

        // Animasi
        float wave = 1f;
        switch (mode)
        {
            case GlowMode.Pulse:
                float s = (Mathf.Sin(Time.time * speed * Mathf.PI * 2f) + 1f) * 0.5f;
                wave = Mathf.Lerp(minBrightness, 1f, s);
                break;
            case GlowMode.Flicker:
                float n = Mathf.PerlinNoise(Time.time * speed * 4f, noiseSeed);
                wave = Mathf.Lerp(minBrightness, 1f, n);
                break;
        }

        // Kilat
        float flash = 0f;
        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;
            flash = flashBoost * Mathf.Clamp01(flashTimer / Mathf.Max(0.01f, flashDuration));
        }

        ApplyGlow(blend * wave * (1f + flash));
    }

    void OnDestroy()
    {
        foreach (var m in materials)
            if (m != null) Destroy(m);
    }

    // ---------------------------------------------------------------
    //  Fungsi publik (bisa dipakai dari kode atau Button OnClick)
    // ---------------------------------------------------------------

    public void TurnOn()  { isOn = true; }
    public void TurnOff() { isOn = false; }
    public void Toggle()  { isOn = !isOn; }

    /// <summary>Kilat sesaat, misalnya saat koin diambil atau objek terkena sesuatu.</summary>
    public void Flash() { flashTimer = flashDuration; }

    public void SetColor(Color color) { glowColor = color; }
    public void SetIntensity(float value) { intensity = Mathf.Max(0f, value); }

    // ---------------------------------------------------------------
    //  Internal
    // ---------------------------------------------------------------

    private void CollectMaterials()
    {
        if (renderers.Count == 0)
        {
            Renderer[] found = includeChildren
                ? GetComponentsInChildren<Renderer>()
                : GetComponents<Renderer>();
            renderers.AddRange(found);
        }

        int skipped = 0;
        foreach (var r in renderers)
        {
            if (r == null) continue;

            // .materials membuat salinan, jadi objek lain yang memakai material sama tidak ikut menyala
            foreach (var m in r.materials)
            {
                if (m.HasProperty(propertyId))
                {
                    m.EnableKeyword("_EMISSION");
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                    materials.Add(m);
                }
                else
                {
                    skipped++;
                }
            }
        }

        if (materials.Count == 0)
        {
            Debug.LogWarning($"[GlowEmission] Tidak ada material dengan property '{emissionProperty}' di '{name}'. " +
                             "Pakai material URP/Lit, Simple Lit, atau Standard. Sprite dan material Unlit tidak punya emission.", this);
        }
        else if (skipped > 0)
        {
            Debug.Log($"[GlowEmission] {skipped} material di '{name}' dilewati karena tidak punya emission.", this);
        }
    }

    private void ApplyGlow(float k)
    {
        Color c = glowColor * (intensity * k);
        c.a = 1f;

        for (int i = 0; i < materials.Count; i++)
            if (materials[i] != null) materials[i].SetColor(propertyId, c);

        if (glowLight != null)
        {
            glowLight.color = glowColor;
            glowLight.intensity = lightIntensity * k;
            glowLight.range = lightRange;
            glowLight.enabled = k > 0.001f;
        }
    }
}
