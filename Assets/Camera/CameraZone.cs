using UnityEngine;

public class CameraZone : MonoBehaviour
{
    public Transform focusPoint;

    [Range(2f, 200f)] public float zoneZoom = 100f;
    [Range(0.1f, 5f)] public float slideTime = 2f;
    [Range(0.1f, 10f)] public float zoomSpeed = 2f;

    private CameraZoom camZoom;
    private Camera cam;
    private Transform player;
    public PlayerController playerController;
    private bool inZone = false;
    private bool restoring = false;

    private float previousZoom;

    [Header("Restore Settings")]
    [Tooltip("How close the camera must be to the player before control is handed back.")]
    public float restoreDistance = 0.5f;
    [Tooltip("Safety net: hand control back after this many seconds even if the camera never got close enough.")]
    public float restoreTimeout = 3f;

    private float restoreTimer = 0f;

    [Header("Title Card Settings")]
    public CanvasGroup titleCanvas;
    public float delayBeforeShow = 1f;
    public float displayDuration = 3f;
    public float fadeInTime = 1f;
    public float fadeOutTime = 1f;

    private float titleTimer = 0f;
    private bool titleActive = false;

    // Flags
    private bool cinematicStarted = false;   // has the cinematic begun?
    private bool restoreDone = false;        // has the camera been handed back to CameraZoom?
    private bool zoneFinished = false;       // has everything completed?

    void Start()
    {
        camZoom = Camera.main.GetComponent<CameraZoom>();
        cam = Camera.main;
        player = GameObject.FindGameObjectWithTag("Player").transform;
        playerController = player.GetComponent<PlayerController>();

        if (titleCanvas != null)
        {
            titleCanvas.alpha = 0f;
            titleCanvas.interactable = false;
            titleCanvas.blocksRaycasts = false;
            titleCanvas.gameObject.SetActive(false);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") && !cinematicStarted && !zoneFinished)
        {
            inZone = true;
            restoring = false;
            camZoom.allowFollow = false;
            camZoom.ignoreClamp = true;
            previousZoom = cam.orthographicSize;

            if (playerController != null)
            {
                playerController.SetRunAndInteractEnabled(false);
            }

            if (titleCanvas != null)
            {
                titleCanvas.gameObject.SetActive(true);
                titleCanvas.interactable = true;
                titleCanvas.blocksRaycasts = true;

                titleTimer = 0f;
                titleActive = true;
            }

            cinematicStarted = true;
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        // Ignore exits once the camera has already been handed back (or is already restoring)
        if (!other.CompareTag("Player") || !cinematicStarted || zoneFinished || restoreDone || restoring)
            return;

        BeginRestore();
    }

    void LateUpdate()
    {
        if (zoneFinished) return;
        if (!cinematicStarted) return;

        if (inZone)
        {
            // Zoom to focus point
            Vector3 targetPos = new Vector3(
                focusPoint.position.x,
                focusPoint.position.y,
                cam.transform.position.z
            );

            cam.transform.position = Vector3.Lerp(
                cam.transform.position,
                targetPos,
                Time.deltaTime / slideTime
            );

            cam.orthographicSize = Mathf.MoveTowards(
                cam.orthographicSize,
                zoneZoom,
                zoomSpeed * Time.deltaTime
            );
        }
        else if (restoring)
        {
            // Restore back to player
            Vector3 targetPos = new Vector3(
                player.position.x,
                player.position.y,
                cam.transform.position.z
            );

            cam.transform.position = Vector3.Lerp(
                cam.transform.position,
                targetPos,
                Time.deltaTime * 5f
            );

            cam.orthographicSize = Mathf.MoveTowards(
                cam.orthographicSize,
                previousZoom,
                zoomSpeed * Time.deltaTime
            );

            restoreTimer += Time.deltaTime;

            bool closeEnough =
                Vector3.Distance(cam.transform.position, targetPos) < restoreDistance &&
                Mathf.Abs(cam.orthographicSize - previousZoom) < 0.05f;

            // The timeout guarantees we never get stuck chasing a moving player
            if (closeEnough || restoreTimer >= restoreTimeout)
            {
                FinishRestore();
            }
        }

        HandleTitleFade();

        // Finish once the camera is back AND the title card has finished fading
        if (restoreDone && !titleActive)
        {
            DisableZone();
        }
    }

    void BeginRestore()
    {
        inZone = false;
        restoring = true;
        restoreTimer = 0f;

        camZoom.allowFollow = false;
        camZoom.ignoreClamp = true;

        if (playerController != null)
        {
            playerController.SetRunAndInteractEnabled(true);
        }
    }

    void FinishRestore()
    {
        cam.orthographicSize = previousZoom;
        camZoom.allowFollow = true;
        camZoom.ignoreClamp = false;

        restoring = false;
        restoreDone = true;
    }

    void HandleTitleFade()
    {
        if (!titleActive || titleCanvas == null) return;

        titleTimer += Time.deltaTime;

        if (titleTimer < delayBeforeShow)
        {
            titleCanvas.alpha = 0f;
        }
        else if (titleTimer < delayBeforeShow + fadeInTime)
        {
            float t = (titleTimer - delayBeforeShow) / fadeInTime;
            titleCanvas.alpha = Mathf.Lerp(0f, 1f, t);
        }
        else if (titleTimer < delayBeforeShow + fadeInTime + displayDuration)
        {
            titleCanvas.alpha = 1f;
        }
        else if (titleTimer < delayBeforeShow + fadeInTime + displayDuration + fadeOutTime)
        {
            float t = (titleTimer - (delayBeforeShow + fadeInTime + displayDuration)) / fadeOutTime;
            titleCanvas.alpha = Mathf.Lerp(1f, 0f, t);
        }
        else
        {
            titleCanvas.alpha = 0f;
            titleActive = false;

            // Only start a restore if one hasn't already started or finished
            if (!restoring && !restoreDone)
            {
                BeginRestore();
            }
        }
    }

    void DisableZone()
    {
        if (titleCanvas != null)
            titleCanvas.gameObject.SetActive(false);

        // Safety net: always give the camera back, no matter how we got here
        if (camZoom != null)
        {
            camZoom.allowFollow = true;
            camZoom.ignoreClamp = false;
        }

        zoneFinished = true;
        this.enabled = false;
        Debug.Log("CameraZone disabled after cinematic finished.");
    }
}