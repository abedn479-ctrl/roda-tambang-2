using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Menambahkan jejak (trail) pada objek yang bergerak. Jejak memudar dan menghilang seiring waktu.
/// Pasang script ini di objek yang bergerak. TrailRenderer dibuat otomatis kalau belum ada.
/// Warna bisa dipilih di Inspector, lewat preset, atau lewat kode saat game berjalan.
/// </summary>
[DisallowMultipleComponent]
public class ObjectTrail : MonoBehaviour
{
    [System.Serializable]
    public class ColorPreset
    {
        public string name = "Preset";
        public Color startColor = Color.white;
        public Color endColor = Color.white;
    }

    [Header("Warna")]
    [Tooltip("Warna jejak di dekat objek")]
    public Color startColor = new Color(1f, 0.82f, 0.2f, 1f);      // emas
    [Tooltip("Warna jejak di ujung paling belakang")]
    public Color endColor = new Color(0.45f, 0.2f, 0.05f, 1f);     // coklat
    [Tooltip("Centang untuk memakai Gradient buatan sendiri (Start/End Color dan Fade Out diabaikan)")]
    public bool useCustomGradient = false;
    public Gradient customGradient = new Gradient();

    [Header("Memudar")]
    [Tooltip("Lama jejak bertahan sebelum hilang (detik)")]
    public float trailTime = 0.8f;
    [Tooltip("Jejak makin transparan ke arah ekor")]
    public bool fadeOut = true;
    [Tooltip("Jejak makin tipis ke arah ekor")]
    public bool shrinkWidth = true;

    [Header("Bentuk")]
    public float width = 0.3f;
    [Tooltip("Makin kecil makin halus, tapi makin berat")]
    public float minVertexDistance = 0.05f;
    [Range(0, 12)]
    [Tooltip("Kehalusan ujung dan tikungan jejak")]
    public int smoothness = 4;

    [Header("Emisi")]
    [Tooltip("Jejak hanya muncul saat objek bergerak")]
    public bool emitOnlyWhenMoving = false;
    public float movingSpeedThreshold = 0.05f;
    [Tooltip("Hapus jejak kalau objek teleport (berpindah jauh dalam satu frame)")]
    public bool clearOnTeleport = true;
    public float teleportDistance = 5f;

    [Header("Tampilan")]
    [Tooltip("Opsional. Kosongkan untuk material bawaan (Sprites/Default, aman di URP)")]
    public Material customMaterial;
    public int sortingOrder = 0;

    [Header("Preset Warna (bisa dipilih lewat kode / tombol)")]
    public List<ColorPreset> presets = new List<ColorPreset>
    {
        new ColorPreset { name = "Emas",  startColor = new Color(1f, 0.82f, 0.2f),  endColor = new Color(0.45f, 0.2f, 0.05f) },
        new ColorPreset { name = "Api",   startColor = new Color(1f, 0.9f, 0.3f),   endColor = new Color(0.9f, 0.1f, 0f) },
        new ColorPreset { name = "Es",    startColor = new Color(0.8f, 1f, 1f),     endColor = new Color(0.1f, 0.4f, 1f) },
        new ColorPreset { name = "Hijau", startColor = new Color(0.7f, 1f, 0.4f),   endColor = new Color(0f, 0.4f, 0.1f) },
        new ColorPreset { name = "Ungu",  startColor = new Color(1f, 0.6f, 1f),     endColor = new Color(0.35f, 0f, 0.6f) },
    };
    private int presetIndex = -1;

    private TrailRenderer trail;
    private Vector3 lastPosition;
    private bool emitEnabled = true;
    private static Material defaultMaterial;

    // ---------------------------------------------------------------
    //  Siklus hidup
    // ---------------------------------------------------------------

    void Awake()
    {
        trail = GetComponent<TrailRenderer>();
        if (trail == null) trail = gameObject.AddComponent<TrailRenderer>();

        trail.autodestruct = false;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        trail.receiveShadows = false;

        lastPosition = transform.position;
        Apply();
    }

    void OnEnable()
    {
        lastPosition = transform.position;
        if (trail != null) trail.Clear();   // hindari garis dari posisi lama saat objek diaktifkan lagi
    }

    void LateUpdate()
    {
        Vector3 pos = transform.position;
        float dist = (pos - lastPosition).magnitude;

        if (clearOnTeleport && dist > teleportDistance)
            trail.Clear();

        if (emitOnlyWhenMoving)
        {
            float speed = dist / Mathf.Max(Time.deltaTime, 0.0001f);
            trail.emitting = emitEnabled && speed > movingSpeedThreshold;
        }
        else
        {
            trail.emitting = emitEnabled;
        }

        lastPosition = pos;
    }

    // Perubahan di Inspector langsung terlihat (juga saat Play)
    void OnValidate()
    {
        if (trail == null) trail = GetComponent<TrailRenderer>();
        if (trail != null) Apply();
    }

    // ---------------------------------------------------------------
    //  Fungsi publik (bisa dipanggil dari kode atau Button OnClick)
    // ---------------------------------------------------------------

    /// <summary>Satu warna untuk seluruh jejak (tetap memudar kalau Fade Out aktif).</summary>
    public void SetColor(Color color)
    {
        startColor = color;
        endColor = color;
        useCustomGradient = false;
        Apply();
    }

    /// <summary>Warna berbeda untuk kepala dan ekor jejak.</summary>
    public void SetColors(Color start, Color end)
    {
        startColor = start;
        endColor = end;
        useCustomGradient = false;
        Apply();
    }

    /// <summary>Pilih preset warna berdasarkan nomor (0, 1, 2, ...). Cocok untuk Button OnClick.</summary>
    public void SetPreset(int index)
    {
        if (index < 0 || index >= presets.Count) return;
        presetIndex = index;
        SetColors(presets[index].startColor, presets[index].endColor);
    }

    /// <summary>Ganti ke preset berikutnya.</summary>
    public void NextPreset()
    {
        if (presets.Count == 0) return;
        SetPreset((presetIndex + 1) % presets.Count);
    }

    public void SetEmitting(bool value) { emitEnabled = value; }

    public void ClearTrail()
    {
        if (trail != null) trail.Clear();
    }

    // ---------------------------------------------------------------
    //  Internal
    // ---------------------------------------------------------------

    private void Apply()
    {
        trail.time = Mathf.Max(0.01f, trailTime);
        trail.minVertexDistance = Mathf.Max(0.001f, minVertexDistance);
        trail.numCapVertices = smoothness;
        trail.numCornerVertices = smoothness;
        trail.sortingOrder = sortingOrder;

        trail.widthMultiplier = width;
        trail.widthCurve = shrinkWidth
            ? new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f))
            : AnimationCurve.Constant(0f, 1f, 1f);

        trail.colorGradient = BuildGradient();

        Material mat = customMaterial != null ? customMaterial : GetDefaultMaterial();
        if (mat != null) trail.sharedMaterial = mat;
    }

    private Gradient BuildGradient()
    {
        if (useCustomGradient && customGradient != null)
            return customGradient;

        var g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(startColor, 0f),
                new GradientColorKey(endColor, 1f)
            },
            new[]
            {
                new GradientAlphaKey(startColor.a, 0f),
                new GradientAlphaKey(fadeOut ? 0f : endColor.a, 1f)
            });
        return g;
    }

    private static Material GetDefaultMaterial()
    {
        if (defaultMaterial != null) return defaultMaterial;

        // Sprites/Default mendukung warna per-vertex dan jalan di Built-in, URP, maupun HDRP
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Particles/Standard Unlit");

        if (shader == null)
        {
            Debug.LogWarning("[ObjectTrail] Shader bawaan tidak ditemukan. Isi 'Custom Material' secara manual.");
            return null;
        }

        defaultMaterial = new Material(shader) { name = "ObjectTrail_Default" };
        return defaultMaterial;
    }
}
