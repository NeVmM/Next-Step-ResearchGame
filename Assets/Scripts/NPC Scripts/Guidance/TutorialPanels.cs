using UnityEngine;
using UnityEngine.UI;

public class TutorialPanels : MonoBehaviour
{
    public GameObject[] panels;
    public Button nextButton;
    public Button backButton;

    int index;

    void Awake()
    {
        Debug.Log("Tutorial Awake on: " + gameObject.name);
        nextButton.onClick.AddListener(Next);
        backButton.onClick.AddListener(Back);
    }

    void OnEnable()
    {
        TutorialState.Shown = true; // <-- add this
        index = 0;
        Debug.Log("Tutorial OnEnable, showing panel " + index);
        Show();
        Time.timeScale = 0f;
    }

    void OnDisable()
    {
        Time.timeScale = 1f;
    }

    void Next()
    {
        Debug.Log("Next pressed, index = " + index);
        if (index >= panels.Length - 1)
        {
            gameObject.SetActive(false);
            return;
        }
        index++;
        Show();
    }

    void Back()
    {
        if (index <= 0) return;
        index--;
        Show();
    }

    void Show()
    {
        for (int i = 0; i < panels.Length; i++)
            panels[i].SetActive(i == index);

        backButton.gameObject.SetActive(index > 0);
    }

    public static class TutorialState
    {
        public static bool Shown;
    }
}