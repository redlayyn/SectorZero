using UnityEngine;

// Один файл-"полка" для всех картинок игры.
// Перетащи свои спрайты в слоты в Inspector, потом выбери в меню Sector Zero > 4. Apply Sprites.
// Файл ДОЛЖЕН лежать в папке с именем Editor (рядом с SectorZeroBuilder).
[CreateAssetMenu(fileName = "SectorZeroSprites", menuName = "Sector Zero/Sprites")]
public class SectorZeroSprites : ScriptableObject
{
    [Header("Игровые объекты (оставь пустым, если не хочешь менять)")]
    public Sprite ship;         // твой корабль
    public Sprite laser;        // выстрел
    public Sprite asteroid;     // старый одиночный астероид (запасной вариант)
    public Sprite boss;         // старый одиночный босс (запасной вариант)
    public Sprite drone;        // дрон-помощник

    [Header("Враги: 5 типов (в каждой волне уровня свой). Высота на экране в игровых единицах")]
    public Sprite enemy1;
    public Sprite enemy2;
    public Sprite enemy3;
    public Sprite enemy4;
    public Sprite enemy5;
    public float enemyHeight = 1f;

    [Header("Боссы: 5 разных (1-й на волне 5, 2-й на волне 10 и так далее)")]
    public Sprite boss1;
    public Sprite boss2;
    public Sprite boss3;
    public Sprite boss4;
    public Sprite boss5;

    [Header("Размер на экране: высота в игровых единицах (камера видит 10 единиц по высоте)")]
    public float shipHeight = 1f;
    public float laserHeight = 0.5f;
    public float asteroidHeight = 1f;
    public float bossHeight = 2f;       // одинаковая высота для всех пяти боссов
    public float droneHeight = 0.4f;

    [Header("Фон")]
    public Sprite background;   // звёздное небо

    [Header("Интерфейс")]
    public Sprite button;       // картинка кнопки
    public Sprite panel;        // картинка окон (пауза, магазин, настройки)
    public Color buttonTextColor = Color.white;     // цвет надписей на кнопках
}
