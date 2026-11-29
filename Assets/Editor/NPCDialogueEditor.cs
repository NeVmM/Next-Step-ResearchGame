using UnityEngine;
using UnityEditor;
using UnityEditorInternal;
using System.Collections.Generic;

// IMPORTANT: this file must live inside a folder named "Editor" anywhere under
// Assets (e.g. Assets/Editor/NPCDialogueEditor.cs), or Unity will refuse to
// compile it / it will end up in your build.
//
// This assumes NPCDialogue has a field called "dialogueDatabase" of type
// List<DialogueNode> (that's what DialogueManager.cs reads from). If your
// actual field name is different, change the string below.
[CustomEditor(typeof(NPCDialogue), true)] // "true" = also applies to UniqueNPC
public class NPCDialogueEditor : Editor
{
    private const string DatabaseFieldName = "dialogueDatabase";
    private const float Spacing = 4f;

    private ReorderableList nodeList;
    private readonly Dictionary<string, int> tabByNodePath = new Dictionary<string, int>();

    private void OnEnable()
    {
        SerializedProperty dialogueDatabaseProp = serializedObject.FindProperty(DatabaseFieldName);
        if (dialogueDatabaseProp == null) return;

        nodeList = new ReorderableList(serializedObject, dialogueDatabaseProp, true, true, true, true)
        {
            drawHeaderCallback = rect => EditorGUI.LabelField(rect, "Dialogue Nodes"),

            elementHeightCallback = index =>
                GetNodeHeight(dialogueDatabaseProp.GetArrayElementAtIndex(index)),

            drawElementCallback = (rect, index, active, focused) =>
                DrawNode(rect, dialogueDatabaseProp.GetArrayElementAtIndex(index)),

            onAddCallback = list =>
            {
                int index = list.serializedProperty.arraySize;
                list.serializedProperty.InsertArrayElementAtIndex(index);
                SerializedProperty node = list.serializedProperty.GetArrayElementAtIndex(index);

                // Unity's default "+" duplicates the previous element's values.
                // Force everything back to blank instead, with a continuous
                // "Element N" name (node 0 is always the starting node).
                string defaultName = index == 0 ? "Element 0 (starting)" : $"Element {index}";
                node.FindPropertyRelative("nodeName").stringValue = defaultName;
                node.FindPropertyRelative("dialogueLines").arraySize = 0;
                node.FindPropertyRelative("choices").arraySize = 0;
            }
        };
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        // Draw every other field on the component generically, so this editor
        // keeps working even if NPCDialogue has fields we don't know about.
        SerializedProperty iterator = serializedObject.GetIterator();
        bool enterChildren = true;
        while (iterator.NextVisible(enterChildren))
        {
            enterChildren = false;
            if (iterator.propertyPath == "m_Script") continue;
            if (iterator.name == DatabaseFieldName) continue;
            EditorGUILayout.PropertyField(iterator, true);
        }

        EditorGUILayout.Space();

        if (nodeList != null)
        {
            nodeList.DoLayoutList();
        }
        else
        {
            EditorGUILayout.HelpBox(
                $"Couldn't find a '{DatabaseFieldName}' field on NPCDialogue. " +
                "Update DatabaseFieldName at the top of NPCDialogueEditor.cs to match your actual field name.",
                MessageType.Warning);
        }

        serializedObject.ApplyModifiedProperties();
    }

    // ---------------- Node (foldout + tabs) ----------------

    private float GetNodeHeight(SerializedProperty node)
    {
        float h = EditorGUIUtility.singleLineHeight + Spacing; // foldout row
        if (!node.isExpanded) return h;

        h += EditorGUIUtility.singleLineHeight + Spacing; // node name field
        h += EditorGUIUtility.singleLineHeight + Spacing; // tab toolbar

        h += GetTab(node) == 0 ? GetLinesListHeight(node) : GetChoicesListHeight(node);
        return h + Spacing * 2;
    }

    private void DrawNode(Rect rect, SerializedProperty node)
    {
        rect.y += Spacing / 2;

        SerializedProperty nodeNameProp = node.FindPropertyRelative("nodeName");
        Rect foldoutRect = new Rect(rect.x, rect.y, rect.width, EditorGUIUtility.singleLineHeight);
        node.isExpanded = EditorGUI.Foldout(
            foldoutRect, node.isExpanded,
            string.IsNullOrEmpty(nodeNameProp.stringValue) ? "(unnamed node)" : nodeNameProp.stringValue,
            true);

        if (!node.isExpanded) return;

        float y = foldoutRect.yMax + Spacing;

        Rect nameRect = new Rect(rect.x, y, rect.width, EditorGUIUtility.singleLineHeight);
        EditorGUI.PropertyField(nameRect, nodeNameProp, new GUIContent("Node Name"));
        y = nameRect.yMax + Spacing;

        int tab = GetTab(node);
        Rect tabRect = new Rect(rect.x, y, rect.width, EditorGUIUtility.singleLineHeight);
        int newTab = GUI.Toolbar(tabRect, tab, new[] { "Dialogue", "Choices" });
        if (newTab != tab) SetTab(node, newTab);
        y = tabRect.yMax + Spacing;

        if (newTab == 0)
        {
            Rect listRect = new Rect(rect.x, y, rect.width, GetLinesListHeight(node));
            BuildLinesList(node).DoList(listRect);
        }
        else
        {
            Rect listRect = new Rect(rect.x, y, rect.width, GetChoicesListHeight(node));
            BuildChoicesList(node).DoList(listRect);
        }
    }

    private int GetTab(SerializedProperty node) =>
        tabByNodePath.TryGetValue(node.propertyPath, out int t) ? t : 0;

    private void SetTab(SerializedProperty node, int tab) =>
        tabByNodePath[node.propertyPath] = tab;

    // ---------------- Dialogue Lines tab ----------------

    private float GetLinesListHeight(SerializedProperty node)
    {
        SerializedProperty lines = node.FindPropertyRelative("dialogueLines");
        int count = Mathf.Max(lines.arraySize, 1);
        // text area (2 lines) + is-player toggle + exit toggle + jump dropdown
        return 40f + count * (EditorGUIUtility.singleLineHeight * 5f + 14f);
    }

    private ReorderableList BuildLinesList(SerializedProperty node)
    {
        SerializedProperty lines = node.FindPropertyRelative("dialogueLines");
        SerializedProperty allNodes = serializedObject.FindProperty(DatabaseFieldName);

        var list = new ReorderableList(node.serializedObject, lines, true, true, true, true)
        {
            drawHeaderCallback = rect => EditorGUI.LabelField(rect, "Dialogue Lines"),
            elementHeightCallback = index => EditorGUIUtility.singleLineHeight * 5f + 12f,

            drawElementCallback = (rect, index, active, focused) =>
            {
                SerializedProperty line = lines.GetArrayElementAtIndex(index);
                SerializedProperty textProp = line.FindPropertyRelative("text");
                SerializedProperty isPlayerProp = line.FindPropertyRelative("isPlayer");
                SerializedProperty exitProp = line.FindPropertyRelative("exitDialogue");
                SerializedProperty nextNodeProp = line.FindPropertyRelative("nextNodeIndex");

                float lh = EditorGUIUtility.singleLineHeight;
                rect.y += 2;

                Rect textRect = new Rect(rect.x, rect.y, rect.width, lh * 2f);
                textProp.stringValue = EditorGUI.TextArea(textRect, textProp.stringValue);

                Rect toggleRect = new Rect(rect.x, textRect.yMax + 2, rect.width, lh);
                isPlayerProp.boolValue = EditorGUI.ToggleLeft(toggleRect, "Is Player Line", isPlayerProp.boolValue);

                Rect exitRect = new Rect(rect.x, toggleRect.yMax + 2, rect.width, lh);
                exitProp.boolValue = EditorGUI.ToggleLeft(exitRect, "Exit Dialogue After This Line", exitProp.boolValue);

                Rect nextRect = new Rect(rect.x, exitRect.yMax + 2, rect.width, lh);
                using (new EditorGUI.DisabledScope(exitProp.boolValue))
                {
                    DrawLineJumpDropdown(nextRect, nextNodeProp, allNodes);
                }
            },

            onAddCallback = l =>
            {
                int index = l.serializedProperty.arraySize;
                l.serializedProperty.InsertArrayElementAtIndex(index);
                SerializedProperty newLine = l.serializedProperty.GetArrayElementAtIndex(index);
                newLine.FindPropertyRelative("text").stringValue = "";
                newLine.FindPropertyRelative("isPlayer").boolValue = false;
                newLine.FindPropertyRelative("exitDialogue").boolValue = false;
                newLine.FindPropertyRelative("nextNodeIndex").intValue = -1;
            }
        };
        return list;
    }

    // Same idea as DrawNodeDropdown, but includes a "Continue" option (-1)
    // since most lines should just fall through to the next line as normal.
    private void DrawLineJumpDropdown(Rect rect, SerializedProperty nextNodeIndexProp, SerializedProperty allNodes)
    {
        int nodeCount = allNodes.arraySize;
        string[] options = new string[nodeCount + 1];
        options[0] = "— Continue —";
        for (int i = 0; i < nodeCount; i++)
        {
            SerializedProperty n = allNodes.GetArrayElementAtIndex(i);
            string name = n.FindPropertyRelative("nodeName").stringValue;
            options[i + 1] = $"{i}: {(string.IsNullOrEmpty(name) ? "(unnamed)" : name)}";
        }

        int currentValue = nextNodeIndexProp.intValue;
        int currentSelection = Mathf.Clamp(currentValue + 1, 0, nodeCount); // -1 -> 0 ("Continue")
        int selected = EditorGUI.Popup(rect, "Jump To Node", currentSelection, options);
        nextNodeIndexProp.intValue = selected - 1; // back to -1-based (-1 = continue)
    }

    // ---------------- Choices tab ----------------

    private float GetChoicesListHeight(SerializedProperty node)
    {
        SerializedProperty choices = node.FindPropertyRelative("choices");
        int count = Mathf.Max(choices.arraySize, 1);
        return 40f + count * (EditorGUIUtility.singleLineHeight * 4f + 12f);
    }

    private ReorderableList BuildChoicesList(SerializedProperty node)
    {
        SerializedProperty choices = node.FindPropertyRelative("choices");
        SerializedProperty allNodes = serializedObject.FindProperty(DatabaseFieldName);

        var list = new ReorderableList(node.serializedObject, choices, true, true, true, true)
        {
            drawHeaderCallback = rect => EditorGUI.LabelField(rect, "Choices"),
            elementHeightCallback = index => EditorGUIUtility.singleLineHeight * 4f + 10f,

            drawElementCallback = (rect, index, active, focused) =>
            {
                SerializedProperty choice = choices.GetArrayElementAtIndex(index);
                SerializedProperty choiceTextProp = choice.FindPropertyRelative("choiceText");
                SerializedProperty nextNodeProp = choice.FindPropertyRelative("nextNodeIndex");
                SerializedProperty exitProp = choice.FindPropertyRelative("exitDialogue");
                SerializedProperty affinityProp = choice.FindPropertyRelative("affinityDelta");

                float lh = EditorGUIUtility.singleLineHeight;
                rect.y += 2;

                // Drawn manually (not via PropertyField) so attribute decorators
                // like [Header("Affinity Impact")] on the model class don't get
                // re-rendered on top of these rows and squash the input box.
                Rect textRect = new Rect(rect.x, rect.y, rect.width, lh);
                choiceTextProp.stringValue = EditorGUI.TextField(textRect, "Choice Text", choiceTextProp.stringValue);

                Rect exitRect = new Rect(rect.x, textRect.yMax + 2, rect.width, lh);
                exitProp.boolValue = EditorGUI.Toggle(exitRect, "Exit Dialogue", exitProp.boolValue);

                Rect nextRect = new Rect(rect.x, exitRect.yMax + 2, rect.width, lh);
                using (new EditorGUI.DisabledScope(exitProp.boolValue))
                {
                    DrawNodeDropdown(nextRect, nextNodeProp, allNodes);
                }

                Rect affinityRect = new Rect(rect.x, nextRect.yMax + 2, rect.width, lh);
                affinityProp.intValue = EditorGUI.IntField(affinityRect, "Affinity Delta", affinityProp.intValue);
            },

            onAddCallback = l =>
            {
                int index = l.serializedProperty.arraySize;
                l.serializedProperty.InsertArrayElementAtIndex(index);
                SerializedProperty newChoice = l.serializedProperty.GetArrayElementAtIndex(index);
                newChoice.FindPropertyRelative("choiceText").stringValue = "";
                newChoice.FindPropertyRelative("nextNodeIndex").intValue = 0;
                newChoice.FindPropertyRelative("exitDialogue").boolValue = false;
                newChoice.FindPropertyRelative("affinityDelta").intValue = 0;
            }
        };
        return list;
    }

    private void DrawNodeDropdown(Rect rect, SerializedProperty nextNodeIndexProp, SerializedProperty allNodes)
    {
        int count = allNodes.arraySize;
        if (count == 0)
        {
            EditorGUI.LabelField(rect, "Next Node", "(no nodes yet)");
            return;
        }

        string[] options = new string[count];
        for (int i = 0; i < count; i++)
        {
            SerializedProperty n = allNodes.GetArrayElementAtIndex(i);
            string name = n.FindPropertyRelative("nodeName").stringValue;
            options[i] = $"{i}: {(string.IsNullOrEmpty(name) ? "(unnamed)" : name)}";
        }

        int current = Mathf.Clamp(nextNodeIndexProp.intValue, 0, count - 1);
        int selected = EditorGUI.Popup(rect, "Next Node", current, options);
        nextNodeIndexProp.intValue = selected;
    }
}