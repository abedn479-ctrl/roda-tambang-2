using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ShopSystem : MonoBehaviour
{
    [System.Serializable]
    public class ItemGir
    {
        public string nama = "Gir";
        [Tooltip("Gir yang tampil di area shop (Camera 2). Kosongkan kalau mau pakai posisi grid otomatis")]
        public Transform girShop;
        [Tooltip("Paket gir di game utama (lv1, lv 2, ... lv 10). Kosongkan untuk dicari otomatis lewat nama")]
        public Transform paket;
        [Tooltip("Otomatis diambil dari dalam paket (n ORI). Kosongkan saja")]
        public Transform girUtama;
        [Tooltip("Otomatis diambil dari dalam paket (n KECIL). Kosongkan saja")]
        public Transform girKecil;
        [Tooltip("Otomatis diambil dari dalam paket (n BESAR). Kosongkan saja")]
        public Transform girBesar;
        public int harga = 100;
        [Tooltip("Coin yang dihasilkan tiap 360 derajat")]
        public int coinPerPutaran = 1;
        [Tooltip("Pengali kecepatan cart saat gir ini dipakai")]
        public float pengaliCart = 1f;

        [HideInInspector] public bool dimiliki;
        [HideInInspector] public Button tombol;
        [HideInInspector] public TMP_Text label;
        [HideInInspector] public Image latar;
    }

    [Header("Kamera")]
    public Camera kameraUtama;     // Main Camera
    public Camera kameraShop;      // Camera 2

    [Header("Canvas")]
    public Canvas canvasUtama;     // Canvas 1 (tombol SHOP, CoinText, CoinPopup)
    public Canvas canvasShop;      // Canvas 2 (tampilan shop)

    [Header("Referensi")]
    public GearSpinner gearSpinner;
    public CoinManager coinManager;
    public CartMover cartMover;
    [Tooltip("Tombol SHOP di Canvas 1")]
    public Button shopButton;
    [Tooltip("Tombol BACK di Canvas 2. Kosongkan kalau belum punya, nanti dibuat otomatis")]
    public Button tombolKembali;
    [Tooltip("Teks coin di Canvas 2 (opsional)")]
    public TMP_Text teksCoinShop;

    [Header("Isi Otomatis (opsional)")]
    [Tooltip("Kalau diisi, paket lv dicari hanya di dalam objek ini. Kosongkan = cari di seluruh scene")]
    public Transform indukGirUtama;
    [Tooltip("Objek induk dari 10 gir di area shop (misal 'gir dijual'), urut sesuai level")]
    public Transform indukGirShop;

    [Header("Daftar Gir (level 1 sampai 10)")]
    public ItemGir[] daftarGir;

    [Header("Tampilan Tombol BUY")]
    public Vector2 ukuranTombol = new Vector2(300f, 100f);
    public float ukuranFont = 46f;
    [Tooltip("Jarak tombol di bawah gir (piksel layar)")]
    public float jarakBawahPx = 140f;
    public Color warnaBeli = new Color(0.10f, 0.55f, 0.20f, 0.95f);
    public Color warnaKurang = new Color(0.50f, 0.15f, 0.15f, 0.95f);
    public Color warnaMiliki = new Color(0.25f, 0.30f, 0.45f, 0.95f);
    public Color warnaTerpakai = new Color(0.15f, 0.40f, 0.80f, 0.95f);

    [Header("Posisi Grid Cadangan (dipakai jika Gir Shop kosong)")]
    public float gridXMin = 0.15f;
    public float gridXMax = 0.86f;
    [Tooltip("Posisi tombol baris atas (0 = bawah layar, 1 = atas layar)")]
    public float gridYBaris1 = 0.50f;
    public float gridYBaris2 = 0.15f;

    [Header("Beli & Equip")]
    public bool otomatisEquipSaatBeli = true;
    [Tooltip("Paket baru dipindah ke posisi paket lama saat di-equip. Biarkan mati kalau semua paket lv sudah di posisi yang sama")]
    public bool samakanPosisi = false;

    bool shopTerbuka = false;
    int indexEquip = 0;
    int indexPesan = -1;
    float sisaPesan = 0f;
    float timerLabel = 0f;

    Canvas CanvasTombol { get { return canvasShop != null ? canvasShop : canvasUtama; } }

    // ---------- Setup ----------
    void Reset()
    {
        daftarGir = BuatDefault();
        gearSpinner = GetComponent<GearSpinner>();
        coinManager = GetComponent<CoinManager>();
    }

    static ItemGir[] BuatDefault()
    {
        int[] harga = { 0, 50, 150, 300, 600, 1000, 1600, 2500, 4000, 6000 };
        int[] coin = { 1, 2, 3, 4, 6, 8, 10, 13, 16, 20 };
        float[] cart = { 1f, 1.15f, 1.3f, 1.5f, 1.7f, 1.9f, 2.1f, 2.4f, 2.7f, 3f };

        var arr = new ItemGir[10];
        for (int i = 0; i < arr.Length; i++)
        {
            arr[i] = new ItemGir();
            arr[i].nama = "Gir " + (i + 1);
            arr[i].harga = harga[i];
            arr[i].coinPerPutaran = coin[i];
            arr[i].pengaliCart = cart[i];
        }
        return arr;
    }

    void Awake()
    {
        if (daftarGir == null || daftarGir.Length == 0) daftarGir = BuatDefault();

        if (gearSpinner == null) gearSpinner = FindFirstObjectByType<GearSpinner>();
        if (coinManager == null) coinManager = FindFirstObjectByType<CoinManager>();
        if (cartMover == null) cartMover = FindFirstObjectByType<CartMover>();
        if (kameraUtama == null) kameraUtama = Camera.main;

        IsiOtomatis();
    }

    void IsiOtomatis()
    {
        // gir shop: anak-anak dari indukGirShop (kecuali yang bernama KECIL / BESAR)
        if (indukGirShop != null)
        {
            var daftar = new List<Transform>();
            foreach (Transform c in indukGirShop)
            {
                string n = c.name.ToUpper();
                if (n.Contains("KECIL") || n.Contains("BESAR")) continue;
                daftar.Add(c);
            }
            for (int i = 0; i < daftarGir.Length && i < daftar.Count; i++)
                if (daftarGir[i].girShop == null) daftarGir[i].girShop = daftar[i];
        }

        for (int i = 0; i < daftarGir.Length; i++)
        {
            int n = i + 1;
            var g = daftarGir[i];

            // paket gir: objek bernama "lv1", "lv 2", ... "lv 10"
            if (g.paket == null) g.paket = CariPaket(n);

            // ORI / KECIL / BESAR diambil dari dalam paket
            if (g.paket != null)
            {
                foreach (var t in g.paket.GetComponentsInChildren<Transform>(true))
                {
                    if (t == g.paket) continue;
                    string nm = t.name.ToUpper();
                    if (nm.Contains("KECIL")) { if (g.girKecil == null) g.girKecil = t; }
                    else if (nm.Contains("BESAR")) { if (g.girBesar == null) g.girBesar = t; }
                    else if (nm.Contains("ORI")) { if (g.girUtama == null) g.girUtama = t; }
                }
            }

            // gir level 1 = gir yang sudah terpasang di GearSpinner
            if (i == 0 && gearSpinner != null)
            {
                if (g.girUtama == null) g.girUtama = gearSpinner.gearUtama;
                if (g.girKecil == null) g.girKecil = gearSpinner.gearPengikut1;
                if (g.girBesar == null) g.girBesar = gearSpinner.gearPengikut2;
            }
        }
    }

    Transform CariPaket(int n)
    {
        string target = "lv" + n;
        Transform[] semua = indukGirUtama != null
            ? indukGirUtama.GetComponentsInChildren<Transform>(true)
            : FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (var t in semua)
        {
            if (t.name.Replace(" ", "").Equals(target, System.StringComparison.OrdinalIgnoreCase))
                return t;
        }
        return null;
    }

    void Start()
    {
        Canvas cs = CanvasTombol;
        if (cs == null)
        {
            Debug.LogError("ShopSystem: Canvas Shop (Canvas 2) belum diisi!");
            enabled = false;
            return;
        }

        // tombol BACK otomatis kalau belum ada
        if (tombolKembali == null)
        {
            TMP_Text t; Image im;
            tombolKembali = BuatTombolUI("BACK", cs.transform, new Vector2(0f, 1f),
                                         new Vector2(200f, -80f), new Vector2(260f, 90f), out t, out im);
            t.text = "BACK";
            im.color = new Color(0f, 0f, 0f, 0.65f);
        }

        // tombol BUY untuk semua gir
        for (int i = 0; i < daftarGir.Length; i++)
        {
            var g = daftarGir[i];
            g.dimiliki = (i == 0);   // gir level 1 dimiliki dari awal

            if (g.tombol == null)    // buat hanya kalau belum ada di Hierarchy
                g.tombol = BuatTombolUI("BUY_" + g.nama, cs.transform, new Vector2(0.5f, 0.5f),
                                        Vector2.zero, ukuranTombol, out g.label, out g.latar);
            int idx = i;
            g.tombol.onClick.AddListener(() => KlikGir(idx));
            g.tombol.gameObject.SetActive(false);
        }

        if (shopButton != null) shopButton.onClick.AddListener(BukaShop);
        tombolKembali.onClick.AddListener(TutupShop);

        AturTampilan(false);
        Equip(0);
    }

    // ---------- Buat tombol di Hierarchy (saat tidak Play) ----------
    [ContextMenu("Buat Tombol di Hierarchy")]
    void BuatTombolDiEditor()
    {
#if UNITY_EDITOR
        Canvas cs = CanvasTombol;
        if (Application.isPlaying || cs == null || daftarGir == null) return;
        UnityEditor.Undo.RecordObject(this, "Buat Tombol");

        if (tombolKembali == null)
        {
            TMP_Text t; Image im;
            tombolKembali = BuatTombolUI("BACK", cs.transform, new Vector2(0f, 1f),
                                         new Vector2(200f, -80f), new Vector2(260f, 90f), out t, out im);
            t.text = "BACK";
            UnityEditor.Undo.RegisterCreatedObjectUndo(tombolKembali.gameObject, "Buat Tombol");
        }

        for (int i = 0; i < daftarGir.Length; i++)
        {
            var g = daftarGir[i];
            if (g.tombol != null) continue;

            var posisi = new Vector2((i % 5 - 2) * 320f, i < 5 ? 0f : -150f);
            g.tombol = BuatTombolUI("BUY_" + g.nama, cs.transform, new Vector2(0.5f, 0.5f),
                                    posisi, ukuranTombol, out g.label, out g.latar);
            g.label.text = "BUY " + g.harga;
            UnityEditor.Undo.RegisterCreatedObjectUndo(g.tombol.gameObject, "Buat Tombol");
        }

        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }

    // ---------- Buka / tutup shop ----------
    public void BukaShop()
    {
        if (shopTerbuka) return;
        shopTerbuka = true;
        AturTampilan(true);
        PosisikanTombol();
        PerbaruiSemuaLabel();
    }

    public void TutupShop()
    {
        if (!shopTerbuka) return;
        shopTerbuka = false;
        AturTampilan(false);
    }

    // kamera + canvas berganti bersamaan
    void AturTampilan(bool buka)
    {
        if (kameraUtama != null)
        {
            kameraUtama.enabled = !buka;
            var al = kameraUtama.GetComponent<AudioListener>();
            if (al != null) al.enabled = !buka;
        }
        if (kameraShop != null)
        {
            kameraShop.enabled = buka;
            var al = kameraShop.GetComponent<AudioListener>();
            if (al != null) al.enabled = buka;
        }

        if (canvasUtama != null) canvasUtama.gameObject.SetActive(!buka);
        if (canvasShop != null) canvasShop.gameObject.SetActive(buka);

        // klik layar tidak memutar gir saat shop terbuka
        if (gearSpinner != null) gearSpinner.terimaKlik = !buka;

        foreach (var g in daftarGir)
            if (g.tombol != null) g.tombol.gameObject.SetActive(buka);
    }

    void Update()
    {
        if (!shopTerbuka) return;

        if (sisaPesan > 0f) sisaPesan -= Time.unscaledDeltaTime;

        timerLabel -= Time.unscaledDeltaTime;
        if (timerLabel <= 0f)
        {
            timerLabel = 0.15f;
            PerbaruiSemuaLabel();
            if (teksCoinShop != null && coinManager != null)
                teksCoinShop.text = string.Format(coinManager.formatTeks, coinManager.totalCoin);
        }
    }

    void LateUpdate()
    {
        if (shopTerbuka) PosisikanTombol();
    }

    // ---------- Pembuat tombol ----------
    Button BuatTombolUI(string nama, Transform parent, Vector2 anchor, Vector2 posisi, Vector2 ukuran,
                        out TMP_Text teks, out Image latar)
    {
        var go = new GameObject(nama, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);

        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.anchoredPosition = posisi;
        rt.sizeDelta = ukuran;

        latar = go.GetComponent<Image>();
        latar.color = new Color(0f, 0f, 0f, 0.65f);

        var btn = go.GetComponent<Button>();
        btn.targetGraphic = latar;

        var tgo = new GameObject("Teks", typeof(RectTransform));
        tgo.transform.SetParent(go.transform, false);
        var trt = (RectTransform)tgo.transform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = trt.offsetMax = Vector2.zero;

        teks = tgo.AddComponent<TextMeshProUGUI>();
        teks.alignment = TextAlignmentOptions.Center;
        teks.fontSize = ukuranFont;
        teks.color = Color.white;
        teks.raycastTarget = false;

        return btn;
    }

    // ---------- Posisi tombol BUY di bawah tiap gir ----------
    void PosisikanTombol()
    {
        Canvas c = CanvasTombol;
        if (c == null || kameraShop == null) return;

        var cr = (RectTransform)c.transform;
        Camera uiCam = c.renderMode == RenderMode.ScreenSpaceOverlay ? null : c.worldCamera;

        for (int i = 0; i < daftarGir.Length; i++)
        {
            var g = daftarGir[i];
            if (g.tombol == null) continue;

            Vector2 layar;
            if (g.girShop != null)
            {
                Vector3 sp = kameraShop.WorldToScreenPoint(g.girShop.position);
                layar = new Vector2(sp.x, sp.y - jarakBawahPx);
            }
            else
            {
                // cadangan: grid 2 baris x 5 kolom
                int kolom = i % 5;
                int baris = i / 5;
                float fx = Mathf.Lerp(gridXMin, gridXMax, kolom / 4f);
                float fy = baris == 0 ? gridYBaris1 : gridYBaris2;
                layar = new Vector2(fx * Screen.width, fy * Screen.height);
            }

            Vector2 lokal;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(cr, layar, uiCam, out lokal);
            ((RectTransform)g.tombol.transform).anchoredPosition = lokal;
        }
    }

    // ---------- Beli & Equip ----------
    void KlikGir(int i)
    {
        var g = daftarGir[i];

        if (!g.dimiliki)
        {
            if (coinManager != null && coinManager.Belanja(g.harga))
            {
                g.dimiliki = true;
                if (otomatisEquipSaatBeli) Equip(i);
                else PerbaruiSemuaLabel();
            }
            else
            {
                indexPesan = i;
                sisaPesan = 1f;
                PerbaruiSemuaLabel();
            }
        }
        else if (i != indexEquip)
        {
            Equip(i);
        }
    }

    void Equip(int i)
    {
        var baru = daftarGir[i];
        var lama = daftarGir[indexEquip];

        // 1) sembunyikan SEMUA paket gir (lv1 sampai lv10)
        foreach (var g in daftarGir)
        {
            if (g.paket != null)
            {
                g.paket.gameObject.SetActive(false);
            }
            else
            {
                // tanpa paket: sembunyikan gir ORI & KECIL saja (BESAR dipakai bersama)
                if (g.girUtama != null) g.girUtama.gameObject.SetActive(false);
                if (g.girKecil != null) g.girKecil.gameObject.SetActive(false);
            }
        }

        // 2) tampilkan HANYA gir yang dipakai
        if (baru.paket != null)
        {
            if (samakanPosisi && lama.paket != null && lama.paket != baru.paket)
                baru.paket.position = lama.paket.position;
            baru.paket.gameObject.SetActive(true);
        }
        else
        {
            if (baru.girUtama != null) baru.girUtama.gameObject.SetActive(true);
            if (baru.girKecil != null) baru.girKecil.gameObject.SetActive(true);
        }

        // 3) ganti gir yang diputar, hasil coin, dan kecepatan cart
        if (gearSpinner != null)
        {
            if (baru.girUtama != null) gearSpinner.gearUtama = baru.girUtama;
            if (baru.girKecil != null) gearSpinner.gearPengikut1 = baru.girKecil;
            if (baru.girBesar != null) gearSpinner.gearPengikut2 = baru.girBesar;
        }
        if (coinManager != null) coinManager.coinPerPutaran = baru.coinPerPutaran;
        if (cartMover != null) cartMover.pengaliGerak = baru.pengaliCart;

        indexEquip = i;
        PerbaruiSemuaLabel();
    }

    // ---------- Teks & warna tombol ----------
    void PerbaruiSemuaLabel()
    {
        int coin = coinManager != null ? coinManager.totalCoin : 0;

        for (int i = 0; i < daftarGir.Length; i++)
        {
            var g = daftarGir[i];
            if (g.label == null || g.latar == null) continue;

            if (i == indexPesan && sisaPesan > 0f)
            {
                g.label.text = "Coin kurang!";
                g.latar.color = warnaKurang;
            }
            else if (i == indexEquip)
            {
                g.label.text = "EQUIPPED";
                g.latar.color = warnaTerpakai;
            }
            else if (g.dimiliki)
            {
                g.label.text = "EQUIP";
                g.latar.color = warnaMiliki;
            }
            else
            {
                g.label.text = "BUY " + g.harga;
                g.latar.color = coin >= g.harga ? warnaBeli : warnaKurang;
            }
        }
    }
}
