using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class CoinManager : MonoBehaviour
{
    [Header("Sumber Putaran")]
    [Tooltip("Boleh lebih dari satu. Kosongkan untuk mencari semua GearSpinner di scene secara otomatis")]
    public GearSpinner[] sumberGir;

    [Header("Pengaturan Coin")]
    [Tooltip("Derajat putaran gir untuk mendapat 1 hasil coin")]
    public float derajatPerCoin = 360f;
    [Tooltip("Jumlah coin tiap 360 derajat (diubah otomatis oleh ShopSystem saat equip)")]
    public int coinPerPutaran = 1;
    public int totalCoin = 0;

    [Header("UI")]
    public TMP_Text coinText;           // CoinText di Canvas utama
    [Tooltip("Teks coin di Canvas 2 / shop (opsional)")]
    public TMP_Text coinTextShop;
    public string formatTeks = "Coin: {0}";
    public RectTransform popupTemplate; // objek CoinPopup (dipakai sebagai contoh)

    [Header("Popup +1 Coin")]
    public float durasiPopup = 1f;
    public float naikPopup = 80f;
    [Tooltip("Area acak kemunculan popup, relatif dari posisi awal CoinPopup")]
    public Vector2 areaAcak = new Vector2(300f, 150f);

    float[] sudutTerhitung;

    void Start()
    {
        // kalau daftar kosong, cari semua GearSpinner di scene (termasuk yang nonaktif)
        if (sumberGir == null || sumberGir.Length == 0)
            sumberGir = FindObjectsByType<GearSpinner>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        // buang slot kosong
        var daftar = new List<GearSpinner>();
        foreach (var s in sumberGir) if (s != null) daftar.Add(s);
        sumberGir = daftar.ToArray();

        // catat posisi putaran awal tiap sumber
        sudutTerhitung = new float[sumberGir.Length];
        for (int i = 0; i < sumberGir.Length; i++)
            sudutTerhitung[i] = sumberGir[i].TotalSudut;

        if (popupTemplate != null) popupTemplate.gameObject.SetActive(false);

        if (GetComponentInParent<Canvas>() != null)
            Debug.LogWarning("CoinManager berada di dalam Canvas. Pindahkan ke objek yang selalu aktif (misal GameManager), " +
                             "karena Canvas dimatikan saat masuk shop dan coin akan berhenti.");

        PerbaruiTeks();
    }

    void Update()
    {
        if (sumberGir == null || derajatPerCoin <= 0f) return;

        for (int i = 0; i < sumberGir.Length; i++)
        {
            if (sumberGir[i] == null) continue;

            // tiap sumber dihitung terpisah
            while (sumberGir[i].TotalSudut - sudutTerhitung[i] >= derajatPerCoin)
            {
                sudutTerhitung[i] += derajatPerCoin;
                TambahCoin(coinPerPutaran);
            }
        }
    }

    public void TambahCoin(int jumlah)
    {
        totalCoin += jumlah;
        PerbaruiTeks();
        MunculkanPopup(jumlah);
    }

    // dipakai ShopSystem untuk membeli gir
    public bool Belanja(int harga)
    {
        if (totalCoin < harga) return false;
        totalCoin -= harga;
        PerbaruiTeks();
        return true;
    }

    void PerbaruiTeks()
    {
        string s = string.Format(formatTeks, totalCoin);
        if (coinText != null) coinText.text = s;
        if (coinTextShop != null) coinTextShop.text = s;
    }

    void MunculkanPopup(int jumlah)
    {
        if (popupTemplate == null) return;

        // jangan buat popup kalau canvas-nya sedang tersembunyi (misal saat shop terbuka)
        if (!popupTemplate.parent.gameObject.activeInHierarchy) return;

        RectTransform p = Instantiate(popupTemplate, popupTemplate.parent);
        p.gameObject.SetActive(true);

        Vector2 awal = popupTemplate.anchoredPosition;
        p.anchoredPosition = awal + new Vector2(
            Random.Range(-areaAcak.x, areaAcak.x),
            Random.Range(-areaAcak.y, areaAcak.y));

        TMP_Text teks = p.GetComponent<TMP_Text>();
        if (teks != null) teks.text = "+" + jumlah + " Coin";

        // popup menganimasikan dirinya sendiri, tidak bergantung pada CoinManager
        PopupCoin anim = p.gameObject.AddComponent<PopupCoin>();
        anim.Mulai(durasiPopup, naikPopup);
    }
}

// Dipasang otomatis pada tiap popup "+1 Coin" oleh CoinManager (tidak perlu dipasang manual)
public class PopupCoin : MonoBehaviour
{
    float durasi = 1f;
    float naik = 80f;
    float t = 0f;
    Vector2 mulai;
    RectTransform rt;
    CanvasGroup cg;

    public void Mulai(float durasiPopup, float naikPopup)
    {
        durasi = Mathf.Max(0.01f, durasiPopup);
        naik = naikPopup;
        rt = (RectTransform)transform;
        mulai = rt.anchoredPosition;
        cg = GetComponent<CanvasGroup>();
        if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();
        cg.alpha = 1f;
    }

    void Update()
    {
        if (rt == null) return;

        t += Time.unscaledDeltaTime;
        float k = Mathf.Clamp01(t / durasi);
        rt.anchoredPosition = mulai + Vector2.up * (naik * k);
        cg.alpha = 1f - k;

        if (t >= durasi) Destroy(gameObject);
    }

    // kalau canvas dimatikan (misal masuk shop), popup langsung dihapus supaya tidak membeku
    void OnDisable()
    {
        Destroy(gameObject);
    }
}