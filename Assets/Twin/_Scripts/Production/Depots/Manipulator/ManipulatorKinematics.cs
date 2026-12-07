using System.Collections.Generic;
using UnityEngine;

public class ManipulatorKinematics : MonoBehaviour
{
    [SerializeField] private List<ManipulatorJoint> joints = new List<ManipulatorJoint>();
    [SerializeField] private Transform tip;

    [Header("CCD IK")]
    [SerializeField] private int ikIterations = 12;
    [SerializeField] private float ikTolerance = 0.02f;

    public int JointCount => joints.Count;
    public Transform Tip => tip;
    public IReadOnlyList<ManipulatorJoint> Joints => joints;

    private void Awake()
    {
        foreach (ManipulatorJoint j in joints)
        {
            if (j == null) continue;
            j.CaptureBase();
            j.currentValue = j.restValue;
            j.Apply();
        }
    }

    public float[] GetJointValues()
    {
        float[] v = new float[joints.Count];
        for (int i = 0; i < joints.Count; i++) v[i] = joints[i] != null ? joints[i].currentValue : 0f;
        return v;
    }

    public float[] GetRestValues()
    {
        float[] v = new float[joints.Count];
        for (int i = 0; i < joints.Count; i++) v[i] = joints[i] != null ? joints[i].restValue : 0f;
        return v;
    }

    public void SetJointValues(float[] values)
    {
        if (values == null) return;
        for (int i = 0; i < joints.Count && i < values.Length; i++)
        {
            if (joints[i] == null) continue;
            joints[i].currentValue = values[i];
            joints[i].Apply();
        }
    }

    public void ResetToRest()
    {
        foreach (ManipulatorJoint j in joints) if (j != null) j.ResetToRest();
    }

    // CCD: из мировой цели → значения суставов. Приблизительно, для главных осей работает надёжно.
    public bool SolveIK(Vector3 targetPos)
    {
        if (tip == null || joints.Count == 0) return false;

        float tol2 = ikTolerance * ikTolerance;

        for (int iter = 0; iter < ikIterations; iter++)
        {
            if ((tip.position - targetPos).sqrMagnitude < tol2) return true;

            for (int i = joints.Count - 1; i >= 0; i--)
            {
                ManipulatorJoint j = joints[i];
                if (j == null || j.type == JointType.Fixed || j.transform == null) continue;

                Vector3 jointPos = j.transform.position;
                Vector3 toTip = tip.position - jointPos;
                Vector3 toTarget = targetPos - jointPos;
                Vector3 axisWorld = j.transform.TransformDirection(j.axis.normalized);

                if (j.type == JointType.Revolute)
                {
                    Vector3 a = Vector3.ProjectOnPlane(toTip, axisWorld);
                    Vector3 b = Vector3.ProjectOnPlane(toTarget, axisWorld);
                    if (a.sqrMagnitude < 1e-8f || b.sqrMagnitude < 1e-8f) continue;
                    j.currentValue += Vector3.SignedAngle(a, b, axisWorld);
                }
                else
                {
                    j.currentValue += Vector3.Dot(toTarget - toTip, axisWorld);
                }

                j.Apply();   // клампится внутри
            }
        }

        return (tip.position - targetPos).sqrMagnitude < tol2 * 4f;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        if (tip != null) Gizmos.DrawWireSphere(tip.position, 0.05f);

        Gizmos.color = Color.cyan;
        foreach (ManipulatorJoint j in joints)
        {
            if (j == null || j.transform == null) continue;
            Gizmos.DrawWireSphere(j.transform.position, 0.03f);
            Gizmos.DrawLine(j.transform.position,
                j.transform.position + j.transform.TransformDirection(j.axis.normalized) * 0.2f);
        }
    }
}