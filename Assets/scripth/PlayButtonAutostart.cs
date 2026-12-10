using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Pasang di tombol PLAY. Saat ditekan, game langsung jalan tanpa perlu tap layar lagi.
///
/// Dua mode:
/// - SameScene : menu dan gameplay ada di satu scene (menu panel disembunyikan, gameplay diaktifkan)
/// - LoadScene : gameplay ada di scene lain (pasang juga AutoStartGameplay di scene gameplay)
///
/// PENTING: hapus event OnClick yang sudah ada di Inspector tombol PLAY,
/// karena script ini memasang listener sendiri.
/// </summary>
[RequireComponent(typeof(Button))]
public class PlayButtonAutoStart : MonoBehaviour
{
    public enum Mode { SameScene, LoadScene }

    [Header("Mode")]
    public Mode mode = Mode.SameScene;

    [Header("Mode SameScene")]
    [Tooltip("Panel menu yang berisi tombol PLAY (akan disembunyikan)")]
    public GameObject menuPanel;

    [Tooltip("Objek gameplay yang diaktifkan saat PLAY (opsional)")]
    public GameObject gameplayRoot;

    [Tooltip("Hubungkan ke fungsi mulai game kamu, mis. GameManager.StartGame")]
    public UnityEvent onGameStart;

    [Header("Mode LoadScene")]
    public string gameplaySceneName = "Gameplay";

    /// <summary>Dibaca oleh AutoStartGameplay di scene berikutnya.</summary>
    public static bool AutoStartRequested { get; private set; }

    private Button button;
    private bool pressed;

    private void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(OnPlayPressed);
    }

    private void OnDestroy()
    {
        if (button != null) button.onClick.RemoveListener(OnPlayPressed);
    }

    public void OnPlayPressed()
    {
        if (pressed) return; // cegah klik ganda
        pressed = true;

        AutoStartRequested = true;
        Time.timeScale = 1f; // pastikan game tidak ter-pause

        // Lepas fokus UI supaya klik pertama tidak "tertahan" di tombol
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);

        if (mode == Mode.LoadScene)
        {
            SceneManager.LoadScene(gameplaySceneName);
            return;
        }

        // Mode SameScene
        if (gameplayRoot != null) gameplayRoot.SetActive(true);
        if (menuPanel != null) menuPanel.SetActive(false);

        onGameStart?.Invoke();
    }
}