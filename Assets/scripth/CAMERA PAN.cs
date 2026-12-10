using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Pindahkan kamera ke beberapa titik lewat tombol UI.
/// Tiap titik bisa memakai Empty Object, dan posisi/rotasinya bisa diatur langsung di Inspector.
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

        // Hasil akhir posisi & rotasi world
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
    [Tooltip("Tambahkan tombol untuk kembali ke posisi kamera saat game dimulai")]
    public bool addStartButton = true;
    public string startButtonLabel = "Awal";
    [Tooltip("Centang: tombol Awal di paling kiri. Tidak dicentang: di paling kanan")]
    public bool startButtonFirst = true;

    [Header("Tombol UI")]
    [Tooltip("Centang agar tombol dibuat otomatis")]
    public bool autoCreateButtons = true;
    public Vector2 buttonSize = new Vector2(160, 50);
    public float buttonSpacing = 10f;
    public float bottomMargin = 30f;

    [Header("Alat Bantu Editor (klik kanan nama script -> pilih menu)")]
    [Tooltip("Nomor titik (mulai dari 0) yang dipakai oleh menu alat bantu di bawah")]
    public int editIndex = 0;

    private Coroutine moveRoutine;
    private int currentIndex = -1;
    private CameraPoint startPoint;   // posisi awal kamera, dicatat saat game mulai

    void Awake()
    {
        if (targetCamera == null) targetCamera = Camera.main;

        // Catat posisi, rotasi, dan FOV awal kamera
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
        if (autoCreateButtons) CreateButtons();

        if (snapToFirstOnStart && points.Count > 0)
        {
            var p = points[0];
            targetCamera.transform.SetPositionAndRotation(p.GetWorldPosition(), p.GetWorldRotation());
            if (p.fieldOfView > 0f) targetCamera.fieldOfView = p.fieldOfView;
            currentIndex = 0;
        }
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

    /// <summary>Kembali ke posisi awal kamera (saat game dimulai). Bisa dipanggil dari Button OnClick.</summary>
    public void MoveToStart()
    {
        StartMove(startPoint, -1);
    }

    private void StartMove(CameraPoint target, int indexAfter)
    {
        if (moveRoutine != null) StopCoroutine(moveRoutine);
        moveRoutine = StartCoroutine(MoveRoutine(target, indexAfter));
    }

    /// <summary>Opsional: tombol "Next" untuk lanjut ke titik berikutnya.</summary>
    public void MoveToNext()
    {
        if (points.Count == 0) return;
        MoveToPoint((currentIndex + 1) % points.Count);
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

    // Gizmo: titik tampil di Scene view sebagai ikon kamera + garis arah pandang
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
    //  Pembuatan tombol otomatis
    // ---------------------------------------------------------------
    private void CreateButtons()
    {
        if (FindObjectOfType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            es.AddComponent(System.Type.GetType(
                "UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem"));
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        var canvasGO = new GameObject("CameraButtonsCanvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasGO.AddComponent<GraphicRaycaster>();

        var container = new GameObject("Buttons", typeof(RectTransform));
        container.transform.SetParent(canvasGO.transform, false);
        var rt = container.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0, bottomMargin);
        rt.sizeDelta = new Vector2(0, buttonSize.y);

        var layout = container.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = buttonSpacing;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = layout.childControlHeight = false;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;

        var fitter = container.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // Tombol "Awal" di paling kiri
        if (addStartButton && startButtonFirst)
            CreateOneButton(container.transform, font, startButtonLabel, MoveToStart);

        // Tombol tiap titik
        for (int i = 0; i < points.Count; i++)
        {
            int index = i;
            string label = string.IsNullOrEmpty(points[i].label) ? "Titik " + (i + 1) : points[i].label;
            CreateOneButton(container.transform, font, label, () => MoveToPoint(index));
        }

        // Tombol "Awal" di paling kanan
        if (addStartButton && !startButtonFirst)
            CreateOneButton(container.transform, font, startButtonLabel, MoveToStart);
    }

    private void CreateOneButton(Transform parent, Font font, string label, UnityEngine.Events.UnityAction onClick)
    {
        var btnGO = new GameObject("Btn_" + label, typeof(RectTransform));
        btnGO.transform.SetParent(parent, false);
        btnGO.GetComponent<RectTransform>().sizeDelta = buttonSize;

        var img = btnGO.AddComponent<Image>();
        img.color = new Color(0.12f, 0.12f, 0.12f, 0.85f);

        var btn = btnGO.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);

        var txtGO = new GameObject("Text", typeof(RectTransform));
        txtGO.transform.SetParent(btnGO.transform, false);
        var txtRT = txtGO.GetComponent<RectTransform>();
        txtRT.anchorMin = Vector2.zero;
        txtRT.anchorMax = Vector2.one;
        txtRT.offsetMin = txtRT.offsetMax = Vector2.zero;

        var txt = txtGO.AddComponent<Text>();
        txt.text = string.IsNullOrEmpty(label) ? "Awal" : label;
        txt.font = font;
        txt.fontSize = 22;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = Color.white;
    }
}