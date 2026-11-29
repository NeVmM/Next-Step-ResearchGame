using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class SceneSequence : MonoBehaviour
{
    [SerializeField] GameObject firstObject;
    [SerializeField] GameObject secondObject;
    [SerializeField] Button continueButton;
    [SerializeField] TMP_Text continueText;      // the text inside the button
    [SerializeField] float firstDuration = 5f;
    [SerializeField] float continueDelay = 5f;
    [SerializeField] float pulseSpeed = 2f;
    [SerializeField] float minAlpha = 0.5f;
    [SerializeField] string nextSceneName = "School";
    [SerializeField] float preloadDelay = 0f;   // try raising this if it still stutters

    AsyncOperation op;
    Coroutine pulseRoutine;
    bool canContinue;

    void Start()
    {
        firstObject.SetActive(true);
        secondObject.SetActive(false);

        // button is active but its text is invisible and it can't be clicked yet
        continueButton.interactable = false;
        SetTextAlpha(0f);
        continueButton.onClick.AddListener(OnContinueClicked);

        StartCoroutine(Sequence());
        pulseRoutine = StartCoroutine(ShowContinueButton());
    }

    IEnumerator Sequence()
    {
        // Load in the background at low priority so animations stay smooth
        Application.backgroundLoadingPriority = ThreadPriority.Low;

        if (preloadDelay > 0f)
            yield return new WaitForSeconds(preloadDelay);

        op = SceneManager.LoadSceneAsync(nextSceneName);
        op.allowSceneActivation = false;

        // wait out the remainder of the first duration
        float remaining = Mathf.Max(0f, firstDuration - preloadDelay);
        yield return new WaitForSeconds(remaining);

        firstObject.SetActive(false);
        secondObject.SetActive(true);
    }

    IEnumerator ShowContinueButton()
    {
        yield return new WaitForSeconds(continueDelay);

        continueButton.interactable = true;

        while (true)
        {
            float t = (Mathf.Sin(Time.unscaledTime * pulseSpeed) + 1f) / 2f;
            SetTextAlpha(Mathf.Lerp(minAlpha, 1f, t));
            yield return null;
        }
    }

    void OnContinueClicked()
    {
        if (canContinue) return;
        canContinue = true;

        continueButton.interactable = false;
        StopCoroutine(pulseRoutine);
        SetTextAlpha(1f);
        StartCoroutine(GoToSchool());
    }

    IEnumerator GoToSchool()
    {
        // wait until School is fully preloaded (it stops at 0.9)
        while (op.progress < 0.9f)
            yield return null;

        op.allowSceneActivation = true;
    }

    void SetTextAlpha(float a)
    {
        Color c = continueText.color;
        c.a = a;
        continueText.color = c;
    }
}