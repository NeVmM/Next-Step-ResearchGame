using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GamePauseExit : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public GameObject gamepauseexitMenu;
    public GameObject darkBG;
    public Animator transitionAnimator;
    public Image gamepauseexitButton; // assign the Exit Button GameObject here
    public Color normalColor = Color.white;
    public Color hoverColor = Color.black;

    public void OnPointerEnter(PointerEventData eventData)
    {
        gamepauseexitButton.color = hoverColor;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        gamepauseexitButton.color = normalColor;
    }

    public void OnStartClick()
    {
        // Trigger the fade animation
        transitionAnimator.SetTrigger("FadeIN");

        // Start coroutine to load menu after fade
        StartCoroutine(ReturnToMainMenuAfterFade());

        Debug.Log("Returning to Main Menu...");
    }

    private IEnumerator ReturnToMainMenuAfterFade()
    {
        // Realtime so it still works if the pause menu set Time.timeScale = 0
        yield return new WaitForSecondsRealtime(1.5f);

        if (CourseAffinityManager.Instance != null)
            CourseAffinityManager.Instance.ResetAll();

        Time.timeScale = 1f; // make sure the menu isn't frozen
        SceneManager.LoadScene("Menu");
    }
}
