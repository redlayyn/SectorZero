using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;
using DG.Tweening;

// Окно настроек: громкость музыки и эффектов. Используется и в главном меню, и в паузе.
// Повесь скрипт на ПОСТОЯННО АКТИВНЫЙ объект (не на само окно), окно перетащи в поле Panel.
// Громкость сохраняется в PlayerPrefs и применяется при старте любой сцены.
public class SettingsPanel : MonoBehaviour
{
    // Открыты ли настройки (читает PauseMenu для клавиши Esc)
    public static bool IsOpen { get; private set; }

    [Header("Звук")]
    public AudioMixer mixer;            // твой AudioMixer
    public Slider musicSlider;
    public Slider sfxSlider;

    [Header("Окно")]
    public RectTransform panel;         // окно настроек
    public CanvasGroup panelGroup;      // Canvas Group на этом окне
    public Button closeButton;

    [Header("Раскладка")]
    public bool autoFixLayout = true;   // при запуске подгоняет подписи и ползунки внутрь окна

    // Имена параметров, которые ты "выставишь наружу" (Expose) в AudioMixer
    const string MusicParam = "MusicVolume";
    const string SfxParam = "SFXVolume";

    void Start()
    {
        IsOpen = false;

        // Кнопка закрытия подписывается первой, чтобы окно закрывалось в любом случае
        closeButton.onClick.AddListener(Close);

        // Подписи и ползунки встают внутрь окна (чинит выход за рамку)
        if (autoFixLayout) FixLayout();

        // Диапазон ползунков: 0.0001..1 (ноль нельзя: логарифм нуля не существует)
        musicSlider.minValue = 0.0001f;
        musicSlider.maxValue = 1f;
        sfxSlider.minValue = 0.0001f;
        sfxSlider.maxValue = 1f;

        // Загружаем сохранённые значения (по умолчанию 0.75)
        musicSlider.value = PlayerPrefs.GetFloat(MusicParam, 0.75f);
        sfxSlider.value = PlayerPrefs.GetFloat(SfxParam, 0.75f);

        // Применяем сразу при старте сцены
        ApplyMusic(musicSlider.value);
        ApplySfx(sfxSlider.value);

        musicSlider.onValueChanged.AddListener(ApplyMusic);
        sfxSlider.onValueChanged.AddListener(ApplySfx);

        panel.gameObject.SetActive(false);
    }

    void ApplyMusic(float value)
    {
        // Ползунок 0..1 переводим в децибелы (-80..0)
        if (mixer != null) mixer.SetFloat(MusicParam, Mathf.Log10(value) * 20f);
        else AudioManager.SetMusicVolume(value);    // без микшера меняем громкость напрямую
        PlayerPrefs.SetFloat(MusicParam, value);
    }

    void ApplySfx(float value)
    {
        if (mixer != null) mixer.SetFloat(SfxParam, Mathf.Log10(value) * 20f);
        else AudioManager.SetSfxVolume(value);
        PlayerPrefs.SetFloat(SfxParam, value);
    }

    void FixLayout()
    {
        panel.sizeDelta = new Vector2(900f, 560f);
        SetRect(panel.Find("MusicLabel"), new Vector2(-300f, 70f), new Vector2(220f, 50f));
        SetRect(panel.Find("SfxLabel"), new Vector2(-300f, -30f), new Vector2(220f, 50f));
        SetRect(panel.Find("MusicSlider"), new Vector2(120f, 70f), new Vector2(460f, 30f));
        SetRect(panel.Find("SfxSlider"), new Vector2(120f, -30f), new Vector2(460f, 30f));
    }

    static void SetRect(Transform t, Vector2 position, Vector2 size)
    {
        RectTransform rt = t as RectTransform;
        if (rt == null) return;

        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    public void Open()
    {
        if (IsOpen) return;
        IsOpen = true;
        AudioManager.WindowOpen();

        // Окно всегда поверх остальных, чтобы кнопка Close не оказалась под другим окном
        panel.SetAsLastSibling();

        // Подстраховка: кнопка закрытия точно подписана на Close
        closeButton.onClick.RemoveListener(Close);
        closeButton.onClick.AddListener(Close);

        panel.gameObject.SetActive(true);
        panel.DOKill();
        panelGroup.DOKill();

        // Окно вырастает из нуля. SetUpdate(true): работает и на паузе (timeScale = 0)
        panel.localScale = Vector3.zero;
        panelGroup.alpha = 0f;
        panel.DOScale(1f, 0.3f).SetEase(Ease.OutBack).SetUpdate(true);
        panelGroup.DOFade(1f, 0.25f).SetUpdate(true);
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        AudioManager.WindowClose();

        PlayerPrefs.Save();

        panel.DOKill();
        panelGroup.DOKill();

        panel.DOScale(0f, 0.2f).SetEase(Ease.InBack).SetUpdate(true);
        panelGroup.DOFade(0f, 0.2f).SetUpdate(true).OnComplete(() => panel.gameObject.SetActive(false));
    }
}
