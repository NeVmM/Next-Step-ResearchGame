using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ExitButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public GameObject exitMenu;
    public GameObject darkBG;
    public Animator transitionAnimator;
    public Image exitButton; // assign the Exit Button GameObject here
    public Color normalColor = Color.white;
    public Color hoverColor = Color.black;



    public void OnPointerEnter(PointerEventData eventData)
    {
        exitButton.color = hoverColor;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        exitButton.color = normalColor;
    }

    public void Start()
    {
        //exitMenu.SetActive(false); // bs this script have been the culprit making me press 2 times before script fires! total BS!
        darkBG.SetActive(false);
    }

    public void OnStartClick()
    {
        exitMenu.SetActive(true);
        darkBG.SetActive(true);
    }
}



/*


public void OnStartClick()
{
transitionAnimator.SetTrigger("FadeIN");
StartCoroutine(QuitAfterFade());
// Optional: log a message so you can see it works in the Editor
Debug.Log("Game is quitting...");
// This will quit the application when built
Application.Quit();
}

private IEnumerator QuitAfterFade()
{
yield return new WaitForSeconds(1.5f); // wait for fade animation
    #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false; // stops Play Mode in Editor
    #else
        Application.Quit(); // quits in build
    #endif
}


*/