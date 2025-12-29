using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class UIManager : MonoBehaviour
{
    [Header("Buttons")]
    [SerializeField] private Button pauseButton;
    [SerializeField] private Button continueButton;
    [SerializeField] private Button backButton;

    private bool isPaused = false;

    private void Awake()
    {
        pauseButton.onClick.AddListener(PauseGame);
        continueButton.onClick.AddListener(ContinueGame);
        backButton.onClick.AddListener(BackMainMenu);
    }

    private void PauseGame()
    {
        if (isPaused) return;

        Time.timeScale = 0f;
        isPaused = true;
    }

    private void ContinueGame()
    {
        if (!isPaused) return;

        Time.timeScale = 1f;
        isPaused = false;
    }

    private void BackMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("PlayerUserInterface");
    }
}
