using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MenuTransitionStart : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Animator transitionAnimator;




    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (transitionAnimator != null)
        {
            // Play the fade-in animation when the scene loads
            transitionAnimator.SetTrigger("FadeIN");
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        // Example: highlight button if you want hover effects later
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        // Example: reset button color if needed
    }
}
