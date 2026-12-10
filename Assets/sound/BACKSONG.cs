using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public class BackSongMp3 : MonoBehaviour
{
    [Header("File Lagu")]
    [Tooltip("Lokasi mp3 di dalam folder Assets, contoh: Audio/lagu.mp3 (tanpa 'Assets/' di depan)")]
    public string lokasiDiAssets = "Audio/lagu.mp3";

    [Header("Pemutaran")]
    [Range(0f, 1f)] public float volume = 0.4f;
    public bool ulangTerus = true;
    [Tooltip("Lama fade-in saat lagu mulai (detik). 0 = langsung")]
    public float durasiFadeIn = 2f;

    [Header("Saat Shop Terbuka")]
    [Range(0f, 1f)] public float volumeDiShop = 0.4f;
    [Tooltip("Kosongkan untuk dicari otomatis. Hanya untuk mengetahui shop terbuka atau tidak")]
    public GearSpinner gearSpinner;

    AudioSource src;
    float mulai;
    bool siap = false;

    void Start()
    {
        if (gearSpinner == null) gearSpinner = FindFirstObjectByType<GearSpinner>();

        src = gameObject.AddComponent<AudioSource>();
        src.loop = ulangTerus;
        src.playOnAwake = false;
        src.spatialBlend = 0f;   // 2D, sama keras dari kamera utama maupun kamera shop
        src.volume = 0f;

        StartCoroutine(Muat());
    }

    IEnumerator Muat()
    {
        // 1) langsung dari folder Assets (jalan di Unity Editor)
        string path = System.IO.Path.Combine(Application.dataPath, lokasiDiAssets);

        // 2) di hasil build folder Assets tidak ada, jadi coba StreamingAssets dengan nama file yang sama
        if (!System.IO.File.Exists(path))
        {
            string alt = System.IO.Path.Combine(Application.streamingAssetsPath,
                                                System.IO.Path.GetFileName(lokasiDiAssets));
            if (System.IO.File.Exists(alt)) path = alt;
        }

        if (!System.IO.File.Exists(path))
        {
            Debug.LogError("BackSongMp3: file tidak ditemukan di '" + path +
                           "'. Cek Lokasi Di Assets (contoh: Audio/lagu.mp3), nama dan ekstensinya harus sama persis.");
            yield break;
        }

        string url = new System.Uri(path).AbsoluteUri;

        using (var req = UnityWebRequestMultimedia.GetAudioClip(url, AudioType.MPEG))
        {
            yield return req.SendWebRequest();

            if (req.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("BackSongMp3: gagal memuat '" + path + "'. " + req.error);
                yield break;
            }

            AudioClip clip = DownloadHandlerAudioClip.GetContent(req);
            if (clip == null)
            {
                Debug.LogError("BackSongMp3: file terbaca tapi tidak bisa didecode sebagai mp3.");
                yield break;
            }

            src.clip = clip;
            src.Play();
            mulai = Time.time;
            siap = true;
        }
    }

    void Update()
    {
        if (!siap || src == null) return;

        src.loop = ulangTerus;

        bool diShop = gearSpinner != null && !gearSpinner.terimaKlik;
        float target = diShop ? volumeDiShop : volume;

        if (durasiFadeIn > 0f)
            target *= Mathf.Clamp01((Time.time - mulai) / durasiFadeIn);

        src.volume = Mathf.MoveTowards(src.volume, target, Time.deltaTime);
    }
}