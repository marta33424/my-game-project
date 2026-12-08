using UnityEngine;
using UnityEngine.UI;

public enum EntityCategory
{
    GroundUnit,
    AirUnit,
    Building
}

public class Health : MonoBehaviour
{
    public bool isPlayer = true;
    public EntityCategory category = EntityCategory.GroundUnit;
    public int hp = 1500;

    [Tooltip("Додаткова дистанція зупинки для великих будівель")]
    public float extraStopDistance = 0f;

    [Header("UI")]
    public Image hpFillImage;

    [Header("Автобар над юнітами та малими вежами")]
    public GameObject unitHpBarPrefab;
    public float hpBarOffsetY = 0.45f;

    [Header("Ефект руйнування")]
    public GameObject destroyEffectPrefab;
    public float destroyEffectDuration = 1f;

    private int maxHp;
    private bool isDead = false;

    void Start()
    {
        maxHp = Mathf.Max(1, hp);
        SetupUnitHpBarIfNeeded();
        UpdateHpBar();
    }

    private void SetupUnitHpBarIfNeeded()
    {
        if (unitHpBarPrefab == null || hpFillImage != null) return;

        GameObject barInstance = Instantiate(unitHpBarPrefab, transform);
        Vector3 parentScale = transform.lossyScale;

        barInstance.transform.localPosition = new Vector3(
            0f,
            hpBarOffsetY / Mathf.Max(0.01f, parentScale.y),
            0f
        );
        barInstance.transform.localRotation = Quaternion.identity;

        Vector3 baseScale = unitHpBarPrefab.transform.localScale;
        barInstance.transform.localScale = new Vector3(
            baseScale.x / Mathf.Max(0.01f, parentScale.x),
            baseScale.y / Mathf.Max(0.01f, parentScale.y),
            baseScale.z / Mathf.Max(0.01f, parentScale.z)
        );

        Image[] images = barInstance.GetComponentsInChildren<Image>(true);
        foreach (Image img in images)
        {
            if (img.gameObject.name == "Fill")
            {
                hpFillImage = img;
                break;
            }
        }

        if (hpFillImage == null && images.Length > 0)
        {
            hpFillImage = images[images.Length - 1];
        }
    }

    public void SetMaxHp(int newMaxHp)
    {
        hp = newMaxHp;
        maxHp = Mathf.Max(1, newMaxHp);
        UpdateHpBar();
    }

    public void TakeDamage(int damage)
    {
        if (isDead) return;

        hp -= damage;
        if (hp < 0) hp = 0;

        Debug.Log(gameObject.name + " отримав шкоду! Залишилось: " + hp);
        UpdateHpBar();

        if (hp <= 0)
        {
            isDead = true;

            if (category == EntityCategory.Building)
            {
                if (!isPlayer && !gameObject.name.Contains("MainTower"))
                {
                    MatchStats.RegisterEnemyTowerDestroyed();
                }

                AudioManager.Instance?.PlayTowerDestroy();

                if (destroyEffectPrefab != null)
                {
                    GameObject fx = Instantiate(destroyEffectPrefab, transform.position, Quaternion.identity);
                    Destroy(fx, Mathf.Max(0.1f, destroyEffectDuration));
                }
            }

            Destroy(gameObject);
        }
    }

    public void Heal(int amount)
    {
        if (hp <= 0 || amount <= 0) return;

        int cap = Mathf.Max(maxHp, hp);
        hp = Mathf.Min(cap, hp + amount);

        Debug.Log(gameObject.name + " відновив здоров'я! Поточне HP: " + hp);
        UpdateHpBar();
    }

    private void UpdateHpBar()
    {
        if (hpFillImage != null)
        {
            int denominator = Mathf.Max(1, maxHp);
            hpFillImage.fillAmount = Mathf.Clamp01((float)hp / denominator);
        }
    }
}