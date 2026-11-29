using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CourseFloorIndicator : MonoBehaviour
{
    // add the main text and any shadow copies here (main text FIRST)
    public TMP_Text[] labels;

    [Header("Background Box")]
    public bool showBox = true;
    public Color boxColor = new Color(0f, 0f, 0f, 0.55f);   // alpha = transparency
    public Vector2 padding = new Vector2(20f, 12f);          // space around the text
    public Sprite boxSprite;                                  // optional, e.g. rounded sprite
    public Image background;                                  // optional: leave empty to auto-create

    string currentCourse;

    void OnEnable() { TargetNPCMarker.OnChanged += Refresh; }
    void OnDisable() { TargetNPCMarker.OnChanged -= Refresh; }

    void Start()
    {
        SetupBox();
        Hide();
    }

    void SetupBox()
    {
        if (!showBox || labels == null || labels.Length == 0 || labels[0] == null) return;

        var main = labels[0].rectTransform;

        if (background == null)
        {
            var go = new GameObject("IndicatorBox", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(main.parent, false);
            background = go.GetComponent<Image>();
        }

        background.color = boxColor;
        background.raycastTarget = false;
        if (boxSprite != null)
        {
            background.sprite = boxSprite;
            background.type = Image.Type.Sliced;
        }

        // centered anchors/pivot so the size we set is the real size
        var rt = background.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);

        // put the box behind the lowest label in the hierarchy
        int lowest = main.GetSiblingIndex();
        foreach (var l in labels)
            if (l != null && l.transform.parent == main.parent)
                lowest = Mathf.Min(lowest, l.transform.GetSiblingIndex());
        rt.SetSiblingIndex(lowest);
    }

    // hook this to each course button's OnClick (one string parameter)
    public void ShowCourse(string course)
    {
        // tapping the same course again hides the text
        if (currentCourse == course)
        {
            Hide();
            return;
        }

        currentCourse = course;
        SetAllActive(true);
        Refresh();
    }

    public void Hide()
    {
        currentCourse = null;
        SetAllActive(false);
    }

    void SetAllActive(bool active)
    {
        foreach (var l in labels)
            if (l != null) l.gameObject.SetActive(active);

        if (background != null)
            background.gameObject.SetActive(active && showBox);
    }

    void Refresh()
    {
        if (string.IsNullOrEmpty(currentCourse)) return;

        var total = new SortedDictionary<int, int>();
        var done = new Dictionary<int, int>();

        foreach (var m in TargetNPCMarker.All)
        {
            if (m.course != currentCourse) continue;
            if (!total.ContainsKey(m.floor)) { total[m.floor] = 0; done[m.floor] = 0; }
            total[m.floor]++;
            if (m.interacted) done[m.floor]++;
        }

        int all = 0, allDone = 0;
        var sb = new StringBuilder();
        foreach (var kv in total)
        {
            sb.Append($"Floor {kv.Key}: {done[kv.Key]}/{kv.Value}\n");
            all += kv.Value;
            allDone += done[kv.Key];
        }
        sb.Insert(0, $"{currentCourse}: {allDone}/{all} found\n");

        string result = sb.ToString();
        foreach (var l in labels)
            if (l != null) l.text = result;

        UpdateBox();
    }

    void UpdateBox()
    {
        if (!showBox || background == null || labels.Length == 0 || labels[0] == null) return;

        var main = labels[0];
        main.ForceMeshUpdate();

        Bounds b = main.textBounds;
        var rt = background.rectTransform;

        // stick the box's left edge to the left edge of the text
        Vector3 leftMid = main.transform.TransformPoint(new Vector3(b.min.x, b.center.y, 0f));
        rt.position = leftMid;
        rt.localPosition += new Vector3(-padding.x, 0f, 0f);   // push left by the padding

        rt.sizeDelta = new Vector2(
            b.size.x * main.rectTransform.localScale.x,
            b.size.y * main.rectTransform.localScale.y) + padding * 2f;
    }
}