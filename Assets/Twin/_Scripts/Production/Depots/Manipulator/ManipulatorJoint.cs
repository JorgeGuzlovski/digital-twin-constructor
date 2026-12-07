using System;
using UnityEngine;

public enum JointType { Prismatic, Revolute, Fixed }

[Serializable]
public class ManipulatorJoint
{
    public string name;
    public JointType type = JointType.Revolute;
    public Vector3 axis = Vector3.up;
    public Transform transform;
    public float minValue = -180f;
    public float maxValue = 180f;
    public float restValue = 0f;

    [NonSerialized] public float currentValue;

    private Vector3 baseLocalPos;
    private Quaternion baseLocalRot;
    private bool captured;

    // Базовая поза = поза, в которой значение сустава равно 0
    public void CaptureBase()
    {
        if (transform == null) return;
        baseLocalPos = transform.localPosition;
        baseLocalRot = transform.localRotation;
        captured = true;
    }

    public void Apply()
    {
        if (transform == null) return;
        if (!captured) CaptureBase();

        float v = Mathf.Clamp(currentValue, minValue, maxValue);
        currentValue = v;

        switch (type)
        {
            case JointType.Prismatic:
                transform.localPosition = baseLocalPos + axis.normalized * v;
                break;

            case JointType.Revolute:
                transform.localRotation = baseLocalRot * Quaternion.AngleAxis(v, axis.normalized);
                break;

            case JointType.Fixed:
                break;
        }
    }

    public void ResetToRest()
    {
        currentValue = restValue;
        Apply();
    }
}