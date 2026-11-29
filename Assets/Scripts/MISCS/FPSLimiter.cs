using UnityEngine;

public class FPSLimiter : MonoBehaviour
{
    [Range(1, 240)]
    public int FPS = 60;

    void Awake()
    {
        QualitySettings.vSyncCount = 0; // disable V-Sync
        Application.targetFrameRate = FPS; // use inspector value
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
    }
}
