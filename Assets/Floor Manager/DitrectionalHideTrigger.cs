using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Define any number of directional "rules" in the Inspector. Each rule has its own
/// Objects To Hide list, Objects To Show list, and a list of directions/conditions —
/// if the player enters/exits this trigger matching ANY condition in that rule's list,
/// that rule's hide list fades out and its show list fades in.
///
/// Add multiple rules (e.g. one for "Enter Right", one for "Enter Left") to cover both
/// sides of a doorway/hallway from the same trigger collider, or put several conditions
/// on a single rule if they should trigger the same hide/show behavior.
/// </summary>
public class DirectionalHideTrigger : MonoBehaviour
{
    public enum TriggerCondition
    {
        EnterRight,
        EnterLeft,
        EnterUp,
        EnterDown,
        ExitRight,
        ExitLeft,
        ExitUp,
        ExitDown
    }

    [System.Serializable]
    public class TriggerRule : ISerializationCallbackReceiver
    {
        [Tooltip("Movement directions (and enter/exit) that fire this rule. Rule fires if ANY of these match.")]
        public List<TriggerCondition> conditions = new List<TriggerCondition>();

        [Header("Objects To Hide")]
        public List<GameObject> objectsToHide = new List<GameObject>();

        [Header("Objects To Show")]
        public List<GameObject> objectsToShow = new List<GameObject>();

        // --- Legacy field, kept only so existing single-condition assignments made
        // before this update survive the switch to a list. Not shown in the Inspector
        // and not used at runtime once migrated — see OnAfterDeserialize below.
        [SerializeField, HideInInspector]
        private TriggerCondition condition;
        [SerializeField, HideInInspector]
        private bool migratedCondition;

        // Runtime-only fade state, not shown in the Inspector.
        [System.NonSerialized] public FadeGroup hideGroup;
        [System.NonSerialized] public FadeGroup showGroup;

        public void OnBeforeSerialize() { }

        public void OnAfterDeserialize()
        {
            // Runs once per rule the first time this asset/scene loads with the new
            // script. If the rule previously had a single "condition" assigned and the
            // new "conditions" list is still empty, carry that old value over so nothing
            // gets reset when you paste this script in.
            if (!migratedCondition)
            {
                if (conditions == null)
                    conditions = new List<TriggerCondition>();

                if (conditions.Count == 0)
                    conditions.Add(condition);

                migratedCondition = true;
            }
        }
    }

    [Header("Rules")]
    public List<TriggerRule> rules = new List<TriggerRule>();

    [Header("Default State")]
    [Tooltip("Objects force-hidden on Start, independent of the rules above.")]
    public List<GameObject> hiddenOnStart = new List<GameObject>();

    [Header("Fade Settings")]
    [Tooltip("Enable smooth alpha fade transition instead of instant toggle.")]
    public bool useFade = true;

    [Range(0.05f, 5f)]
    [Tooltip("Duration of the fade in seconds.")]
    public float fadeDuration = 0.5f;

    [Tooltip("Deactivate GameObjects completely (SetActive false) after fading out.")]
    public bool deactivateOnHide = true;

    [Header("Player Settings")]
    public string playerTag = "Player";

    [Tooltip("Minimum speed needed to count as 'moving' in a direction. Avoids false triggers if the player is nearly stopped.")]
    public float minSpeedThreshold = 0.05f;

    // === Internal cache structures ===
    public struct CachedSprite
    {
        public SpriteRenderer renderer;
        public float baseAlpha;
    }

    public struct CachedTilemap
    {
        public Tilemap tilemap;
        public float baseAlpha;
    }

    public struct CachedCanvasGroup
    {
        public CanvasGroup group;
        public float baseAlpha;
    }

    // Bundles a list of target objects with its own fade cache/state, so every
    // rule's hide list and show list can fade completely independently.
    public class FadeGroup
    {
        public List<GameObject> targets;
        public List<CachedSprite> sprites = new List<CachedSprite>();
        public List<CachedTilemap> tilemaps = new List<CachedTilemap>();
        public List<CachedCanvasGroup> canvasGroups = new List<CachedCanvasGroup>();
        public float alphaRatio = 1f;
        public Coroutine coroutine;
    }

    void Awake()
    {
        foreach (TriggerRule rule in rules)
        {
            rule.hideGroup = new FadeGroup { targets = rule.objectsToHide };
            rule.showGroup = new FadeGroup { targets = rule.objectsToShow };
            CacheGroup(rule.hideGroup);
            CacheGroup(rule.showGroup);
        }
    }

    void Start()
    {
        foreach (GameObject obj in hiddenOnStart)
        {
            if (obj != null)
                obj.SetActive(false);
        }

        foreach (TriggerRule rule in rules)
        {
            InitGroupState(rule.hideGroup);
            InitGroupState(rule.showGroup);
        }
    }

    void InitGroupState(FadeGroup group)
    {
        bool anyInactive = false;
        foreach (GameObject obj in group.targets)
        {
            if (obj != null && !obj.activeSelf)
            {
                anyInactive = true;
                break;
            }
        }

        group.alphaRatio = anyInactive ? 0f : 1f;
        ApplyAlpha(group, group.alphaRatio);
    }

    void OnDisable()
    {
        foreach (TriggerRule rule in rules)
        {
            StopGroupCoroutine(rule.hideGroup);
            StopGroupCoroutine(rule.showGroup);
        }
    }

    void StopGroupCoroutine(FadeGroup group)
    {
        if (group != null && group.coroutine != null)
        {
            StopCoroutine(group.coroutine);
            group.coroutine = null;
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        HandleTrigger(other, isEnter: true);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        HandleTrigger(other, isEnter: false);
    }

    void HandleTrigger(Collider2D other, bool isEnter)
    {
        if (!other.CompareTag(playerTag)) return;

        Vector2 moveDir = GetMovementDirection(other);
        if (moveDir == Vector2.zero) return;

        foreach (TriggerRule rule in rules)
        {
            if (!MatchesAny(moveDir, isEnter, rule.conditions)) continue;

            SetGroupVisible(rule.hideGroup, false);
            SetGroupVisible(rule.showGroup, true);
        }
    }

    Vector2 GetMovementDirection(Collider2D other)
    {
        Rigidbody2D rb = other.attachedRigidbody;
        if (rb == null) return Vector2.zero;

        Vector2 vel = rb.linearVelocity;
        if (vel.sqrMagnitude < minSpeedThreshold * minSpeedThreshold)
            return Vector2.zero;

        return vel;
    }

    // Rule fires if ANY condition in its list matches the current movement.
    bool MatchesAny(Vector2 moveDir, bool isEnter, List<TriggerCondition> conditions)
    {
        if (conditions == null) return false;

        for (int i = 0; i < conditions.Count; i++)
        {
            if (Matches(moveDir, isEnter, conditions[i]))
                return true;
        }
        return false;
    }

    bool Matches(Vector2 moveDir, bool isEnter, TriggerCondition condition)
    {
        // Treat whichever axis has the larger magnitude as the "dominant" direction,
        // so diagonal movement still resolves to Right/Left/Up/Down.
        bool horizontalDominant = Mathf.Abs(moveDir.x) >= Mathf.Abs(moveDir.y);

        switch (condition)
        {
            case TriggerCondition.EnterRight:
                return isEnter && horizontalDominant && moveDir.x > 0;
            case TriggerCondition.EnterLeft:
                return isEnter && horizontalDominant && moveDir.x < 0;
            case TriggerCondition.EnterUp:
                return isEnter && !horizontalDominant && moveDir.y > 0;
            case TriggerCondition.EnterDown:
                return isEnter && !horizontalDominant && moveDir.y < 0;

            case TriggerCondition.ExitRight:
                return !isEnter && horizontalDominant && moveDir.x > 0;
            case TriggerCondition.ExitLeft:
                return !isEnter && horizontalDominant && moveDir.x < 0;
            case TriggerCondition.ExitUp:
                return !isEnter && !horizontalDominant && moveDir.y > 0;
            case TriggerCondition.ExitDown:
                return !isEnter && !horizontalDominant && moveDir.y < 0;
        }

        return false;
    }

    void SetGroupVisible(FadeGroup group, bool show)
    {
        StopGroupCoroutine(group);

        // Re-sync with the object's actual current visibility before fading. This matters
        // when the same GameObject is shared between two different rules (e.g. hidden by
        // one rule's hide list, shown by another rule's show list) - each rule keeps its
        // own alphaRatio bookkeeping, which can otherwise go stale and think the object is
        // already at its target alpha, skipping the animation.
        group.alphaRatio = GetCurrentRatio(group);

        if (!useFade || fadeDuration <= 0f)
            SetGroupInstant(group, show);
        else
            group.coroutine = StartCoroutine(FadeGroupRoutine(group, show));
    }

    IEnumerator FadeGroupRoutine(FadeGroup group, bool show)
    {
        float targetRatio = show ? 1f : 0f;

        // When fading in, activate GameObjects immediately so they can render.
        if (show)
        {
            SetGroupActive(group, true);
            ApplyAlpha(group, group.alphaRatio);
        }

        while (!Mathf.Approximately(group.alphaRatio, targetRatio))
        {
            float step = (fadeDuration > 0f) ? (Time.deltaTime / fadeDuration) : 1f;
            group.alphaRatio = Mathf.MoveTowards(group.alphaRatio, targetRatio, step);
            ApplyAlpha(group, group.alphaRatio);
            yield return null;
        }

        group.alphaRatio = targetRatio;
        ApplyAlpha(group, targetRatio);

        // When hiding, deactivate GameObjects once completely invisible if requested.
        if (!show && deactivateOnHide)
            SetGroupActive(group, false);

        group.coroutine = null;
    }

    void SetGroupInstant(FadeGroup group, bool show)
    {
        group.alphaRatio = show ? 1f : 0f;
        ApplyAlpha(group, group.alphaRatio);
        SetGroupActive(group, show);
    }

    void SetGroupActive(FadeGroup group, bool active)
    {
        foreach (GameObject obj in group.targets)
        {
            if (obj != null)
                obj.SetActive(active);
        }
    }

    // Reads the object's true current alpha/active state from the scene, rather than
    // trusting this group's possibly-stale stored ratio.
    float GetCurrentRatio(FadeGroup group)
    {
        GameObject first = null;
        foreach (GameObject obj in group.targets)
        {
            if (obj != null) { first = obj; break; }
        }
        if (first == null) return group.alphaRatio;

        if (!first.activeSelf) return 0f;

        if (group.sprites.Count > 0)
        {
            var item = group.sprites[0];
            if (item.renderer != null && item.baseAlpha > 0.0001f)
                return Mathf.Clamp01(item.renderer.color.a / item.baseAlpha);
        }

        if (group.tilemaps.Count > 0)
        {
            var item = group.tilemaps[0];
            if (item.tilemap != null && item.baseAlpha > 0.0001f)
                return Mathf.Clamp01(item.tilemap.color.a / item.baseAlpha);
        }

        if (group.canvasGroups.Count > 0)
        {
            var item = group.canvasGroups[0];
            if (item.group != null && item.baseAlpha > 0.0001f)
                return Mathf.Clamp01(item.group.alpha / item.baseAlpha);
        }

        // Active, with no renderer/tilemap/canvas info to sample - assume fully visible.
        return 1f;
    }

    void ApplyAlpha(FadeGroup group, float ratio)
    {
        for (int i = 0; i < group.sprites.Count; i++)
        {
            var item = group.sprites[i];
            if (item.renderer != null)
            {
                Color c = item.renderer.color;
                c.a = item.baseAlpha * ratio;
                item.renderer.color = c;
            }
        }

        for (int i = 0; i < group.tilemaps.Count; i++)
        {
            var item = group.tilemaps[i];
            if (item.tilemap != null)
            {
                Color c = item.tilemap.color;
                c.a = item.baseAlpha * ratio;
                item.tilemap.color = c;
            }
        }

        for (int i = 0; i < group.canvasGroups.Count; i++)
        {
            var item = group.canvasGroups[i];
            if (item.group != null)
            {
                item.group.alpha = item.baseAlpha * ratio;
            }
        }
    }

    /// <summary>
    /// Finds and caches all child SpriteRenderers, Tilemaps, and CanvasGroups for a group,
    /// storing their starting alpha so semi-transparent objects restore properly.
    /// </summary>
    void CacheGroup(FadeGroup group)
    {
        group.sprites.Clear();
        group.tilemaps.Clear();
        group.canvasGroups.Clear();

        var addedSprites = new HashSet<SpriteRenderer>();
        var addedTilemaps = new HashSet<Tilemap>();
        var addedCanvasGroups = new HashSet<CanvasGroup>();

        foreach (GameObject obj in group.targets)
        {
            if (obj == null) continue;

            foreach (var sr in obj.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr != null && addedSprites.Add(sr))
                {
                    float baseA = sr.color.a > 0.001f ? sr.color.a : 1f;
                    group.sprites.Add(new CachedSprite { renderer = sr, baseAlpha = baseA });
                }
            }

            foreach (var tm in obj.GetComponentsInChildren<Tilemap>(true))
            {
                if (tm != null && addedTilemaps.Add(tm))
                {
                    float baseA = tm.color.a > 0.001f ? tm.color.a : 1f;
                    group.tilemaps.Add(new CachedTilemap { tilemap = tm, baseAlpha = baseA });
                }
            }

            foreach (var cg in obj.GetComponentsInChildren<CanvasGroup>(true))
            {
                if (cg != null && addedCanvasGroups.Add(cg))
                {
                    float baseA = cg.alpha > 0.001f ? cg.alpha : 1f;
                    group.canvasGroups.Add(new CachedCanvasGroup { group = cg, baseAlpha = baseA });
                }
            }
        }
    }
}