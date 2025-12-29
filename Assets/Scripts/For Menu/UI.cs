using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;

public class UI : MonoBehaviour
{
    [Header("UI Elements")]
    public GameObject startButton;
    public GameObject exitButton;
    public GameObject aboutGameButton;
    [SerializeField] private GameObject panelAboutGame;
    private bool isAboutGameActive = false;

    [SerializeField] private float animationDuration = 0.3f;
    [SerializeField] private ParticleSystem confettiParticle;
    Vector2 startButtonOriginalPos;
    Vector2 exitButtonOriginalPos;
    Vector2 aboutButtonOriginalPos;

    Vector2 startButtonCurrentPos;
    Vector2 exitButtonCurrentPos;
    Vector2 aboutButtonCurrentPos;

    public AudioClip clickSound;

    void Start()
    {
        startButtonOriginalPos = startButton.GetComponent<RectTransform>().anchoredPosition;
        exitButtonOriginalPos = exitButton.GetComponent<RectTransform>().anchoredPosition;
        aboutButtonOriginalPos = aboutGameButton.GetComponent<RectTransform>().anchoredPosition;

        startButtonCurrentPos = startButtonOriginalPos;
        exitButtonCurrentPos = exitButtonOriginalPos;
        aboutButtonCurrentPos = aboutButtonOriginalPos;
    }

    public void StartGame()
    {
        SceneManager.LoadScene("Puzzle");
    }

    public void AboutGame()
    {
        isAboutGameActive = !isAboutGameActive;
        panelAboutGame.SetActive(isAboutGameActive);
        AudioSource.PlayClipAtPoint(clickSound, transform.position);

        if (isAboutGameActive)
        {
            PlayConfetti();
            StartCoroutine(MoveButtons());
        }
        else
        {
            PlayConfetti();
            StartCoroutine(ResetButtons());
        }
    }
    private void PlayConfetti()
    {
        if (!confettiParticle) return;

        confettiParticle.transform.position = GetBottomScreenWorldPosition();
        confettiParticle.Play();
    }

    private Vector3 GetBottomScreenWorldPosition()
    {
        Camera cam = Camera.main;

        Vector3 screenPos = new Vector3(
            Screen.width / 2f,
            0f,
            cam.nearClipPlane + 1f
        );

        return cam.ScreenToWorldPoint(screenPos);
    }



    private IEnumerator MoveButtons()
    {
        Vector2 startButtonTargetPos = startButtonOriginalPos + new Vector2(-400, 0);
        Vector2 exitButtonTargetPos = exitButtonOriginalPos + new Vector2(-400, 0);
        Vector2 aboutButtonTargetPos = aboutButtonOriginalPos + new Vector2(-400, 0);

        Vector2 startCurrent = startButton.GetComponent<RectTransform>().anchoredPosition;
        Vector2 exitCurrent = exitButton.GetComponent<RectTransform>().anchoredPosition;
        Vector2 aboutCurrent = aboutGameButton.GetComponent<RectTransform>().anchoredPosition;

        float elapsedTime = 0f;

        while (elapsedTime < animationDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsedTime / animationDuration);

            startButton.GetComponent<RectTransform>().anchoredPosition =
                Vector2.Lerp(startCurrent, startButtonTargetPos, t);
            exitButton.GetComponent<RectTransform>().anchoredPosition =
                Vector2.Lerp(exitCurrent, exitButtonTargetPos, t);
            aboutGameButton.GetComponent<RectTransform>().anchoredPosition =
                Vector2.Lerp(aboutCurrent, aboutButtonTargetPos, t);

            yield return null;
        }

        startButtonCurrentPos = startButtonTargetPos;
        exitButtonCurrentPos = exitButtonTargetPos;
        aboutButtonCurrentPos = aboutButtonTargetPos;
    }

    private IEnumerator ResetButtons()
    {
        Vector2 startCurrent = startButton.GetComponent<RectTransform>().anchoredPosition;
        Vector2 exitCurrent = exitButton.GetComponent<RectTransform>().anchoredPosition;
        Vector2 aboutCurrent = aboutGameButton.GetComponent<RectTransform>().anchoredPosition;

        float elapsedTime = 0f;

        while (elapsedTime < animationDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsedTime / animationDuration);

            startButton.GetComponent<RectTransform>().anchoredPosition =
                Vector2.Lerp(startCurrent, startButtonOriginalPos, t);
            exitButton.GetComponent<RectTransform>().anchoredPosition =
                Vector2.Lerp(exitCurrent, exitButtonOriginalPos, t);
            aboutGameButton.GetComponent<RectTransform>().anchoredPosition =
                Vector2.Lerp(aboutCurrent, aboutButtonOriginalPos, t);

            yield return null;
        }

        startButtonCurrentPos = startButtonOriginalPos;
        exitButtonCurrentPos = exitButtonOriginalPos;
        aboutButtonCurrentPos = aboutButtonOriginalPos;
    }

    public void QuitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}