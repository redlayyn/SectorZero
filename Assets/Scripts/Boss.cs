using UnityEngine;
using TMPro;
using DG.Tweening;

// Босс-монстр: влетает сверху, качается влево-вправо и выплёвывает врагов изо рта.
// На половине HP звереет: двигается быстрее, плюётся чаще и стреляет веером по кораблю.
// Его тоже нужно уничтожить лазерами (и дронами, и ультой).
public class Boss : MonoBehaviour, IDamageable
{
    // Текущий живой босс (null, если босса нет)
    public static Boss Current { get; private set; }

    [Header("Параметры (до умножения на волну)")]
    public int baseHealth = 40;
    public int reward = 100;            // награда за убийство
    public float moveSpeed = 1.2f;      // скорость качания влево-вправо
    public float moveRange = 3f;        // на сколько единиц уходит влево/вправо
    public float spitInterval = 2f;     // раз в сколько секунд плюётся врагом
    public float hoverDepth = 2.5f;     // на сколько ниже верхнего края экрана висит

    [Header("Вторая фаза (ярость)")]
    public float rageThreshold = 0.5f;  // когда HP упадёт до этой доли, босс звереет
    public float fanInterval = 2.6f;    // раз в сколько секунд стреляет веером (только в ярости)
    public float bulletSpeed = 5f;      // скорость пуль веера
    public float rageSpeedFactor = 1.4f;    // во сколько раз быстрее двигается в ярости
    public float rageSpitFactor = 0.65f;    // во сколько раз чаще плюётся в ярости

    [Header("Ссылки (перетащи в Inspector)")]
    public SpriteRenderer spriteRenderer;   // спрайт босса
    public Transform mouthPoint;            // пустой объект у рта: отсюда вылетают враги и пули
    public TMP_Text hpText;                 // цифра HP (можно оставить пустым)
    public GameObject explosionPrefab;      // эффект взрыва (можно оставить пустым)

    [Header("Подпись HP")]
    public bool hpTextBelow = false;        // false: цифра над спрайтом, true: под спрайтом
    public float hpTextGap = 0.1f;          // расстояние от края спрайта
    public float hpTextSize = 5f;           // размер цифры HP
    public bool useHealthBar = true;        // полоска здоровья над боссом
    public float healthBarHeight = 0.2f;    // толщина полоски

    public int maxHealth { get; private set; }

    int health;
    float spitTimer;
    float fanTimer;
    float movePhase;
    float hoverY;
    bool entered;       // долетел ли до своей позиции
    bool enraged;       // включилась ли вторая фаза
    bool isDead;
    int bossNumber = 1; // 1-й босс на волне 5, 2-й на волне 10 и так далее
    HealthBar healthBar;
    PlayerController player;

    void Awake()
    {
        Current = this;
        maxHealth = baseHealth;
        health = baseHealth;
    }

    // Вызывается из GameManager сразу после создания
    public void Setup(float healthMultiplier, float speedMultiplier)
    {
        maxHealth = Mathf.Max(1, Mathf.RoundToInt(baseHealth * healthMultiplier));
        health = maxHealth;
        spitInterval = spitInterval / speedMultiplier;   // с каждой волной плюётся чаще
        UpdateHpText();
    }

    void Start()
    {
        float top = Camera.main.ViewportToWorldPoint(new Vector3(0, 1, 0)).y;
        hoverY = top - hoverDepth;

        player = Object.FindFirstObjectByType<PlayerController>();

        GameManager manager = GameManager.Instance;
        bossNumber = Mathf.Max(1, manager.currentWave / Mathf.Max(1, manager.bossEveryNWaves));

        // Плавный влёт сверху на свою позицию
        transform.DOMoveY(hoverY, 1.5f)
                 .SetEase(Ease.OutBack)
                 .OnComplete(() => entered = true)
                 .SetLink(gameObject);

        // Полоска здоровья над боссом (создаётся кодом)
        float labelGap = hpTextGap;
        if (useHealthBar)
        {
            float barWidth = Mathf.Clamp(spriteRenderer.bounds.size.x * 0.6f, 1f, 5f);
            healthBar = HealthBar.Create(spriteRenderer, barWidth, healthBarHeight, hpTextGap, hpTextBelow);
            labelGap += healthBarHeight + 0.08f;    // цифра стоит дальше полоски
        }

        // Цифра HP меньше и не закрывает спрайт
        if (hpText != null) hpText.fontSize = hpTextSize;
        Fx.PlaceLabel(hpText, spriteRenderer, hpTextBelow, labelGap);
        UpdateHpText();

        AudioManager.BossAppear();
        GameHud.BossIntro(bossNumber);
    }

    void Update()
    {
        if (!entered || isDead) return;

        // Качаемся влево-вправо (фаза накапливается, поэтому при ярости нет рывка)
        movePhase += Time.deltaTime * moveSpeed;
        float x = Mathf.Sin(movePhase) * moveRange;
        transform.position = new Vector3(x, hoverY, 0f);

        // Плюёмся врагами по таймеру
        spitTimer += Time.deltaTime;
        if (spitTimer >= spitInterval)
        {
            spitTimer = 0f;
            Spit();
        }

        // В ярости ещё и стреляем веером
        if (enraged)
        {
            fanTimer += Time.deltaTime;
            if (fanTimer >= fanInterval)
            {
                fanTimer = 0f;
                FireFan();
            }
        }
    }

    void Spit()
    {
        Vector3 pos = (mouthPoint != null) ? mouthPoint.position : transform.position;
        GameManager.Instance.SpawnAsteroidAt(pos);
        AudioManager.BossSpit();

        // Лёгкий "толчок", будто босс выплюнул врага
        transform.DOKill(true);
        transform.DOPunchScale(Vector3.one * 0.15f, 0.2f).SetLink(gameObject);
    }

    // Веер пуль, нацеленный на корабль. Чем позже босс, тем больше пуль.
    void FireFan()
    {
        Vector3 origin = (mouthPoint != null) ? mouthPoint.position : transform.position;

        float baseAngle = -90f;     // по умолчанию прямо вниз
        if (player != null && player.gameObject.activeInHierarchy)
        {
            Vector3 toPlayer = player.transform.position - origin;
            baseAngle = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;
        }

        int count = Mathf.Clamp(3 + bossNumber, 3, 9);
        float spread = 70f;
        float step = (count > 1) ? spread / (count - 1) : 0f;

        for (int i = 0; i < count; i++)
        {
            float angle = (baseAngle + (i - (count - 1) / 2f) * step) * Mathf.Deg2Rad;
            Vector3 direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
            EnemyBullet.Spawn(origin, direction, bulletSpeed + bossNumber * 0.4f, new Color(1f, 0.3f, 0.35f), 0.34f);
        }

        AudioManager.BossSpit();
        Fx.Shake(0.15f, 0.12f);
    }

    // Вторая фаза: босс звереет
    void EnterRage()
    {
        enraged = true;
        moveSpeed *= rageSpeedFactor;
        spitInterval *= rageSpitFactor;
        fanTimer = fanInterval * 0.5f;      // первый веер скоро

        Fx.Shake(0.4f, 0.4f);
        AudioManager.BossAppear();
        GameManager.Instance.ShowBanner("BOSS ENRAGED", new Color(1f, 0.3f, 0.3f));
        GameHud.BossRage();

        // Босс краснеет и остаётся таким до конца боя
        spriteRenderer.DOKill(true);
        spriteRenderer.DOColor(new Color(1f, 0.55f, 0.55f), 0.5f).SetLink(gameObject);
    }

    public void TakeDamage(int damage)
    {
        if (isDead) return;

        health -= damage;
        UpdateHpText();
        if (healthBar != null) healthBar.SetValue((float)health / Mathf.Max(1, maxHealth));

        // Подёргивание и красная вспышка (как у обычного врага)
        transform.DOKill(true);
        transform.DOShakeScale(0.15f, 0.15f, 20).SetLink(gameObject);

        spriteRenderer.DOKill(true);
        spriteRenderer.DOColor(Color.red, 0.07f).SetLoops(2, LoopType.Yoyo).SetLink(gameObject);

        if (health <= 0)
        {
            Die();
            return;
        }

        AudioManager.Hit();

        if (!enraged && health <= maxHealth * rageThreshold)
        {
            EnterRage();
        }
    }

    void Die()
    {
        isDead = true;
        Current = null;

        if (explosionPrefab != null)
        {
            Instantiate(explosionPrefab, transform.position, Quaternion.identity);
        }
        AudioManager.BossExplosion();
        Fx.Burst(transform.position, new Color(1f, 0.5f, 0.1f), 60, 8f, 0.3f, 1f);
        Fx.Shake(0.5f, 0.5f);

        GameHud.BossDeath();
        GameManager.Instance.OnBossKilled(reward);
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    void UpdateHpText()
    {
        if (hpText != null)
        {
            hpText.text = Mathf.Max(0, health).ToString();
        }
    }
}
