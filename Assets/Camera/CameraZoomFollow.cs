using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public class CameraZoom : MonoBehaviour
{
    [Header("Zoom")]
    public Camera cam;
    public float zoomSpeed;
    public float minZoom;
    public float maxZoom;

    [Tooltip("1 = zoom matches your fingers exactly. Higher = more sensitive.")]
    public float pinchSensitivity = 1f;

    [Tooltip("Higher = snappier, lower = smoother/floatier. Try 8 to 15.")]
    public float zoomSmoothing = 10f;

    [Header("Follow")]
    public Transform target;
    public float smoothTime = 0.2f;
    Vector3 velocity = Vector3.zero;

    [HideInInspector] public bool allowFollow = true;
    [HideInInspector] public bool ignoreClamp = false;

    private float targetZoom;
    private float lastSize;

    // Fingers that started on UI (joystick zone, buttons...) - never used for pinch
    private readonly HashSet<int> uiFingers = new HashSet<int>();
    private readonly List<RaycastResult> raycastResults = new List<RaycastResult>();
    private PointerEventData pointerData;

    void Start()
    {
        targetZoom = cam.orthographicSize;
        lastSize = cam.orthographicSize;
    }

    void Update()
    {
        TrackUIFingers();

        // If another script (CameraZone, etc.) changed the zoom, adopt it
        if (Mathf.Abs(cam.orthographicSize - lastSize) > 0.0001f)
            targetZoom = cam.orthographicSize;

        if (!PhoneScroll.IsHoveringPhone)
        {
            // PC: scroll wheel
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            targetZoom -= scroll * zoomSpeed;

            // Phone: pinch using ONLY fingers that did not start on UI
            Touch t0 = default, t1 = default;
            int found = 0;

            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);

                if (uiFingers.Contains(t.fingerId)) continue;
                if (t.fingerId == FloatingJoystick.ActiveFingerId) continue;

                if (found == 0) t0 = t;
                else if (found == 1) t1 = t;
                found++;
            }

            if (found == 2)
            {
                Vector2 prev0 = t0.position - t0.deltaPosition;
                Vector2 prev1 = t1.position - t1.deltaPosition;

                float prevDist = (prev0 - prev1).magnitude;
                float currDist = (t0.position - t1.position).magnitude;

                if (prevDist > 0.01f && currDist > 0.01f)
                {
                    // fingers spreading = currDist bigger = zoom in (smaller size)
                    float ratio = prevDist / currDist;
                    targetZoom *= Mathf.Pow(ratio, pinchSensitivity);
                }
            }

            if (!ignoreClamp)
                targetZoom = Mathf.Clamp(targetZoom, minZoom, maxZoom);

            // Smoothly move toward the target (frame-rate independent)
            float t01 = 1f - Mathf.Exp(-zoomSmoothing * Time.deltaTime);
            cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, targetZoom, t01);
        }
        else
        {
            targetZoom = cam.orthographicSize;
        }

        lastSize = cam.orthographicSize;

        if (allowFollow && target != null)
        {
            Vector3 targetPosition = new Vector3(target.position.x, target.position.y, transform.position.z);
            transform.position = Vector3.SmoothDamp(transform.position, targetPosition, ref velocity, smoothTime);
        }
    }

    void TrackUIFingers()
    {
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch t = Input.GetTouch(i);

            if (t.phase == TouchPhase.Began)
            {
                if (IsOverUI(t.position))
                    uiFingers.Add(t.fingerId);
            }
            else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
            {
                uiFingers.Remove(t.fingerId);
            }
        }
    }

    bool IsOverUI(Vector2 screenPos)
    {
        if (EventSystem.current == null) return false;

        if (pointerData == null)
            pointerData = new PointerEventData(EventSystem.current);

        pointerData.position = screenPos;
        raycastResults.Clear();
        EventSystem.current.RaycastAll(pointerData, raycastResults);

        return raycastResults.Count > 0;
    }
}