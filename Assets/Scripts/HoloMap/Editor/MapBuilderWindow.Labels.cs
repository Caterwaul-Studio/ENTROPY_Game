using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public partial class MapBuilderWindow
{
    const float MinLabelPixels = 8f;
    const float MaxLabelPixels = 64f;
    const float MinLabelSize = 0.25f;
    const float MaxLabelSize = 5f;

    static readonly int PlaceHint = "MapBuilderPlaceLabel".GetHashCode();
    static readonly int LabelTextHint = "MapBuilderLabelText".GetHashCode();

    const float PickPixels = 10f;
    const float PickTiePixels = 3f;

    // Just under Unity's 5px default, so label text beats box select
    const float LabelTextPickDistance = 4.9f;
    static readonly Color LabelShadowColor = new Color(0f, 0f, 0f, 0.8f);
    static readonly Color SceneLabelColor = new Color(0.85f, 0.95f, 1f, 1f);
    static readonly GUIContent LabelSizeLabel = new GUIContent("Label Size (m)");
    static readonly GUIContent SmallLabelSizeLabel = new GUIContent("Small Label Size (m)");
    static readonly GUIContent SmallLabel = new GUIContent("Small");
    static readonly GUIContent LabelColorLabel = new GUIContent("Label Color");
    static readonly GUIContent LabelFontLabel = new GUIContent("Label Font");
    static readonly GUIContent FindButton = new GUIContent("Find");

    private bool placingLabels;
    private bool toolsWereHidden;
    private int selectedLabel = -1;
    private Transform hoverSource;
    private GUIStyle sceneLabelStyle;
    private readonly GUIContent sceneLabelContent = new GUIContent();

    // The overlay's outlines in world space, for clicking map pieces
    private struct PickShape
    {
        public Transform source;
        public Vector3[] lines;
        public Bounds bounds;
    }
    private readonly List<PickShape> pickShapes = new List<PickShape>();
    private bool pickShapesStale = true;

    private void SetPlacing(bool placing)
    {
        if (placing == placingLabels) return;

        placingLabels = placing;
        if (placing)
        {
            SelectBox(-1, -1);
            toolsWereHidden = Tools.hidden;
            Tools.hidden = true;
            overlayIsStale = true;
        }
        else
        {
            Tools.hidden = toolsWereHidden;
            hoverSource = null;
        }
        Repaint();
        SceneView.RepaintAll();
    }

    private void SelectLabel(int index)
    {
        selectedLabel = index;
        selectedSector = selectedBox = -1;
        Selection.activeObject = null;
        Repaint();
    }

    private void MarkLabelsChanged(MapLevel owner)
    {
        EditorUtility.SetDirty(owner);
        Repaint();
        SceneView.RepaintAll();
    }

    private bool IsHighlighted(Transform source)
    {
        if (source == hoverSource) return true;
        if (overlayLevel == null || selectedLabel < 0 || selectedLabel >= overlayLevel.labels.Count) return false;

        GameObject anchor = overlayLevel.labels[selectedLabel].anchor;
        return anchor != null && anchor.transform == source;
    }

    private void DrawLabelsSection()
    {
        EditorGUILayout.Space();
        GUILayout.Label($"Labels ({level.labels.Count})", EditorStyles.boldLabel);

        EditorGUI.BeginChangeCheck();
        float size = EditorGUILayout.Slider(LabelSizeLabel, level.labelSize, MinLabelSize, MaxLabelSize);
        float smallSize = EditorGUILayout.Slider(SmallLabelSizeLabel, level.smallLabelSize, MinLabelSize, MaxLabelSize);
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(level, "Change Label Size");
            level.labelSize = Mathf.Round(size * 10f) / 10f;
            level.smallLabelSize = Mathf.Round(smallSize * 20f) / 20f;
            MarkLabelsChanged(level);
        }

        var font = (TMP_FontAsset)EditorGUILayout.ObjectField(LabelFontLabel, library.labelFont, typeof(TMP_FontAsset), false);
        if (font != library.labelFont)
        {
            Undo.RecordObject(library, "Change Label Font");
            library.labelFont = font;
            MarkChanged(library);
        }

        EditorGUI.BeginChangeCheck();
        Color color = EditorGUILayout.ColorField(LabelColorLabel, library.labelColor);
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(library, "Change Label Color");
            library.labelColor = color;
            MarkChanged(library);
        }

        if (level.labels.Count == 0)
        {
            EditorGUILayout.HelpBox("No labels yet. Press Place Labels, then click a map piece or door in the Scene view.", MessageType.None);
            return;
        }

        for (int i = 0; i < level.labels.Count; i++)
        {
            if (DrawLabelRow(i))
            {
                RemoveLabelLater(level, i);
                break;
            }
        }
    }

    private void RemoveLabelLater(MapLevel owner, int index)
    {
        GUI.FocusControl(null);
        EditorApplication.delayCall += () =>
        {
            if (owner == null || index >= owner.labels.Count) return;

            Undo.RecordObject(owner, "Remove Map Label");
            owner.labels.RemoveAt(index);
            if (selectedLabel == index) selectedLabel = -1;
            else if (selectedLabel > index) selectedLabel--;
            MarkLabelsChanged(owner);
        };
    }

    private bool DrawLabelRow(int index)
    {
        MapLevel.LabelEntry label = level.labels[index];
        bool lost = !MapBuilder.GetLabelPosition(label, level.transform, out Vector3 world);

        using (new EditorGUILayout.HorizontalScope())
        {
            using (new EditorGUI.DisabledScope(lost))
            {
                if (GUILayout.Button(FindButton, GUILayout.Width(40)))
                {
                    FindLabel(index, world);
                }
            }

            if (lost)
            {
                var warning = new GUIContent(EditorGUIUtility.IconContent("console.warnicon.sml").image, "Its anchor was deleted. Set a new one or remove the label");
                GUILayout.Label(warning, GUILayout.Width(20));
            }

            string text = EditorGUILayout.DelayedTextField(label.text);
            if (text != label.text)
            {
                Undo.RecordObject(level, "Rename Map Label");
                label.text = text;
                MarkLabelsChanged(level);
            }

            bool small = GUILayout.Toggle(label.small, SmallLabel, EditorStyles.miniButton, GUILayout.Width(44));
            if (small != label.small)
            {
                Undo.RecordObject(level, "Change Label Size");
                label.small = small;
                MarkLabelsChanged(level);
            }

            var anchor = (GameObject)EditorGUILayout.ObjectField(label.anchor, typeof(GameObject), true, GUILayout.Width(140));
            if (anchor != label.anchor)
            {
                SetAnchor(label, anchor, lost, world);
            }

            if (GUILayout.Button("X", GUILayout.Width(22))) return true;
        }
        return false;
    }

    private void SetAnchor(MapLevel.LabelEntry label, GameObject anchor, bool lost, Vector3 world)
    {
        if (anchor != null && anchor.scene != level.gameObject.scene)
        {
            report.Clear();
            report.Add($"{anchor.name} can't be a label's anchor: it has to be an object in the level's scene.");
            return;
        }

        Undo.RecordObject(level, "Change Label Anchor");
        label.anchor = anchor;
        if (lost && anchor != null) world = MapBuilder.GetLabelSpot(anchor.transform, level.transform);
        MapBuilder.SetLabelPosition(label, level.transform, world);
        MarkLabelsChanged(level);
    }

    private void FindLabel(int index, Vector3 world)
    {
        if (!showOverlay)
        {
            showOverlay = true;
            overlayIsStale = true;
        }

        // Refresh first so it can't clear the new selection
        RefreshOverlay();
        SelectLabel(index);

        SceneView view = SceneView.lastActiveSceneView;
        if (view != null) view.Frame(new Bounds(world, Vector3.one * level.labelSize * 4f), false);
        SceneView.RepaintAll();
    }

    private int AddLabel(MapLevel owner, Transform piece, Vector3? spot)
    {
        var label = new MapLevel.LabelEntry
        {
            text = piece != null ? MapBuilder.GetLabelText(piece.name) : "Label",
            anchor = piece != null ? piece.gameObject : null,
        };

        Undo.RecordObject(owner, "Add Map Label");
        MapBuilder.SetLabelPosition(label, owner.transform, spot ?? MapBuilder.GetLabelSpot(piece, owner.transform));
        owner.labels.Add(label);
        SelectLabel(owner.labels.Count - 1);
        MarkLabelsChanged(owner);
        return selectedLabel;
    }

    private void RefreshPickShapes()
    {
        pickShapesStale = false;
        pickShapes.Clear();
        foreach (MapBuilder.Placement placement in overlayPlacements)
        {
            if (placement.source == null || !placement.active) continue;

            List<Vector3> local = placement.proxy != null ? GetBoxLines(GetProxyBounds(placement.proxy))
                : placement.wires.Count > 0 ? MapBuilder.GetWireLines(placement)
                : MapBuilder.HasShape(placement.kind) ? GetBoxLines(placement.box)
                : null;
            if (local == null || local.Count < 2) continue;

            Matrix4x4 world = placement.source.localToWorldMatrix;
            var lines = new Vector3[local.Count];
            for (int i = 0; i < lines.Length; i++) lines[i] = world.MultiplyPoint3x4(local[i]);
            var bounds = new Bounds(lines[0], Vector3.zero);
            foreach (Vector3 point in lines) bounds.Encapsulate(point);
            pickShapes.Add(new PickShape { source = placement.source, lines = lines, bounds = bounds });
        }
    }

    private static Bounds GetProxyBounds(GameObject proxy)
    {
        Bounds bounds = default;
        bool any = false;
        foreach (MeshFilter filter in proxy.GetComponentsInChildren<MeshFilter>())
        {
            if (filter.sharedMesh == null) continue;
            Matrix4x4 local = proxy.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            foreach (Vector3 corner in GetBoxLines(filter.sharedMesh.bounds))
            {
                Vector3 point = local.MultiplyPoint3x4(corner);
                if (!any) bounds = new Bounds(point, Vector3.zero);
                bounds.Encapsulate(point);
                any = true;
            }
        }
        return bounds;
    }

    private static List<Vector3> GetBoxLines(Bounds box)
    {
        var corners = new Vector3[8];
        for (int i = 0; i < 8; i++)
        {
            corners[i] = box.center + Vector3.Scale(box.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
        }
        var lines = new List<Vector3>();
        for (int i = 0; i < 8; i++)
        {
            for (int bit = 1; bit < 8; bit <<= 1)
            {
                if ((i & bit) != 0) continue;
                lines.Add(corners[i]);
                lines.Add(corners[i | bit]);
            }
        }
        return lines;
    }

    // The outline nearest the mouse, and on a near tie the smaller piece, so a door beats the hall around it
    private Transform PickPiece(Vector2 mouse, Camera camera)
    {
        if (pickShapesStale) RefreshPickShapes();

        var near = new List<(PickShape shape, float distance)>();
        float closest = PickPixels;
        foreach (PickShape shape in pickShapes)
        {
            if (!IsNearOnScreen(shape.bounds, mouse, camera)) continue;

            float distance = float.MaxValue;
            for (int i = 0; i + 1 < shape.lines.Length; i += 2)
            {
                if (!ToScreen(shape.lines[i], camera, out Vector2 a) || !ToScreen(shape.lines[i + 1], camera, out Vector2 b)) continue;
                distance = Mathf.Min(distance, HandleUtility.DistancePointLine(mouse, a, b));
            }
            if (distance > PickPixels) continue;
            near.Add((shape, distance));
            closest = Mathf.Min(closest, distance);
        }

        Transform best = null;
        float bestSize = float.MaxValue;
        foreach ((PickShape shape, float distance) in near)
        {
            float size = shape.bounds.size.sqrMagnitude;
            if (distance > closest + PickTiePixels || size >= bestSize) continue;
            best = shape.source;
            bestSize = size;
        }
        return best;
    }

    private static bool ToScreen(Vector3 world, Camera camera, out Vector2 screen)
    {
        screen = HandleUtility.WorldToGUIPoint(world);
        return camera.WorldToViewportPoint(world).z > 0f;
    }

    private static bool IsNearOnScreen(Bounds bounds, Vector2 mouse, Camera camera)
    {
        Rect rect = default;
        bool any = false;
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = bounds.center + Vector3.Scale(bounds.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
            if (!ToScreen(corner, camera, out Vector2 point)) continue;
            if (!any) rect = new Rect(point, Vector2.zero);
            rect.min = Vector2.Min(rect.min, point);
            rect.max = Vector2.Max(rect.max, point);
            any = true;
        }
        if (!any) return false;
        rect.min -= Vector2.one * PickPixels;
        rect.max += Vector2.one * PickPixels;
        return rect.Contains(mouse);
    }

    private void PlaceLabel(Vector2 mouse, bool exactSpot, Camera camera)
    {
        Transform piece = PickPiece(mouse, camera);
        Vector3? spot = null;
        if (exactSpot || piece == null)
        {
            if (!HandleUtility.PlaceObject(mouse, out Vector3 hit, out _)) return;
            spot = hit + overlayLevel.transform.up * MapBuilder.LabelGap;
        }
        AddLabel(overlayLevel, piece, spot);
    }

    private void OnLabelsSceneGUI(SceneView view)
    {
        if (!DrawsInScene || library == null) return;

        if (EditorApplication.isPlayingOrWillChangePlaymode || StageUtility.GetCurrentStageHandle() != StageUtility.GetMainStageHandle())
        {
            SetPlacing(false);
            return;
        }

        RefreshOverlay();
        if (overlayLevel == null)
        {
            SetPlacing(false);
            return;
        }

        DrawSceneLabels(view);
        if (placingLabels) HandlePlacing(view);
    }

    private void DrawSceneLabels(SceneView view)
    {
        UnityEngine.Event current = UnityEngine.Event.current;
        Camera camera = view.camera;
        int clicked = -1;
        for (int i = 0; i < overlayLevel.labels.Count; i++)
        {
            MapLevel.LabelEntry label = overlayLevel.labels[i];
            if (string.IsNullOrWhiteSpace(label.text) || !MapBuilder.GetLabelPosition(label, overlayLevel.transform, out Vector3 world)) continue;
            if (camera.WorldToViewportPoint(world).z <= 0f) continue;

            Rect rect = GetSceneLabelRect(label.text.Trim(), world, camera, i == selectedLabel, label.small ? overlayLevel.smallLabelSize : overlayLevel.labelSize);
            int textId = GUIUtility.GetControlID(LabelTextHint, FocusType.Passive);
            switch (current.GetTypeForControl(textId))
            {
                case EventType.Repaint:
                    DrawSceneLabel(rect);
                    break;

                case EventType.Layout:
                    // Later labels win ties, so the one on top gets the click
                    if (!placingLabels && rect.Contains(current.mousePosition)) HandleUtility.AddControl(textId, LabelTextPickDistance);
                    break;

                case EventType.MouseDown:
                    if (current.button == 0 && !current.alt && HandleUtility.nearestControl == textId) clicked = i;
                    break;
            }

            float dot = HandleUtility.GetHandleSize(world) * 0.06f;
            using (new Handles.DrawingScope(i == selectedLabel ? Color.white : SceneLabelColor))
            {
                if (Handles.Button(world, Quaternion.identity, dot, dot * 1.5f, Handles.DotHandleCap))
                {
                    SelectLabel(i);
                }
            }

            if (i == selectedLabel && !placingLabels)
            {
                EditorGUI.BeginChangeCheck();
                Vector3 moved = Handles.PositionHandle(world, Quaternion.identity);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(overlayLevel, "Move Map Label");
                    MapBuilder.SetLabelPosition(label, overlayLevel.transform, moved);
                    MarkLabelsChanged(overlayLevel);
                }
            }
        }

        if (clicked >= 0 && current.type == EventType.MouseDown)
        {
            SelectLabel(clicked);
            current.Use();
        }

        if (!placingLabels && selectedLabel >= 0 && current.type == EventType.KeyDown && current.keyCode == KeyCode.Escape)
        {
            selectedLabel = -1;
            current.Use();
            Repaint();
        }
    }

    private Rect GetSceneLabelRect(string text, Vector3 world, Camera camera, bool selected, float labelSize)
    {
        Vector2 bottom = HandleUtility.WorldToGUIPoint(world);
        Vector2 top = HandleUtility.WorldToGUIPoint(world + camera.transform.up * labelSize);
        float pixels = Mathf.Clamp(Vector2.Distance(bottom, top), MinLabelPixels, MaxLabelPixels);

        if (sceneLabelStyle == null)
        {
            sceneLabelStyle = new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.LowerCenter };
        }
        sceneLabelStyle.fontSize = Mathf.RoundToInt(pixels);
        sceneLabelStyle.normal.textColor = selected ? Color.white : SceneLabelColor;

        sceneLabelContent.text = text;
        Vector2 size = sceneLabelStyle.CalcSize(sceneLabelContent);
        return new Rect(bottom.x - size.x * 0.5f, bottom.y - size.y, size.x, size.y);
    }

    private void DrawSceneLabel(Rect rect)
    {
        Color color = sceneLabelStyle.normal.textColor;
        Handles.BeginGUI();
        sceneLabelStyle.normal.textColor = LabelShadowColor;
        GUI.Label(new Rect(rect.x + 1f, rect.y + 1f, rect.width, rect.height), sceneLabelContent, sceneLabelStyle);
        sceneLabelStyle.normal.textColor = color;
        GUI.Label(rect, sceneLabelContent, sceneLabelStyle);
        Handles.EndGUI();
    }

    private void HandlePlacing(SceneView view)
    {
        UnityEngine.Event current = UnityEngine.Event.current;
        int id = GUIUtility.GetControlID(PlaceHint, FocusType.Passive);
        EditorGUIUtility.AddCursorRect(new Rect(0f, 0f, view.position.width, view.position.height), MouseCursor.ArrowPlus);

        switch (current.GetTypeForControl(id))
        {
            case EventType.Layout:
                HandleUtility.AddDefaultControl(id);
                break;

            case EventType.MouseMove:
                Transform hovered = HandleUtility.nearestControl == id ? PickPiece(current.mousePosition, view.camera) : null;
                if (hovered != hoverSource)
                {
                    hoverSource = hovered;
                    view.Repaint();
                }
                break;

            case EventType.MouseLeaveWindow:
                if (hoverSource != null)
                {
                    hoverSource = null;
                    view.Repaint();
                }
                break;

            case EventType.MouseDown:
                if (current.button == 0 && !current.alt && HandleUtility.nearestControl == id)
                {
                    GUIUtility.hotControl = id;
                    PlaceLabel(current.mousePosition, current.shift, view.camera);
                    current.Use();
                }
                break;

            case EventType.MouseUp:
                if (GUIUtility.hotControl == id)
                {
                    GUIUtility.hotControl = 0;
                    current.Use();
                }
                break;

            case EventType.KeyDown:
                if (current.keyCode == KeyCode.Escape)
                {
                    SetPlacing(false);
                    current.Use();
                }
                break;
        }
    }
}
