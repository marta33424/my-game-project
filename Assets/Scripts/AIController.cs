using System.Collections.Generic;
using UnityEngine;

public enum AIDifficulty
{
    Easy,
    Normal
}

public class AIController : MonoBehaviour
{
    private const string DifficultyPrefKey = "AIDifficulty";

    [Header("Системи та префаб за замовчуванням")]
    public GameManager gameManager;
    public GameObject fallbackUnitPrefab;

    [Header("Складність ШІ")]
    public AIDifficulty difficulty = AIDifficulty.Normal;

    [Header("Легкий рівень")]
    public float easyThinkInterval = 3.2f;
    public float easyStartingEnergy = 2f;
    public float easyRegenMultiplier = 0.7f;
    [Range(0f, 1f)] public float easySmartChance = 0.25f;

    [Header("Звичайний рівень")]
    public float normalThinkInterval = 1.6f;
    public float normalStartingEnergy = 4f;
    public float normalRegenMultiplier = 1f;
    [Range(0f, 1f)] public float normalSmartChance = 0.8f;

    [Header("Енергія ШІ")]
    public float maxEnergy = 10f;
    public float normalRegenPerSecond = 0.5f;
    public float lastMinuteRegenPerSecond = 1f;
    public float currentEnergy;

    [Header("Маршрути противника (згори вниз)")]
    public LaneRoute leftLane;
    public LaneRoute rightLane;

    [Header("Колода ШІ (6 карт)")]
    public List<CardDefinition> deck = new List<CardDefinition>();

    [Header("Заклинання")]
    [Range(0f, 1f)] public float spellUseChance = 0.65f;

    private float thinkTimer;
    private float activeThinkInterval;
    private float activeRegenMultiplier = 1f;
    private float activeSmartChance = 0.8f;

    private int HandSize => Mathf.Min(4, deck.Count);

    void Start()
    {
        if (gameManager == null)
        {
            gameManager = FindFirstObjectByType<GameManager>();
        }

        difficulty = (AIDifficulty)PlayerPrefs.GetInt(DifficultyPrefKey, (int)difficulty);
        ApplyDifficultySettings();
        thinkTimer = Mathf.Min(1f, activeThinkInterval);
    }

    public void ApplyDifficultySettings()
    {
        if (difficulty == AIDifficulty.Easy)
        {
            activeThinkInterval = easyThinkInterval;
            activeRegenMultiplier = easyRegenMultiplier;
            activeSmartChance = easySmartChance;
            currentEnergy = Mathf.Clamp(easyStartingEnergy, 0f, maxEnergy);
        }
        else
        {
            activeThinkInterval = normalThinkInterval;
            activeRegenMultiplier = normalRegenMultiplier;
            activeSmartChance = normalSmartChance;
            currentEnergy = Mathf.Clamp(normalStartingEnergy, 0f, maxEnergy);
        }
    }

    void Update()
    {
        if (GameManager.IsMatchEnded) return;

        RegenerateEnergy();

        thinkTimer -= Time.deltaTime;
        if (thinkTimer <= 0f)
        {
            thinkTimer = activeThinkInterval;
            TryMakeMove();
        }
    }

    private void RegenerateEnergy()
    {
        float remainingTime = gameManager != null ? gameManager.RemainingTime : 240f;
        bool isLastMinute = remainingTime <= 60f;
        float baseRegen = isLastMinute ? lastMinuteRegenPerSecond : normalRegenPerSecond;
        float regenRate = baseRegen * activeRegenMultiplier;

        currentEnergy = Mathf.Min(maxEnergy, currentEnergy + regenRate * Time.deltaTime);
    }

    private void TryMakeMove()
    {
        if (HandSize <= 0) return;

        List<int> playableIndices = new List<int>();
        for (int i = 0; i < HandSize; i++)
        {
            CardDefinition card = deck[i];
            if (card != null && currentEnergy >= card.GetEnergyCost())
            {
                playableIndices.Add(i);
            }
        }

        if (playableIndices.Count == 0) return;

        int chosenHandIndex = ChooseCardIndex(playableIndices);
        CardDefinition chosenCard = deck[chosenHandIndex];

        if (chosenCard.isSpell && chosenCard.spellData != null)
        {
            bool shouldCast = Random.value <= spellUseChance && FindBestSpellPosition(chosenCard.spellData).HasValue;
            if (shouldCast && TryCastSpell(chosenHandIndex, chosenCard))
            {
                return;
            }

            // Якщо заклинання зараз застосовувати недоцільно — пробуємо виставити доступного юніта
            int fallbackUnitIndex = FindBestUnitIndex(playableIndices);
            if (fallbackUnitIndex >= 0)
            {
                TrySpawnUnit(fallbackUnitIndex, deck[fallbackUnitIndex], ChooseLane());
            }
            return;
        }

        if (!chosenCard.isSpell && chosenCard.unitData != null)
        {
            bool useLeftLane = ChooseLane();
            TrySpawnUnit(chosenHandIndex, chosenCard, useLeftLane);
        }
    }

    private int FindBestUnitIndex(List<int> playableIndices)
    {
        int bestIndex = -1;
        float bestScore = float.MinValue;

        foreach (int idx in playableIndices)
        {
            CardDefinition card = deck[idx];
            if (card == null || card.isSpell || card.unitData == null) continue;

            float score = EvaluateCard(card);
            if (score > bestScore)
            {
                bestScore = score;
                bestIndex = idx;
            }
        }

        return bestIndex;
    }

    private int ChooseCardIndex(List<int> playableIndices)
    {
        if (Random.value > activeSmartChance)
        {
            return playableIndices[Random.Range(0, playableIndices.Count)];
        }

        int bestIndex = playableIndices[0];
        float bestScore = EvaluateCard(deck[bestIndex]);

        for (int i = 1; i < playableIndices.Count; i++)
        {
            int idx = playableIndices[i];
            float score = EvaluateCard(deck[idx]);
            if (score > bestScore)
            {
                bestScore = score;
                bestIndex = idx;
            }
        }

        return bestIndex;
    }

    private float EvaluateCard(CardDefinition card)
    {
        if (card == null) return -1f;

        if (card.isSpell && card.spellData != null)
        {
            return FindBestSpellPosition(card.spellData).HasValue ? 2.2f : 0.1f;
        }

        float totalThreat = CountPlayerUnitsNearLane(leftLane) + CountPlayerUnitsNearLane(rightLane);
        float score = 1.2f + Random.Range(-0.2f, 0.2f);

        if (difficulty == AIDifficulty.Normal && totalThreat >= 2f)
        {
            score += 0.6f;
        }

        return score;
    }

    private bool ChooseLane()
    {
        if (Random.value > activeSmartChance)
        {
            return Random.value < 0.5f;
        }

        float leftEnemies = CountPlayerUnitsNearLane(leftLane);
        float rightEnemies = CountPlayerUnitsNearLane(rightLane);

        if (!Mathf.Approximately(leftEnemies, rightEnemies))
        {
            return leftEnemies > rightEnemies;
        }

        float leftTowerHp = GetTowerHp(leftLane);
        float rightTowerHp = GetTowerHp(rightLane);

        if (!Mathf.Approximately(leftTowerHp, rightTowerHp))
        {
            return leftTowerHp < rightTowerHp;
        }

        return Random.value < 0.5f;
    }

    private float GetTowerHp(LaneRoute route)
    {
        if (route == null || route.tower == null || !route.tower.gameObject.activeInHierarchy)
        {
            return float.MaxValue;
        }

        if (route.tower.TryGetComponent<Health>(out Health h) && h.hp > 0)
        {
            return h.hp;
        }

        return float.MaxValue;
    }

    private float CountPlayerUnitsNearLane(LaneRoute route)
    {
        if (route == null) return 0f;

        Transform anchor = route.tower != null ? route.tower : route.spawnPoint;
        if (anchor == null) return 0f;

        float count = 0f;
        foreach (Health h in Object.FindObjectsByType<Health>(FindObjectsSortMode.None))
        {
            if (h == null || !h.gameObject.activeInHierarchy || h.hp <= 0) continue;
            if (!h.isPlayer || h.category == EntityCategory.Building) continue;

            if (Vector2.Distance(h.transform.position, anchor.position) <= 8f)
            {
                count += 1f;
            }
        }

        return count;
    }

    private bool TrySpawnUnit(int handIndex, CardDefinition card, bool isLeftLane)
    {
        LaneRoute route = isLeftLane ? leftLane : rightLane;
        if (route == null || route.spawnPoint == null) return false;

        GameObject prefabToSpawn = card.unitData.enemyPrefab != null
            ? card.unitData.enemyPrefab
            : (card.unitData.prefab != null ? card.unitData.prefab : fallbackUnitPrefab);
        if (prefabToSpawn == null) return false;

        int cost = card.GetEnergyCost();
        if (currentEnergy < cost) return false;

        currentEnergy -= cost;
        CycleCard(handIndex);

        GameObject obj = Instantiate(prefabToSpawn, route.spawnPoint.position, Quaternion.identity);
        Unit unit = obj.GetComponent<Unit>();
        if (unit != null)
        {
            unit.data = card.unitData;
            unit.bridge = route.bridge;
            unit.tower = route.tower;
            unit.mainCastle = route.mainCastle;
            unit.ApplyData(false);
        }

        return true;
    }

    private bool TryCastSpell(int handIndex, CardDefinition card)
    {
        SpellData spell = card.spellData;
        if (spell == null) return false;

        Vector3? targetPos = FindBestSpellPosition(spell);
        if (!targetPos.HasValue) return false;

        int cost = card.GetEnergyCost();
        if (currentEnergy < cost) return false;

        currentEnergy -= cost;
        CycleCard(handIndex);

        ApplySpellEffect(spell, targetPos.Value);

        if (spell.effectPrefab != null)
        {
            GameObject fx = Instantiate(spell.effectPrefab, targetPos.Value, Quaternion.identity);
            Destroy(fx, Mathf.Max(0.1f, spell.effectDuration));
        }

        return true;
    }

    private Vector3? FindBestSpellPosition(SpellData spell)
    {
        bool targetPlayerSide = spell.effectType == SpellEffectType.DamageEnemies;

        foreach (Health h in Object.FindObjectsByType<Health>(FindObjectsSortMode.None))
        {
            if (h == null || !h.gameObject.activeInHierarchy || h.hp <= 0) continue;
            if (h.category == EntityCategory.Building) continue;
            if (h.isPlayer == targetPlayerSide)
            {
                Vector3 pos = h.transform.position;
                pos.z = 0f;
                return pos;
            }
        }

        return null;
    }

    private void CycleCard(int handIndex)
    {
        CardDefinition played = deck[handIndex];
        deck.RemoveAt(handIndex);
        deck.Add(played);
    }

    private void ApplySpellEffect(SpellData spell, Vector3 center)
    {
        float radiusSqr = spell.radius * spell.radius;

        foreach (Health h in Object.FindObjectsByType<Health>(FindObjectsSortMode.None))
        {
            if (h == null || !h.gameObject.activeInHierarchy || h.hp <= 0) continue;
            if (!spell.affectBuildings && h.category == EntityCategory.Building) continue;

            float dx = h.transform.position.x - center.x;
            float dy = h.transform.position.y - center.y;
            if ((dx * dx + dy * dy) > radiusSqr) continue;

            if (spell.effectType == SpellEffectType.DamageEnemies && h.isPlayer)
            {
                h.TakeDamage(spell.power);
            }
            else if (spell.effectType == SpellEffectType.HealAllies && !h.isPlayer)
            {
                h.Heal(spell.power);
            }
        }
    }
}