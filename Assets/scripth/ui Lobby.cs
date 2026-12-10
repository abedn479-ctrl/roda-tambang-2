using UnityEngine;
using UnityEngine.UI;

public class GantiTampilan : MonoBehaviour
{
    [Header("Tampilan awal")]
    public GameObject canvasAwal;
    public GameObject kameraAwal;

    [Header("Tampilan setelah tombol diklik")]
    public GameObject canvasTujuan;
    public GameObject kameraTujuan;

    [Header("Tombol")]
    public Button tombolPlay;
    public Button tombolKamera;

    void Start()
    {
        canvasAwal.SetActive(true);
        kameraAwal.SetActive(true);
        canvasTujuan.SetActive(false);
        kameraTujuan.SetActive(false);

        if (tombolPlay != null) tombolPlay.onClick.AddListener(Ganti);
        if (tombolKamera != null) tombolKamera.onClick.AddListener(HilangkanCanvas);
    }

    public void Ganti()
    {
        Debug.Log("Tombol PLAY diklik");

        canvasAwal.SetActive(false);
        kameraAwal.SetActive(false);
        canvasTujuan.SetActive(true);
        kameraTujuan.SetActive(true);
    }

    public void HilangkanCanvas()
    {
        canvasTujuan.SetActive(false);
    }
}