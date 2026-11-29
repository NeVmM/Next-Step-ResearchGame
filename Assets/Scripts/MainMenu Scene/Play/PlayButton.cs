using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PlayButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Animator transitionAnimator;
    public Image playButton; // assign the Play Button GameObject here
    public Color normalColor = Color.white;
    public Color hoverColor = Color.black;



    public void OnPointerEnter(PointerEventData eventData)
    {
        playButton.color = hoverColor;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        playButton.color = normalColor;
    }


    public void OnStartClick()
    {
        transitionAnimator.SetTrigger("FadeIN");
        Debug.Log("Start button clicked, transitioning to loading scene...");
        StartCoroutine(LoadSceneAfterFade());

        /*SceneLoader.SceneToLoad = "SchoolDay";
        SceneManager.LoadScene("LoadingScene");*/
    }

    private IEnumerator LoadSceneAfterFade()
    {
        // Adjust wait time to match your fade animation length
        yield return new WaitForSeconds(1.15f);
        SceneLoader.SceneToLoad = "SchoolDay";
        SceneManager.LoadSceneAsync("LoadingScene");

        playButton.color = normalColor; // Reset color after click
    }
}
