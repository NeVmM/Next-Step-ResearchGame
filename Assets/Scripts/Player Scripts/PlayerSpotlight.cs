using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class PlayerSpotlight : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject[] spotlights;

    [Header("Settings")]
    [SerializeField] private float wallTargetAlpha = 0.3f;
    [SerializeField] private float fadeSpeed = 2f;
    [SerializeField] private float yTolerance = 0.05f;
    [SerializeField] private float spotlightDelay = 0.1f;

    [Header("Probe")]
    [SerializeField] private Transform playerCenter;

    private HashSet<Collider2D> activeColliders = new HashSet<Collider2D>();
    private Dictionary<Collider2D, Coroutine> wallRoutines = new Dictionary<Collider2D, Coroutine>();
    private List<SpriteRenderer> fadeTargets = new List<SpriteRenderer>();      // trees currently fading
    private List<SpriteRenderer> spotlightRenderers = new List<SpriteRenderer>();
    private Coroutine spotlightRoutine;
    private bool spotlightsOn;

    void Start()
    {
        foreach (var s in spotlights)
        {
            if (s != null)
            {
                s.SetActive(false);
                var sr = s.GetComponent<SpriteRenderer>();
                if (sr != null) spotlightRenderers.Add(sr);
            }
        }
    }

    // ---------- Called by TreeFadeHallway ----------
    public void EnterFadeZone(SpriteRenderer target)
    {
        if (target == null || fadeTargets.Contains(target)) return;

        fadeTargets.Add(target);
        SetMaskLayer(target.renderingLayerMask);
        ShowSpotlights();
    }

    public void ExitFadeZone(SpriteRenderer target)
    {
        if (!fadeTargets.Remove(target)) return;

        if (fadeTargets.Count > 0)
            SetMaskLayer(fadeTargets[fadeTargets.Count - 1].renderingLayerMask); // fall back to another tree
        else if (activeColliders.Count == 0)
            HideSpotlights();
    }

    // ---------- Wall logic ----------
    void OnTriggerStay2D(Collider2D other)
    {
        if (IsIgnored(other)) return;

        SpriteRenderer sr = other.GetComponent<SpriteRenderer>();
        if (sr == null) return;

        float centerY = playerCenter.position.y;
        float pivotY = other.transform.position.y;
        bool behind = centerY > pivotY + yTolerance;

        activeColliders.Add(other);
        Collider2D closestWall = GetClosestWallAbove(centerY);

        if (other == closestWall)
        {
            RestartWallRoutine(other, sr, behind ? wallTargetAlpha : 1f);

            // trees take priority over walls for the mask
            if (behind && fadeTargets.Count == 0)
            {
                SetMaskLayer(sr.renderingLayerMask);
                ShowSpotlights();
            }
        }
        else
        {
            RestartWallRoutine(other, sr, 1f);
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (IsIgnored(other)) return;
        activeColliders.Remove(other);

        Collider2D closestWall = GetClosestWallAbove(playerCenter.position.y);

        if (other != closestWall)
        {
            SpriteRenderer sr = other.GetComponent<SpriteRenderer>();
            if (sr != null) RestartWallRoutine(other, sr, 1f);
        }

        if (activeColliders.Count == 0 && fadeTargets.Count == 0)
            HideSpotlights();
    }

    private Collider2D GetClosestWallAbove(float centerY)
    {
        Collider2D closest = null;
        float minDelta = float.MaxValue;

        foreach (var col in activeColliders)
        {
            float delta = centerY - col.transform.position.y;
            if (delta > yTolerance && delta < minDelta)
            {
                minDelta = delta;
                closest = col;
            }
        }
        return closest;
    }

    private bool IsIgnored(Collider2D other) =>
        other.CompareTag("NPC") ||
        other.CompareTag("StairRightUp") ||
        other.CompareTag("StairLeftUp") ||
        other.GetComponentInParent<TreeFadeHallway>() != null ||
        other.GetComponentInParent<LobbyCanteenTriggerTrees>() != null;

    // ---------- Spotlight helpers ----------
    private void SetMaskLayer(uint layerMask)
    {
        foreach (var spr in spotlightRenderers)
        {
            var mask = spr.GetComponent<SpriteMask>();
            if (mask != null) mask.renderingLayerMask = layerMask;
        }
    }

    private void ShowSpotlights()
    {
        if (spotlightsOn) return;
        spotlightsOn = true;

        if (spotlightRoutine != null) StopCoroutine(spotlightRoutine);
        spotlightRoutine = StartCoroutine(ShowSpotlightsSequentially());
    }

    private void HideSpotlights()
    {
        if (!spotlightsOn) return;
        spotlightsOn = false;

        if (spotlightRoutine != null) StopCoroutine(spotlightRoutine);
        spotlightRoutine = StartCoroutine(HideSpotlightsSequentially());
        SetMaskLayer(1); // Default
    }

    // ---------- Fading ----------
    private void RestartWallRoutine(Collider2D col, SpriteRenderer sr, float targetAlpha)
    {
        if (wallRoutines.TryGetValue(col, out var routine) && routine != null)
            StopCoroutine(routine);

        wallRoutines[col] = StartCoroutine(FadeAlpha(sr, targetAlpha, fadeSpeed));
    }

    private void SetAlpha(SpriteRenderer sr, float a)
    {
        Color c = sr.color;
        sr.color = new Color(c.r, c.g, c.b, a);
    }

    private IEnumerator FadeAlpha(SpriteRenderer sr, float target, float speed)
    {
        while (Mathf.Abs(sr.color.a - target) > 0.01f)
        {
            SetAlpha(sr, Mathf.MoveTowards(sr.color.a, target, speed * Time.deltaTime));
            yield return null;
        }
        SetAlpha(sr, target);
    }

    private IEnumerator ShowSpotlightsSequentially()
    {
        for (int i = 0; i < spotlights.Length; i++)
        {
            if (spotlights[i] != null)
                spotlights[i].SetActive(true);

            if (i < spotlights.Length - 1)
                yield return new WaitForSeconds(spotlightDelay);
        }
    }

    private IEnumerator HideSpotlightsSequentially()
    {
        for (int i = spotlights.Length - 1; i >= 0; i--)
        {
            if (spotlights[i] != null)
                spotlights[i].SetActive(false);

            if (i > 0)
                yield return new WaitForSeconds(spotlightDelay);
        }
        spotlightRoutine = null;
    }
}