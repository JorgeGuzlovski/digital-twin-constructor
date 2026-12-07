using System.Collections.Generic;
using UnityEngine;

public class BeltSlats : MonoBehaviour
{
    [SerializeField] private Conveyor conveyor;
    [SerializeField] private GameObject slatPrefab;      // unit cube вдоль X; null = примитив
    [SerializeField] private float targetSpacing = 0.25f;
    [SerializeField, Range(0.1f, 1f)] private float fill = 0.8f;
    [SerializeField] private float beltWidth = 0.6f;
    [SerializeField] private float slatThickness = 0.03f;
    [SerializeField] private float rollerRadius = 0.08f;
    [SerializeField] private bool showReturnRun = false;
    [SerializeField] private Material material;
    [SerializeField] private Vector3 surfaceOffset = new Vector3(0f, -0.05f, 0f);

    private readonly List<Transform> slats = new List<Transform>();
    private float perimeter, straight, spacing, phase, radius;
    private int count;
    private Vector3 a, b;

    private void Start()
    {
        Build();
        if (Clock.Instance != null) Clock.Instance.OnSimulationTick += Tick;
    }

    private void OnDestroy()
    {
        if (Clock.Instance != null) Clock.Instance.OnSimulationTick -= Tick;
    }

    [ContextMenu("Rebuild")]
    public void Build()
    {
        for (int i = slats.Count - 1; i >= 0; i--)
            if (slats[i] != null) Destroy(slats[i].gameObject);
        slats.Clear();

        if (conveyor == null || conveyor.Segments.Count == 0) return;

        // Один ремень: от входа первой зоны до выхода последней
        Vector3 off = conveyor.transform.TransformVector(surfaceOffset);
        a = conveyor.Segments[0].GetEntryPoint() + off;
        b = conveyor.Segments[conveyor.Segments.Count - 1].GetEndPoint() + off;
        straight = Vector3.Distance(a, b);
        if (straight < 0.01f) return;

        radius = Mathf.Max(0.01f, rollerRadius);
        perimeter = 2f * straight + 2f * Mathf.PI * radius;
        count = Mathf.Max(4, Mathf.RoundToInt(perimeter / Mathf.Max(0.02f, targetSpacing)));
        spacing = perimeter / count;   // петля замыкается без шва

        for (int i = 0; i < count; i++)
        {
            GameObject go;
            if (slatPrefab != null) go = Instantiate(slatPrefab, transform);
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.transform.SetParent(transform, false);
                Collider c = go.GetComponent<Collider>();
                if (c != null) Destroy(c);
            }

            go.transform.localScale = new Vector3(spacing * fill, slatThickness, beltWidth);

            Renderer r = go.GetComponent<Renderer>();
            if (r != null && material != null) r.sharedMaterial = material;

            slats.Add(go.transform);
        }

        Layout();
    }

    private void Tick(float dt)
    {
        if (conveyor == null || count == 0) return;

        if (!conveyor.IsBeltStopped)
            phase = Mathf.Repeat(phase + conveyor.Speed * dt, perimeter);

        Layout();
    }

    private void Layout()
    {
        Vector3 dir = (b - a).normalized;
        Vector3 up = conveyor.transform.up;
        Vector3 axis = Vector3.Cross(up, dir).normalized;
        Quaternion baseRot = Quaternion.LookRotation(Vector3.Cross(dir, up), up);

        float r = radius;
        float arc = Mathf.PI * r;
        Vector3 cB = b - up * r;
        Vector3 cA = a - up * r;

        for (int i = 0; i < slats.Count; i++)
        {
            if (slats[i] == null) continue;

            float s = Mathf.Repeat(phase + i * spacing, perimeter);
            Vector3 pos;
            float deg;
            bool visible = true;

            if (s < straight)
            {
                pos = a + dir * s;
                deg = 0f;
            }
            else if (s < straight + arc)
            {
                float th = (s - straight) / r;
                pos = cB + up * (r * Mathf.Cos(th)) + dir * (r * Mathf.Sin(th));
                deg = th * Mathf.Rad2Deg;
                visible = showReturnRun;
            }
            else if (s < 2f * straight + arc)
            {
                float u = s - straight - arc;
                pos = b - dir * u - up * (2f * r);
                deg = 180f;
                visible = showReturnRun;
            }
            else
            {
                float th = (s - 2f * straight - arc) / r;
                pos = cA - up * (r * Mathf.Cos(th)) - dir * (r * Mathf.Sin(th));
                deg = 180f + th * Mathf.Rad2Deg;
                visible = showReturnRun;
            }

            slats[i].position = pos;
            slats[i].rotation = Quaternion.AngleAxis(deg, axis) * baseRot;
            if (slats[i].gameObject.activeSelf != visible) slats[i].gameObject.SetActive(visible);
        }
    }
}