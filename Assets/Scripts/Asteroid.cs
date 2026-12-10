using System.Collections.Generic;
using UnityEngine;
using TMPro;
using DG.Tweening;

// Как ведёт себя враг. Для врагов 1..5 из GameManager тип выбирается сам (см. Auto Enemy Behaviors).
public enum EnemyBehavior
{
    Straight,   // летит прямо вниз
    Zigzag,     // виляет из стороны в сторону
    Shooter,    // стреляет в корабль
    Kamikaze,   // на экране разворачивается и таранит корабль
    Splitter    // при смерти делится на две маленькие части
}

// Враг (астероид): летит вниз, имеет HP, получает урон от лазера.
// Бывает трёх размеров: маленький (0), средний (1), большой (2).
public class Asteroid : MonoBehaviour, IDamageable
{
    // Список всех живых врагов. Нужен для ульты и дронов.
    public static readonly List<Asteroid> Active = new List<Asteroid>();

    // Множители размеров относительно СРЕДНЕГО врага (индекс = размер 0, 1, 2)
    static readonly float[] TierHealth = { 0.5f, 1f, 2f };      // HP
    static readonly float[] TierSpeed  = { 1.3f, 1f, 0.7f };    // скорость падения
    static readonly float[] TierScale  = { 0.7f, 1f, 1.4f };    // размер на экране
    static readonly float[] TierReward = { 0.5f, 1f, 2.5f };    // награда

    [Header("Базовые параметры (средний враг, 1-я волна)")]
    public int baseHealth = 3;
    public float baseSpeed = 2f;
    public int reward = 5;

    [Header("Поведение")]
    public EnemyBehavior behavior = EnemyBehavior.Straight;
    public float zigzagAmplitude = 3f;      // зигзаг: боковая скорость
    public float zigzagFrequency = 2.5f;    // зигзаг: как часто меняет сторону
    public float shootInterval = 2.4f;      // стрелок: пауза между выстрелами, сек
    public float bulletSpeed = 4.5f;        // стрелок: скорость пули
    public float kamikazeTurnRate = 110f;   // камикадзе: скорость поворота, градусов в секунду
    public int splitCount = 2;              // делящийся: на сколько частей распадается

    [Header("Ссылки (перетащи в Inspector)")]
    public SpriteRenderer spriteRenderer;   // спрайт врага
    public TMP_Text hpText;                 // цифра HP (можно оставить пустым)
    public GameObject explosionPrefab;      // свой эффект взрыва (можно оставить пустым: частицы создаются кодом)

    [Header("Подпись HP")]
    public bool hpTextBelow = false;        // false: цифра над спрайтом, true: под спрайтом
    public float hpTextGap = 0.1f;          // расстояние от края спрайта
    public float hpTextSize = 3.5f;         // размер цифры HP
    public bool useHealthBar = true;        // полоска здоровья над врагом
    public float healthBarHeight = 0.12f;   // толщина полоски

    [Header("Эффекты")]
    public Color deathColor = new Color(1f, 0.6f, 0.2f);    // цвет частиц при взрыве
    public bool popIn = true;                               // враг появляется с "прыжком" размера

    // Из какого префаба создан враг (нужно делящемуся врагу). Выставляет GameManager.
    [HideInInspector] public GameObject sourcePrefab;

    int health;
    int startHealth;
    float speed;
    int currentReward;
    int tier = 1;
    Vector3 baseScale;
    float bottomY;      // ниже этой линии враг удаляется
    float screenTop;    // верхний край экрана
    float minX, maxX;   // боковые границы
    bool isDead;        // защита от двойной смерти в один кадр
    bool isMini;        // маленькая часть делящегося врага (сама уже не делится)
    HealthBar healthBar;

    Transform player;
    float age;
    float phase;
    float shootTimer;
    float driftX;
    Vector3 moveDir = Vector3.down;

    void OnEnable()  { Active.Add(this); }
    void OnDisable() { Active.Remove(this); }

    void Awake()
    {
        // Значения по умолчанию, если Setup() не вызывали
        health = baseHealth;
        startHealth = health;
        speed = baseSpeed;
        currentReward = reward;
        baseScale = transform.localScale;
        phase = Random.value * Mathf.PI * 2f;
    }

    void Start()
    {
        Camera cam = Camera.main;
        Vector3 bottomLeft = cam.ViewportToWorldPoint(new Vector3(0, 0, 0));
        Vector3 topRight = cam.ViewportToWorldPoint(new Vector3(1, 1, 0));
        bottomY = bottomLeft.y - 1f;
        screenTop = topRight.y;
        minX = bottomLeft.x + 0.5f;
        maxX = topRight.x - 0.5f;

        PlayerController pc = Object.FindFirstObjectByType<PlayerController>();
        if (pc != null) player = pc.transform;

        shootTimer = Random.Range(0f, shootInterval);

        // Полоска здоровья над врагом (создаётся кодом)
        float labelGap = hpTextGap;
        if (useHealthBar)
        {
            float barWidth = Mathf.Clamp(spriteRenderer.bounds.size.x * 0.8f, 0.5f, 3f);
            healthBar = HealthBar.Create(spriteRenderer, barWidth, healthBarHeight, hpTextGap, hpTextBelow);
            labelGap += healthBarHeight + 0.05f;    // цифра стоит дальше полоски
        }

        // Цифра HP меньше и не закрывает спрайт: стоит над (или под) врагом
        if (hpText != null) hpText.fontSize = hpTextSize;
        Fx.PlaceLabel(hpText, spriteRenderer, hpTextBelow, labelGap);
        UpdateHpText();

        // Появление: враг быстро вырастает из точки
        if (popIn)
        {
            Vector3 target = transform.localScale;
            transform.localScale = Vector3.zero;
            transform.DOScale(target, 0.3f).SetEase(Ease.OutBack).SetLink(gameObject);
        }
    }

    // Вызывается из GameManager сразу после создания врага.
    // Умножает базовые параметры на коэффициенты волны и размера (tier: 0, 1 или 2).
    public void Setup(float healthMultiplier, float speedMultiplier, int tier = 1)
    {
        this.tier = Mathf.Clamp(tier, 0, 2);

        health = Mathf.Max(1, Mathf.RoundToInt(baseHealth * healthMultiplier * TierHealth[this.tier]));
        speed = baseSpeed * speedMultiplier * TierSpeed[this.tier];
        currentReward = Mathf.Max(1, Mathf.RoundToInt(reward * TierReward[this.tier]));
        transform.localScale = baseScale * TierScale[this.tier];
        startHealth = health;

        UpdateHpText();
    }

    // Превращает врага в маленькую часть делящегося (вызывается сразу после создания)
    public void MakeMini(int hp, float parentSpeed, int rewardValue, float sideDrift)
    {
        isMini = true;
        behavior = EnemyBehavior.Straight;
        health = Mathf.Max(1, hp);
        startHealth = health;
        speed = parentSpeed * 1.1f;
        currentReward = Mathf.Max(1, rewardValue);
        driftX = sideDrift;
        transform.localScale = baseScale * 0.6f;
    }

    void Update()
    {
        age += Time.deltaTime;

        Vector3 move = Vector3.down * speed;

        switch (behavior)
        {
            case EnemyBehavior.Zigzag:
                move.x = Mathf.Cos(age * zigzagFrequency + phase) * zigzagAmplitude;
                break;

            case EnemyBehavior.Kamikaze:
                move = KamikazeMove();
                break;

            case EnemyBehavior.Shooter:
                ShooterTick();
                break;
        }

        move.x += driftX;

        // Space.World - по миру, даже если враг повёрнут
        transform.Translate(move * Time.deltaTime, Space.World);

        // Враг не уходит за боковые края экрана
        Vector3 position = transform.position;
        position.x = Mathf.Clamp(position.x, minX, maxX);
        transform.position = position;

        // Улетел за нижний край экрана - просто удаляем (без награды)
        if (transform.position.y < bottomY)
        {
            Destroy(gameObject);
        }
    }

    // Камикадзе: падает вниз, а оказавшись на экране, плавно разворачивается к кораблю и ускоряется
    Vector3 KamikazeMove()
    {
        if (player == null || !player.gameObject.activeInHierarchy || transform.position.y > screenTop - 0.5f)
        {
            return Vector3.down * speed;
        }

        Vector3 desired = (player.position - transform.position).normalized;
        moveDir = Vector3.RotateTowards(moveDir, desired, kamikazeTurnRate * Mathf.Deg2Rad * Time.deltaTime, 0f);
        return moveDir * speed * 1.8f;
    }

    // Стрелок: раз в несколько секунд стреляет по кораблю, пока находится на экране
    void ShooterTick()
    {
        if (player == null || !player.gameObject.activeInHierarchy) return;
        if (transform.position.y > screenTop - 0.3f) return;

        shootTimer += Time.deltaTime;
        if (shootTimer >= shootInterval)
        {
            shootTimer = 0f;
            Vector3 direction = player.position - transform.position;
            EnemyBullet.Spawn(transform.position, direction, bulletSpeed, new Color(1f, 0.4f, 0.3f));
        }
    }

    // Получить урон (вызывается из Laser.cs и Drone.cs)
    public void TakeDamage(int damage)
    {
        if (isDead) return;

        health -= damage;
        UpdateHpText();
        if (healthBar != null) healthBar.SetValue((float)health / Mathf.Max(1, startHealth));

        // --- Эффекты DOTween ---
        // Подёргивание масштабом. DOShakePosition здесь не подходит:
        // враг двигается через Translate, и тряска позиции конфликтовала бы с движением.
        transform.DOKill(true);   // завершаем прошлое подёргивание, чтобы масштаб не "уплывал"
        transform.DOShakeScale(0.15f, 0.2f, 20).SetLink(gameObject);

        // Красная вспышка: белый -> красный -> обратно
        spriteRenderer.DOKill(true);
        spriteRenderer.DOColor(Color.red, 0.07f).SetLoops(2, LoopType.Yoyo).SetLink(gameObject);

        if (health <= 0)
        {
            Die(true);
        }
        else
        {
            AudioManager.Hit();
        }
    }

    // giveReward = true: игрок получает кредиты. false: враг врезался в корабль.
    public void Die(bool giveReward)
    {
        if (isDead) return;
        isDead = true;
        AudioManager.Explosion();

        // Частицы: чем больше враг, тем их больше
        Fx.Burst(transform.position, deathColor, 10 + tier * 8, 4f, 0.15f * TierScale[tier], 0.6f);
        Fx.Burst(transform.position, Color.white, 6, 2f, 0.25f * TierScale[tier], 0.18f);    // белая вспышка

        // Большой враг взрывается с лёгкой тряской камеры
        if (tier == 2)
        {
            Fx.Shake(0.15f, 0.2f);
        }

        if (explosionPrefab != null)
        {
            Instantiate(explosionPrefab, transform.position, Quaternion.identity);
        }

        if (giveReward)
        {
            // Менеджер считает комбо и возвращает итоговую награду
            int gained = GameManager.Instance.OnAsteroidKilled(currentReward);
            bool bonus = GameManager.Instance.ComboMultiplier > 1.01f;
            Fx.FloatingText(transform.position, "+" + gained, bonus ? new Color(1f, 0.6f, 0.2f) : new Color(1f, 0.85f, 0.3f));

            // Делящийся враг рассыпается на маленькие части
            if (behavior == EnemyBehavior.Splitter && !isMini && sourcePrefab != null)
            {
                SpawnSplits();
            }
        }

        Destroy(gameObject);
    }

    void SpawnSplits()
    {
        for (int i = 0; i < splitCount; i++)
        {
            float side = (i % 2 == 0) ? -1f : 1f;
            Vector3 offset = new Vector3(side * 0.4f, 0f, 0f);

            GameObject piece = Instantiate(sourcePrefab, transform.position + offset, Quaternion.identity);
            Asteroid mini = piece.GetComponent<Asteroid>();
            if (mini != null)
            {
                mini.MakeMini(startHealth / 2, speed, currentReward / 2, side * 1.2f);
            }
        }
    }

    // Столкновение с кораблём игрока
    void OnTriggerEnter2D(Collider2D other)
    {
        if (isDead) return;

        if (other.CompareTag("Player"))
        {
            PlayerController playerController = other.GetComponentInParent<PlayerController>();
            if (playerController != null)
            {
                playerController.TakeHit();
            }
            Die(false);
        }
    }

    void UpdateHpText()
    {
        if (hpText != null)
        {
            hpText.text = Mathf.Max(0, health).ToString();
        }
    }
}
