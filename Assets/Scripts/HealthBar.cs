using UnityEngine;

// Полоска здоровья над врагом или боссом.
// Создаётся кодом: ни спрайтов, ни префабов для неё не нужно. Её создают скрипты Asteroid и Boss.
public class HealthBar : MonoBehaviour
{
    static Sprite backSprite;   // квадрат 1x1, точка привязки по центру
    static Sprite fillSprite;   // квадрат 1x1, точка привязки слева (чтобы полоска убывала справа налево)

    SpriteRenderer fillRenderer;
    Transform fillTransform;
    float width;
    float height;

    // target - спрайт врага, над (или под) которым ставится полоска
    public static HealthBar Create(SpriteRenderer target, float worldWidth, float worldHeight, float gap, bool below)
    {
        EnsureSprites();

        Bounds bounds = target.bounds;
        float y = below ? bounds.min.y - gap - worldHeight / 2f
                        : bounds.max.y + gap + worldHeight / 2f;

        GameObject root = new GameObject("HealthBar");
        root.transform.SetParent(target.transform, false);
        root.transform.position = new Vector3(bounds.center.x, y, target.transform.position.z);

        // Масштаб врага не должен менять размер полоски, поэтому гасим его обратным масштабом
        Vector3 s = target.transform.lossyScale;
        root.transform.localScale = new Vector3(
            1f / Mathf.Max(0.0001f, Mathf.Abs(s.x)),
            1f / Mathf.Max(0.0001f, Mathf.Abs(s.y)),
            1f);

        // Тёмная подложка
        GameObject back = new GameObject("Back");
        back.transform.SetParent(root.transform, false);
        back.transform.localScale = new Vector3(worldWidth + 0.06f, worldHeight + 0.06f, 1f);
        SpriteRenderer backRenderer = back.AddComponent<SpriteRenderer>();
        backRenderer.sprite = backSprite;
        backRenderer.color = new Color(0f, 0f, 0f, 0.65f);
        backRenderer.sortingOrder = 20;

        // Цветная заливка (зелёная, к концу красная)
        GameObject fill = new GameObject("Fill");
        fill.transform.SetParent(root.transform, false);
        fill.transform.localPosition = new Vector3(-worldWidth / 2f, 0f, 0f);
        SpriteRenderer fillRenderer = fill.AddComponent<SpriteRenderer>();
        fillRenderer.sprite = fillSprite;
        fillRenderer.sortingOrder = 21;

        HealthBar bar = root.AddComponent<HealthBar>();
        bar.fillRenderer = fillRenderer;
        bar.fillTransform = fill.transform;
        bar.width = worldWidth;
        bar.height = worldHeight;
        bar.SetValue(1f);
        return bar;
    }

    // fraction: 1 = здоровье полное, 0 = пусто
    public void SetValue(float fraction)
    {
        fraction = Mathf.Clamp01(fraction);
        fillTransform.localScale = new Vector3(Mathf.Max(0.0001f, width * fraction), height, 1f);
        fillRenderer.color = Color.Lerp(new Color(0.95f, 0.25f, 0.25f), new Color(0.35f, 0.9f, 0.45f), fraction);
    }

    static void EnsureSprites()
    {
        if (backSprite != null && fillSprite != null) return;

        Texture2D tex = Texture2D.whiteTexture;
        Rect rect = new Rect(0, 0, tex.width, tex.height);
        backSprite = Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), tex.width);
        fillSprite = Sprite.Create(tex, rect, new Vector2(0f, 0.5f), tex.width);
    }
}
