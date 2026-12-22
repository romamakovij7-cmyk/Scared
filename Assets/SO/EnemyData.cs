using UnityEngine;

[CreateAssetMenu(fileName = "NewEnemy", menuName = "GameData/EnemyData")]
public class EnemyData : ScriptableObject
{
    [Header("Основні характеристики")]
    public string enemyName;
    public int health;
    public float speed;
    public int damage;
    [Min(0f)]
    public float attackRange = 2f;

    [Header("Візуал")]
    public Sprite enemySprite;
    public Color enemyColor = Color.white;
}