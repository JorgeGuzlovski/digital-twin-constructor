using UnityEngine;

[CreateAssetMenu(fileName = "OperationKind", menuName = "Simulator/Operation Kind")]
public class OperationKind : ScriptableObject
{
    [SerializeField] private string displayName = "Operation";
    [SerializeField] private float defaultProcessingTime = 1f;
    [SerializeField] private ProcessSequence defaultSequence;
    [SerializeField] private Color color = Color.white;

    public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? name : displayName;
    public float DefaultProcessingTime => Mathf.Max(0.01f, defaultProcessingTime);
    public ProcessSequence DefaultSequence => defaultSequence;
    public Color Color => color;

    public override string ToString() => DisplayName;
}