using UnityEngine;
using static TutorialPanels;

[RequireComponent(typeof(Collider2D))]
public class TutorialTrigger : MonoBehaviour
{
    [SerializeField] private GameObject tutorialPanels;
    [SerializeField] private string playerTag = "Player";

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag(playerTag)) return;

        if (tutorialPanels == null)
        {
            Debug.LogWarning("TutorialTrigger: tutorialPanels is not assigned.");
            return;
        }

        if (TutorialState.Shown)
        {
            Debug.Log("TutorialTrigger: TutorialState.Shown is already true, skipping.");
            return; // don't disable, so you can see it's the flag
        }

        tutorialPanels.SetActive(true);
        gameObject.SetActive(false); // one-time only
    }
}