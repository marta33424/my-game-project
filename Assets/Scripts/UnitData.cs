using UnityEngine;

public enum UnitMovementType
{
    Ground,
    Air
}

[CreateAssetMenu(fileName = "NewUnitData", menuName = "Arcane Towers/Unit Data")]
public class UnitData : ScriptableObject
{
    [Header("Карта і вартість")]
    public string unitName = "Unit";
    public Sprite icon;
    public Vector2 iconSize = new Vector2(85f, 85f);
    public GameObject prefab;
    public GameObject enemyPrefab;
    [Min(1)] public int energyCost = 3;

    [Header("Характеристики")]
    [Min(1)] public int maxHp = 200;
    [Min(0f)] public float moveSpeed = 2f;
    [Min(0)] public int damage = 40;
    [Min(0.1f)] public float attackCooldown = 1f;
    [Min(0f)] public float detectionRange = 4f;
    [Min(0f)] public float attackRange = 1.2f;

    [Header("Тип юніта та допустимі цілі")]
    public UnitMovementType movementType = UnitMovementType.Ground;
    public bool canAttackGround = true;
    public bool canAttackAir = false;
    public bool canAttackBuildings = true;
}