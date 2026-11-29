using UnityEngine;
using UnityEngine.UI;

[System.Serializable]
public class FadeObject
{
    public GameObject target;   // here to drag object on
    [Range(0f, 1f)] public float minOpacity = 0.2f;
    [Range(0f, 1f)] public float maxOpacity = 1f;
    [Range(0.1f, 5f)] public float speed = 1f;
}

public class DesignOpacityChangerOvertime : MonoBehaviour
{
    [Header("Objects to Fade")]
    public FadeObject[] fadeObjects;   //shows in the inspector

    private bool[] fadingOut;

    void Start()
    {
        fadingOut = new bool[fadeObjects.Length];
        for (int i = 0; i < fadingOut.Length; i++)
            fadingOut[i] = false;
    }

    void Update()
    {
        for (int i = 0; i < fadeObjects.Length; i++)
        {
            if (fadeObjects[i].target == null) continue;

            Renderer rend = fadeObjects[i].target.GetComponent<Renderer>();
            Image img = fadeObjects[i].target.GetComponent<Image>();

            float currentAlpha = rend ? rend.material.color.a : img ? img.color.a : 1f;

            // Fade direction
            currentAlpha += (fadingOut[i] ? -1 : 1) * fadeObjects[i].speed * Time.deltaTime;

            // Clamp
            currentAlpha = Mathf.Clamp(currentAlpha, fadeObjects[i].minOpacity, fadeObjects[i].maxOpacity);

            // Flip direction at bounds
            if (Mathf.Approximately(currentAlpha, fadeObjects[i].minOpacity)) fadingOut[i] = false;
            if (Mathf.Approximately(currentAlpha, fadeObjects[i].maxOpacity)) fadingOut[i] = true;

            // Apply
            if (rend)
            {
                Color c = rend.material.color;
                c.a = currentAlpha;
                rend.material.color = c;
            }
            else if (img)
            {
                Color c = img.color;
                c.a = currentAlpha;
                img.color = c;
            }
        }
    }
}