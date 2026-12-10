using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

public class CartMover : MonoBehaviour
{
    public enum ModeGabung { Jumlah, Terbesar }

    [Header("Sumber Putaran (gir yang berputar)")]
    [Tooltip("Isi dengan gir-gir (1 ORI, 2 ORI, ... 10 ORI). Boleh lebih dari satu. Kosongkan untuk dicari otomatis")]
    public Transform[] sumberGir;
    [Tooltip("Terbesar = hanya gir yang paling cepat berputar yang dipakai. Jumlah = putaran semua gir dijumlahkan")]
    public ModeGabung modeGabung = ModeGabung.Terbesar;

    [Header("Gerak Cart")]
    public Vector3 arahGerak = Vector3.right;   // sumbu X
    public float jarak = 5f;                    // jarak dari posisi awal ke ujung
    [Tooltip("Derajat putaran gir untuk cart menempuh satu arah (360 = 1 putaran penuh)")]
    public float derajatPerSatuArah = 360f;
    [Tooltip("Pengali kecepatan cart (diubah otomatis oleh ShopSystem sesuai gir yang di-equip)")]
    public float pengaliGerak = 1f;
    [Tooltip("Centang kalau arah gerak mengikuti sumbu lokal cart / induknya")]
    public bool pakaiLokal = false;
    [Tooltip("Jeda (detik) saat cart sampai di ujung sebelum berbalik")]
    public float jedaDiUjung = 0f;

    Vector3 posisiAwal;
    float posisiSepanjangJalur = 0f;   // 0 = posisi awal, jarak = ujung
    int arah = 1;                      // 1 = maju, -1 = kembali
    Quaternion[] rotasiSebelumnya;
    float sisaJeda = 0f;

    void Start()
    {
        posisiAwal = pakaiLokal ? transform.localPosition : transform.position;

        // kalau daftar kosong, cari semua gir bernama "1 ORI", "2 ORI", ... (termasuk yang nonaktif)
        if (sumberGir == null || sumberGir.Length == 0)
        {
            var hasil = new List<Transform>();
            var semua = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var t in semua)
            {
                if (Regex.IsMatch(t.name, @"^\s*\d+\s*ORI\s*$", RegexOptions.IgnoreCase))
                    hasil.Add(t);
            }
            sumberGir = hasil.ToArray();
        }

        // buang slot kosong
        var daftar = new List<Transform>();
        foreach (var s in sumberGir) if (s != null) daftar.Add(s);
        sumberGir = daftar.ToArray();

        // catat rotasi awal tiap gir
        rotasiSebelumnya = new Quaternion[sumberGir.Length];
        for (int i = 0; i < sumberGir.Length; i++)
            rotasiSebelumnya[i] = sumberGir[i].localRotation;

        Debug.Log("CartMover: " + sumberGir.Length + " gir dipakai sebagai sumber putaran.");
    }

    void Update()
    {
        if (sumberGir == null || derajatPerSatuArah <= 0f || jarak <= 0f) return;

        // hitung seberapa jauh gir berputar sejak frame lalu
        float selisihSudut = 0f;
        for (int i = 0; i < sumberGir.Length; i++)
        {
            var t = sumberGir[i];
            if (t == null) continue;

            Quaternion sekarang = t.localRotation;

            // gir yang sedang disembunyikan tidak dihitung
            if (!t.gameObject.activeInHierarchy)
            {
                rotasiSebelumnya[i] = sekarang;
                continue;
            }

            float d = Quaternion.Angle(rotasiSebelumnya[i], sekarang);
            rotasiSebelumnya[i] = sekarang;

            if (modeGabung == ModeGabung.Jumlah) selisihSudut += d;
            else selisihSudut = Mathf.Max(selisihSudut, d);
        }

        if (sisaJeda > 0f)
        {
            sisaJeda -= Time.deltaTime;
            return;
        }

        float gerak = selisihSudut / derajatPerSatuArah * jarak * pengaliGerak;

        // gerak bisa melewati ujung; pantulkan sisanya supaya tetap mulus
        while (gerak > 0f)
        {
            float sisaJalur = (arah == 1) ? (jarak - posisiSepanjangJalur) : posisiSepanjangJalur;

            if (gerak < sisaJalur)
            {
                posisiSepanjangJalur += arah * gerak;
                gerak = 0f;
            }
            else
            {
                posisiSepanjangJalur = (arah == 1) ? jarak : 0f;
                gerak -= sisaJalur;
                arah = -arah;                 // berbalik arah
                if (jedaDiUjung > 0f) { sisaJeda = jedaDiUjung; break; }
            }
        }

        Vector3 offset = arahGerak.normalized * posisiSepanjangJalur;
        if (pakaiLokal) transform.localPosition = posisiAwal + offset;
        else transform.position = posisiAwal + offset;
    }
}