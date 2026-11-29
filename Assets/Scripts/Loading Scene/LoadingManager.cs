using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;

public class LoadingManager : MonoBehaviour
{
    public Slider loadingBar;
    public Animator transitionAnimator;



    void Start()
    {
        StartCoroutine(LoadLevel());
    }

    IEnumerator LoadLevel()
    {
        AsyncOperation operation = SceneManager.LoadSceneAsync("NoReplace");
        operation.allowSceneActivation = false;

        float displayedProgress = 0f;

        while (!operation.isDone)
        {
            // Unity's real loading progress (0 to 1)
            float targetProgress = Mathf.Clamp01(operation.progress / 0.9f);

            // Smoothly move the slider toward the real progress
            displayedProgress = Mathf.MoveTowards(
                displayedProgress,
                targetProgress,
                Time.deltaTime * 0.20f   // Change this speed, lower the slower, higher the faster
            );

            loadingBar.value = displayedProgress * 100f;

            // Only activate when BOTH are finished
            if (displayedProgress >= 1f && operation.progress >= 0.9f)
            {
                transitionAnimator.SetTrigger("LoadingFadeIN");

                yield return new WaitForSeconds(1.5f); // Animation duration

                operation.allowSceneActivation = true;
            }

            yield return null;
        }
    }
}