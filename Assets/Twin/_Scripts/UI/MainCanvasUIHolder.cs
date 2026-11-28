using UnityEngine;
using TMPro;

public class MainCanvasUIHolder : MonoBehaviour
{
    public static MainCanvasUIHolder Instance { get; private set; }

    [SerializeField] public TMP_Text elapsedTimeCounterText;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        if (elapsedTimeCounterText == null)
        {
            GameObject canvas = GameObject.Find("MainUICanvas");
            if (canvas != null)
            {
                Transform holder = canvas.transform.Find("ElapsedTimeCounter");
                if (holder != null) elapsedTimeCounterText = holder.GetComponent<TMP_Text>();
            }
        }

        if (Clock.Instance != null)
            Clock.Instance.OnSimulationTick += HandleTick;

        UpdateText();
    }

    private void OnDestroy()
    {
        if (Clock.Instance != null)
            Clock.Instance.OnSimulationTick -= HandleTick;
    }

    private void HandleTick(float deltaTime) => UpdateText();

    private void UpdateText()
    {
        if (Clock.Instance == null || elapsedTimeCounterText == null) return;
        elapsedTimeCounterText.text = Clock.Instance.elapsedTime.ToString("F2");
    }
}