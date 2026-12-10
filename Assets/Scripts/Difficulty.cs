using UnityEngine;

// Сложность игры. Выбирается кнопкой в главном меню, хранится в PlayerPrefs.
public static class Difficulty
{
    const string Key = "Difficulty";
    static readonly string[] Names = { "Easy", "Normal", "Hard" };

    // 0 = Easy, 1 = Normal, 2 = Hard
    public static int Current
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt(Key, 1), 0, 2); }
        set
        {
            PlayerPrefs.SetInt(Key, Mathf.Clamp(value, 0, 2));
            PlayerPrefs.Save();
        }
    }

    public static string Name { get { return Names[Current]; } }

    // Во сколько раз враги живучее и быстрее обычного
    public static float HealthFactor { get { return Current == 0 ? 0.75f : (Current == 2 ? 1.3f : 1f); } }
    public static float SpeedFactor { get { return Current == 0 ? 0.9f : (Current == 2 ? 1.15f : 1f); } }

    // Сколько жизней добавить или убрать (Easy +1, Hard -1)
    public static int ExtraLives { get { return Current == 0 ? 1 : (Current == 2 ? -1 : 0); } }

    // Переключить на следующую сложность по кругу
    public static void Next()
    {
        Current = (Current + 1) % 3;
    }
}
