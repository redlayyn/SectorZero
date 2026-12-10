using UnityEngine;
using TMPro;
using DG.Tweening;

// Общие визуальные эффекты. Класс статический: вызывается откуда угодно, вешать никуда не нужно.
//   Fx.Shake()  - тряска камеры
//   Fx.Burst()  - всплеск частиц (искры, взрыв), создаётся прямо из кода
public static class Fx
{
    static Material particleMaterial;

    // Тряска камеры: duration - сколько секунд, strength - насколько сильно
    public static void Shake(float duration = 0.2f, float strength = 0.3f)
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        // Завершаем прошлую тряску, чтобы камера вернулась на место и не "уплывала"
        cam.transform.DOKill(true);
        cam.transform.DOShakePosition(duration, strength, 20);
    }

    // Всплеск частиц в точке position
    public static void Burst(Vector3 position, Color color, int count = 20,
                             float speed = 4f, float size = 0.15f, float lifetime = 0.6f)
    {
        Material material = GetMaterial();
        if (material == null) return;   // шейдер не найден: просто пропускаем эффект

        GameObject go = new GameObject("BurstFx");
        go.transform.position = position;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);     // настраивать можно только остановленную систему

        ParticleSystem.MainModule main = ps.main;
        main.duration = 1f;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = lifetime;
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
        main.startColor = color;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        // Один резкий выброс всех частиц сразу
        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, (short)count) });

        // Разлёт во все стороны по кругу
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.1f;

        // К концу жизни частицы гаснут и уменьшаются
        ParticleSystem.ColorOverLifetimeModule colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        colorOverLifetime.color = gradient;

        ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        ParticleSystemRenderer particleRenderer = go.GetComponent<ParticleSystemRenderer>();
        particleRenderer.sharedMaterial = material;
        particleRenderer.sortingOrder = 50;     // рисуем поверх спрайтов

        ps.Play();
        Object.Destroy(go, lifetime + 1f);      // убираем объект, когда частицы закончились
    }

    // Ставит цифру HP над (или под) спрайтом, чтобы она не закрывала картинку врага
    public static void PlaceLabel(TMP_Text label, SpriteRenderer sprite, bool below, float gap)
    {
        if (label == null || sprite == null) return;

        Bounds bounds = sprite.bounds;

        // Над спрайтом текст растёт вверх от точки, под спрайтом растёт вниз
        label.rectTransform.pivot = new Vector2(0.5f, below ? 1f : 0f);
        label.alignment = below ? TextAlignmentOptions.Top : TextAlignmentOptions.Bottom;

        float y = below ? bounds.min.y - gap : bounds.max.y + gap;
        label.transform.position = new Vector3(bounds.center.x, y, label.transform.position.z);
    }

    // ---------- Звёздный параллакс: три слоя падающих звёзд ----------
    public static void CreateStarLayers()
    {
        Material material = GetMaterial();
        Camera cam = Camera.main;
        if (material == null || cam == null) return;

        float height = cam.orthographicSize * 2f;
        float width = height * cam.aspect;

        // скорость, размер, частота, яркость, растягивать ли в полоску
        CreateStarLayer(cam, material, width, height, 0.5f, 0.035f, 16f, 0.35f, false);
        CreateStarLayer(cam, material, width, height, 1.4f, 0.055f, 8f, 0.6f, true);
        CreateStarLayer(cam, material, width, height, 3.0f, 0.08f, 3.5f, 0.85f, true);
    }

    static void CreateStarLayer(Camera cam, Material material, float width, float height,
                                float speed, float size, float rate, float alpha, bool stretch)
    {
        GameObject go = new GameObject("StarLayer");
        go.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y + height / 2f + 0.6f, 0f);

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.duration = 5f;
        main.loop = true;
        main.prewarm = true;                    // экран сразу заполнен звёздами
        main.startLifetime = (height + 1.5f) / speed;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, alpha * 0.4f), new Color(0.8f, 0.9f, 1f, alpha));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 600;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = rate;

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(width, 0.1f, 0.1f);

        ParticleSystem.VelocityOverLifetimeModule velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = 0f;
        velocity.y = -speed;
        velocity.z = 0f;

        ParticleSystemRenderer particleRenderer = go.GetComponent<ParticleSystemRenderer>();
        particleRenderer.sharedMaterial = material;
        particleRenderer.sortingOrder = -9;     // над фоном, под всеми остальными
        if (stretch)
        {
            particleRenderer.renderMode = ParticleSystemRenderMode.Stretch;
            particleRenderer.velocityScale = 0.06f;
            particleRenderer.lengthScale = 1f;
        }

        ps.Play();
    }

    // ---------- Огонь из двигателя корабля ----------
    public static void CreateEngineFlame(SpriteRenderer ship)
    {
        Material material = GetMaterial();
        if (material == null || ship == null) return;

        Bounds bounds = ship.bounds;

        GameObject go = new GameObject("EngineFlame");
        go.transform.SetParent(ship.transform, true);
        go.transform.position = new Vector3(bounds.center.x, bounds.min.y + bounds.size.y * 0.12f, ship.transform.position.z);

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.duration = 1f;
        main.loop = true;
        main.startLifetime = 0.4f;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(bounds.size.x * 0.14f, bounds.size.x * 0.26f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 120;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 70f;

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = bounds.size.x * 0.06f;

        ParticleSystem.VelocityOverLifetimeModule velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = 0f;
        velocity.y = -2.8f;
        velocity.z = 0f;

        // Цвет: бело-жёлтый -> оранжевый -> красный, к концу прозрачный
        ParticleSystem.ColorOverLifetimeModule colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(new Color(1f, 0.95f, 0.6f), 0f),
                new GradientColorKey(new Color(1f, 0.5f, 0.1f), 0.5f),
                new GradientColorKey(new Color(1f, 0.15f, 0.05f), 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0.95f, 0f),
                new GradientAlphaKey(0.6f, 0.5f),
                new GradientAlphaKey(0f, 1f)
            });
        colorOverLifetime.color = gradient;

        ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        ParticleSystemRenderer particleRenderer = go.GetComponent<ParticleSystemRenderer>();
        particleRenderer.sharedMaterial = material;
        particleRenderer.sortingOrder = ship.sortingOrder - 1;      // позади корабля

        ps.Play();
    }

    // ---------- Светящийся след за снарядом ----------
    public static void AddTrail(GameObject go, Color color, float width, float time)
    {
        Material material = GetMaterial();
        if (material == null || go.GetComponent<TrailRenderer>() != null) return;

        TrailRenderer trail = go.AddComponent<TrailRenderer>();
        trail.sharedMaterial = material;
        trail.time = time;
        trail.startWidth = width;
        trail.endWidth = 0f;
        trail.minVertexDistance = 0.05f;
        trail.sortingOrder = 4;

        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
        trail.colorGradient = gradient;
    }

    // ---------- Всплывающая надпись ("+5"): вылетает, поднимается и гаснет ----------
    public static void FloatingText(Vector3 position, string text, Color color)
    {
        GameObject go = new GameObject("FloatingText");
        go.transform.position = position;

        TextMeshPro label = go.AddComponent<TextMeshPro>();
        label.text = text;
        label.fontSize = 4f;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.color = color;
        label.sortingOrder = 40;
        label.rectTransform.sizeDelta = new Vector2(4f, 1f);

        go.transform.localScale = Vector3.zero;
        go.transform.DOScale(1f, 0.2f).SetEase(Ease.OutBack).SetLink(go);
        go.transform.DOMoveY(position.y + 1.1f, 0.9f).SetEase(Ease.OutCubic).SetLink(go);
        DOTween.To(() => label.alpha, a => label.alpha = a, 0f, 0.45f).SetDelay(0.45f).SetLink(go);

        Object.Destroy(go, 1.0f);
    }

    // Простой материал для частиц (создаётся один раз)
    static Material GetMaterial()
    {
        if (particleMaterial == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) return null;

            particleMaterial = new Material(shader);
            particleMaterial.hideFlags = HideFlags.HideAndDontSave;
        }
        return particleMaterial;
    }
}
