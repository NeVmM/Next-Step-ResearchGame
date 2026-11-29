using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class SceneTransition : MonoBehaviour
{
    public Animator transitionAnimator;   // attach your transition screen Animator
    public float transitionTime = 1.5f;   // match this to your animation length

    // Call this when you want to change scenes
    public void LoadScene(string sceneName)
    {
        StartCoroutine(PlayTransitionAndLoad(sceneName));
    }

    private IEnumerator PlayTransitionAndLoad(string sceneName)
    {
        // Play the transition animation
        transitionAnimator.SetTrigger("FadeIN");

        // Wait for the animation to finish
        yield return new WaitForSeconds(transitionTime);

        // Load the new scene
        SceneManager.LoadScene(sceneName);
    }
}
