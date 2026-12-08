using UnityEngine;
using UnityEngine.SceneManagement;

public enum MatchResult
{
    None,
    Victory,
    Defeat,
    Draw
}

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    public static bool IsMatchEnded => Instance != null && Instance.matchEnded;

    [Header("Споруди гравця")]
    public Health playerMainCastle;
    public Health playerLeftTower;
    public Health playerRightTower;

    [Header("Споруди противника")]
    public Health enemyMainCastle;
    public Health enemyLeftTower;
    public Health enemyRightTower;

    [Header("Налаштування матчу")]
    public float matchDurationSeconds = 240f;

    public float RemainingTime { get; private set; }
    public MatchResult CurrentResult { get; private set; } = MatchResult.None;
    public string ResultReason { get; private set; } = "";

    private bool matchEnded = false;

    void Awake()
    {
        Instance = this;
        RemainingTime = matchDurationSeconds;
    }

    void Update()
    {
        if (matchEnded) return;

        if (IsDestroyed(enemyMainCastle))
        {
            EndMatch(MatchResult.Victory, "Ворожу головну фортецю знищено!");
            return;
        }

        if (IsDestroyed(playerMainCastle))
        {
            EndMatch(MatchResult.Defeat, "Вашу головну фортецю знищено!");
            return;
        }

        // 2. Відлік часу матчу (4 хвилини = 240 сек)
        if (RemainingTime > 0f)
        {
            RemainingTime -= Time.deltaTime;
            if (RemainingTime <= 0f)
            {
                RemainingTime = 0f;
                EvaluateTimeOutResult();
            }
        }
    }

    private void EvaluateTimeOutResult()
    {
        int enemyTowersDestroyed = CountDestroyed(enemyLeftTower) + CountDestroyed(enemyRightTower);
        int playerTowersDestroyed = CountDestroyed(playerLeftTower) + CountDestroyed(playerRightTower);

        if (enemyTowersDestroyed > playerTowersDestroyed)
        {
            EndMatch(MatchResult.Victory, $"Час вийшов! Знищено башт: {enemyTowersDestroyed} проти {playerTowersDestroyed}");
            return;
        }

        if (playerTowersDestroyed > enemyTowersDestroyed)
        {
            EndMatch(MatchResult.Defeat, $"Час вийшов! Знищено башт: {enemyTowersDestroyed} проти {playerTowersDestroyed}");
            return;
        }

        int playerTotalHp = GetSafeHp(playerMainCastle) + GetSafeHp(playerLeftTower) + GetSafeHp(playerRightTower);
        int enemyTotalHp = GetSafeHp(enemyMainCastle) + GetSafeHp(enemyLeftTower) + GetSafeHp(enemyRightTower);

        if (playerTotalHp > enemyTotalHp)
        {
            EndMatch(MatchResult.Victory, $"Час вийшов! Більше сумарного HP: {playerTotalHp} проти {enemyTotalHp}");
        }
        else if (enemyTotalHp > playerTotalHp)
        {
            EndMatch(MatchResult.Defeat, $"Час вийшов! Менше сумарного HP: {playerTotalHp} проти {enemyTotalHp}");
        }
        else
        {
            EndMatch(MatchResult.Draw, "Час вийшов! Абсолютна нічия.");
        }
    }

    private void EndMatch(MatchResult result, string reason)
    {
        matchEnded = true;
        CurrentResult = result;
        ResultReason = reason;
        Debug.Log($"Матч завершено: {result} ({reason})");
    }

    private bool IsDestroyed(Health h)
    {
        return h == null || h.hp <= 0;
    }

    private int CountDestroyed(Health h)
    {
        return IsDestroyed(h) ? 1 : 0;
    }

    private int GetSafeHp(Health h)
    {
        return (h != null && h.hp > 0) ? h.hp : 0;
    }

    public void RestartMatch()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}