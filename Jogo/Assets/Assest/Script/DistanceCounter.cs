using UnityEngine;
using TMPro;

public class DistanceCounter : MonoBehaviour
{
    [Header("Configuração")]
    public TextMeshProUGUI textUI;
    public float updateSpeed = 8f;   // Velocidade da animação
    public int StartValue = 0;

    [HideInInspector] public int TargetValue;  // Valor real (não animado)
    float _displayValue;                       // Valor exibido na tela

    // 🔹 Exposto para BackgroundManager2D (lido via reflection)
    public int CurrentMeters => TargetValue;

    void Start()
    {
        TargetValue = StartValue;
        _displayValue = StartValue;
        UpdateText();
    }

    void Update()
    {
        if (Mathf.Approximately(_displayValue, TargetValue)) return;

        _displayValue = Mathf.Lerp(_displayValue, TargetValue, Time.unscaledDeltaTime * updateSpeed);
        if (Mathf.Abs(_displayValue - TargetValue) < 0.01f)
            _displayValue = TargetValue;

        UpdateText();
    }

    void UpdateText()
    {
        if (textUI != null)
            textUI.text = $"{Mathf.RoundToInt(_displayValue)} M";
    }

    public void AddMeter(int amount = 1)
    {
        TargetValue += amount;
    }
}
