using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DG.Tweening;
using TMPro;

// Главное меню: три кнопки. Повесь на любой активный объект в сцене MainMenu.
public class MainMenu : MonoBehaviour
{
    [Header("Кнопки")]
    public Button playButton;
    public Button settingsButton;
    public Button exitButton;

    [Header("Прочее")]
    public SettingsPanel settings;          // окно настроек этой сцены
    public RectTransform titleText;         // название игры (можно оставить пустым): будет плавно "парить"
    public string gameScene = "Game";       // имя игровой сцены

    void Start()
    {
        Time.timeScale = 1f;

        // Звёздный параллакс на фоне
        Fx.CreateStarLayers();

        // Кнопка выбора сложности (копия кнопки Exit). Создаём до анимации кнопок.
        CreateDifficultyButton();

        playButton.onClick.AddListener(Play);
        settingsButton.onClick.AddListener(OpenSettings);
        exitButton.onClick.AddListener(Exit);

        // Кнопки по очереди "выпрыгивают" из нулевого размера
        Button[] buttons = { playButton, settingsButton, exitButton };
        for (int i = 0; i < buttons.Length; i++)
        {
            Transform t = buttons[i].transform;
            t.localScale = Vector3.zero;
            t.DOScale(1f, 0.4f).SetEase(Ease.OutBack).SetDelay(0.15f * i).SetLink(buttons[i].gameObject);
        }

        // Название покачивается вверх-вниз по кругу
        if (titleText != null)
        {
            titleText.DOAnchorPosY(titleText.anchoredPosition.y + 15f, 1.5f)
                     .SetEase(Ease.InOutSine)
                     .SetLoops(-1, LoopType.Yoyo)
                     .SetLink(titleText.gameObject);
        }
    }

    void CreateDifficultyButton()
    {
        RectTransform exitRect = (RectTransform)exitButton.transform;

        TMP_FontAsset font = null;
        TMP_Text exitLabel = exitButton.GetComponentInChildren<TMP_Text>(true);
        if (exitLabel != null) font = exitLabel.font;

        Button difficultyButton = UiKit.MakeButton(exitRect.parent, exitButton, font,
            "Difficulty: " + Difficulty.Name, exitRect.sizeDelta, null, true);

        // Ставим под кнопкой Exit
        RectTransform rect = (RectTransform)difficultyButton.transform;
        rect.anchoredPosition = exitRect.anchoredPosition + new Vector2(0f, -(exitRect.sizeDelta.y + 30f));

        TMP_Text label = difficultyButton.GetComponentInChildren<TMP_Text>(true);
        difficultyButton.onClick.AddListener(() =>
        {
            Difficulty.Next();
            if (label != null) label.text = "Difficulty: " + Difficulty.Name;
        });

        // Появляется, как остальные кнопки
        rect.localScale = Vector3.zero;
        rect.DOScale(1f, 0.4f).SetEase(Ease.OutBack).SetDelay(0.5f).SetLink(difficultyButton.gameObject);
    }

    void Play()
    {
        DOTween.KillAll();
        SceneManager.LoadScene(gameScene);
    }

    void OpenSettings()
    {
        settings.Open();
    }

    void Exit()
    {
#if UNITY_EDITOR
        // В редакторе Application.Quit() ничего не делает, поэтому выключаем Play Mode
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
