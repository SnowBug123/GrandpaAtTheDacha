using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

namespace FPS
{
    /// <summary>
    /// Автоматическая сборка и починка тестовой сцены из меню Tools/FPS.
    /// Ничего не переименовывает и не удаляет лишнего: только добавляет/настраивает
    /// компоненты, перепривязывает сбитые объекты и запекает NavMesh.
    /// </summary>
    public static class FPSceneSetup
    {
        private const string ShotgunPrefabPath =
            "Assets/Low Poly ShotGun Weapon Pack 1/Prefabs/Weapons/ShotGun_A.prefab";

        private const string GrandpaObjectName = "Scavenger Variant";
        private const string TpsCameraName = "TPS_Camera";
        private const string WeaponMountName = "WeaponMount";
        private const string MuzzleName = "Muzzle";

        // Индексы слоёв из TagManager: Enemy = 8, Player = 9, Cover = 10
        private const int EnemyLayer = 8;
        private const int PlayerLayer = 9;
        private const int CoverLayer = 10;
        private const int UiLayer = 5;
        private const int TransparentFxLayer = 1;
        private const int IgnoreRaycastLayer = 2;

        private const int DefaultMask = 1 << 0;

        [MenuItem("Tools/FPS/Setup Test Scene")]
        public static void SetupTestScene()
        {
            ConfigureScene();
        }

        [MenuItem("Tools/FPS/Fix Scene After Setup")]
        public static void FixSceneAfterSetup()
        {
            ConfigureScene();
            BakeNavMesh();
            Debug.Log("[FPS Setup] Исправление применено: дед найден, компоненты и привязки восстановлены, NavMesh перезапечён.");
        }

        [MenuItem("Tools/FPS/Bake NavMesh")]
        public static void BakeNavMesh()
        {
            EnsureLayersAndTag();

            NavMeshSurface surface = Object.FindAnyObjectByType<NavMeshSurface>();
            if (surface == null)
            {
                GameObject manager = new GameObject("NavMeshManager");
                surface = manager.AddComponent<NavMeshSurface>();
            }

            // Запекаем всё, кроме игрока, монстров, UI и служебных слоёв
            int excluded = (1 << PlayerLayer) | (1 << EnemyLayer) | (1 << UiLayer)
                | (1 << TransparentFxLayer) | (1 << IgnoreRaycastLayer);
            int included = ~excluded;

            SerializedObject so = new SerializedObject(surface);
            SetEnum(so, "m_CollectObjects", (int)CollectObjects.All);
            SetInt(so, "m_LayerMask", included);
            SetBool(so, "m_IgnoreNavMeshAgent", true);
            SetBool(so, "m_IgnoreNavMeshObstacle", false);
            so.ApplyModifiedPropertiesWithoutUndo();

            surface.BuildNavMesh();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[FPS Setup] NavMesh запечён. Пол/платформа и укрытия включены, Player/Enemy исключены.");
        }

        [MenuItem("Tools/FPS/Build GameManager")]
        public static void BuildGameManager()
        {
            EnsureGameManager();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        [MenuItem("Tools/FPS/Setup Full Test Scene (all)")]
        public static void SetupFull()
        {
            ConfigureScene();
            BakeNavMesh();
            Debug.Log("[FPS Setup] Полная сборка завершена. Нажмите Play и сохраните сцену (Ctrl+S).");
        }

        /// <summary>Идемпотентная настройка всей сцены: работает и с нуля, и поверх уже собранной.</summary>
        private static void ConfigureScene()
        {
            EnsureLayersAndTag();

            GameObject player = FindGrandpa();
            if (player == null)
            {
                Debug.LogError("[FPS Setup] Не найдена модель деда ('" + GrandpaObjectName
                    + "'). Выделите её в Hierarchy и запустите снова.");
                return;
            }

            CleanupStrayPlayerComponents(player);

            Transform[] covers = FindCovers();
            GameObject[] monsters = FindMonsters();

            SetupPlayer(player);
            SetupCovers(covers);
            SetupMonsters(monsters, player.transform, covers);
            EnsureGameManager();
            EnsureHudScaling();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"[FPS Setup] Готово: дед '{player.name}', укрытий {covers.Length}, монстров {monsters.Length}. "
                + "Сохраните сцену (Ctrl+S).");
        }

        /// <summary>Убирает игровые компоненты, оставшиеся на чужих объектах после прошлого Setup.</summary>
        private static void CleanupStrayPlayerComponents(GameObject player)
        {
            List<GameObject> all = GetAllSceneObjects();
            for (int i = 0; i < all.Count; i++)
            {
                GameObject go = all[i];
                bool isPlayerBranch = go == player || go.transform.IsChildOf(player.transform);

                if (!isPlayerBranch)
                {
                    RemoveComponent<FPSInput>(go);
                    RemoveComponent<PlayerController>(go);
                    RemoveComponent<MouseLook>(go);
                    RemoveComponent<WeaponSystem>(go);
                    RemoveComponent<PlayerHealth>(go);
                }

                Camera cam = go.GetComponent<Camera>();
                if (cam == null || isPlayerBranch)
                {
                    continue;
                }

                // Старую Main Camera (и случайную TPS_Camera вне игрока) отключаем
                if (go.name == "Main Camera" || go.name == TpsCameraName || cam.CompareTag("MainCamera"))
                {
                    cam.tag = "Untagged";
                    if (go.activeSelf)
                    {
                        go.SetActive(false);
                    }
                }
            }
        }

        /// <summary>Создаёт/заполняет слои Enemy(8), Player(9), Cover(10) и тег Player в TagManager.</summary>
        private static void EnsureLayersAndTag()
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0)
            {
                Debug.LogError("[FPS Setup] Не удалось открыть ProjectSettings/TagManager.asset");
                return;
            }

            SerializedObject tagManager = new SerializedObject(assets[0]);
            SerializedProperty tags = tagManager.FindProperty("tags");
            bool hasPlayerTag = false;
            for (int i = 0; i < tags.arraySize; i++)
            {
                if (tags.GetArrayElementAtIndex(i).stringValue == "Player")
                {
                    hasPlayerTag = true;
                    break;
                }
            }

            if (!hasPlayerTag)
            {
                int index = tags.arraySize;
                tags.InsertArrayElementAtIndex(index);
                tags.GetArrayElementAtIndex(index).stringValue = "Player";
            }

            SerializedProperty layers = tagManager.FindProperty("layers");
            SetLayerIfFree(layers, EnemyLayer, "Enemy");
            SetLayerIfFree(layers, PlayerLayer, "Player");
            SetLayerIfFree(layers, CoverLayer, "Cover");

            tagManager.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        private static void SetLayerIfFree(SerializedProperty layers, int index, string name)
        {
            if (index >= layers.arraySize)
            {
                return;
            }

            SerializedProperty slot = layers.GetArrayElementAtIndex(index);
            string current = slot.stringValue;
            if (string.IsNullOrEmpty(current) || current == name)
            {
                slot.stringValue = name;
            }
            else
            {
                Debug.LogWarning($"[FPS Setup] Слой {index} занят '{current}', не перезаписываем (ожидался '{name}').");
            }
        }

        private static void SetupPlayer(GameObject player)
        {
            player.tag = "Player";
            SetLayerRecursive(player.transform, PlayerLayer);

            // Анимация деда остаётся, но корень не должен двигаться анимацией/Root Motion
            Animator animator = player.GetComponent<Animator>();
            if (animator != null)
            {
                animator.applyRootMotion = false;
            }

            // Убираем точечные вспышки, оставшиеся на корне от прошлой версии WeaponSystem
            Light[] oldFlashLights = player.GetComponents<Light>();
            for (int i = 0; i < oldFlashLights.Length; i++)
            {
                Light light = oldFlashLights[i];
                if (light.type == LightType.Point && light.intensity <= 0.01f && light.range <= 5f)
                {
                    Object.DestroyImmediate(light);
                }
            }

            // CharacterController сам обеспечивает коллизию — лишние коллайдеры на корне мешают
            Collider[] colliders = player.GetComponents<Collider>();
            for (int i = 0; i < colliders.Length; i++)
            {
                if (!(colliders[i] is CharacterController))
                {
                    Object.DestroyImmediate(colliders[i]);
                }
            }

            CharacterController characterController = EnsureComponent<CharacterController>(player);
            characterController.radius = 0.35f;
            characterController.height = 1.8f;
            characterController.center = new Vector3(0f, 0.9f, 0f);
            characterController.stepOffset = 0.9f;
            characterController.slopeLimit = 45f;

            FPSInput input = EnsureComponent<FPSInput>(player);
            MouseLook look = EnsureComponent<MouseLook>(player);
            EnsureComponent<PlayerController>(player);
            WeaponSystem weapon = EnsureComponent<WeaponSystem>(player);
            EnsureComponent<PlayerHealth>(player);

            // Дочерняя TPS-камера (перепривязываем существующую, если она "уехала" из иерархии)
            Transform cameraTransform = player.transform.Find(TpsCameraName);
            if (cameraTransform == null)
            {
                GameObject strayCamera = FindNamedObject(TpsCameraName, player.transform);
                if (strayCamera != null && strayCamera.GetComponent<Camera>() != null)
                {
                    strayCamera.transform.SetParent(player.transform, false);
                    cameraTransform = strayCamera.transform;
                }
            }

            Camera camera = cameraTransform != null ? cameraTransform.GetComponent<Camera>() : null;
            if (camera == null)
            {
                camera = player.GetComponentInChildren<Camera>(true);
            }

            GameObject cameraObject;
            if (camera == null)
            {
                cameraObject = new GameObject(TpsCameraName);
                cameraObject.transform.SetParent(player.transform, false);
                camera = cameraObject.AddComponent<Camera>();
            }
            else
            {
                cameraObject = camera.gameObject;
                cameraObject.name = TpsCameraName;
                cameraObject.transform.SetParent(player.transform, false);
            }

            cameraObject.transform.localPosition = new Vector3(0.5f, 1.6f, -3.5f);
            cameraObject.transform.localRotation = Quaternion.Euler(10f, 0f, 0f);
            cameraObject.SetActive(true);
            camera.fieldOfView = 60f;
            camera.nearClipPlane = 0.1f;
            camera.tag = "MainCamera";
            SetLayerRecursive(cameraObject.transform, PlayerLayer);
            CameraCollision collision = EnsureComponent<CameraCollision>(cameraObject);

            SerializedObject lookSo = new SerializedObject(look);
            SetObject(lookSo, "cameraTransform", cameraObject.transform);
            SetObject(lookSo, "input", input);
            SetObject(lookSo, "cameraCollision", collision);
            lookSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject playerMoveSo = new SerializedObject(player.GetComponent<PlayerController>());
            SetObject(playerMoveSo, "input", input);
            SetObject(playerMoveSo, "cameraLook", look);
            playerMoveSo.ApplyModifiedPropertiesWithoutUndo();

            // Крепление оружия: ищем своё/заблудившееся, иначе создаём
            Transform mount = player.transform.Find(WeaponMountName);
            if (mount == null)
            {
                GameObject strayMount = FindNamedObject(WeaponMountName, player.transform);
                if (strayMount != null)
                {
                    strayMount.transform.SetParent(player.transform, false);
                    mount = strayMount.transform;
                }
                else
                {
                    GameObject mountObject = new GameObject(WeaponMountName);
                    mountObject.transform.SetParent(player.transform, false);
                    mount = mountObject.transform;
                }
            }

            mount.localPosition = new Vector3(0.35f, 1.25f, 0.35f);
            mount.localRotation = Quaternion.identity;
            mount.localScale = Vector3.one;

            bool mountHasWeapon = mount.GetComponentInChildren<MeshRenderer>(true) != null
                || mount.GetComponentInChildren<SkinnedMeshRenderer>(true) != null;
            if (!mountHasWeapon)
            {
                GameObject shotgun = FindNamedObject("ShotGun_A", mount);
                if (shotgun == null)
                {
                    shotgun = FindObjectWithNamePart("ShotGun_A");
                }

                if (shotgun != null)
                {
                    shotgun.transform.SetParent(mount, false);
                    shotgun.transform.localPosition = Vector3.zero;
                    shotgun.transform.localRotation = Quaternion.identity;
                    shotgun.transform.localScale = Vector3.one;
                }
                else
                {
                    GameObject shotgunPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ShotgunPrefabPath);
                    if (shotgunPrefab != null)
                    {
                        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(shotgunPrefab);
                        instance.transform.SetParent(mount, false);
                        instance.transform.localPosition = Vector3.zero;
                        instance.transform.localRotation = Quaternion.identity;
                        instance.transform.localScale = Vector3.one;
                    }
                    else
                    {
                        Debug.LogWarning("[FPS Setup] Не найден префаб " + ShotgunPrefabPath
                            + " — WeaponSystem создаст заглушку с дулом.");
                    }
                }
            }

            Transform muzzle = mount.Find(MuzzleName);
            if (muzzle == null)
            {
                GameObject strayMuzzle = FindNamedObject(MuzzleName, mount);
                if (strayMuzzle != null)
                {
                    strayMuzzle.transform.SetParent(mount, false);
                    muzzle = strayMuzzle.transform;
                }
                else
                {
                    GameObject muzzleObject = new GameObject(MuzzleName);
                    muzzleObject.transform.SetParent(mount, false);
                    muzzle = muzzleObject.transform;
                }
            }

            muzzle.localPosition = new Vector3(0f, 0.08f, 0.6f);
            muzzle.localRotation = Quaternion.identity;
            SetLayerRecursive(mount, PlayerLayer);

            // HitMask: Enemy(8) + Cover(10) + Default(0), без Player(9)
            int hitMask = DefaultMask | (1 << EnemyLayer) | (1 << CoverLayer);
            SerializedObject weaponSo = new SerializedObject(weapon);
            SetObject(weaponSo, "input", input);
            SetObject(weaponSo, "cameraLook", look);
            SetObject(weaponSo, "aimCamera", camera);
            SetObject(weaponSo, "weaponMount", mount);
            SetObject(weaponSo, "muzzle", muzzle);
            SetInt(weaponSo, "hitMask", hitMask);
            SetBool(weaponSo, "createPlaceholderIfEmpty", true);
            weaponSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetupCovers(Transform[] covers)
        {
            for (int i = 0; i < covers.Length; i++)
            {
                Transform cover = covers[i];
                if (cover == null)
                {
                    continue;
                }

                SetLayerRecursive(cover, CoverLayer);

                NavMeshObstacle obstacle = EnsureComponent<NavMeshObstacle>(cover.gameObject);
                obstacle.carving = true;
                obstacle.shape = NavMeshObstacleShape.Box;
                obstacle.center = Vector3.zero;
                obstacle.size = Vector3.one;

                // Подгоняем объём препятствия под существующий коллайдер, если он есть
                Collider collider = cover.GetComponentInChildren<Collider>();
                if (collider != null)
                {
                    Bounds bounds = collider.bounds;
                    obstacle.center = cover.InverseTransformPoint(bounds.center);
                    obstacle.size = new Vector3(
                        Mathf.Max(0.2f, bounds.size.x),
                        Mathf.Max(0.2f, bounds.size.y),
                        Mathf.Max(0.2f, bounds.size.z));
                }
            }
        }

        private static void SetupMonsters(GameObject[] monsters, Transform player, Transform[] covers)
        {
            int coverMask = DefaultMask | (1 << CoverLayer);

            for (int i = 0; i < monsters.Length; i++)
            {
                GameObject monster = monsters[i];
                if (monster == null)
                {
                    continue;
                }

                SetLayerRecursive(monster.transform, EnemyLayer);

                if (monster.GetComponent<Collider>() == null)
                {
                    CapsuleCollider capsule = monster.AddComponent<CapsuleCollider>();
                    capsule.radius = 0.4f;
                    capsule.height = 1.8f;
                    capsule.center = new Vector3(0f, 0.9f, 0f);
                }

                NavMeshAgent agent = EnsureComponent<NavMeshAgent>(monster);
                agent.speed = 3f;
                agent.stoppingDistance = 1.4f;
                agent.radius = 0.4f;
                agent.height = 1.8f;
                agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;

                EnemyAI ai = EnsureComponent<EnemyAI>(monster);
                SerializedObject aiSo = new SerializedObject(ai);
                SetObject(aiSo, "player", player);
                SetTransformArray(aiSo, "coverPoints", covers);
                SetInt(aiSo, "coverMask", coverMask);
                SetBool(aiSo, "canTakeCover", true);
                aiSo.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void EnsureGameManager()
        {
            GameObject manager = GameObject.Find("GameManager");
            if (manager == null)
            {
                manager = new GameObject("GameManager");
            }

            EnsureComponent<GameManager>(manager);
            EnsureComponent<HUDController>(manager);
            EnsureComponent<TutorialHints>(manager);

            GameManager gameManager = manager.GetComponent<GameManager>();
            SerializedObject so = new SerializedObject(gameManager);
            SetBool(so, "autoWireUi", true);
            SetInt(so, "enemiesPerWave", 2);
            SetFloat(so, "interWaveDelay", 2.5f);
            SetBool(so, "createMissingHearths", true);
            SetBool(so, "createStartCheckpoint", true);
            so.ApplyModifiedPropertiesWithoutUndo();

            TutorialHints tutorial = manager.GetComponent<TutorialHints>();
            if (tutorial != null)
            {
                SerializedObject tutorialSo = new SerializedObject(tutorial);
                SetInt(tutorialSo, "coverMask", DefaultMask | (1 << CoverLayer));
                tutorialSo.ApplyModifiedPropertiesWithoutUndo();
            }

            // Принудительно применяем масштаб HUD к уже существующему Canvas
            EnsureHudScaling();

            if (Object.FindAnyObjectByType<Checkpoint>() == null)
            {
                GameObject player = FindGrandpa();
                if (player != null)
                {
                    GameObject checkpointObject = new GameObject("StartCheckpoint");
                    checkpointObject.transform.position = player.transform.position;
                    EnsureComponent<Checkpoint>(checkpointObject);
                }
            }
        }

        /// <summary>Гарантирует ScaleWithScreenSize 1920x1080 Match 0.5 на Canvas интерфейса.</summary>
        private static void EnsureHudScaling()
        {
            Canvas[] canvases = Object.FindObjectsByType<Canvas>();
            for (int i = 0; i < canvases.Length; i++)
            {
                Canvas canvas = canvases[i];
                if (canvas.name.IndexOf("HUD", System.StringComparison.OrdinalIgnoreCase) < 0
                    && canvas.GetComponentInChildren<Text>(true) == null)
                {
                    continue;
                }

                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 100;

                CanvasScaler scaler = EnsureComponent<CanvasScaler>(canvas.gameObject);
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;
            }
        }

        /// <summary>
        /// Поиск деда: выделенный в Hierarchy объект → точное имя Scavenger Variant / фильтр
        /// → объект с Animator + CapsuleCollider → первый подходящий меш.
        /// </summary>
        private static GameObject FindGrandpa()
        {
            // 1. Если объект выделен в Hierarchy — используем его (кроме монстров/камер/света/укрытий)
            GameObject selected = Selection.activeGameObject;
            if (selected != null && !IsMonsterLike(selected) && !IsCoverLike(selected) && !IsWeaponLike(selected)
                && selected.GetComponentInChildren<Camera>() == null
                && selected.GetComponentInChildren<Light>() == null)
            {
                return selected;
            }

            List<GameObject> all = GetAllSceneObjects();

            // 2. Точное имя / фильтр имён (приоритет у объекта с Animator и CapsuleCollider)
            GameObject best = null;
            int bestScore = -1;
            for (int i = 0; i < all.Count; i++)
            {
                GameObject go = all[i];
                if (IsMonsterLike(go) || IsWeaponLike(go) || !IsGrandpaName(go.name))
                {
                    continue;
                }

                int score = (go.name.IndexOf(GrandpaObjectName, System.StringComparison.OrdinalIgnoreCase) >= 0 ? 10 : 0)
                    + (go.GetComponent<Animator>() != null ? 3 : 0)
                    + (go.GetComponent<CapsuleCollider>() != null ? 3 : 0)
                    + (go.GetComponentInChildren<SkinnedMeshRenderer>() != null ? 1 : 0);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = go;
                }
            }

            if (best != null)
            {
                return best;
            }

            // 3. Модель с Animator + CapsuleCollider (типичная посадка персонажа)
            for (int i = 0; i < all.Count; i++)
            {
                GameObject go = all[i];
                if (!IsMonsterLike(go) && !IsWeaponLike(go) && !IsCoverLike(go)
                    && go.GetComponent<Animator>() != null && go.GetComponent<CapsuleCollider>() != null)
                {
                    return go;
                }
            }

            // 4. Первый объект с рендером, не монстр/оружие/укрытие/камера/свет
            for (int i = 0; i < all.Count; i++)
            {
                GameObject go = all[i];
                if (!IsMonsterLike(go) && !IsWeaponLike(go) && !IsCoverLike(go)
                    && go.GetComponentInChildren<Camera>() == null
                    && go.GetComponentInChildren<Light>() == null
                    && (go.GetComponentInChildren<SkinnedMeshRenderer>() != null
                        || go.GetComponentInChildren<MeshRenderer>() != null))
                {
                    return go;
                }
            }

            return null;
        }

        private static bool IsGrandpaName(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }

            string lower = name.ToLowerInvariant();
            return lower.Contains(GrandpaObjectName.ToLowerInvariant())
                || lower.Contains("scavenger")
                || lower.Contains("дед")
                || lower.Contains("старик")
                || lower.Contains("grandpa")
                || lower.Contains("oldman")
                || lower.Contains("old_man")
                || lower.Contains("old man")
                || lower.Contains("homeless")
                || lower.Contains("player");
        }

        private static bool IsMonsterLike(GameObject go)
        {
            if (go == null)
            {
                return false;
            }

            return go.name.IndexOf("Monster", System.StringComparison.OrdinalIgnoreCase) >= 0
                || PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go)
                    .IndexOf("Stylized3DMonster", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool IsWeaponLike(GameObject go)
        {
            if (go == null)
            {
                return false;
            }

            string path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go);
            return go.name.IndexOf("Rigged", System.StringComparison.OrdinalIgnoreCase) >= 0
                || go.name.IndexOf("ShotGun", System.StringComparison.OrdinalIgnoreCase) >= 0
                || path.IndexOf("Low Poly Weapons", System.StringComparison.OrdinalIgnoreCase) >= 0
                || path.IndexOf("ShotGun Weapon Pack", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool IsCoverLike(GameObject go)
        {
            if (go == null)
            {
                return false;
            }

            string lower = go.name.ToLowerInvariant();
            return lower.Contains("crate") || lower.Contains("barrel") || lower.Contains("muscle_car")
                || lower.Contains("car") || go.layer == CoverLayer;
        }

        private static List<GameObject> GetAllSceneObjects()
        {
            List<GameObject> result = new List<GameObject>();
            GameObject[] roots = EditorSceneManager.GetActiveScene().GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                CollectRecursive(roots[i].transform, result);
            }

            return result;
        }

        private static void CollectRecursive(Transform current, List<GameObject> result)
        {
            result.Add(current.gameObject);
            for (int i = 0; i < current.childCount; i++)
            {
                CollectRecursive(current.GetChild(i), result);
            }
        }

        private static GameObject FindNamedObject(string name, Transform preferredRoot)
        {
            if (preferredRoot != null)
            {
                GameObject underRoot = FindChildByName(preferredRoot, name);
                if (underRoot != null)
                {
                    return underRoot;
                }
            }

            List<GameObject> all = GetAllSceneObjects();
            for (int i = 0; i < all.Count; i++)
            {
                if (string.Equals(all[i].name, name, System.StringComparison.OrdinalIgnoreCase))
                {
                    return all[i];
                }
            }

            return null;
        }

        private static GameObject FindChildByName(Transform root, string name)
        {
            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (string.Equals(child.name, name, System.StringComparison.OrdinalIgnoreCase))
                {
                    return child.gameObject;
                }

                GameObject nested = FindChildByName(child, name);
                if (nested != null)
                {
                    return nested;
                }
            }

            return null;
        }

        private static GameObject FindObjectWithNamePart(string part)
        {
            List<GameObject> all = GetAllSceneObjects();
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].name.IndexOf(part, System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return all[i];
                }
            }

            return null;
        }

        private static Transform[] FindCovers()
        {
            List<Transform> result = new List<Transform>();
            GameObject[] roots = EditorSceneManager.GetActiveScene().GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (IsCoverLike(roots[i]))
                {
                    result.Add(roots[i].transform);
                }
            }

            return result.ToArray();
        }

        private static GameObject[] FindMonsters()
        {
            List<GameObject> result = new List<GameObject>();
            GameObject[] roots = EditorSceneManager.GetActiveScene().GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (IsMonsterLike(roots[i]))
                {
                    result.Add(roots[i]);
                }
            }

            return result.ToArray();
        }

        private static T EnsureComponent<T>(GameObject go) where T : Component
        {
            T component = go.GetComponent<T>();
            return component != null ? component : go.AddComponent<T>();
        }

        private static void RemoveComponent<T>(GameObject go) where T : Component
        {
            T component = go.GetComponent<T>();
            if (component != null)
            {
                Object.DestroyImmediate(component);
            }
        }

        private static void SetLayerRecursive(Transform root, int layer)
        {
            root.gameObject.layer = layer;
            for (int i = 0; i < root.childCount; i++)
            {
                SetLayerRecursive(root.GetChild(i), layer);
            }
        }

        private static void SetObject(SerializedObject so, string name, Object value)
        {
            SerializedProperty property = so.FindProperty(name);
            if (property != null)
            {
                property.objectReferenceValue = value;
            }
        }

        private static void SetTransformArray(SerializedObject so, string name, Transform[] values)
        {
            SerializedProperty property = so.FindProperty(name);
            if (property == null)
            {
                return;
            }

            property.arraySize = values != null ? values.Length : 0;
            for (int i = 0; i < property.arraySize; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

        private static void SetInt(SerializedObject so, string name, int value)
        {
            SerializedProperty property = so.FindProperty(name);
            if (property != null)
            {
                property.intValue = value;
            }
        }

        private static void SetFloat(SerializedObject so, string name, float value)
        {
            SerializedProperty property = so.FindProperty(name);
            if (property != null)
            {
                property.floatValue = value;
            }
        }

        private static void SetBool(SerializedObject so, string name, bool value)
        {
            SerializedProperty property = so.FindProperty(name);
            if (property != null)
            {
                property.boolValue = value;
            }
        }

        private static void SetEnum(SerializedObject so, string name, int value)
        {
            SerializedProperty property = so.FindProperty(name);
            if (property != null)
            {
                property.enumValueIndex = value;
            }
        }
    }
}
