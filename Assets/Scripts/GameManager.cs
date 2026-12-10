using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;
using DG.Tweening;

// Главный менеджер: кредиты, счёт, рекорды, волны, спавн астероидов и босса, UI, победа и Game Over.
// Синглтон: в любом скрипте доступен через GameManager.Instance
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Экономика")]
    public int credits = 0;
    public int laserDamage = 1;     // урон одного лазера (магазин увеличивает)

    [Header("Волны")]
    public int currentWave = 1;
    public int killsToNextWave = 10;        // сколько астероидов убить до следующей волны
    public float healthGrowth = 1.2f;       // +20% к HP за каждую новую волну
    public float speedGrowth = 1.1f;        // +10% к скорости за каждую новую волну

    [Header("Спавн астероидов")]
    public GameObject asteroidPrefab;       // запасной враг, если список врагов ниже пуст

    [Header("Враги: 5 типов, в каждой волне уровня свой")]
    public GameObject[] enemyPrefabs;       // 5 префабов врагов (Enemy1..Enemy5)
    public int wavesPerLevel = 5;           // сколько волн в одном уровне
    public float spawnInterval = 1.2f;      // пауза между астероидами, сек
    public float spawnPadding = 0.8f;       // отступ от боковых краёв экрана

    [Header("Босс (можно оставить пустым - тогда боссов не будет)")]
    public GameObject bossPrefab;           // запасной босс, если список боссов ниже пуст
    public GameObject[] bossPrefabs;        // 5 разных боссов: 1-й на волне 5, 2-й на волне 10 и так далее
    public int bossEveryNWaves = 5;         // босс появляется на каждой 5-й волне
    public int bossesToWin = 2;             // экран победы после убийства стольких боссов

    [Header("UI (перетащи в Inspector)")]
    public TMP_Text creditsText;
    public TMP_Text waveText;
    public TMP_Text livesText;
    public CanvasGroup gameOverPanel;       // панель Game Over с компонентом Canvas Group
    public TMP_Text gameOverText;           // итоговый текст на панели Game Over (можно оставить пустым)
    public TMP_Text bestText;               // "Best: N" на экране (можно оставить пустым)

    [Header("Победа (можно оставить пустым - тогда победы не будет)")]
    public CanvasGroup victoryPanel;        // панель победы с Canvas Group
    public TMP_Text victoryText;            // итоговый текст на панели победы

    [Header("Прочее")]
    public string mainMenuScene = "MainMenu";   // имя сцены главного меню

    public bool isGameOver { get; private set; }
    public bool isVictoryOpen { get; private set; }

    // Открыто ли окно, которое останавливает игру (управление, пауза и магазин это учитывают)
    public bool isUiBlocked { get { return isGameOver || isVictoryOpen || isPopupOpen; } }

    // Открыто ли всплывающее окно (подсказка, конец уровня): игра на паузе
    public bool isPopupOpen { get; private set; }
    public void SetPopupOpen(bool open) { isPopupOpen = open; }

    [Header("Комбо и поведение врагов")]
    public float comboWindow = 4f;              // сколько секунд даётся на следующее убийство, чтобы не потерять комбо
    public bool autoEnemyBehaviors = true;      // тип врага задаёт его поведение: прямо, зигзаг, стрелок, камикадзе, делящийся

    // Комбо: серия убийств без урона. Каждые 5 убийств +25% к награде (максимум +150%).
    public int combo { get; private set; }
    public float ComboMultiplier { get { return 1f + 0.25f * Mathf.Min(combo / 5, 6); } }
    public float ComboTimeFraction { get { return comboWindow > 0f ? Mathf.Clamp01(comboTimer / comboWindow) : 0f; } }

    // Иконка жизни (берётся из спрайта корабля)
    public Sprite LifeSprite { get { return lifeSprite; } }
    public void SetLifeIcon(Sprite sprite) { lifeSprite = sprite; }

    float comboTimer;
    int levelKills;
    int levelCredits;
    int levelBestCombo;
    float levelStartTime;
    Sprite lifeSprite;
    int livesNow;
    GameHud hud;

    // Счёт = сколько кредитов заработано за этот забег (траты в магазине его не уменьшают)
    public int score { get; private set; }

    const string BestScoreKey = "BestScore";
    const string BestWaveKey = "BestWave";

    int killsInWave = 0;
    int bossesKilled = 0;
    bool victoryShown = false;
    float spawnMinX, spawnMaxX, spawnY;

    void Awake()
    {
        // Синглтон: должен быть только один GameManager
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // После Game Over/паузы время стоит, поэтому при старте сцены возвращаем нормальное
        Time.timeScale = 1f;
    }

    void Start()
    {
        // Область спавна: ширина экрана по камере, высота чуть выше верхнего края
        Camera cam = Camera.main;
        Vector3 bottomLeft = cam.ViewportToWorldPoint(new Vector3(0, 0, 0));
        Vector3 topRight = cam.ViewportToWorldPoint(new Vector3(1, 1, 0));
        spawnMinX = bottomLeft.x + spawnPadding;
        spawnMaxX = topRight.x - spawnPadding;
        spawnY = topRight.y + 1f;

        gameOverPanel.gameObject.SetActive(false);
        if (victoryPanel != null) victoryPanel.gameObject.SetActive(false);

        // Подпись уровня и волны подгоняет размер шрифта, чтобы помещаться в рамку
        waveText.enableAutoSizing = true;
        waveText.fontSizeMin = 24f;
        waveText.fontSizeMax = 44f;

        UpdateCreditsText();
        UpdateWaveText();
        UpdateBestText();

        StartCoroutine(SpawnLoop());

        // Эффекты: звёздный параллакс и надпись в начале уровня
        Fx.CreateStarLayers();

        // Интерфейс, который строится кодом: иконки жизней, комбо, окна, реплики боссов
        hud = GameHud.Create(this);
        if (hud.SetLives(livesNow)) livesText.text = "";
        levelStartTime = Time.time;

        // Самый первый запуск: подсказка по управлению, потом надпись уровня
        if (!hud.ShowTutorialIfFirstTime(() => ShowBanner("LEVEL 1 - WAVE 1", Color.white)))
        {
            ShowBanner("LEVEL 1 - WAVE 1", Color.white);
        }
    }

    void Update()
    {
        // Комбо сгорает, если долго нет убийств
        if (combo > 0 && !isUiBlocked)
        {
            comboTimer -= Time.deltaTime;
            if (comboTimer <= 0f) ResetCombo();
        }
    }

    // Комбо обрывается (например, когда корабль получил урон)
    public void ResetCombo()
    {
        combo = 0;
        comboTimer = 0f;
    }

    // Экран между уровнями со статистикой
    void ShowLevelComplete()
    {
        int level = (currentWave - 1) / wavesPerLevel + 1;
        float seconds = Time.time - levelStartTime;

        hud.ShowLevelComplete(level, levelKills, levelCredits, seconds, levelBestCombo, () =>
        {
            levelKills = 0;
            levelCredits = 0;
            levelBestCombo = 0;
            levelStartTime = Time.time;
        });
    }

    // Поведение зависит от типа врага: 1 прямо, 2 зигзаг, 3 стрелок, 4 камикадзе, 5 делится
    EnemyBehavior BehaviorForWave()
    {
        EnemyBehavior[] map =
        {
            EnemyBehavior.Straight, EnemyBehavior.Zigzag, EnemyBehavior.Shooter,
            EnemyBehavior.Kamikaze, EnemyBehavior.Splitter
        };
        int index = (currentWave - 1) % enemyPrefabs.Length;
        return map[index % map.Length];
    }

    // ---------- Спавн ----------

    IEnumerator SpawnLoop()
    {
        while (!isGameOver)
        {
            yield return new WaitForSeconds(spawnInterval);

            // Пока жив босс, астероиды сверху не падают - босс плюётся сам
            if (Boss.Current == null)
            {
                float x = Random.Range(spawnMinX, spawnMaxX);
                SpawnAsteroidAt(new Vector3(x, spawnY, 0f));
            }
        }
    }

    // Создаёт астероид в нужной точке (его же использует босс, когда плюётся)
    public void SpawnAsteroidAt(Vector3 position)
    {
        bool distinctEnemies = (enemyPrefabs != null && enemyPrefabs.Length > 0);

        GameObject prefab = PickEnemyPrefab();
        GameObject obj = Instantiate(prefab, position, Quaternion.identity);

        // Если заданы 5 типов врагов, размер не меняем: у каждого врага свой спрайт и свои характеристики
        int tier = distinctEnemies ? 1 : PickTier();
        Asteroid enemy = obj.GetComponent<Asteroid>();
        enemy.sourcePrefab = prefab;    // нужно делящемуся врагу
        enemy.Setup(GetHealthMultiplier(), GetSpeedMultiplier(), tier);

        // Поведение по типу врага (если в самом префабе оно не задано вручную)
        if (autoEnemyBehaviors && distinctEnemies && enemy.behavior == EnemyBehavior.Straight)
        {
            enemy.behavior = BehaviorForWave();
        }
    }

    // Враг зависит от волны: 1-я волна уровня - 1-й враг, 2-я - 2-й и так далее по кругу
    GameObject PickEnemyPrefab()
    {
        if (enemyPrefabs != null && enemyPrefabs.Length > 0)
        {
            GameObject prefab = enemyPrefabs[(currentWave - 1) % enemyPrefabs.Length];
            if (prefab != null) return prefab;
        }
        return asteroidPrefab;
    }

    // Случайный размер астероида: 50% маленький, 35% средний, 15% большой
    int PickTier()
    {
        float r = Random.value;
        int tier = (r < 0.5f) ? 0 : (r < 0.85f ? 1 : 2);

        // Большие астероиды появляются только с 3-й волны
        if (currentWave < 3 && tier == 2) tier = 1;

        return tier;
    }

    bool HasBoss()
    {
        return bossPrefab != null || (bossPrefabs != null && bossPrefabs.Length > 0);
    }

    // Босс зависит от волны: на волне 5 первый, на волне 10 второй и так далее по кругу
    GameObject PickBossPrefab()
    {
        if (bossPrefabs != null && bossPrefabs.Length > 0)
        {
            int index = (currentWave / bossEveryNWaves - 1) % bossPrefabs.Length;
            if (index < 0) index = 0;

            GameObject prefab = bossPrefabs[index];
            if (prefab != null) return prefab;
        }
        return bossPrefab;
    }

    void SpawnBoss()
    {
        GameObject obj = Instantiate(PickBossPrefab(), new Vector3(0f, spawnY + 2f, 0f), Quaternion.identity);
        obj.GetComponent<Boss>().Setup(GetHealthMultiplier(), GetSpeedMultiplier());
    }

    // Pow: множитель накапливается каждую волну (+20% от прошлой волны)
    public float GetHealthMultiplier() { return Mathf.Pow(healthGrowth, currentWave - 1) * Difficulty.HealthFactor; }
    public float GetSpeedMultiplier()  { return Mathf.Pow(speedGrowth, currentWave - 1) * Difficulty.SpeedFactor; }

    // ---------- Экономика и волны ----------

    // Вызывается из Asteroid.cs, когда астероид уничтожен игроком
    // Возвращает, сколько кредитов получено (с учётом бонуса за комбо)
    public int OnAsteroidKilled(int reward)
    {
        // Комбо: серия убийств без урона увеличивает награду
        combo++;
        comboTimer = comboWindow;
        if (combo > levelBestCombo) levelBestCombo = combo;

        int gained = Mathf.Max(1, Mathf.RoundToInt(reward * ComboMultiplier));
        levelKills++;
        levelCredits += gained;
        AddCredits(gained);

        // Пока жив босс, убийства врагов не двигают волну вперёд
        if (Boss.Current != null) return gained;

        killsInWave++;
        if (killsInWave >= killsToNextWave)
        {
            killsInWave = 0;
            currentWave++;
            UpdateWaveText();

            // Пульсация текста волны
            waveText.transform.DOKill(true);
            waveText.transform.DOPunchScale(Vector3.one * 0.3f, 0.3f).SetLink(waveText.gameObject);

            // Каждая N-я волна начинается с босса
            if (HasBoss() && currentWave % bossEveryNWaves == 0)
            {
                SpawnBoss();    // у босса свой звук появления
                ShowBanner("WARNING: BOSS", new Color(1f, 0.3f, 0.3f));
            }
            else
            {
                AudioManager.WaveUp();

                int level = (currentWave - 1) / wavesPerLevel + 1;
                int waveInLevel = (currentWave - 1) % wavesPerLevel + 1;
                ShowBanner("LEVEL " + level + " - WAVE " + waveInLevel, Color.white);
            }
        }

        return gained;
    }

    // Вызывается из Boss.cs, когда босс убит
    public void OnBossKilled(int reward)
    {
        AddCredits(reward);
        levelCredits += reward;
        bossesKilled++;

        if (!victoryShown && victoryPanel != null && bossesKilled >= bossesToWin)
        {
            ShowVictory();
        }
        else if (hud != null)
        {
            ShowLevelComplete();    // конец уровня: экран со статистикой
        }
    }

    public void AddCredits(int amount)
    {
        credits += amount;
        score += amount;
        UpdateCreditsText();

        // Пульсация счётчика кредитов: увеличился и вернулся обратно
        creditsText.transform.DOKill(true);
        creditsText.transform.DOPunchScale(Vector3.one * 0.25f, 0.25f, 5, 0.5f).SetLink(creditsText.gameObject);
    }

    // Для магазина: возвращает true, если хватило денег
    public bool TrySpendCredits(int cost)
    {
        if (credits < cost) return false;

        credits -= cost;
        UpdateCreditsText();
        return true;
    }

    // ---------- Рекорды ----------

    // Сохраняет лучший счёт и лучшую волну. Возвращает true, если побит рекорд счёта.
    public bool SaveRecords()
    {
        bool newRecord = score > PlayerPrefs.GetInt(BestScoreKey, 0);

        if (newRecord)
        {
            PlayerPrefs.SetInt(BestScoreKey, score);
        }
        if (currentWave > PlayerPrefs.GetInt(BestWaveKey, 0))
        {
            PlayerPrefs.SetInt(BestWaveKey, currentWave);
        }

        PlayerPrefs.Save();
        UpdateBestText();
        return newRecord;
    }

    // Стереть рекорды (вызывается из ShopManager.ResetProgress)
    public void ClearRecords()
    {
        PlayerPrefs.DeleteKey(BestScoreKey);
        PlayerPrefs.DeleteKey(BestWaveKey);
        PlayerPrefs.DeleteKey("TutorialSeen");     // подсказка "как играть" покажется снова
    }

    // ---------- UI ----------

    void UpdateCreditsText() { creditsText.text = "Credits: " + credits; }
    void UpdateWaveText()
    {
        int level = (currentWave - 1) / wavesPerLevel + 1;
        int waveInLevel = (currentWave - 1) % wavesPerLevel + 1;
        waveText.text = "Level " + level + " - Wave " + waveInLevel + "/" + wavesPerLevel;
    }

    void UpdateBestText()
    {
        if (bestText != null)
        {
            bestText.text = "Best: " + PlayerPrefs.GetInt(BestScoreKey, 0);
        }
    }

    public void SetLives(int lives)
    {
        livesNow = lives;

        // Если есть иконка (спрайт корабля), жизни показываются иконками, а не надписью
        if (hud != null && hud.SetLives(lives))
        {
            livesText.text = "";
        }
        else
        {
            livesText.text = "Lives: " + Mathf.Max(0, lives);
        }
    }

    // Строка с итогами забега для панелей победы и Game Over
    string BuildResultText(string title, bool newRecord)
    {
        string text = title
                    + "\nScore: " + score
                    + "\nWave: " + currentWave
                    + "\nBest: " + PlayerPrefs.GetInt(BestScoreKey, 0);

        if (newRecord) text += "\nNEW RECORD!";
        return text;
    }

    // ---------- Победа ----------

    void ShowVictory()
    {
        victoryShown = true;
        isVictoryOpen = true;

        bool newRecord = SaveRecords();
        if (victoryText != null)
        {
            victoryText.text = BuildResultText("VICTORY!", newRecord);
        }

        AudioManager.Victory();

        // Окно появляется из нулевого масштаба. SetUpdate(true): работает при timeScale = 0
        victoryPanel.gameObject.SetActive(true);
        victoryPanel.alpha = 0f;
        victoryPanel.transform.localScale = Vector3.zero;

        victoryPanel.DOKill();
        victoryPanel.transform.DOKill();
        victoryPanel.DOFade(1f, 0.5f).SetUpdate(true);
        victoryPanel.transform.DOScale(1f, 0.5f).SetEase(Ease.OutBack).SetUpdate(true);

        Time.timeScale = 0f;
    }

    // Повесь на кнопку "Continue" на панели победы (OnClick): бесконечный режим
    public void ContinueAfterVictory()
    {
        if (!isVictoryOpen) return;

        isVictoryOpen = false;
        Time.timeScale = 1f;

        victoryPanel.DOKill();
        victoryPanel.transform.DOKill();
        victoryPanel.transform.DOScale(0f, 0.2f).SetEase(Ease.InBack).SetUpdate(true);
        victoryPanel.DOFade(0f, 0.2f).SetUpdate(true).OnComplete(() => victoryPanel.gameObject.SetActive(false));
    }

    // Повесь на кнопку "Menu" на панелях победы и Game Over (OnClick)
    public void ExitToMenu()
    {
        SaveRecords();
        DOTween.KillAll();
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuScene);
    }

    // ---------- Эффекты интерфейса ----------

    Image damageOverlay;

    // Крупная надпись по центру экрана: появляется, держится и гаснет
    public void ShowBanner(string text, Color color)
    {
        if (waveText == null || waveText.canvas == null) return;

        GameObject go = new GameObject("Banner", typeof(RectTransform));
        go.transform.SetParent(waveText.canvas.transform, false);

        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, 180f);
        rt.sizeDelta = new Vector2(1400f, 160f);

        TextMeshProUGUI label = go.AddComponent<TextMeshProUGUI>();
        label.font = waveText.font;
        label.text = text;
        label.fontSize = 90f;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.color = color;
        label.raycastTarget = false;
        label.alpha = 0f;

        go.transform.localScale = Vector3.one * 1.6f;

        Sequence sequence = DOTween.Sequence();
        sequence.Append(go.transform.DOScale(1f, 0.35f).SetEase(Ease.OutBack));
        sequence.Join(DOTween.To(() => label.alpha, a => label.alpha = a, 1f, 0.2f));
        sequence.AppendInterval(0.9f);
        sequence.Append(DOTween.To(() => label.alpha, a => label.alpha = a, 0f, 0.5f));
        sequence.OnComplete(() => Destroy(go));
        sequence.SetLink(go);
    }

    // Красная вспышка по экрану, когда корабль получил урон
    public void DamageFlash()
    {
        if (waveText == null || waveText.canvas == null) return;

        if (damageOverlay == null)
        {
            GameObject go = new GameObject("DamageFlash", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(waveText.canvas.transform, false);
            go.transform.SetAsFirstSibling();       // за надписями HUD, чтобы они остались читаемыми

            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            damageOverlay = go.GetComponent<Image>();
            damageOverlay.raycastTarget = false;
        }

        damageOverlay.DOKill();
        damageOverlay.color = new Color(1f, 0.1f, 0.1f, 0.35f);
        damageOverlay.DOFade(0f, 0.45f).SetUpdate(true);
    }

    // ---------- Game Over ----------

    public void GameOver()
    {
        if (isGameOver) return;
        isGameOver = true;

        bool newRecord = SaveRecords();
        if (gameOverText != null)
        {
            gameOverText.text = BuildResultText("GAME OVER", newRecord);
        }

        AudioManager.GameOver();
        GameHud.PlayerDied();       // босс издевается, если игрок проиграл в бою

        // Окно плавно появляется: из нулевого масштаба и из прозрачности.
        // SetUpdate(true) обязателен: ниже мы ставим timeScale = 0,
        // а без этого флага твины на паузе не проигрываются.
        gameOverPanel.gameObject.SetActive(true);
        gameOverPanel.alpha = 0f;
        gameOverPanel.transform.localScale = Vector3.zero;

        gameOverPanel.DOFade(1f, 0.5f).SetUpdate(true);
        gameOverPanel.transform.DOScale(1f, 0.5f).SetEase(Ease.OutBack).SetUpdate(true);

        Time.timeScale = 0f;    // останавливаем игру
    }

    // Повесь на кнопку Restart (OnClick)
    public void RestartGame()
    {
        DOTween.KillAll();
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
