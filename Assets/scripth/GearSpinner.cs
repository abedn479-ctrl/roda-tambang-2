using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class GearSpinner : MonoBehaviour
{
    public enum ArahPutar { Searah, Berlawanan }

    [Header("Gir Utama (ORI)")]
    public Transform gearUtama;

    [Header("Gir Pengikut (hanya ikut berputar)")]
    public Transform gearPengikut1;
    public Transform gearPengikut2;

    [Header("Kecepatan Tiap Gir (pengali)")]
    [Tooltip("1 = normal, 2 = dua kali lebih cepat, 0.5 = setengah kecepatan, 0 = diam")]
    [Min(0f)] public float pengaliUtama = 1f;
    [Min(0f)] public float pengaliPengikut1 = 1f;
    [Min(0f)] public float pengaliPengikut2 = 1f;

    [Header("Arah Putaran")]
    [Tooltip("Searah = putaran normal, Berlawanan = dibalik")]
    public ArahPutar arahGearUtama = ArahPutar.Searah;
    public ArahPutar arahPengikut1 = ArahPutar.Berlawanan;
    public ArahPutar arahPengikut2 = ArahPutar.Berlawanan;

    [Header("Pengaturan Putaran")]
    public Vector3 sumbuPutar = Vector3.up;
    public float kecepatanDasar = 30f;
    public float bantuanPerKlik = 120f;
    public float kecepatanMaks = 600f;
    public float peredaman = 2f;

    [Header("Mulai")]
    [Tooltip("Jika aktif, gir langsung berputar saat Play tanpa perlu klik dulu")]
    public bool mulaiOtomatis = true;

    [Header("Input")]
    [Tooltip("Dimatikan otomatis oleh ShopSystem saat shop terbuka")]
    public bool terimaKlik = true;

    // dibaca oleh script lain
    public float TotalSudut { get; private set; }
    public bool SudahMulai { get; private set; }

    float kecepatanSekarang = 0f;

    void Start()
    {
        if (mulaiOtomatis)
        {
            SudahMulai = true;
            kecepatanSekarang = kecepatanDasar;
        }
    }

    void Update()
    {
        if (KlikLayar())
        {
            if (!SudahMulai)
            {
                SudahMulai = true;
                kecepatanSekarang = kecepatanDasar;
            }
            kecepatanSekarang = Mathf.Min(kecepatanSekarang + bantuanPerKlik, kecepatanMaks);
        }

        if (!SudahMulai) return;

        kecepatanSekarang = Mathf.MoveTowards(kecepatanSekarang, kecepatanDasar,
                                              peredaman * bantuanPerKlik * Time.deltaTime);

        float sudut = kecepatanSekarang * Time.deltaTime;

        // TotalSudut memakai kecepatan dasar, tidak terpengaruh pengali dan arah tiap gir
        TotalSudut += sudut;

        if (gearUtama != null)
            gearUtama.Rotate(sumbuPutar, sudut * Arah(arahGearUtama) * pengaliUtama, Space.Self);

        if (gearPengikut1 != null)
            gearPengikut1.Rotate(sumbuPutar, sudut * Arah(arahPengikut1) * pengaliPengikut1, Space.Self);

        if (gearPengikut2 != null)
            gearPengikut2.Rotate(sumbuPutar, sudut * Arah(arahPengikut2) * pengaliPengikut2, Space.Self);
    }

    float Arah(ArahPutar a)
    {
        return a == ArahPutar.Searah ? 1f : -1f;
    }

    bool KlikLayar()
    {
        if (!terimaKlik) return false;

        bool klik = false;
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) klik = true;
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) klik = true;
#else
        if (Input.GetMouseButtonDown(0)) klik = true;
#endif
        // abaikan klik yang mengenai tombol UI (misal tombol SHOP)
        if (klik && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return false;
        return klik;
    }
}