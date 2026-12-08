using System;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class CardDefinition
{
    public string cardName;
    public int energyCost = 3;
    public bool isSpell = false;
    public UnitData unitData;
    public SpellData spellData;

    public string GetDisplayName()
    {
        if (!string.IsNullOrWhiteSpace(cardName))
        {
            return cardName;
        }

        if (isSpell && spellData != null)
        {
            return spellData.spellName;
        }

        if (!isSpell && unitData != null)
        {
            return unitData.unitName;
        }

        return "Card";
    }

    public int GetEnergyCost()
    {
        if (isSpell && spellData != null)
        {
            return spellData.energyCost;
        }

        if (!isSpell && unitData != null)
        {
            return unitData.energyCost;
        }

        return energyCost;
    }

    public Sprite GetIcon()
    {
        if (isSpell && spellData != null)
        {
            return spellData.icon;
        }

        if (!isSpell && unitData != null)
        {
            return unitData.icon;
        }

        return null;
    }

    public Vector2 GetIconSize()
    {
        if (isSpell && spellData != null)
        {
            return spellData.iconSize;
        }

        if (!isSpell && unitData != null)
        {
            return unitData.iconSize;
        }

        return new Vector2(85f, 85f);
    }
}

[System.Serializable]
public class LaneRoute
{
    public Transform spawnPoint;
    public Transform bridge;
    public Transform tower;
    public Transform mainCastle;
}

public class CardSystem : MonoBehaviour
{
    public EnergySystem energySystem;
    public GameObject unitPrefab;

    public LaneRoute leftLane;
    public LaneRoute rightLane;

    private int selectedHandIndex = 0;

    public List<CardDefinition> deck = new List<CardDefinition>();

    public int HandSize => Mathf.Min(4, deck.Count);

    void Start()
    {
        if (energySystem == null)
        {
            energySystem = FindFirstObjectByType<EnergySystem>();
        }
    }

    public CardDefinition GetHandCard(int handIndex)
    {
        if (handIndex < 0 || handIndex >= HandSize)
        {
            return null;
        }

        return deck[handIndex];
    }

    public bool IsSpellCard(int handIndex)
    {
        CardDefinition card = GetHandCard(handIndex);
        return card != null && card.isSpell && card.spellData != null;
    }

    public bool CanPlayCard(int handIndex)
    {
        CardDefinition card = GetHandCard(handIndex);
        if (card == null)
        {
            return false;
        }

        int cost = card.GetEnergyCost();
        if (energySystem != null && !energySystem.HasEnoughEnergy(cost))
        {
            return false;
        }

        return true;
    }

    public bool TryPlayCard(int handIndex, out CardDefinition playedCard)
    {
        playedCard = null;

        if (!CanPlayCard(handIndex))
        {
            return false;
        }

        CardDefinition card = GetHandCard(handIndex);
        int cost = card.GetEnergyCost();

        if (energySystem != null && !energySystem.TrySpendEnergy(cost))
        {
            return false;
        }

        deck.RemoveAt(handIndex);
        deck.Add(card);

        playedCard = card;
        return true;
    }

    public bool SpawnUnitFromHand(int handIndex, bool isLeftLane)
    {
        LaneRoute route = isLeftLane ? leftLane : rightLane;
        if (route == null || route.spawnPoint == null)
        {
            return false;
        }

        CardDefinition card = GetHandCard(handIndex);
        if (card == null || card.isSpell || card.unitData == null)
        {
            return false;
        }

        GameObject prefabToSpawn = card.unitData.prefab != null ? card.unitData.prefab : unitPrefab;
        if (prefabToSpawn == null)
        {
            return false;
        }

        if (!TryPlayCard(handIndex, out CardDefinition playedCard))
        {
            return false;
        }

        GameObject obj = Instantiate(prefabToSpawn, route.spawnPoint.position, Quaternion.identity);
        Unit unit = obj.GetComponent<Unit>();
        if (unit != null)
        {
            unit.data = playedCard.unitData;
            unit.bridge = route.bridge;
            unit.tower = route.tower;
            unit.mainCastle = route.mainCastle;
            unit.ApplyData(true);
        }

        return true;
    }

    public bool CastSpellFromHand(int handIndex, Vector3 worldPosition)
    {
        CardDefinition card = GetHandCard(handIndex);
        if (card == null || !card.isSpell || card.spellData == null)
        {
            return false;
        }

        if (!CanPlayCard(handIndex))
        {
            return false;
        }

        SpellData spell = card.spellData;
        Vector3 castPos = new Vector3(worldPosition.x, worldPosition.y, 0f);

        if (!TryPlayCard(handIndex, out _))
        {
            return false;
        }

        if (spell.effectType == SpellEffectType.DamageEnemies)
        {
            AudioManager.Instance?.PlayFireball();
        }
        else if (spell.effectType == SpellEffectType.HealAllies)
        {
            AudioManager.Instance?.PlayHeal();
        }

        ApplySpellEffect(spell, castPos);

        if (spell.effectPrefab != null)
        {
            GameObject fx = Instantiate(spell.effectPrefab, castPos, Quaternion.identity);
            Destroy(fx, Mathf.Max(0.1f, spell.effectDuration));
        }

        return true;
    }

    private void ApplySpellEffect(SpellData spell, Vector3 center)
    {
        float radiusSqr = spell.radius * spell.radius;

        foreach (Health h in UnityEngine.Object.FindObjectsByType<Health>(FindObjectsSortMode.None))
        {
            if (h == null || !h.gameObject.activeInHierarchy || h.hp <= 0)
            {
                continue;
            }

            if (!spell.affectBuildings && h.category == EntityCategory.Building)
            {
                continue;
            }

            float dx = h.transform.position.x - center.x;
            float dy = h.transform.position.y - center.y;
            float distSqr = dx * dx + dy * dy;

            if (distSqr > radiusSqr)
            {
                continue;
            }

            if (spell.effectType == SpellEffectType.DamageEnemies && !h.isPlayer)
            {
                h.TakeDamage(spell.power);
            }
            else if (spell.effectType == SpellEffectType.HealAllies && h.isPlayer)
            {
                h.Heal(spell.power);
            }
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1)) selectedHandIndex = 0;
        if (Input.GetKeyDown(KeyCode.Alpha2)) selectedHandIndex = 1;
        if (Input.GetKeyDown(KeyCode.Alpha3)) selectedHandIndex = 2;
        if (Input.GetKeyDown(KeyCode.Alpha4)) selectedHandIndex = 3;

        if (Input.GetKeyDown(KeyCode.L) || Input.GetKeyDown(KeyCode.A))
        {
            SpawnUnitFromHand(selectedHandIndex, true);
        }
        else if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.D))
        {
            SpawnUnitFromHand(selectedHandIndex, false);
        }
    }
}