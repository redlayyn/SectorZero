using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using SectorZero.Patterns;

namespace SectorZero.EditorTools
{
    public static class PatternsSceneBuilder
    {
        private const string AnimFolder = "Assets/Animations/Patterns";
        private const string PrefabFolder = "Assets/Prefabs/Patterns";
        private const string ScenePath = "Assets/Scenes/PatternsPractice.unity";

        [MenuItem("Sector Zero/Build Patterns Scene")]
        public static void BuildPatternsScene()
        {
            EnsureFolders();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.orthographic = true;
                cam.orthographicSize = 5f;
                cam.backgroundColor = new Color(0.08f, 0.09f, 0.14f, 1f);
            }

            Sprite shipSprite = FindAnySprite("Ship", "Player", "player");
            Sprite enemySprite = FindAnySprite("Asteroid", "Boss", "Enemy", "enemy");
            Sprite laserSprite = FindAnySprite("Laser", "laser", "Bullet");
            Sprite btnSprite = FindAnySprite("button_200", "Button", "button");

            if (shipSprite == null) shipSprite = CreateFallbackSprite("PlayerFallback", new Color(0.2f, 0.7f, 1f));
            if (enemySprite == null) enemySprite = CreateFallbackSprite("EnemyFallback", new Color(0.95f, 0.3f, 0.3f));
            if (laserSprite == null) laserSprite = CreateFallbackSprite("LaserFallback", Color.white);

            GameObject projPrefab = CreateProjectilePrefab(laserSprite);

            AnimatorController playerAnimCtrl = CreatePlayerAnimatorController();

            GameObject playerObj = new GameObject("PlayerCharacter");
            playerObj.transform.position = new Vector3(-5.2f, 0f, 0f);
            playerObj.transform.localScale = new Vector3(1.2f, 1.2f, 1f);
            SpriteRenderer playerSr = playerObj.AddComponent<SpriteRenderer>();
            playerSr.sprite = shipSprite;
            playerObj.transform.rotation = Quaternion.Euler(0f, 0f, -90f);

            Animator playerAnim = playerObj.AddComponent<Animator>();
            playerAnim.runtimeAnimatorController = playerAnimCtrl;

            GameObject playerFirePoint = new GameObject("FirePoint");
            playerFirePoint.transform.SetParent(playerObj.transform);
            playerFirePoint.transform.localPosition = new Vector3(0f, 0.8f, 0f);

            PlayerCombatContext playerContext = playerObj.AddComponent<PlayerCombatContext>();
            playerContext.Init(playerAnim, playerFirePoint.transform, projPrefab);

            AnimatorController enemyAnimCtrl = CreateEnemyAnimatorController();

            EnemyBehaviorBase[] enemies = new EnemyBehaviorBase[3];
            enemies[0] = CreateEnemyObject<EnemyOneShot>("Enemy_1_OneShot", new Vector3(4.8f, 0f, 0f), enemySprite, new Color(0.4f, 1f, 0.5f), enemyAnimCtrl, projPrefab);
            enemies[1] = CreateEnemyObject<EnemySpammer>("Enemy_2_Spammer", new Vector3(4.8f, 0f, 0f), enemySprite, new Color(1f, 0.35f, 0.35f), enemyAnimCtrl, projPrefab);
            enemies[2] = CreateEnemyObject<EnemySynced>("Enemy_3_Synced", new Vector3(4.8f, 0f, 0f), enemySprite, new Color(0.8f, 0.4f, 1f), enemyAnimCtrl, projPrefab);

            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            GameObject canvasObj = new GameObject("Canvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            canvasObj.AddComponent<GraphicRaycaster>();

            CreateUIText(canvasObj.transform, "HintText", "Кнопки 1-3: смена стратегии атаки и врага | Клавиша Q: атака", new Vector2(0, 460), new Vector2(1200, 60), 28);

            string[] labels = { "1. Одиночный выстрел", "2. Веерный залп", "3. Мощный импульс" };
            Button[] buttons = new Button[3];
            float[] xPositions = { -380f, 0f, 380f };

            for (int i = 0; i < 3; i++)
            {
                buttons[i] = CreateUIButton(canvasObj.transform, $"StrategyBtn_{i + 1}", labels[i], new Vector2(xPositions[i], -420f), new Vector2(330f, 80f), btnSprite);
            }

            GameObject managersObj = new GameObject("PatternsManagers");
            AttackPerformer performer = managersObj.AddComponent<AttackPerformer>();
            EnemySwitcher switcher = managersObj.AddComponent<EnemySwitcher>();
            PatternsBootstrapper bootstrapper = managersObj.AddComponent<PatternsBootstrapper>();

            SerializedObject soBoot = new SerializedObject(bootstrapper);
            soBoot.FindProperty("playerContext").objectReferenceValue = playerContext;
            soBoot.FindProperty("attackPerformer").objectReferenceValue = performer;
            soBoot.FindProperty("enemySwitcher").objectReferenceValue = switcher;

            SerializedProperty btnsProp = soBoot.FindProperty("strategyButtons");
            btnsProp.arraySize = 3;
            for (int i = 0; i < 3; i++)
                btnsProp.GetArrayElementAtIndex(i).objectReferenceValue = buttons[i];

            SerializedProperty enemiesProp = soBoot.FindProperty("enemies");
            enemiesProp.arraySize = 3;
            for (int i = 0; i < 3; i++)
                enemiesProp.GetArrayElementAtIndex(i).objectReferenceValue = enemies[i];

            soBoot.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog("Готово", "Сцена PatternsPractice успешно собрана! Нажми Play и проверь кнопки и клавишу Q.", "OK");
        }

        private static void EnsureFolders()
        {
            CreateFolderRecursive(AnimFolder);
            CreateFolderRecursive(PrefabFolder);
            CreateFolderRecursive("Assets/Scenes");
        }

        private static void CreateFolderRecursive(string path)
        {
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }

        private static Sprite FindAnySprite(params string[] keywords)
        {
            string[] guids = AssetDatabase.FindAssets("t:Sprite");
            foreach (string key in keywords)
            {
                foreach (string guid in guids)
                {
                    string p = AssetDatabase.GUIDToAssetPath(guid);
                    if (p.Contains("Fallback")) continue;
                    string fileName = Path.GetFileNameWithoutExtension(p);
                    if (fileName.IndexOf(key, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return AssetDatabase.LoadAssetAtPath<Sprite>(p);
                    }
                }
            }
            return null;
        }

        private static Sprite CreateFallbackSprite(string name, Color color)
        {
            string path = $"{PrefabFolder}/{name}.png";
            Texture2D tex = new Texture2D(64, 64);
            Color[] pixels = new Color[64 * 64];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(path);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static GameObject CreateProjectilePrefab(Sprite sprite)
        {
            string prefabPath = $"{PrefabFolder}/PatternProjectile.prefab";
            GameObject temp = new GameObject("PatternProjectile");
            SpriteRenderer sr = temp.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            temp.transform.localScale = new Vector3(0.4f, 0.4f, 1f);
            temp.AddComponent<PatternProjectile>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, prefabPath);
            Object.DestroyImmediate(temp);
            return prefab;
        }

        private static T CreateEnemyObject<T>(string objName, Vector3 pos, Sprite sprite, Color tint, AnimatorController ctrl, GameObject projPrefab) where T : EnemyBehaviorBase
        {
            GameObject obj = new GameObject(objName);
            obj.transform.position = pos;
            obj.transform.localScale = new Vector3(1.3f, 1.3f, 1f);

            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = tint;

            Animator anim = obj.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;

            GameObject fp = new GameObject("FirePoint");
            fp.transform.SetParent(obj.transform);
            fp.transform.localPosition = new Vector3(-0.9f, 0f, 0f);

            T comp = obj.AddComponent<T>();
            comp.Init(anim, fp.transform, projPrefab);
            return comp;
        }

        private static AnimatorController CreatePlayerAnimatorController()
        {
            string ctrlPath = $"{AnimFolder}/PlayerPatternsCtrl.controller";
            if (File.Exists(ctrlPath)) AssetDatabase.DeleteAsset(ctrlPath);

            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("Attack1", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Attack2", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Attack3", AnimatorControllerParameterType.Trigger);

            AnimationClip idleClip = CreateScaleClip($"{AnimFolder}/Player_Idle.anim", 1.2f, 1.25f, 0.8f, true);
            AnimationClip atk1Clip = CreateScaleClip($"{AnimFolder}/Player_Attack1.anim", 1.2f, 1.55f, 0.25f, false);
            AnimationClip atk2Clip = CreateScaleClip($"{AnimFolder}/Player_Attack2.anim", 1.2f, 1.75f, 0.35f, false);
            AnimationClip atk3Clip = CreateScaleClip($"{AnimFolder}/Player_Attack3.anim", 1.2f, 2.0f, 0.45f, false);

            var root = ctrl.layers[0].stateMachine;
            var idleState = root.AddState("Idle");
            idleState.motion = idleClip;
            root.defaultState = idleState;

            AddTriggerState(root, idleState, "Attack1", atk1Clip);
            AddTriggerState(root, idleState, "Attack2", atk2Clip);
            AddTriggerState(root, idleState, "Attack3", atk3Clip);

            return ctrl;
        }

        private static AnimatorController CreateEnemyAnimatorController()
        {
            string ctrlPath = $"{AnimFolder}/EnemyPatternsCtrl.controller";
            if (File.Exists(ctrlPath)) AssetDatabase.DeleteAsset(ctrlPath);

            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);

            AnimationClip idleClip = CreateScaleClip($"{AnimFolder}/Enemy_Idle.anim", 1.3f, 1.36f, 0.9f, true);
            AnimationClip atkClip = CreateScaleClip($"{AnimFolder}/Enemy_Attack.anim", 1.3f, 1.8f, 0.35f, false);

            var root = ctrl.layers[0].stateMachine;
            var idleState = root.AddState("Idle");
            idleState.motion = idleClip;
            root.defaultState = idleState;

            AddTriggerState(root, idleState, "Attack", atkClip);

            return ctrl;
        }

        private static void AddTriggerState(AnimatorStateMachine root, AnimatorState idleState, string triggerName, AnimationClip clip)
        {
            var state = root.AddState(triggerName);
            state.motion = clip;

            var toAtk = idleState.AddTransition(state);
            toAtk.AddCondition(AnimatorConditionMode.If, 0, triggerName);
            toAtk.hasExitTime = false;
            toAtk.duration = 0.05f;

            var backToIdle = state.AddTransition(idleState);
            backToIdle.hasExitTime = true;
            backToIdle.exitTime = 0.9f;
            backToIdle.duration = 0.05f;
        }

        private static AnimationClip CreateScaleClip(string path, float baseScale, float peakScale, float duration, bool loop)
        {
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);

            AnimationClip clip = new AnimationClip();
            AnimationCurve curveX = new AnimationCurve(
                new Keyframe(0f, baseScale),
                new Keyframe(duration * 0.5f, peakScale),
                new Keyframe(duration, baseScale)
            );
            AnimationCurve curveY = new AnimationCurve(
                new Keyframe(0f, baseScale),
                new Keyframe(duration * 0.5f, peakScale),
                new Keyframe(duration, baseScale)
            );
            AnimationCurve curveZ = new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(duration, 1f)
            );

            clip.SetCurve("", typeof(Transform), "localScale.x", curveX);
            clip.SetCurve("", typeof(Transform), "localScale.y", curveY);
            clip.SetCurve("", typeof(Transform), "localScale.z", curveZ);

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        private static Button CreateUIButton(Transform parent, string name, string label, Vector2 anchoredPos, Vector2 size, Sprite sprite)
        {
            GameObject btnObj = new GameObject(name);
            btnObj.transform.SetParent(parent, false);

            RectTransform rt = btnObj.AddComponent<RectTransform>();
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image img = btnObj.AddComponent<Image>();
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
            }

            Button btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = img;

            GameObject txtObj = new GameObject("Text");
            txtObj.transform.SetParent(btnObj.transform, false);
            RectTransform txtRt = txtObj.AddComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = Vector2.zero;
            txtRt.offsetMax = Vector2.zero;

            Text txt = txtObj.AddComponent<Text>();
            txt.text = label;
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = 24;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = Color.white;

            return btn;
        }

        private static void CreateUIText(Transform parent, string name, string content, Vector2 anchoredPos, Vector2 size, int fontSize)
        {
            GameObject txtObj = new GameObject(name);
            txtObj.transform.SetParent(parent, false);

            RectTransform rt = txtObj.AddComponent<RectTransform>();
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Text txt = txtObj.AddComponent<Text>();
            txt.text = content;
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = fontSize;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = Color.white;
        }
    }
}
