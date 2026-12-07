using System.Collections.Generic;
using UnityEngine;

public class ProcessPlayer
{
    private ProcessSequence sequence;
    private Transform product;
    private Transform station;
    private ManipulatorKinematics kinematics;
    private Dictionary<string, Transform> parts;
    private ManipulatorJoint spinJoint;
    private float spinFrom;
    private Quaternion carryRotation;
    private bool carrying;

    private readonly Dictionary<Transform, Vector3> restPos = new Dictionary<Transform, Vector3>();
    private readonly Dictionary<Transform, Quaternion> restRot = new Dictionary<Transform, Quaternion>();
    private readonly Dictionary<string, Transform> fallbackCache = new Dictionary<string, Transform>();
    private readonly HashSet<string> warnedParts = new HashSet<string>();


    private float[] currentJointValues;
    private float[] stepStartJointValues;
    private float[] stepTargetJointValues;

    private int stepIndex;
    private float stepElapsed;
    private float totalWeight = 1f;
    private bool entered;
    private Transform active;
    private Vector3 moveFrom;
    private Quaternion rotFrom;
    private Vector3 gripFrom;
    private System.Action onAdvancePhase;
    private System.Func<Vector3?> resolvePlacePoint;

    public bool IsPlaying { get; private set; }

    public void Begin(ProcessSequence seq, Transform product, Transform station,
                      ManipulatorKinematics kinematics, Dictionary<string, Transform> parts,
                      System.Action onAdvancePhase = null,
                      System.Func<Vector3?> resolvePlacePoint = null)
    {
        this.onAdvancePhase = onAdvancePhase;
        this.resolvePlacePoint = resolvePlacePoint;
        this.sequence = seq;
        this.product = product;
        this.station = station;
        this.kinematics = kinematics;
        this.parts = parts;

        restPos.Clear(); restRot.Clear(); fallbackCache.Clear(); warnedParts.Clear();
        if (parts != null)
            foreach (var kv in parts)
                if (kv.Value != null) { restPos[kv.Value] = kv.Value.position; restRot[kv.Value] = kv.Value.rotation; }

        currentJointValues = kinematics != null ? kinematics.GetJointValues() : new float[0];

        stepIndex = 0; stepElapsed = 0f; entered = false; active = null;
        IsPlaying = seq != null && seq.Steps.Count > 0;
        totalWeight = IsPlaying ? seq.TotalWeight : 1f;
    }

    public void RebindProduct(Transform t)
    {
        product = t;
        active = t;
        if (t != null) { moveFrom = t.position; rotFrom = t.rotation; }
    }

    private ManipulatorJoint FindJoint(string jointName)
    {
        if (kinematics == null || string.IsNullOrEmpty(jointName)) return null;
        string key = jointName.Trim();
        foreach (ManipulatorJoint j in kinematics.Joints)
            if (j != null && j.name == key) return j;
        return null;
    }

    public void Advance(float normalizedDelta)
    {
        if (!IsPlaying || sequence == null) return;

        float budget = Mathf.Max(0f, normalizedDelta) * totalWeight;
        int guard = 0;

        while (budget > 0f && stepIndex < sequence.Steps.Count && guard++ < 512)
        {
            ProcessStep step = sequence.Steps[stepIndex];
            if (step == null) { stepIndex++; entered = false; continue; }

            EnsureEntered(step);

            float w = Mathf.Max(0.0001f, step.weight);
            float use = Mathf.Min(w - stepElapsed, budget);
            stepElapsed += use;
            budget -= use;

            Apply(step, Mathf.Clamp01(stepElapsed / w));

            if (stepElapsed >= w - 1e-5f)
            {
                Apply(step, 1f);
                stepIndex++;
                stepElapsed = 0f;
                entered = false;
            }
        }

        if (stepIndex >= sequence.Steps.Count) IsPlaying = false;
    }

    public void Stop()
    {
        if (kinematics != null) kinematics.ResetToRest();

        foreach (var kv in restPos)
            if (kv.Key != null) { kv.Key.position = kv.Value; kv.Key.rotation = restRot[kv.Key]; }

        IsPlaying = false;
        sequence = null;
        product = null;
        active = null;
        carrying = false;
    }

    private void EnsureEntered(ProcessStep step)
    {
        if (entered) return;
        entered = true;

        active = Resolve(step);
        moveFrom = active != null ? active.position : Vector3.zero;
        rotFrom = active != null ? active.rotation : Quaternion.identity;
        gripFrom = kinematics != null && kinematics.Tip != null ? kinematics.Tip.position : Vector3.zero;

        spinJoint = null;
        if (step.type == ProcessStepType.SpinJoint)
        {
            spinJoint = FindJoint(step.jointName);
            if (spinJoint != null) spinFrom = spinJoint.currentValue;
            else Debug.LogWarning($"ProcessPlayer: сустав '{step.jointName}' не найден — SpinJoint пропущен");
        }

        if (active != null && !restPos.ContainsKey(active))
        {
            restPos[active] = active.position;
            restRot[active] = active.rotation;
        }

        // Snapshot joint values at step start for interpolation
        stepStartJointValues = kinematics != null ? kinematics.GetJointValues() : new float[0];

        // Compute target
        switch (step.type)
        {
            case ProcessStepType.MoveJointsTo:
                stepTargetJointValues = step.jointTargets != null && step.jointTargets.Length > 0
                    ? (float[])step.jointTargets.Clone()
                    : (kinematics != null ? kinematics.GetRestValues() : new float[0]);
                break;
            case ProcessStepType.ReturnToRest:
                stepTargetJointValues = kinematics != null ? kinematics.GetRestValues() : new float[0];
                break;
            case ProcessStepType.AdvancePhase:
                onAdvancePhase?.Invoke();
                break;
            default:
                stepTargetJointValues = null;
                break;
        }

        // Non-kinematic side effects
        Transform tip = kinematics != null ? kinematics.Tip : null;
        switch (step.type)
        {
            case ProcessStepType.AttachToGrip:
                if (tip != null && active != null)
                {
                    active.SetParent(tip, true);
                    carryRotation = active.rotation;   // запомнили, как продукт стоял на ленте
                    carrying = true;
                }
                break;

            case ProcessStepType.Detach:
                if (active != null) active.SetParent(null, true);
                carrying = false;
                break;
            case ProcessStepType.Signal:
                if (!string.IsNullOrEmpty(step.signal)) Debug.Log($"[Process] {step.signal}");
                break;
        }
    }

    private void Apply(ProcessStep step, float t)
    {
        switch (step.type)
        {
            case ProcessStepType.MoveJointsTo:
            case ProcessStepType.ReturnToRest:
                if (kinematics != null && stepTargetJointValues != null)
                {
                    for (int i = 0; i < currentJointValues.Length && i < stepTargetJointValues.Length; i++)
                        currentJointValues[i] = Mathf.Lerp(stepStartJointValues[i], stepTargetJointValues[i], t);
                    kinematics.SetJointValues(currentJointValues);
                }
                break;

            case ProcessStepType.HoldJoints:
            case ProcessStepType.Wait:
                break;
            case ProcessStepType.MoveGripToNextEntry:
                if (kinematics != null && resolvePlacePoint != null)
                {
                    Vector3? pp = resolvePlacePoint();
                    if (pp.HasValue)
                    {
                        Transform frame = kinematics.transform;
                        Vector3 targetWorld = pp.Value + frame.TransformVector(step.offset);
                        SolveAndStabilize(Vector3.Lerp(gripFrom, targetWorld, t));
                    }
                }
                break;

            case ProcessStepType.MoveGripTo:
                if (kinematics != null && station != null)
                {
                    Vector3 targetWorld = station.TransformPoint(step.gripTarget);
                    SolveAndStabilize(Vector3.Lerp(gripFrom, targetWorld, t));
                }
                break;

            case ProcessStepType.MoveGripToProduct:
                if (kinematics != null && station != null && product != null)
                {
                    Vector3 targetWorld = product.position + station.TransformVector(step.offset);
                    SolveAndStabilize(Vector3.Lerp(gripFrom, targetWorld, t));
                }
                break;

            case ProcessStepType.MoveToStationOffset:
                if (active != null && station != null)
                    active.position = Vector3.Lerp(moveFrom, station.TransformPoint(step.offset), t);
                break;

            case ProcessStepType.Rotate:
                if (active != null)
                    active.rotation = rotFrom * Quaternion.AngleAxis(step.angle * t, step.rotationAxis);
                break;

            case ProcessStepType.SpinJoint:
                if (spinJoint != null)
                {
                    spinJoint.currentValue = spinFrom + step.jointDelta * t;
                    spinJoint.Apply();

                    // Полный оборот ≡ той же ориентации: схлопываем в [-360, 360],
                    // чтобы ReturnToRest не крутил схват обратно на 360°
                    if (t >= 1f && spinJoint.type == JointType.Revolute)
                    {
                        spinJoint.currentValue %= 360f;
                        spinJoint.Apply();
                    }

                    currentJointValues = kinematics.GetJointValues();
                }
                break;
        }
    }

    private Transform Resolve(ProcessStep step)
    {
        if (string.IsNullOrEmpty(step.partName)) return product;

        string key = step.partName.Trim();
        if (parts != null && parts.TryGetValue(key, out Transform t)) return t;
        if (fallbackCache.TryGetValue(key, out Transform cached)) return cached;

        Transform found = station != null ? FindDeep(station, key) : null;
        fallbackCache[key] = found;

        if (found == null && warnedParts.Add(key))
            Debug.LogWarning($"ProcessPlayer: часть '{key}' не найдена — шаг пропущен");

        return found;
    }

    private void SolveAndStabilize(Vector3 goal)
    {
        kinematics.SolveIK(goal);
        currentJointValues = kinematics.GetJointValues();

        // Продукт едет в той ориентации, в которой был взят, а не в ориентации схвата
        if (carrying && product != null)
            product.rotation = carryRotation;
    }

    private static Transform FindDeep(Transform root, string name)
    {
        foreach (Transform child in root)
        {
            if (child.name == name) return child;
            Transform deep = FindDeep(child, name);
            if (deep != null) return deep;
        }
        return null;
    }
}