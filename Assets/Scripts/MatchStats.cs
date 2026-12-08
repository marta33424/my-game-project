using UnityEngine;

public static class MatchStats
{
    public static int CardsPlayed { get; private set; }
    public static int EnemyTowersDestroyed { get; private set; }
    public static float MatchDurationSeconds { get; private set; }

    public static void Reset()
    {
        CardsPlayed = 0;
        EnemyTowersDestroyed = 0;
        MatchDurationSeconds = 0f;
    }

    public static void RegisterCardPlayed()
    {
        CardsPlayed++;
    }

    public static void RegisterEnemyTowerDestroyed()
    {
        EnemyTowersDestroyed++;
    }

    public static void SetMatchDuration(float elapsedSeconds)
    {
        MatchDurationSeconds = Mathf.Max(0f, elapsedSeconds);
    }

    public static string FormatStatsText()
    {
        int totalSeconds = Mathf.FloorToInt(MatchDurationSeconds);
        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;

        return $"Час матчу: {minutes:00}:{seconds:00}\n" +
               $"Карт використано: {CardsPlayed}\n" +
               $"Ворожих башт знищено: {EnemyTowersDestroyed}";
    }
}