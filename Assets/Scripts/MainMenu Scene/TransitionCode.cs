using UnityEngine;

public class SceneTransitionManager : MonoBehaviour
{
    public Animator transitionAnimator;

    void Start()
    {
        // Play fade-in when the scene starts
        if (transitionAnimator != null)
        {
            transitionAnimator.SetTrigger("FadeOUT");
        }
    }
}
