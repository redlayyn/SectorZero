using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Реплики боссов: русские и английские (английские показываются, если в системе не нашёлся шрифт с кириллицей)
public static class BossLines
{
    public static readonly string[] IntroRu =
    {
        "Ты слишком мал, пилот. Никто не заметит, как ты упадёшь.",
        "Я чувствую страх в твоих двигателях.",
        "Каждая звезда здесь - чья-то могила.",
        "Беги, пилот. Беги, пока можешь.",
        "Сектор Ноль принадлежит мне. Навсегда."
    };
    public static readonly string[] IntroEn =
    {
        "You are too small, pilot. No one will notice you fall.",
        "I can smell the fear in your engines.",
        "Every star out here is somebody's grave.",
        "Run, pilot. Run while you still can.",
        "Sector Zero is mine. Forever."
    };

    public static readonly string[] RageRu = { "ТЫ ЗАСТАВИЛ МЕНЯ ЗЛИТЬСЯ!", "ТЕПЕРЬ - ТЬМА!", "Хватит игр. УМРИ!" };
    public static readonly string[] RageEn = { "YOU MADE ME ANGRY!", "NOW - DARKNESS!", "Enough games. DIE!" };

    public static readonly string[] DeathRu = { "Это... ещё не конец...", "Тьма вернётся...", "Ты... пожалеешь..." };
    public static readonly string[] DeathEn = { "This... is not the end...", "The dark will return...", "You... will regret this..." };

    public static readonly string[] TauntRu = { "Слабак.", "Я же предупреждал.", "Так и знал." };
    public static readonly string[] TauntEn = { "Pathetic.", "I warned you.", "I knew it." };
}

// Интерфейс игры, который создаётся кодом (ничего не нужно собирать в сцене):
// иконки жизней, счётчик комбо, окна "уровень пройден" и "как играть", реплики боссов.
// Его создаёт GameManager при старте сцены.
public class GameHud : MonoBehaviour
{
    public static GameHud Instance { get; private set; }

    GameManager gm;
    Canvas canvas;
    TMP_FontAsset font;
    Image stylePanel;       // образец окна (берётся у панели Game Over)
    Button styleButton;     // образец кнопки (берётся у кнопки на панели Game Over)

    // Иконки жизней
    RectTransform lifeContainer;
    Image[] lifeIcons;
    int lifeSlots;

    // Комбо
    TextMeshProUGUI comboLabel;
    int shownCombo;

    // Реплики босса
    RectTransform dialogueBox;
    CanvasGroup dialogueGroup;
    TextMeshProUGUI dialogueLabel;
    Sequence dialogueSequence;

    // Всплывающее окно
    RectTransform popupRoot;

    public static GameHud Create(GameManager manager)
    {
        GameObject go = new GameObject("GameHud");
        GameHud hud = go.AddComponent<GameHud>();
        hud.Init(manager);
        return hud;
    }

    void Init(GameManager manager)
    {
        Instance = this;
        gm = manager;
        canvas = gm.waveText.canvas;
        font = gm.waveText.font;

        // Оформление окон и кнопок берём у уже существующих, чтобы всё выглядело одинаково
        if (gm.gameOverPanel != null)
        {
            stylePanel = gm.gameOverPanel.GetComponent<Image>();
            styleButton = gm.gameOverPanel.GetComponentInChildren<Button>(true);
        }

        comboLabel = UiKit.Text(canvas.transform, font, "", 36f, new Color(1f, 0.75f, 0.25f), TextAlignmentOptions.Left);
        comboLabel.fontStyle = FontStyles.Bold;
        UiKit.Place(comboLabel.rectTransform, new Vector2(0f, 1f), new Vector2(30f, -125f), new Vector2(800f, 50f));
        comboLabel.alpha = 0f;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (gm == null || comboLabel == null) return;

        // Комбо показывается, когда серия убийств длиннее двух
        int combo = gm.combo;
        if (combo >= 3)
        {
            string bonus = string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:0.00}", gm.ComboMultiplier);
            comboLabel.text = "COMBO x" + combo + "   BONUS x" + bonus;
            comboLabel.alpha = Mathf.Lerp(0.55f, 1f, gm.ComboTimeFraction);     // тускнеет, когда серия вот-вот оборвётся

            if (combo != shownCombo)
            {
                comboLabel.transform.DOKill(true);
                comboLabel.transform.DOPunchScale(Vector3.one * 0.15f, 0.15f).SetLink(comboLabel.gameObject);
            }
        }
        else
        {
            comboLabel.alpha = 0f;
        }
        shownCombo = combo;
    }

    // ---------- Иконки жизней ----------

    // Возвращает true, если жизни показаны иконками (тогда текст "Lives" не нужен)
    public bool SetLives(int lives)
    {
        Sprite sprite = gm.LifeSprite;
        if (sprite == null) return false;

        if (lifeIcons == null || lives > lifeSlots)
        {
            BuildLifeIcons(sprite, Mathf.Max(lives, lifeSlots));
        }

        for (int i = 0; i < lifeIcons.Length; i++)
        {
            bool alive = i < lives;

            // Потерянная жизнь вздрагивает и гаснет
            if (!alive && lifeIcons[i].color.a > 0.5f)
            {
                lifeIcons[i].transform.DOKill(true);
                lifeIcons[i].transform.DOPunchScale(Vector3.one * 0.5f, 0.35f).SetLink(lifeIcons[i].gameObject);
            }

            lifeIcons[i].color = alive ? Color.white : new Color(1f, 1f, 1f, 0.18f);
        }
        return true;
    }

    void BuildLifeIcons(Sprite sprite, int count)
    {
        if (lifeContainer != null) Destroy(lifeContainer.gameObject);

        // Контейнер встаёт на место надписи "Lives"
        RectTransform source = gm.livesText.rectTransform;
        lifeContainer = UiKit.NewRect("LifeIcons", source.parent);
        lifeContainer.anchorMin = source.anchorMin;
        lifeContainer.anchorMax = source.anchorMax;
        lifeContainer.pivot = source.pivot;
        lifeContainer.anchoredPosition = source.anchoredPosition;
        lifeContainer.sizeDelta = new Vector2(source.sizeDelta.x, 56f);

        lifeSlots = count;
        lifeIcons = new Image[count];

        float size = 50f;
        float gap = 8f;

        for (int j = 0; j < count; j++)
        {
            RectTransform rt = UiKit.NewRect("Life", lifeContainer);
            rt.anchorMin = new Vector2(1f, 0.5f);
            rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = new Vector2(-(count - 1 - j) * (size + gap), 0f);

            Image image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            lifeIcons[j] = image;
        }
    }

    // ---------- Реплики боссов ----------

    public static void BossIntro(int bossNumber)
    {
        if (Instance != null) Instance.Say(BossLines.IntroRu, BossLines.IntroEn, bossNumber - 1);
    }

    public static void BossRage()
    {
        if (Instance != null) Instance.Say(BossLines.RageRu, BossLines.RageEn, Random.Range(0, 100));
    }

    public static void BossDeath()
    {
        if (Instance != null) Instance.Say(BossLines.DeathRu, BossLines.DeathEn, Random.Range(0, 100));
    }

    // Босс издевается, если игрок проиграл прямо во время боя
    public static void PlayerDied()
    {
        if (Instance != null && Boss.Current != null)
        {
            Instance.Say(BossLines.TauntRu, BossLines.TauntEn, Random.Range(0, 100));
        }
    }

    void Say(string[] russian, string[] english, int index)
    {
        TMP_FontAsset cyrillic = UiKit.CyrillicFont(font);
        bool useRussian = UiKit.HasCyrillic;

        string[] lines = useRussian ? russian : english;
        if (lines == null || lines.Length == 0) return;

        string text = lines[((index % lines.Length) + lines.Length) % lines.Length];
        ShowDialogue(text, useRussian ? cyrillic : font);
    }

    void ShowDialogue(string text, TMP_FontAsset useFont)
    {
        if (dialogueBox == null)
        {
            dialogueBox = UiKit.NewRect("BossDialogue", canvas.transform);
            UiKit.Place(dialogueBox, new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(1500f, 110f));

            Image background = dialogueBox.gameObject.AddComponent<Image>();
            background.color = new Color(0f, 0f, 0f, 0.62f);
            background.raycastTarget = false;
            dialogueGroup = dialogueBox.gameObject.AddComponent<CanvasGroup>();

            dialogueLabel = UiKit.Text(dialogueBox, useFont, "", 46f, new Color(1f, 0.28f, 0.28f), TextAlignmentOptions.Center);
            dialogueLabel.fontStyle = FontStyles.Bold | FontStyles.Italic;
            UiKit.Stretch(dialogueLabel.rectTransform);
        }

        if (useFont != null) dialogueLabel.font = useFont;
        dialogueLabel.text = text;
        dialogueLabel.maxVisibleCharacters = 0;
        dialogueBox.gameObject.SetActive(true);
        dialogueBox.SetAsLastSibling();

        if (dialogueSequence != null) dialogueSequence.Kill();

        dialogueGroup.alpha = 0f;
        dialogueSequence = DOTween.Sequence();
        dialogueSequence.Append(DOTween.To(() => dialogueGroup.alpha, a => dialogueGroup.alpha = a, 1f, 0.2f));

        // Буквы печатаются по одной
        float typing = Mathf.Max(0.3f, text.Length * 0.035f);
        dialogueSequence.Join(DOTween.To(() => 0, count => dialogueLabel.maxVisibleCharacters = count, text.Length, typing).SetEase(Ease.Linear));

        dialogueSequence.AppendInterval(2.2f);
        dialogueSequence.Append(DOTween.To(() => dialogueGroup.alpha, a => dialogueGroup.alpha = a, 0f, 0.5f));
        dialogueSequence.OnComplete(() => dialogueBox.gameObject.SetActive(false));
        dialogueSequence.SetLink(gameObject);
    }

    // ---------- Окна ----------

    // Подсказка "как играть" при самом первом запуске. Возвращает true, если окно показано.
    public bool ShowTutorialIfFirstTime(System.Action onClosed)
    {
        if (PlayerPrefs.GetInt("TutorialSeen", 0) == 1) return false;

        string body =
            "WASD / Arrows - move\n" +
            "Space - shoot\n" +
            "X - ultimate (clears the screen)\n" +
            "B - shop     Esc - pause\n\n" +
            "Destroy enemies in a row to build a COMBO bonus.\n" +
            "A boss arrives every 5th wave.";

        ShowPopup("HOW TO PLAY", body, "START", () =>
        {
            PlayerPrefs.SetInt("TutorialSeen", 1);
            PlayerPrefs.Save();
            if (onClosed != null) onClosed();
        });
        return true;
    }

    // Экран между уровнями со статистикой
    public void ShowLevelComplete(int level, int kills, int credits, float seconds, int bestCombo, System.Action onClosed)
    {
        int minutes = (int)(seconds / 60f);
        int rest = (int)(seconds % 60f);

        string body =
            "Enemies destroyed: " + kills + "\n" +
            "Credits earned: " + credits + "\n" +
            "Best combo: x" + bestCombo + "\n" +
            "Time: " + minutes + ":" + rest.ToString("00");

        ShowPopup("LEVEL " + level + " COMPLETE", body, "CONTINUE", onClosed);
    }

    void ShowPopup(string title, string body, string buttonLabel, System.Action onClose)
    {
        if (popupRoot != null) Destroy(popupRoot.gameObject);

        // Затемнение на весь экран (клики сквозь него не проходят)
        popupRoot = UiKit.NewRect("Popup", canvas.transform);
        UiKit.Stretch(popupRoot);
        Image dim = popupRoot.gameObject.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.65f);

        RectTransform panel = UiKit.Panel(popupRoot, stylePanel, new Vector2(900f, 620f));

        TextMeshProUGUI titleLabel = UiKit.Text(panel, font, title, 58f, Color.white, TextAlignmentOptions.Center);
        titleLabel.fontStyle = FontStyles.Bold;
        UiKit.Place(titleLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(820f, 80f));

        TextMeshProUGUI bodyLabel = UiKit.Text(panel, font, body, 34f, new Color(0.9f, 0.93f, 1f), TextAlignmentOptions.Top);
        UiKit.Place(bodyLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(820f, 340f));

        Button button = UiKit.MakeButton(panel, styleButton, font, buttonLabel, new Vector2(360f, 90f), () => ClosePopup(onClose));
        UiKit.Place((RectTransform)button.transform, new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(360f, 90f));

        // Пока окно открыто, игра стоит
        gm.SetPopupOpen(true);
        Time.timeScale = 0f;
        AudioManager.WindowOpen();

        panel.localScale = Vector3.one * 0.8f;
        panel.DOScale(1f, 0.25f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(popupRoot.gameObject);
    }

    void ClosePopup(System.Action onClose)
    {
        if (popupRoot != null) Destroy(popupRoot.gameObject);
        popupRoot = null;

        Time.timeScale = 1f;
        gm.SetPopupOpen(false);
        AudioManager.WindowClose();

        if (onClose != null) onClose();
    }
}
