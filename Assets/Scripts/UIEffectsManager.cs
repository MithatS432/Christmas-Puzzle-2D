using UnityEngine;
using TMPro;

public class UIEffectsManager : MonoBehaviour
{
    [Header("Combo UI")]
    [SerializeField] private TextMeshProUGUI comboText;
    [SerializeField] private Animator comboAnimator;

    [Header("Bell UI")]
    [SerializeField] private Animator bellAnimator;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip comboSound;
    [SerializeField] private AudioClip completeSound;

    [Header("Combo Settings")]
    [SerializeField] private float comboTimeout = 3f;

    private int comboCount;
    private float lastMatchTime;

    private void Update()
    {
        if (comboCount > 0 && Time.time - lastMatchTime > comboTimeout)
        {
            ResetCombo();
        }
    }

    public void OnCombo(int comboCount)
    {
        if (comboCount < 3) return;
        if (comboCount % 3 != 0) return;

        comboText.gameObject.SetActive(true);

        comboText.text = $"COMBO x{comboCount}";

        comboAnimator.Play("Combo", 0, 0f);
        comboAnimator.Update(0f);

        comboAnimator.SetTrigger("Combo");

        PlaySound(comboSound);
        Invoke("DisableCombo", 1f);
    }
    public void DisableCombo()
    {
        comboText.gameObject.SetActive(false);
    }




    public void OnLevelComplete()
    {
        bellAnimator.SetTrigger("Complete");
        PlaySound(completeSound);
    }

    private void ResetCombo()
    {
        comboCount = 0;
        comboText.text = "";
    }

    private void PlaySound(AudioClip clip)
    {
        if (!clip || !audioSource) return;
        audioSource.PlayOneShot(clip);
    }
}
