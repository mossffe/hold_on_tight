using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class ScatterBrushWindow : EditorWindow
{
    private enum BrushMode { Paint, Erase }

    private bool brushActive = false;
    private BrushMode mode = BrushMode.Paint;
    private float brushRadius = 2.0f;
    private int countPerClick = 3;
    private float minSpacing = 0.5f;
    private Vector2 scaleRange = new Vector2(0.8f, 1.3f);
    private bool alignToNormal = true;
    private bool randomYRotation = true;
    private Transform parentContainer;
    private LayerMask targetLayers = ~0;

    [SerializeField] private List<GameObject> prefabs = new List<GameObject>();
    private SerializedObject serializedWindow;
    private SerializedProperty prefabsProperty;
    private Vector3 lastPaintPos;

    [MenuItem("Tools/Prefab Scatter Brush")]
    public static void ShowWindow()
    {
        GetWindow<ScatterBrushWindow>("Scatter Brush");
    }

    private void OnEnable()
    {
        serializedWindow = new SerializedObject(this);
        prefabsProperty = serializedWindow.FindProperty("prefabs");
        SceneView.duringSceneGui += OnSceneGUI;
    }

    private void OnDisable()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
    }

    private void OnGUI()
    {
        serializedWindow.Update();

        EditorGUILayout.Space();
        brushActive = GUILayout.Toggle(brushActive, brushActive ? "Brush ACTIVE (Click/Drag in Scene)" : "Enable Scatter Brush", "Button", GUILayout.Height(30));
        EditorGUILayout.Space();

        mode = (BrushMode)GUILayout.Toolbar((int)mode, new[] { "Paint Mode", "Eraser Mode" }, GUILayout.Height(24));
        EditorGUILayout.Space();

        brushRadius = EditorGUILayout.Slider("Brush Radius", brushRadius, 0.1f, 20f);

        if (mode == BrushMode.Paint)
        {
            countPerClick = EditorGUILayout.IntSlider("Density (Per Stamp)", countPerClick, 1, 25);
            minSpacing = EditorGUILayout.Slider("Min Spacing", minSpacing, 0.05f, 5f);
            scaleRange = EditorGUILayout.Vector2Field("Random Scale (Min / Max)", scaleRange);
            alignToNormal = EditorGUILayout.Toggle("Align to Surface Slope", alignToNormal);
            randomYRotation = EditorGUILayout.Toggle("Random Y Rotation", randomYRotation);
        }

        parentContainer = (Transform)EditorGUILayout.ObjectField("Parent Container (Optional)", parentContainer, typeof(Transform), true);

        EditorGUILayout.Space();
        EditorGUILayout.PropertyField(prefabsProperty, new GUIContent("Prefabs to Scatter / Erase"), true);
        serializedWindow.ApplyModifiedProperties();

        if (brushActive)
        {
            EditorGUILayout.HelpBox("Left-Click or Drag in Scene View. Hold Shift while in Paint Mode to quickly erase.", MessageType.Info);
        }
    }

    private void OnSceneGUI(SceneView sceneView)
    {
        if (!brushActive || prefabs == null || prefabs.Count == 0) return;

        Event e = Event.current;
        Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);

        if (Physics.Raycast(ray, out RaycastHit hit, 500f, targetLayers))
        {
            bool isErasing = mode == BrushMode.Erase || e.shift;

            Handles.color = isErasing ? new Color(1f, 0.25f, 0.25f, 0.9f) : new Color(0.2f, 0.9f, 1f, 0.9f);
            Handles.DrawWireDisc(hit.point, hit.normal, brushRadius);
            sceneView.Repaint();

            int controlID = GUIUtility.GetControlID(FocusType.Passive);
            HandleUtility.AddDefaultControl(controlID);

            if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && e.button == 0 && !e.alt)
            {
                if (isErasing)
                {
                    EraseInRadius(hit.point);
                    e.Use();
                }
                else if (e.type == EventType.MouseDown || Vector3.Distance(hit.point, lastPaintPos) >= minSpacing)
                {
                    ScatterAtPoint(hit.point, hit.normal);
                    lastPaintPos = hit.point;
                    e.Use();
                }
            }
        }
    }

    private void ScatterAtPoint(Vector3 center, Vector3 normal)
    {
        Quaternion surfaceRot = Quaternion.FromToRotation(Vector3.up, normal);

        for (int i = 0; i < countPerClick; i++)
        {
            GameObject chosenPrefab = prefabs[Random.Range(0, prefabs.Count)];
            if (chosenPrefab == null) continue;

            Vector2 randomCircle = Random.insideUnitCircle * brushRadius;
            Vector3 offset = surfaceRot * new Vector3(randomCircle.x, 0f, randomCircle.y);
            Vector3 rayStart = center + offset + normal * 2f;

            if (Physics.Raycast(rayStart, -normal, out RaycastHit subHit, 5f, targetLayers))
            {
                GameObject instance = PrefabUtility.InstantiatePrefab(chosenPrefab) as GameObject;
                if (instance == null)
                {
                    instance = Instantiate(chosenPrefab);
                }

                Undo.RegisterCreatedObjectUndo(instance, "Scatter Prefab");

                instance.transform.position = subHit.point;

                Quaternion rot = alignToNormal ? Quaternion.FromToRotation(Vector3.up, subHit.normal) : Quaternion.identity;
                if (randomYRotation)
                {
                    rot *= Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                }
                instance.transform.rotation = rot;

                float s = Random.Range(scaleRange.x, scaleRange.y);
                instance.transform.localScale = chosenPrefab.transform.localScale * s;

                if (parentContainer != null)
                {
                    instance.transform.SetParent(parentContainer, true);
                }
            }
        }
    }

    private void EraseInRadius(Vector3 center)
    {
        HashSet<GameObject> targetsToDelete = new HashSet<GameObject>();

        Collider[] hits = Physics.OverlapSphere(center, brushRadius);
        foreach (Collider col in hits)
        {
            if (col == null) continue;
            GameObject candidate = GetMatchingRoot(col.transform);
            if (candidate != null)
            {
                targetsToDelete.Add(candidate);
            }
        }

        if (parentContainer != null)
        {
            foreach (Transform child in parentContainer)
            {
                if (child != null && Vector3.Distance(child.position, center) <= brushRadius)
                {
                    targetsToDelete.Add(child.gameObject);
                }
            }
        }

        foreach (GameObject target in targetsToDelete)
        {
            if (target != null)
            {
                Undo.DestroyObjectImmediate(target);
            }
        }
    }

    private GameObject GetMatchingRoot(Transform hitTransform)
    {
        GameObject prefabRoot = PrefabUtility.GetNearestPrefabInstanceRoot(hitTransform.gameObject);
        if (prefabRoot != null)
        {
            GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(prefabRoot);
            if (source != null && prefabs.Contains(source))
            {
                return prefabRoot;
            }
        }

        Transform current = hitTransform;
        while (current != null)
        {
            if (parentContainer != null && current.parent == parentContainer)
            {
                return current.gameObject;
            }

            foreach (GameObject prefab in prefabs)
            {
                if (prefab != null && (current.name == prefab.name || current.name == prefab.name + "(Clone)"))
                {
                    return current.gameObject;
                }
            }

            current = current.parent;
        }

        return null;
    }
}