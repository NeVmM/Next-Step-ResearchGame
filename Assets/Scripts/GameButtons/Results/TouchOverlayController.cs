using System;
using System.Collections;
using System.Runtime.InteropServices;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class TouchOverlayController : MonoBehaviour, IPointerDownHandler
{
    [System.Serializable]
    public class PanelEntry
    {
        public GameObject panel;
        public ResultsManager resultsManager;
        public TMP_Text mottoText;

        public bool isLastStop;
        public bool isCertificate;
    }

    [Header("Panels")]
    public PanelEntry[] panels;

    private int currentIndex = 0;
    private bool isProcessing = false;

    public GameObject transitionCover;
    public GameObject transitionEntry;

    [Header("Motto Effects")]
    public GameObject mottoEffectPrefab;
    public RectTransform effectsLayer;

    private GameObject currentEffectInstance;

    [Header("Overlay Interaction")]
    // Optional: if empty, the script uses (or adds) a CanvasGroup on THIS object
    // (Touchscreen Button Next)
    public CanvasGroup overlayCanvasGroup;

    [Header("Certificate")]
    public TMP_InputField nameInputField;
    public TMP_Text studentNameText;
    public RectTransform certificateCaptureArea;

    [Header("Final Panel")]
    public TMP_Text downloadSuccessText;

    // Remember where the last press happened (works with old and new Input System)
    private Vector2 lastPointerPosition;
    private Camera lastPointerCamera;

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void DownloadCertificateFile(
        string filename,
        byte[] data,
        int dataSize
    );
#endif

    void Awake()
    {
        if (overlayCanvasGroup == null)
            overlayCanvasGroup = GetComponent<CanvasGroup>();

        if (overlayCanvasGroup == null)
            overlayCanvasGroup = gameObject.AddComponent<CanvasGroup>();
    }

    void Start()
    {
        if (panels == null || panels.Length == 0)
            return;

        EnableOverlayInteraction();

        foreach (var entry in panels)
        {
            if (entry.panel != null)
                entry.panel.SetActive(false);
        }

        currentIndex = 0;

        if (panels[0].panel != null)
        {
            panels[0].panel.SetActive(true);
            ShowFirstMottoFor(panels[0]);
        }

        if (panels[0].isLastStop)
            DisableOverlayInteraction();
    }

    // Records the press position so we know if the player tapped the input field
    public void OnPointerDown(PointerEventData eventData)
    {
        lastPointerPosition = eventData.position;
        lastPointerCamera = eventData.pressEventCamera;
    }

    // True if the Is Certificate box is ticked OR the name input field lives inside this panel
    private bool IsCertificatePanel(PanelEntry entry)
    {
        if (entry == null)
            return false;

        if (entry.isCertificate)
            return true;

        if (nameInputField != null &&
            entry.panel != null &&
            nameInputField.transform.IsChildOf(entry.panel.transform))
            return true;

        return false;
    }

    private void ShowFirstMottoFor(PanelEntry entry)
    {
        if (entry.resultsManager == null || entry.mottoText == null)
            return;

        entry.resultsManager.ResetMottoSequence();

        string firstMotto = entry.resultsManager.GetNextMotto();

        if (!string.IsNullOrEmpty(firstMotto))
        {
            entry.mottoText.text = firstMotto;
            SpawnMottoEffect(entry.resultsManager);
        }
    }

    // Called by the full-screen overlay Button
    public void OnOverlayPressed()
    {
        if (panels == null ||
            panels.Length == 0 ||
            currentIndex >= panels.Length ||
            isProcessing)
            return;

        PanelEntry entry = panels[currentIndex];

        // Final panel: nothing to advance
        if (entry.isLastStop)
        {
            DisableOverlayInteraction();
            return;
        }

        // Certificate panel
        if (IsCertificatePanel(entry))
        {
            // Tap on the name input field: focus it, don't advance
            if (nameInputField != null &&
                nameInputField.gameObject.activeInHierarchy &&
                RectTransformUtility.RectangleContainsScreenPoint(
                    (RectTransform)nameInputField.transform,
                    lastPointerPosition,
                    lastPointerCamera))
            {
                nameInputField.Select();
                nameInputField.ActivateInputField();
                return;
            }

            // Tap anywhere else: generate the certificate and go to the next panel
            StartCoroutine(ProcessCertificate(entry));
            return;
        }

        // Normal panel: advance the current course's motto first
        if (entry.resultsManager != null && entry.mottoText != null)
        {
            string nextMotto = entry.resultsManager.GetNextMotto();

            if (!string.IsNullOrEmpty(nextMotto))
            {
                entry.mottoText.text = nextMotto;
                SpawnMottoEffect(entry.resultsManager);
                return;
            }
        }

        AdvanceToNextPanel();
    }

    private void AdvanceToNextPanel()
    {
        if (currentIndex >= panels.Length)
            return;

        PanelEntry current = panels[currentIndex];

        if (current.panel != null)
            current.panel.SetActive(false);

        currentIndex++;

        if (currentIndex >= panels.Length)
        {
            DisableOverlayInteraction();
            return;
        }

        PanelEntry next = panels[currentIndex];

        if (next.panel != null)
            next.panel.SetActive(true);

        ShowFirstMottoFor(next);

        // Certificate: the overlay stays ON so taps elsewhere can continue.
        // OnOverlayPressed handles taps on the input field.

        // Final panel: allow its own buttons to receive clicks
        if (next.isLastStop)
        {
            DisableOverlayInteraction();
            return;
        }
    }

    private void DisableOverlayInteraction()
    {
        SetOverlayActive(false);
    }

    private void EnableOverlayInteraction()
    {
        SetOverlayActive(true);
    }

    private void SetOverlayActive(bool active)
    {
        if (overlayCanvasGroup != null)
        {
            overlayCanvasGroup.interactable = active;
            overlayCanvasGroup.blocksRaycasts = active;
        }

        // Backup: also toggle the Button and Image on this same object
        Button button = GetComponent<Button>();
        if (button != null)
            button.interactable = active;

        Graphic graphic = GetComponent<Graphic>();
        if (graphic != null)
            graphic.raycastTarget = active;
    }

    // Can still be called by a Generate Certificate Button (optional)
    public void OnCertificateContinuePressed()
    {
        if (panels == null ||
            currentIndex >= panels.Length ||
            isProcessing)
            return;

        PanelEntry entry = panels[currentIndex];

        if (IsCertificatePanel(entry))
            StartCoroutine(ProcessCertificate(entry));
    }

    private IEnumerator ProcessCertificate(PanelEntry entry)
    {
        isProcessing = true;

        // Get student name
        string enteredName = "";

        if (nameInputField != null)
            enteredName = nameInputField.text.Trim();

        if (string.IsNullOrWhiteSpace(enteredName))
            enteredName = "Student";

        // Update certificate name
        if (studentNameText != null)
            studentNameText.text = enteredName;

        // Hide input field before screenshot
        if (nameInputField != null)
            nameInputField.gameObject.SetActive(false);

        // Wait for UI rendering
        yield return new WaitForEndOfFrame();

        // Capture and download
        bool downloaded = CaptureAndDownloadCertificate(enteredName);

        // Hide certificate
        if (entry.panel != null)
            entry.panel.SetActive(false);

        // Move to final panel
        currentIndex++;

        if (currentIndex < panels.Length)
        {
            PanelEntry next = panels[currentIndex];

            if (next.panel != null)
                next.panel.SetActive(true);

            if (downloadSuccessText != null)
            {
                downloadSuccessText.text = downloaded
                    ? "Your certificate download has started! Check your Downloads folder."
                    : "Certificate download failed. Please try again.";
            }

            if (next.isLastStop)
                DisableOverlayInteraction();
        }
        else
        {
            DisableOverlayInteraction();
        }

        isProcessing = false;
    }

    private bool CaptureAndDownloadCertificate(string studentName)
    {
        if (certificateCaptureArea == null)
        {
            Debug.LogError("Certificate Capture Area is not assigned!");
            return false;
        }

#if UNITY_WEBGL && !UNITY_EDITOR

        Canvas canvas = certificateCaptureArea.GetComponentInParent<Canvas>();

        Camera canvasCamera = null;

        if (canvas != null &&
            canvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            canvasCamera = canvas.worldCamera;
        }

        Vector3[] corners = new Vector3[4];

        certificateCaptureArea.GetWorldCorners(corners);

        Vector2 bottomLeft =
            RectTransformUtility.WorldToScreenPoint(
                canvasCamera, corners[0]);

        Vector2 topRight =
            RectTransformUtility.WorldToScreenPoint(
                canvasCamera, corners[2]);

        int x = Mathf.Clamp(
            Mathf.FloorToInt(bottomLeft.x),
            0, Screen.width - 1);

        int y = Mathf.Clamp(
            Mathf.FloorToInt(bottomLeft.y),
            0, Screen.height - 1);

        int width = Mathf.Clamp(
            Mathf.CeilToInt(topRight.x) - x,
            1, Screen.width - x);

        int height = Mathf.Clamp(
            Mathf.CeilToInt(topRight.y) - y,
            1, Screen.height - y);

        Texture2D screenshot = new Texture2D(
            width,
            height,
            TextureFormat.RGB24,
            false
        );

        screenshot.ReadPixels(
            new Rect(x, y, width, height),
            0,
            0
        );

        screenshot.Apply();

        byte[] pngBytes = screenshot.EncodeToPNG();

        Destroy(screenshot);

        string safeName = MakeSafeFilename(studentName);

        string filename =
            "NextStep_Certificate_" + safeName + ".png";

        DownloadCertificateFile(
            filename,
            pngBytes,
            pngBytes.Length
        );

        Debug.Log("Certificate download requested: " + filename);

        return true;

#else

        Debug.LogWarning(
            "Certificate downloading requires a WebGL build."
        );

        return false;

#endif
    }

    private string MakeSafeFilename(string input)
    {
        StringBuilder result = new StringBuilder();

        foreach (char c in input)
        {
            if (char.IsLetterOrDigit(c))
                result.Append(c);
            else if (c == ' ' || c == '-' || c == '_')
                result.Append('_');
        }

        return result.Length > 0
            ? result.ToString()
            : "Student";
    }

    private void SpawnMottoEffect(ResultsManager resultsManager)
    {
        if (mottoEffectPrefab == null ||
            effectsLayer == null ||
            resultsManager == null)
            return;

        if (!resultsManager.GetCurrentCourseInfo(
            out string courseName,
            out float percentage,
            out int rank))
            return;

        if (currentEffectInstance != null)
            Destroy(currentEffectInstance);

        currentEffectInstance = Instantiate(
            mottoEffectPrefab,
            effectsLayer
        );

        RectTransform rt =
            currentEffectInstance.GetComponent<RectTransform>();

        if (rt != null)
        {
            rt.anchoredPosition = Vector2.zero;
            rt.localScale = new Vector3(1.5f, 1.5f, 1f);
        }

        ResultEntryUI ui =
            currentEffectInstance.GetComponent<ResultEntryUI>();

        if (ui == null)
            ui = currentEffectInstance.GetComponentInChildren<ResultEntryUI>();

        if (ui != null)
            ui.Setup(courseName, percentage, rank);
    }
}