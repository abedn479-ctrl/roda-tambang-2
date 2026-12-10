using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Pindahkan kamera ke beberapa titik lewat tombol UI bertema emas & coklat.
/// Tombol bisa dipasang di BANYAK Canvas sekaligus (Canvas 1, 2, 3, ...).
/// Tiap titik bisa memakai Empty Object, dan posisi/rotasinya bisa diatur di Inspector.
/// </summary>
public class CameraPointSwitcher : MonoBehaviour
{
    [System.Serializable]
    public class CameraPoint
    {
        [Tooltip("Teks pada tombol")]
        public string label = "Titik";

        [Tooltip("Opsional. Empty Object sebagai acuan. Kalau kosong, nilai di bawah dipakai sebagai posisi/rotasi DUNIA (world).")]
        public Transform point;

        [Tooltip("Kalau 'Point' diisi: geseran dari Empty Object (lokal). Kalau kosong: posisi world kamera.")]
        public Vector3 position;

        [Tooltip("Kalau 'Point' diisi: putaran tambahan dari Empty Object. Kalau kosong: rotasi world kamera (derajat).")]
        public Vector3 rotation;

        [Tooltip("Lama perpindahan ke titik ini. Isi 0 untuk memakai durasi default.")]
        public float customDuration = 0f;

        [Tooltip("Field of View di titik ini. Isi 0 untuk tidak mengubah FOV.")]
        public float fieldOfView = 0f;

        public Vector3 GetWorldPosition()
        {
            return point != null ? point.TransformPoint(position) : position;
        }

        public Quaternion GetWorldRotation()
        {
            return point != null
                ? point.rotation * Quaternion.Euler(rotation)
                : Quaternion.Euler(rotation);
        }
    }

    // ---------------------------------------------------------------
    //  Pengaturan
    // ---------------------------------------------------------------

    [Header("Kamera")]
    [Tooltip("Kosongkan untuk memakai Camera.main")]
    public Camera targetCamera;

    [Header("Daftar Titik")]
    public List<CameraPoint> points = new List<CameraPoint>();

    [Header("Gerakan")]
    public float moveDuration = 1.2f;
    public AnimationCurve ease = AnimationCurve.EaseInOut(0, 0, 1, 1);
    [Tooltip("Ikut memakai rotasi titik")]
    public bool followRotation = true;
    [Tooltip("Langsung pindah ke titik pertama saat Play")]
    public bool snapToFirstOnStart = false;

    [Header("Posisi Awal (tombol balik ke awal)")]
    public bool addStartButton = true;
    public string startButtonLabel = "Awal";
    [Tooltip("Centang: tombol Awal di paling kiri. Tidak dicentang: di paling kanan")]
    public bool startButtonFirst = true;

    [Header("Tombol UI - Lokasi")]
    [Tooltip("Centang agar tombol dibuat otomatis")]
    public bool autoCreateButtons = true;
    [Tooltip("Drag Canvas 1, Canvas 2, Canvas 3, ... ke sini. Panel tombol dibuat di SETIAP canvas ini.\nKosongkan untuk membuat satu canvas sendiri yang selalu tampil di atas.")]
    public List<Canvas> targetCanvases = new List<Canvas>();
    [Tooltip("Dipakai kalau 'Target Canvases' kosong. Makin besar makin di atas canvas lain.")]
    public int ownCanvasSortingOrder = 100;

    [Header("Tombol UI - Ukuran")]
    public Vector2 buttonSize = new Vector2(170, 54);
    public float buttonSpacing = 8f;
    public float bottomMargin = 30f;
    [Tooltip("Jarak antara tepi panel dan tombol")]
    public int panelPadding = 12;
    [Tooltip("Tebal garis emas di pinggir tombol dan panel")]
    public int borderThickness = 3;
    public int fontSize = 22;
    [Tooltip("Opsional. Kosongkan untuk font bawaan Unity")]
    public Font customFont;

    [Header("Tema Emas & Coklat")]
    public Color gold = new Color(0.84f, 0.65f, 0.18f);
    public Color goldBright = new Color(1f, 0.86f, 0.38f);
    public Color brownDark = new Color(0.16f, 0.09f, 0.04f);
    public Color brownMid = new Color(0.43f, 0.26f, 0.12f);
    public Color activeFill = new Color(0.86f, 0.64f, 0.16f);
    public Color textColor = new Color(1f, 0.91f, 0.58f);

    [Header("Alat Bantu Editor (klik kanan nama script -> pilih menu)")]
    [Tooltip("Nomor titik (mulai dari 0) yang dipakai oleh menu alat bantu di bawah")]
    public int editIndex = 0;

    // ---------------------------------------------------------------
    //  Data internal
    // ---------------------------------------------------------------

    private class ButtonView
    {
        public Image border;
        public Image fill;
        public Text text;
        public Outline textOutline;
    }

    private Coroutine moveRoutine;
    private int currentIndex = -1;                 // -1 = posisi awal
    private CameraPoint startPoint;
    private readonly Dictionary<int, List<ButtonView>> views = new Dictionary<int, List<ButtonView>>();
    private static Sprite roundedSprite;

    void Awake()
    {
        if (targetCamera == null) targetCamera = Camera.main;
        if (targetCamera == null)
        {
            Debug.LogError("[CameraPointSwitcher] Kamera tidak ditemukan. Isi 'Target Camera' atau beri tag MainCamera.");
            enabled = false;
            return;
        }

        startPoint = new CameraPoint
        {
            label = startButtonLabel,
            point = null,
            position = targetCamera.transform.position,
            rotation = targetCamera.transform.rotation.eulerAngles,
            fieldOfView = targetCamera.fieldOfView
        };
    }

    void Start()
    {
        if (snapToFirstOnStart && points.Count > 0)
        {
            var p = points[0];
            targetCamera.transform.SetPositionAndRotation(p.GetWorldPosition(), p.GetWorldRotation());
            if (p.fieldOfView > 0f) targetCamera.fieldOfView = p.fieldOfView;
            currentIndex = 0;
        }

        if (autoCreateButtons) CreateButtons();
        RefreshHighlight();
    }

    // ---------------------------------------------------------------
    //  Perpindahan kamera
    // ---------------------------------------------------------------

    /// <summary>Bisa dipanggil dari Button OnClick (parameter = nomor titik: 0, 1, 2, ...).</summary>
    public void MoveToPoint(int index)
    {
        if (index < 0 || index >= points.Count)
        {
            Debug.LogWarning($"[CameraPointSwitcher] Titik {index} tidak ada.");
            return;
        }

        StartMove(points[index], index);
    }

    /// <summary>Kembali ke posisi awal kamera (saat game dimulai).</summary>
    public void MoveToStart()
    {
        StartMove(startPoint, -1);
    }

    /// <summary>Opsional: tombol "Next" untuk lanjut ke titik berikutnya.</summary>
    public void MoveToNext()
    {
        if (points.Count == 0) return;
        MoveToPoint((currentIndex + 1) % points.Count);
    }

    private void StartMove(CameraPoint target, int indexAfter)
    {
        if (moveRoutine != null) StopCoroutine(moveRoutine);
        currentIndex = indexAfter;
        RefreshHighlight();
        moveRoutine = StartCoroutine(MoveRoutine(target, indexAfter));
    }

    private IEnumerator MoveRoutine(CameraPoint target, int indexAfter)
    {
        Transform cam = targetCamera.transform;

        Vector3 startPos = cam.position;
        Quaternion startRot = cam.rotation;
        float startFov = targetCamera.fieldOfView;

        float duration = target.customDuration > 0f ? target.customDuration : moveDuration;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, duration);
            float k = ease.Evaluate(Mathf.Clamp01(t));

            // Dibaca tiap frame, jadi kalau Empty Object bergerak, kamera tetap mengikuti
            cam.position = Vector3.LerpUnclamped(startPos, target.GetWorldPosition(), k);
            if (followRotation)
                cam.rotation = Quaternion.SlerpUnclamped(startRot, target.GetWorldRotation(), k);
            if (target.fieldOfView > 0f)
                targetCamera.fieldOfView = Mathf.LerpUnclamped(startFov, target.fieldOfView, k);

            yield return null;
        }

        cam.position = target.GetWorldPosition();
        if (followRotation) cam.rotation = target.GetWorldRotation();
        if (target.fieldOfView > 0f) targetCamera.fieldOfView = target.fieldOfView;

        currentIndex = indexAfter;
        moveRoutine = null;
    }

    // ---------------------------------------------------------------
    //  Alat bantu editor (klik kanan komponen -> pilih menu)
    // ---------------------------------------------------------------

    [ContextMenu("1) Ambil posisi kamera sekarang -> simpan ke titik 'Edit Index'")]
    private void CaptureFromCamera()
    {
        Camera cam = targetCamera != null ? targetCamera : Camera.main;
        if (cam == null || editIndex < 0 || editIndex >= points.Count)
        {
            Debug.LogWarning("[CameraPointSwitcher] Kamera tidak ditemukan atau Edit Index di luar daftar.");
            return;
        }

#if UNITY_EDITOR
        Undo.RecordObject(this, "Simpan posisi kamera ke titik");
#endif
        CameraPoint p = points[editIndex];
        if (p.point != null)
        {
            p.position = p.point.InverseTransformPoint(cam.transform.position);
            p.rotation = (Quaternion.Inverse(p.point.rotation) * cam.transform.rotation).eulerAngles;
        }
        else
        {
            p.position = cam.transform.position;
            p.rotation = cam.transform.rotation.eulerAngles;
        }
        p.fieldOfView = cam.fieldOfView;

#if UNITY_EDITOR
        EditorUtility.SetDirty(this);
#endif
        Debug.Log($"[CameraPointSwitcher] Titik {editIndex} disimpan dari posisi kamera saat ini.");
    }

    [ContextMenu("2) Lihat titik 'Edit Index' (pindahkan kamera ke sana, tanpa Play)")]
    private void PreviewPoint()
    {
        Camera cam = targetCamera != null ? targetCamera : Camera.main;
        if (cam == null || editIndex < 0 || editIndex >= points.Count) return;

#if UNITY_EDITOR
        Undo.RecordObject(cam.transform, "Preview titik kamera");
#endif
        CameraPoint p = points[editIndex];
        cam.transform.SetPositionAndRotation(p.GetWorldPosition(), p.GetWorldRotation());
        if (p.fieldOfView > 0f) cam.fieldOfView = p.fieldOfView;
    }

    void OnDrawGizmos()
    {
        for (int i = 0; i < points.Count; i++)
        {
            CameraPoint p = points[i];
            Vector3 pos = p.GetWorldPosition();
            Quaternion rot = p.GetWorldRotation();

            Gizmos.color = (i == editIndex) ? Color.yellow : Color.cyan;
            Gizmos.DrawSphere(pos, 0.15f);
            Gizmos.DrawRay(pos, rot * Vector3.forward * 1.5f);

            Matrix4x4 old = Gizmos.matrix;
            Gizmos.matrix = Matrix4x4.TRS(pos, rot, Vector3.one);
            float fov = p.fieldOfView > 0f ? p.fieldOfView : (Camera.main != null ? Camera.main.fieldOfView : 60f);
            Gizmos.DrawFrustum(Vector3.zero, fov, 1.2f, 0.1f, 1.6f);
            Gizmos.matrix = old;

#if UNITY_EDITOR
            Handles.Label(pos + Vector3.up * 0.3f, $"{i}: {p.label}");
#endif
        }
    }

    // ---------------------------------------------------------------
    //  Pembuatan UI
    // ---------------------------------------------------------------

    private void CreateButtons()
    {
        EnsureEventSystem();
        Font font = customFont != null ? customFont : GetDefaultFont();

        // Kumpulkan canvas tujuan (abaikan yang kosong)
        var canvases = new List<Canvas>();
        foreach (var c in targetCanvases)
            if (c != null) canvases.Add(c);

        // Tidak ada canvas diisi -> buat canvas sendiri yang selalu di atas
        if (canvases.Count == 0)
            canvases.Add(CreateOwnCanvas());

        foreach (var c in canvases)
        {
            if (c.GetComponent<GraphicRaycaster>() == null)
                c.gameObject.AddComponent<GraphicRaycaster>();

            BuildPanel(c.transform, font);
        }
    }

    private void EnsureEventSystem()
    {
#if UNITY_2023_1_OR_NEWER
        bool exists = FindFirstObjectByType<EventSystem>() != null;
#else
        bool exists = FindObjectOfType<EventSystem>() != null;
#endif
        if (exists) return;

        var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        es.AddComponent(System.Type.GetType(
            "UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem"));
#else
        es.AddComponent<StandaloneInputModule>();
#endif
    }

    private static Font GetDefaultFont()
    {
#if UNITY_2022_2_OR_NEWER
        return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
        return Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
    }

    private Canvas CreateOwnCanvas()
    {
        var canvasGO = new GameObject("CameraButtonsCanvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = ownCanvasSortingOrder;

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        canvasGO.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    // Panel: bingkai emas -> isi coklat gelap -> deretan tombol
    private void BuildPanel(Transform canvasTransform, Font font)
    {
        var root = new GameObject("CameraButtonsPanel", typeof(RectTransform));
        root.transform.SetParent(canvasTransform, false);
        var rt = (RectTransform)root.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0, bottomMargin);

        var frame = root.AddComponent<Image>();
        frame.sprite = GetRoundedSprite();
        frame.type = Image.Type.Sliced;
        frame.color = gold;
        frame.raycastTarget = false;

        var shadow = root.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.55f);
        shadow.effectDistance = new Vector2(0f, -5f);

        var frameLayout = root.AddComponent<HorizontalLayoutGroup>();
        frameLayout.padding = new RectOffset(borderThickness, borderThickness, borderThickness, borderThickness);
        frameLayout.childControlWidth = true;
        frameLayout.childControlHeight = true;
        frameLayout.childForceExpandWidth = false;
        frameLayout.childForceExpandHeight = false;

        var fitter = root.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Isi panel
        var inner = new GameObject("Inner", typeof(RectTransform));
        inner.transform.SetParent(root.transform, false);

        var innerImg = inner.AddComponent<Image>();
        innerImg.sprite = GetRoundedSprite();
        innerImg.type = Image.Type.Sliced;
        innerImg.color = brownDark;
        innerImg.raycastTarget = false;

        var row = inner.AddComponent<HorizontalLayoutGroup>();
        row.padding = new RectOffset(panelPadding, panelPadding, panelPadding, panelPadding);
        row.spacing = buttonSpacing;
        row.childAlignment = TextAnchor.MiddleCenter;
        row.childControlWidth = false;
        row.childControlHeight = false;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;

        // Tombol-tombol
        if (addStartButton && startButtonFirst)
            CreateOneButton(inner.transform, font, startButtonLabel, -1, MoveToStart);

        for (int i = 0; i < points.Count; i++)
        {
            int index = i;
            string label = string.IsNullOrEmpty(points[i].label) ? "Titik " + (i + 1) : points[i].label;
            CreateOneButton(inner.transform, font, label, index, () => MoveToPoint(index));
        }

        if (addStartButton && !startButtonFirst)
            CreateOneButton(inner.transform, font, startButtonLabel, -1, MoveToStart);
    }

    private void CreateOneButton(Transform parent, Font font, string label, int index,
                                 UnityEngine.Events.UnityAction onClick)
    {
        if (string.IsNullOrEmpty(label)) label = "Awal";

        // Bingkai emas (sekaligus area klik)
        var btnGO = new GameObject("Btn_" + label, typeof(RectTransform));
        btnGO.transform.SetParent(parent, false);
        ((RectTransform)btnGO.transform).sizeDelta = buttonSize;

        var border = btnGO.AddComponent<Image>();
        border.sprite = GetRoundedSprite();
        border.type = Image.Type.Sliced;
        border.color = gold;

        var shadow = btnGO.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
        shadow.effectDistance = new Vector2(0f, -3f);

        // Isi coklat
        var fill = CreateStretchedImage("Fill", btnGO.transform, borderThickness, GetRoundedSprite(), brownMid);

        // Kilau tipis di bagian atas
        var shineGO = new GameObject("Shine", typeof(RectTransform));
        shineGO.transform.SetParent(btnGO.transform, false);
        var shineRT = (RectTransform)shineGO.transform;
        shineRT.anchorMin = new Vector2(0f, 0.5f);
        shineRT.anchorMax = new Vector2(1f, 1f);
        shineRT.offsetMin = new Vector2(borderThickness + 3, 0f);
        shineRT.offsetMax = new Vector2(-(borderThickness + 3), -(borderThickness + 2));
        var shine = shineGO.AddComponent<Image>();
        shine.sprite = GetRoundedSprite();
        shine.type = Image.Type.Sliced;
        shine.color = new Color(1f, 0.9f, 0.6f, 0.12f);
        shine.raycastTarget = false;

        // Teks
        var txtGO = new GameObject("Text", typeof(RectTransform));
        txtGO.transform.SetParent(btnGO.transform, false);
        var txtRT = (RectTransform)txtGO.transform;
        txtRT.anchorMin = Vector2.zero;
        txtRT.anchorMax = Vector2.one;
        txtRT.offsetMin = new Vector2(8f, 2f);
        txtRT.offsetMax = new Vector2(-8f, -2f);

        var txt = txtGO.AddComponent<Text>();
        txt.text = label;
        txt.font = font;
        txt.fontStyle = FontStyle.Bold;
        txt.fontSize = fontSize;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = textColor;
        txt.raycastTarget = false;
        txt.resizeTextForBestFit = true;
        txt.resizeTextMinSize = 12;
        txt.resizeTextMaxSize = fontSize;

        var outline = txtGO.AddComponent<Outline>();
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        // Tombol
        var btn = btnGO.AddComponent<Button>();
        btn.targetGraphic = fill;
        btn.transition = Selectable.Transition.ColorTint;

        var cb = btn.colors;
        cb.normalColor = new Color(0.9f, 0.9f, 0.9f, 1f);
        cb.highlightedColor = Color.white;
        cb.pressedColor = new Color(0.65f, 0.65f, 0.65f, 1f);
        cb.selectedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
        cb.fadeDuration = 0.08f;
        btn.colors = cb;

        btn.navigation = new Navigation { mode = Navigation.Mode.None };
        btn.onClick.AddListener(onClick);

        // Simpan agar bisa disorot saat aktif
        if (!views.ContainsKey(index)) views[index] = new List<ButtonView>();
        views[index].Add(new ButtonView { border = border, fill = fill, text = txt, textOutline = outline });
    }

    private static Image CreateStretchedImage(string name, Transform parent, float inset, Sprite sprite, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);

        var img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    // Tombol yang sedang aktif tampil emas terang, yang lain coklat
    private void RefreshHighlight()
    {
        foreach (var pair in views)
        {
            bool active = pair.Key == currentIndex;
            foreach (var v in pair.Value)
            {
                if (v.border == null) continue;
                v.border.color = active ? goldBright : gold;
                v.fill.color = active ? activeFill : brownMid;
                v.text.color = active ? brownDark : textColor;
                v.textOutline.effectColor = active
                    ? new Color(1f, 0.93f, 0.6f, 0.45f)
                    : new Color(0.1f, 0.05f, 0.02f, 0.9f);
            }
        }
    }

    // Sprite kotak bersudut bulat yang dibuat lewat kode (tanpa perlu aset gambar)
    private static Sprite GetRoundedSprite()
    {
        if (roundedSprite != null) return roundedSprite;

        const int size = 64;
        const float radius = 18f;
        const float border = 20f;

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        var pixels = new Color32[size * size];
        float half = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f - half;
                float py = y + 0.5f - half;
                float dx = Mathf.Max(Mathf.Abs(px) - (half - radius), 0f);
                float dy = Mathf.Max(Mathf.Abs(py) - (half - radius), 0f);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(radius - d + 0.5f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();

        roundedSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f),
            100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        return roundedSprite;
    }
}