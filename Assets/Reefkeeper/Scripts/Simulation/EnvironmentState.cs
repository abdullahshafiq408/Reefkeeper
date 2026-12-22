using UnityEngine;

/// <summary>Temperature, pollution and reef health (proposal Table 3).</summary>
public class EnvironmentState : MonoBehaviour
{
    [Header("Temperature (°C)")]
    [SerializeField] float temperature = 28f;
    [SerializeField] float tempDriftPerDay = 0.3f;
    [SerializeField] float minTemperature = 24f;
    [SerializeField] float maxTemperature = 33f;
    [SerializeField] float algaeSlowTemperature = 30f;    // algae growth halved at or above
    [SerializeField] float heatDamageTemperature = 32f;   // reef health -3/day at or above
    [SerializeField] float heatDamagePerDay = 3f;

    [Header("Pollution (0-100)")]
    [SerializeField] float pollution = 40f;
    [SerializeField] float pollutionPerDay = 2f;
    [SerializeField] float pollutionDamageLevel = 50f;    // reef health -1/day at or above
    [SerializeField] float pollutionDamagePerDay = 1f;
    [SerializeField] float fishKillLevel = 70f;           // extra fish deaths at or above
    [SerializeField, Range(0f, 1f)] float fishKillRate = 0.05f;

    [Header("Reef health (0-100)")]
    [SerializeField] float reefHealth = 60f;
    [SerializeField] float recoverBelowPollution = 25f;
    [SerializeField] float recoveryPerDay = 1f;

    public float Temperature => temperature;
    public float Pollution => pollution;
    public float ReefHealth => reefHealth;

    public float AlgaeSlowTemperature => algaeSlowTemperature;
    public float HeatDamageTemperature => heatDamageTemperature;
    public float PollutionDamageLevel => pollutionDamageLevel;
    public float FishKillLevel => fishKillLevel;

    public float AlgaeGrowthMultiplier => temperature >= algaeSlowTemperature ? 0.5f : 1f;
    public float ExtraFishDeathRate => pollution >= fishKillLevel ? fishKillRate : 0f;
    public bool HeatHurtsReef => temperature >= heatDamageTemperature;
    public bool PollutionHurtsReef => pollution >= pollutionDamageLevel;

    /// <summary>Called once per tick by DayCycleManager.</summary>
    public void ApplyDailyRules(bool allSpeciesAboveWinMinimums)
    {
        temperature = Mathf.Min(maxTemperature, temperature + tempDriftPerDay);
        pollution = Mathf.Clamp(pollution + pollutionPerDay, 0f, 100f);

        float delta = 0f;
        if (HeatHurtsReef) delta -= heatDamagePerDay;
        if (PollutionHurtsReef) delta -= pollutionDamagePerDay;
        if (pollution < recoverBelowPollution && allSpeciesAboveWinMinimums) delta += recoveryPerDay;
        ChangeReefHealth(delta);
    }

    public void ChangeTemperature(float amount)
    {
        temperature = Mathf.Clamp(temperature + amount, minTemperature, maxTemperature);
    }

    public void ChangePollution(float amount)
    {
        pollution = Mathf.Clamp(pollution + amount, 0f, 100f);
    }

    public void ChangeReefHealth(float amount)
    {
        if (Mathf.Approximately(amount, 0f)) return;
        reefHealth = Mathf.Clamp(reefHealth + amount, 0f, 100f);
        EventBus.RaiseReefHealthChanged(reefHealth);
    }
}
