using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class EndGame_Yes : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Animator transitionAnimator;
    public Image endGameButton; // assign the End Game Button GameObject here
    public Color normalColor = Color.white;
    public Color hoverColor = Color.black;



    public void OnPointerEnter(PointerEventData eventData)
    {
        endGameButton.color = hoverColor;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        endGameButton.color = normalColor;
    }


    public void OnStartClick()
    {
        transitionAnimator.SetTrigger("FadeIN");

        Debug.Log("Start button clicked, transitioning to results scene...");
        StartCoroutine(LoadSceneAfterFade());

        /*SceneLoader.SceneToLoad = "SchoolDay";
        SceneManager.LoadScene("LoadingScene");*/
    }

    private IEnumerator LoadSceneAfterFade()
    {
        // Adjust wait time to match your fade animation length
        yield return new WaitForSeconds(1.15f);

        //SceneLoader.SceneToLoad = "Results";
        //SceneManager.LoadSceneAsync("LoadingScene");

        SceneManager.LoadScene("Results");
        endGameButton.color = normalColor; // Reset color after click
    }
}
