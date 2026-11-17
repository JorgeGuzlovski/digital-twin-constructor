using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class MainCanvasUIHolder : MonoBehaviour
{
    public static MainCanvasUIHolder Instance { get; private set; }

    private GameObject MainUICanvas;
    private GameObject elapsedTimeCounterTMPHolder;

    public TMP_Text elapsedTimeCounterText;

    private void OnEnable()
    {
        Clock.Instance.OnSimulationTick += HandleTick;
    }

    private void OnDisable()
    {
        Clock.Instance.OnSimulationTick -= HandleTick;
    }

    private void HandleTick(float deltaTime)
    {
        UpdateText();
    }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(Instance);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void UpdateText()
    {
        if (Clock.Instance == null || elapsedTimeCounterText == null) return;

        elapsedTimeCounterText.text = Clock.Instance.elapsedTime.ToString("F2");
    }

    private void Start()
    {
        MainUICanvas = GameObject.Find("MainUICanvas");
        elapsedTimeCounterTMPHolder = MainUICanvas.transform.Find("ElapsedTimeCounter").gameObject;
        elapsedTimeCounterText = elapsedTimeCounterTMPHolder.GetComponent<TMP_Text>();
    }
}
