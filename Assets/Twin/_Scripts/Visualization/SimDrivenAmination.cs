using UnityEngine;

public class SimDrivenAnimator : MonoBehaviour
{
    [SerializeField] private Animator animator;

    private void Awake()
    {
        if (animator == null) animator = GetComponent<Animator>();
        if (animator != null) animator.enabled = false;   // выключаем авто-обновление от часов Unity
    }

    private void Start()
    {
        if (Clock.Instance != null) Clock.Instance.OnSimulationTick += Tick;
    }

    private void OnDestroy()
    {
        if (Clock.Instance != null) Clock.Instance.OnSimulationTick -= Tick;
    }

    private void Tick(float dt)
    {
        if (animator != null) animator.Update(dt);   // шаг анимации = сим-тик
    }
}