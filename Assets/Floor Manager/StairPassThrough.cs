using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Generalized version of the stair/floor switching pattern.
///
/// - On Start(): hides "initialHideObjects" and shows "initialShowObjects".
/// - When the player enters this trigger, we remember where they entered.
/// - When the player exits, we compare exit position to enter position to
///   figure out which direction they left in (Right/Left/Up/Down).
/// - Whichever DirectionRule matches that direction gets applied:
///   its "objectsToShow" fade in / activate, its "objectsToHide" fade out /
///   deactivate.
///
/// You can add as many DirectionRules as you want in the Inspector
/// (e.g. one for "exited right", one for "exited left", etc.), and each
/// rule has its own independent show/hide lists.
/// </summary>
public class DirectionalObjectSwitcher : MonoBehaviour
{
    // =========================================================
    // DIRECTION ENUM
    // =========================================================

    public enum ExitDirection
    {
        Right,
        Left,
        Up,
        Down
    }

    // =========================================================
    // DIRECTION RULE
    // =========================================================

    [Serializable]
    public class DirectionRule
    {
        [Tooltip("Which direction the player must exit in for this rule to fire.")]
        public ExitDirection direction;

        [Tooltip("Objects to show (fade in / activate) when this rule fires.")]
        public List<GameObject> objectsToShow = new List<GameObject>();

        [Tooltip("Objects to hide (fade out / deactivate) when this rule fires.")]
        public List<GameObject> objectsToHide = new List<GameObject>();
    }

    // =========================================================
    // INSPECTOR FIELDS
    // =========================================================

    [Header("Initial State (on scene Start)")]
    [Tooltip("Objects that should be visible/active from the very start.")]
    public List<GameObject> initialShowObjects = new List<GameObject>();

    [Tooltip("Objects that should be hidden/inactive from the very start.")]
    public List<GameObject> initialHideObjects = new List<GameObject>();

    [Header("Direction Rules")]
    [Tooltip("Add one entry per direction you care about. Only directions you add here will do anything.")]
    public List<DirectionRule> rules = new List<DirectionRule>();

    [Header("Fade Settings")]
    [Tooltip("If true, objects fade their alpha in/out. If false, they just SetActive instantly.")]
    public bool useFade = true;

    [Range(0.1f, 20f)]
    public float fadeSpeed = 6f;

    [Header("Player Detection")]
    public string playerTag = "Player";

    // =========================================================
    // PRIVATE STATE
    // =========================================================

    private Vector2 enterPos;
    private bool hasEnterPos;
    private Coroutine transitionRoutine;

    // =========================================================
    // START
    // =========================================================

    private void Start()
    {
        // Instantly set the initial state (no fade needed at scene start).
        SetActiveAll(initialShowObjects, true);
        SetAlphaAll(initialShowObjects, 1f);

        SetActiveAll(initialHideObjects, false);
        SetAlphaAll(initialHideObjects, 0f);
    }

    // =========================================================
    // TRIGGER ENTER
    // =========================================================

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag(playerTag))
            return;

        enterPos = other.transform.position;
        hasEnterPos = true;
    }

    // =========================================================
    // TRIGGER EXIT
    // =========================================================

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag(playerTag))
            return;

        if (!hasEnterPos)
        {
            // Player exited without a recorded entry point (e.g. spawned
            // inside the trigger). Nothing to compare against, so bail out.
            return;
        }

        Vector2 exitPos = other.transform.position;
        ExitDirection direction = DetermineDirection(exitPos);

        DirectionRule matchedRule = rules.Find(r => r.direction == direction);

        if (matchedRule == null)
        {
            // No rule set up for this direction - nothing to do.
            return;
        }

        if (transitionRoutine != null)
        {
            StopCoroutine(transitionRoutine);
        }

        transitionRoutine = StartCoroutine(ApplyRule(matchedRule));
    }

    // =========================================================
    // DETERMINE DIRECTION
    // =========================================================

    private ExitDirection DetermineDirection(Vector2 exitPos)
    {
        Vector2 delta = exitPos - enterPos;

        // Whichever axis moved more decides if it's horizontal or vertical.
        if (Mathf.Abs(delta.x) >= Mathf.Abs(delta.y))
        {
            return delta.x >= 0 ? ExitDirection.Right : ExitDirection.Left;
        }
        else
        {
            return delta.y >= 0 ? ExitDirection.Up : ExitDirection.Down;
        }
    }

    // =========================================================
    // APPLY RULE
    // =========================================================

    private IEnumerator ApplyRule(DirectionRule rule)
    {
        if (!useFade)
        {
            SetActiveAll(rule.objectsToShow, true);
            SetAlphaAll(rule.objectsToShow, 1f);

            SetActiveAll(rule.objectsToHide, false);
            SetAlphaAll(rule.objectsToHide, 0f);

            yield break;
        }

        // Make sure the "show" objects are active (at alpha 0) before fading in.
        SetActiveAll(rule.objectsToShow, true);
        SetAlphaAll(rule.objectsToShow, 0f);

        float progress = 0f;

        while (progress < 1f)
        {
            progress += Time.deltaTime * fadeSpeed;

            float showAlpha = Mathf.Lerp(0f, 1f, progress);
            float hideAlpha = Mathf.Lerp(1f, 0f, progress);

            SetAlphaAll(rule.objectsToShow, showAlpha);
            SetAlphaAll(rule.objectsToHide, hideAlpha);

            yield return null;
        }

        SetAlphaAll(rule.objectsToShow, 1f);
        SetActiveAll(rule.objectsToShow, true);

        SetAlphaAll(rule.objectsToHide, 0f);
        SetActiveAll(rule.objectsToHide, false);
    }

    // =========================================================
    // LIST HELPERS
    // =========================================================

    private void SetActiveAll(List<GameObject> objects, bool active)
    {
        if (objects == null)
            return;

        foreach (GameObject obj in objects)
        {
            if (obj == null)
                continue;

            obj.SetActive(active);
        }
    }

    private void SetAlphaAll(List<GameObject> objects, float alpha)
    {
        if (objects == null)
            return;

        foreach (GameObject obj in objects)
        {
            if (obj == null)
                continue;

            SetAlpha(obj, alpha);
        }
    }

    // =========================================================
    // ALPHA
    // =========================================================

    private void SetAlpha(GameObject target, float alpha)
    {
        if (target == null)
            return;

        SpriteRenderer[] sprites =
            target.GetComponentsInChildren<SpriteRenderer>(true);

        Tilemap[] tilemaps =
            target.GetComponentsInChildren<Tilemap>(true);

        foreach (SpriteRenderer s in sprites)
        {
            Color c = s.color;
            c.a = alpha;
            s.color = c;
        }

        foreach (Tilemap t in tilemaps)
        {
            Color c = t.color;
            c.a = alpha;
            t.color = c;
        }
    }
}