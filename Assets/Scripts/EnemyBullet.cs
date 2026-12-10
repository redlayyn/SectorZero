using UnityEngine;

// Снаряд врага-стрелка или босса. Создаётся кодом: ни префаба, ни спрайта не нужно.
// Летит по прямой, при попадании в корабль отнимает жизнь.
public class EnemyBullet : MonoBehaviour
{
    static Sprite circleSprite;     // мягкий круг 1x1, общий для всех снарядов

    Vector3 velocity;
    float lifetime = 8f;
    SpriteRenderer spriteRenderer;

    // direction: куда лететь (длина не важна), speed: скорость, size: диаметр круга
    public static void Spawn(Vector3 position, Vector3 direction, float speed, Color color, float size = 0.3f)
    {
        EnsureSprite();

        GameObject go = new GameObject("EnemyBullet");
        go.transform.position = position;
        go.transform.localScale = Vector3.one * size;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = circleSprite;
        sr.color = color;
        sr.sortingOrder = 6;

        Rigidbody2D body = go.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.5f;      // спрайт 1x1, поэтому радиус в локальных единицах 0.5

        EnemyBullet bullet = go.AddComponent<EnemyBullet>();
        bullet.velocity = direction.normalized * speed;
        bullet.spriteRenderer = sr;

        Fx.AddTrail(go, color, size * 0.8f, 0.25f);
    }

    void Update()
    {
        transform.Translate(velocity * Time.deltaTime, Space.World);

        lifetime -= Time.deltaTime;
        if (lifetime <= 0f)
        {
            Destroy(gameObject);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player != null)
        {
            player.TakeHit();
        }

        Fx.Burst(transform.position, spriteRenderer.color, 8, 3f, 0.12f, 0.25f);
        Destroy(gameObject);
    }

    static void EnsureSprite()
    {
        if (circleSprite != null) return;

        int size = 32;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;

        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - size / 2f) / (size / 2f);
                float dy = (y + 0.5f - size / 2f) / (size / 2f);
                float distance = Mathf.Sqrt(dx * dx + dy * dy);

                // Яркая середина и мягкий край
                float alpha = Mathf.Clamp01((1f - distance) * 3f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();
        circleSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }
}
