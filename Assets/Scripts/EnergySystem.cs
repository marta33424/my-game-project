using UnityEngine;

public class EnergySystem : MonoBehaviour
{
    public float maxEnergy = 10f;
    public float startEnergy = 5f;
    public float normalRegenPerSecond = 0.5f;
    public float overtimeRegenPerSecond = 1f;
    public float currentEnergy;
    public bool isLastMinute = false;

    void Start()
    {
        currentEnergy = startEnergy;
    }

    void Update()
    {
        if (currentEnergy < maxEnergy)
        {
            float speed = isLastMinute ? overtimeRegenPerSecond : normalRegenPerSecond;
            currentEnergy += speed * Time.deltaTime;

            if (currentEnergy > maxEnergy)
            {
                currentEnergy = maxEnergy;
            }
        }
    }

    public void SetLastMinute(bool lastMinute)
    {
        isLastMinute = lastMinute;
    }

    public void UpdateLastMinuteByRemainingTime(float remainingTimeSeconds, float lastMinuteThreshold = 60f)
    {
        isLastMinute = remainingTimeSeconds > 0f && remainingTimeSeconds <= lastMinuteThreshold;
    }

    public bool HasEnoughEnergy(int cost)
    {
        return Mathf.FloorToInt(currentEnergy) >= cost;
    }

    public bool TrySpendEnergy(int cost)
    {
        if (!HasEnoughEnergy(cost)) return false;

        currentEnergy -= cost;
        return true;
    }
}