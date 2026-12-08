using UnityEngine;

public enum SpellEffectType
{
    DamageEnemies,
    HealAllies
}

[CreateAssetMenu(fileName = "NewSpellData", menuName = "Arcane Towers/Spell Data")]
public class SpellData : ScriptableObject
{
    [Header("Карта і вартість")]
    public string spellName = "Spell";
    public Sprite icon;
    public Vector2 iconSize = new Vector2(85f, 85f);
    [Min(1)] public int energyCost = 4;

    [Header("Параметри дії")]
    public SpellEffectType effectType = SpellEffectType.DamageEnemies;
    [Min(0.1f)] public float radius = 2.5f;
    [Min(1)] public int power = 150;
    public bool affectBuildings = false;

    [Header("Візуальний ефект")]
    public GameObject effectPrefab;
    [Min(0.1f)] public float effectDuration = 1f;
}