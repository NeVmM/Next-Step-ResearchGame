using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ExitToDesktopButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    //public GameObject exittodesktopMenu;
    public GameObject darkBG;
    public Animator transitionAnimator;
    public Image exittodesktopButton; // assign the Exit Button GameObject here
    public Color normalColor = Color.white;
    public Color hoverColor = Color.black;




    public void OnPointerEnter(PointerEventData eventData)
    {
        exittodesktopButton.color = hoverColor;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        exittodesktopButton.color = normalColor;
    }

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
}
