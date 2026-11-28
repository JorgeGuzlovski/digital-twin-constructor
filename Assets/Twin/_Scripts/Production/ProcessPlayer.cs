using UnityEngine;

public class ProcessPlayer
{
    private ProcessSequence sequence;
    private Transform target;
    private Transform station;
    private Transform grip;

    private int stepIndex;
    private float stepElapsed;
    private float totalWeight = 1f;
    private bool entered;
    private Vector3 moveFrom;
    private Quaternion rotFrom;

    public bool IsPlaying { get; private set; }

    public void Begin(ProcessSequence seq, Transform target, Transform station, Transform grip)
    {
        this.sequence = seq;
        this.target = target;
        this.station = station;
        this.grip = grip;

        stepIndex = 0;
        stepElapsed = 0f;
        entered = false;

        IsPlaying = seq != null && target != null && seq.Steps.Count > 0;
        totalWeight = IsPlaying ? seq.TotalWeight : 1f;
    }

    // normalizedDelta = tick / processingTime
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
        IsPlaying = false;
        sequence = null;
        target = null;
    }

    private void EnsureEntered(ProcessStep step)
    {
        if (entered || target == null) return;
        entered = true;

        moveFrom = target.position;
        rotFrom = target.rotation;

        switch (step.type)
        {
            case ProcessStepType.AttachToGrip:
                if (grip != null) target.SetParent(grip, true);
                break;
            case ProcessStepType.Detach:
                target.SetParent(null, true);
                break;
            case ProcessStepType.Signal:
                if (!string.IsNullOrEmpty(step.signal)) Debug.Log($"[Process] {step.signal}");
                break;
        }
    }

    private void Apply(ProcessStep step, float t)
    {
        if (target == null) return;

        switch (step.type)
        {
            case ProcessStepType.MoveToStationOffset:
                if (station != null)
                    target.position = Vector3.Lerp(moveFrom, station.TransformPoint(step.offset), t);
                break;

            case ProcessStepType.MoveToGrip:
                if (grip != null)
                    target.position = Vector3.Lerp(moveFrom, grip.position, t);
                break;

            case ProcessStepType.Rotate:
                target.rotation = rotFrom * Quaternion.AngleAxis(step.angle * t, step.rotationAxis);
                break;
        }
    }
}