using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class Clock : MonoBehaviour
{
    public static Clock Instance { get; private set; }

    private SimulationInputSystem inputActions;

    public bool paused = false;
    public float timeScale = 1f;
    public float elapsedTime = 0f;

    // Global clock events
    public event Action<float> OnSimulationTick;
    public event Action OnPaused;
    public event Action OnResumed;
    public event Action<float> OnTimeScaleChanged;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // Set simulator bindings palette
            inputActions = new SimulationInputSystem();
        }
        else
        {
            Destroy(gameObject);
        }
    }


    private void OnEnable()
    {
        if (inputActions == null)
            inputActions = new SimulationInputSystem();

        inputActions.Simulation.TogglePause.performed += OnPausePerformed;
        inputActions.Simulation.Enable();
    }

    private void OnDisable()
    {
        if (inputActions == null)
            return;

        inputActions.Simulation.TogglePause.performed -= OnPausePerformed;
        inputActions.Simulation.Disable();
    }

    private void OnPausePerformed(InputAction.CallbackContext context)
    {
        SetPaused(!paused);
    }

    // Pause simulation tick
    public void SetPaused(bool value)
    {
        if (paused == value)
            return;

        paused = value;

        if (paused)
            OnPaused?.Invoke();
        else
            OnResumed?.Invoke();

        Debug.Log(paused ? "Simulation Paused" : "Simulation Resumed");
    }

    // Scale simulation tick with set value
    public void SetTimeScale(float value)
    {
        timeScale = Mathf.Max(0f, value);
        OnTimeScaleChanged?.Invoke(timeScale);
    }

    // Clock ticks based on physical ticks, neither then serialized frames
    private void FixedUpdate()
    {
        if (paused)
            return;

        float dt = Time.fixedDeltaTime * timeScale;
        elapsedTime += dt;

        OnSimulationTick?.Invoke(dt);
    }
}