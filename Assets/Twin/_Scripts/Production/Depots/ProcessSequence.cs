using System;
using System.Collections.Generic;
using UnityEngine;

public enum ProcessStepType
{
    Wait,
    MoveToStationOffset,
    MoveToGrip,
    Rotate,
    AttachToGrip,
    Detach,
    Signal
}

[Serializable]
public class ProcessStep
{
    public ProcessStepType type = ProcessStepType.Wait;
    [Tooltip("Относительная длительность шага. Вся последовательность растягивается под processingTime станции")]
    [Min(0.0001f)] public float weight = 1f;
    public Vector3 offset;
    public Vector3 rotationAxis = Vector3.up;
    public float angle = 90f;
    public string signal;
}

[CreateAssetMenu(fileName = "ProcessSequence", menuName = "Simulator/Process Sequence")]
public class ProcessSequence : ScriptableObject
{
    [SerializeField] private List<ProcessStep> steps = new List<ProcessStep>();

    public IReadOnlyList<ProcessStep> Steps => steps;

    public float TotalWeight
    {
        get
        {
            float sum = 0f;
            foreach (ProcessStep s in steps)
                if (s != null) sum += Mathf.Max(0.0001f, s.weight);
            return Mathf.Max(0.0001f, sum);
        }
    }
}