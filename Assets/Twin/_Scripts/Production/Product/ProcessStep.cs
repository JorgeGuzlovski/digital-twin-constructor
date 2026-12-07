using System;
using UnityEngine;

public enum ProcessStepType
{
    Wait,
    MoveJointsTo,       // joint space: массив целевых значений
    HoldJoints,         // ничего не делать, weight (пауза в текущей позе)
    MoveGripTo,         // Cartesian: цель схвата → CCD IK
    MoveGripToProduct,
    SpinJoint,
    ReturnToRest,       // вернуть все joints в rest
    AttachToGrip,
    AdvancePhase,
    MoveGripToNextEntry,
    Detach,
    Rotate,             // вращение продукта (не части)
    MoveToStationOffset,// двигать часть/продукт в точку (без кинематики)
    Signal
}

[Serializable]
public class ProcessStep
{
    public ProcessStepType type = ProcessStepType.Wait;
    [Min(0.0001f)] public float weight = 1f;

    [Tooltip("Для MoveJointsTo: целевые значения всех joints. Пусто = rest pose.")]
    public float[] jointTargets;

    [Tooltip("Для MoveGripTo: цель в локальных координатах станции.")]
    public Vector3 gripTarget;

    [Tooltip("Имя сустава для SpinJoint")]
    public string jointName;

    [Tooltip("На сколько повернуть: градусы для Revolute, мм/м для Prismatic")]
    public float jointDelta = 360f;

    [Tooltip("Для MoveToStationOffset / Rotate")]
    public string partName;
    public Vector3 offset;
    public Vector3 rotationAxis = Vector3.up;
    public float angle = 90f;
    public string signal;
}