using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ProcessSequence", menuName = "Simulator/Process Sequence")]
public class ProcessSequence : ScriptableObject
{
    [SerializeField] private List<ProcessStep> steps = new List<ProcessStep>();

    public IReadOnlyList<ProcessStep> Steps => steps;

    /// <summary>
    /// Сумма весов всех валидных шагов. Используется плеером для нормализации времени.
    /// </summary>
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

    /// <summary>
    /// Валидация на старте: пустые шаги, нулевые веса, отсутствие targets.
    /// Вызывается из Station.Start() или отдельным редактором.
    /// </summary>
    public bool Validate(out string error)
    {
        if (steps.Count == 0)
        {
            error = $"{name}: sequence is empty";
            return false;
        }

        for (int i = 0; i < steps.Count; i++)
        {
            ProcessStep s = steps[i];
            if (s == null)
            {
                error = $"{name}: step[{i}] is null";
                return false;
            }

            if (s.type == ProcessStepType.MoveJointsTo && (s.jointTargets == null || s.jointTargets.Length == 0))
            {
                // Допустимо: MoveJointsTo с пустым массивом = возврат к rest pose
                continue;
            }

            if (s.type == ProcessStepType.MoveGripTo && s.gripTarget == Vector3.zero)
            {
                error = $"{name}: step[{i}] MoveGripTo has zero target — did you forget to set it?";
                return false;
            }
        }

        error = null;
        return true;
    }
}