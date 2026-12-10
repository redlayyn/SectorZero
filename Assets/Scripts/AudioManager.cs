using UnityEngine;

// Менеджер звука. Положи в КОРЕНЬ иерархии (не внутрь другого объекта) в обеих сценах.
// Он переживает смену сцен, поэтому музыка не прерывается при переходе из меню в игру.
// Все звуки можно оставить пустыми: игра просто будет без них (ошибок не будет).
// Готовые звуки лежат в папке Audio: положи её в Assets и выбери Sector Zero > 8. Add Sounds.
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Источники звука (два AudioSource на этом объекте)")]
    public AudioSource musicSource;     // музыка (можно вывести в группу Music микшера)
    public AudioSource sfxSource;       // эффекты (можно вывести в группу SFX микшера)

    [Header("Музыка")]
    public AudioClip musicClip;

    [Header("Бой")]
    public AudioClip shootClip;
    public AudioClip hitClip;           // попадание лазера по врагу
    public AudioClip explosionClip;     // враг уничтожен
    public AudioClip bossExplosionClip; // босс уничтожен (если пусто, играет обычный взрыв)
    public AudioClip playerHitClip;     // игрок получил урон
    public AudioClip ultClip;
    public AudioClip droneClip;         // выстрел дрона

    [Header("Босс и волны")]
    public AudioClip bossAppearClip;    // босс появился
    public AudioClip bossSpitClip;      // босс плюётся
    public AudioClip waveClip;          // началась новая волна

    [Header("Интерфейс")]
    public AudioClip clickClip;         // клик по кнопке
    public AudioClip buyClip;           // покупка в магазине
    public AudioClip denyClip;          // не хватает кредитов
    public AudioClip windowOpenClip;    // окно открылось
    public AudioClip windowCloseClip;   // окно закрылось

    [Header("Конец игры")]
    public AudioClip gameOverClip;
    public AudioClip victoryClip;

    float sfxVolume = 1f;

    void Awake()
    {
        // Если такой менеджер уже есть (остался с прошлой сцены), этот лишний
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        // Лишний дубликат пропускаем
        if (Instance != this) return;

        if (musicSource != null && musicClip != null)
        {
            musicSource.clip = musicClip;
            musicSource.loop = true;
            musicSource.Play();
        }
    }

    // ---------- Громкость (используется, если в настройках не назначен AudioMixer) ----------

    public static void SetMusicVolume(float value)
    {
        if (Instance != null && Instance.musicSource != null)
        {
            Instance.musicSource.volume = Mathf.Clamp01(value);
        }
    }

    public static void SetSfxVolume(float value)
    {
        if (Instance != null)
        {
            Instance.sfxVolume = Mathf.Clamp01(value);
        }
    }

    // ---------- Статические методы: вызываются как AudioManager.Shoot() ----------
    // Если менеджера в сцене нет, ничего не происходит.

    public static void Shoot()          { if (Instance != null) Instance.Play(Instance.shootClip, 0.6f); }
    public static void Hit()            { if (Instance != null) Instance.Play(Instance.hitClip, 0.5f); }
    public static void Explosion()      { if (Instance != null) Instance.Play(Instance.explosionClip, 0.8f); }
    public static void PlayerHit()      { if (Instance != null) Instance.Play(Instance.playerHitClip, 1f); }
    public static void Ult()            { if (Instance != null) Instance.Play(Instance.ultClip, 1f); }
    public static void Drone()          { if (Instance != null) Instance.Play(Instance.droneClip, 0.4f); }

    public static void BossExplosion()
    {
        if (Instance == null) return;
        AudioClip clip = (Instance.bossExplosionClip != null) ? Instance.bossExplosionClip : Instance.explosionClip;
        Instance.Play(clip, 1f);
    }

    public static void BossAppear()     { if (Instance != null) Instance.Play(Instance.bossAppearClip, 1f); }
    public static void BossSpit()       { if (Instance != null) Instance.Play(Instance.bossSpitClip, 0.7f); }
    public static void WaveUp()         { if (Instance != null) Instance.Play(Instance.waveClip, 0.8f); }

    public static void Click()          { if (Instance != null) Instance.Play(Instance.clickClip, 0.8f); }
    public static void Buy()            { if (Instance != null) Instance.Play(Instance.buyClip, 1f); }
    public static void Deny()           { if (Instance != null) Instance.Play(Instance.denyClip, 0.8f); }
    public static void WindowOpen()     { if (Instance != null) Instance.Play(Instance.windowOpenClip, 0.7f); }
    public static void WindowClose()    { if (Instance != null) Instance.Play(Instance.windowCloseClip, 0.7f); }

    public static void GameOver()       { if (Instance != null) Instance.Play(Instance.gameOverClip, 1f); }
    public static void Victory()        { if (Instance != null) Instance.Play(Instance.victoryClip, 1f); }

    void Play(AudioClip clip, float volume)
    {
        if (clip == null || sfxSource == null) return;
        sfxSource.PlayOneShot(clip, volume * sfxVolume);
    }
}
