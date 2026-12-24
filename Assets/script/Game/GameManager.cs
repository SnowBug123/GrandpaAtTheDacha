using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace FPS
{
    /// <summary>
    /// Описание одной волны: можно указать существующих в сцене монстров
    /// и/или точки спавна с префабами для автоматического появления.
    /// </summary>
    [Serializable]
    public class WaveConfig
    {
        public string waveName = "Волна";
        public GameObject[] sceneEnemies;
        public Transform[] spawnPoints;
        public GameObject[] enemyPrefabs;
    }

    /// <summary>
    /// Управляет ходом игры: здоровье/респаун деда, волны монстров, счёт,
    /// активация очагов после зачистки, контрольные точки, подсказки и HUD.
    /// Все связи находятся автоматически; ручная настройка в инспекторе необязательна.
    /// </summary>
    [DisallowMultipleComponent]
    public class GameManager : MonoBehaviour
    {
        [Header("Игрок и учебные подсказки")]
        [Tooltip("Корень игрока. Если пусто — ищется по тегу Player / PlayerController.")]
        [SerializeField] private Transform player;

        [Tooltip("Автонайти и подключить HUDController и TutorialHints.")]
        [SerializeField] private bool autoWireUi = true;

        [Header("Волны")]
        [Tooltip("Если список пуст — существующие в сцене EnemyAI автоматически разбиваются по enemiesPerWave.")]
        [SerializeField] private WaveConfig[] waves;

        [Tooltip("Сколько монстров в одной волне при авторазбиении (первая локация: 3 волны по 2).")]
        [SerializeField] private int enemiesPerWave = 2;

        [Tooltip("Пауза перед активацией следующей волны, сек.")]
        [SerializeField] private float interWaveDelay = 2.5f;

        [Header("Очаги и контрольные точки")]
        [Tooltip("Очаги по порядку волн. Если пусто — создаются автоматически при зачистке.")]
        [SerializeField] private HearthNode[] hearths;

        [Tooltip("Создать очаг, если для волны не назначен ни один из списка.")]
        [SerializeField] private bool createMissingHearths = true;

        [Tooltip("Создать контрольную точку на старте игрока.")]
        [SerializeField] private bool createStartCheckpoint = true;

        [Header("Тексты HUD")]
        [SerializeField] private string victoryText = "ПОБЕДА — Очаги зажжены";
        [SerializeField] private string respawnText = "Потеря энергии — возврат к контрольной точке";

        private readonly List<List<EnemyAI>> registeredEnemies = new List<List<EnemyAI>>();
        private readonly List<GameObject> activeWaveObjects = new List<GameObject>();
        private readonly List<HearthNode> runtimeHearths = new List<HearthNode>();

        private PlayerHealth playerHealth;
        private PlayerController playerController;
        private HUDController hud;
        private TutorialHints tutorial;

        private Vector3 checkpointPosition;
        private Quaternion checkpointRotation;
        private int currentWaveIndex = -1;
        private int killedCount;
        private int totalEnemies;
        private bool isVictory;
        private bool wavePending;

        /// <summary>Текущий номер волны (с 1), 0 до старта.</summary>
        public int WaveNumber => currentWaveIndex + 1;

        /// <summary>Всего волн.</summary>
        public int WaveCount => waves != null && waves.Length > 0 ? waves.Length : Mathf.CeilToInt(totalEnemies / Mathf.Max(1, enemiesPerWave));

        /// <summary>Количество отключённых монстров.</summary>
        public int KilledCount => killedCount;

        /// <summary>Всего монстров во всех волнах.</summary>
        public int TotalEnemies => totalEnemies;

        /// <summary>Мировая позиция последней контрольной точки.</summary>
        public Vector3 LastCheckpoint => checkpointPosition;

        /// <summary>Достигнута ли победа.</summary>
        public bool IsVictory => isVictory;

        /// <summary>Вызывается при зачистке волны (передаётся номер волны с 1).</summary>
        public static event Action<int> WaveCleared;

        /// <summary>Вызывается при активации очага.</summary>
        public static event Action<HearthNode> HearthActivated;

        /// <summary>Вызывается при победе.</summary>
        public static event Action Victory;

        /// <summary>Вызывается при потере всей энергии игрока (перед респауном).</summary>
        public static event Action Defeat;

        /// <summary>Вызывается после возврата игрока на контрольную точку.</summary>
        public static event Action Respawned;

        private void Awake()
        {
            ResolvePlayer();
        }

        private void Start()
        {
            ResolvePlayer();

            if (createStartCheckpoint && player != null)
            {
                checkpointPosition = player.position;
                checkpointRotation = player.rotation;
            }

            if (autoWireUi)
            {
                WireUi();
            }

            EnemyAI.AnyEnemyDied += OnEnemyDied;
            PlayerHealth.PlayerDefeated += OnPlayerDefeated;
            HearthNode.AnyHearthActivated += OnHearthActivated;

            BuildWaves();
            StartWave(0);
            RefreshHud();
        }

        private void OnDestroy()
        {
            EnemyAI.AnyEnemyDied -= OnEnemyDied;
            PlayerHealth.PlayerDefeated -= OnPlayerDefeated;
            HearthNode.AnyHearthActivated -= OnHearthActivated;

            if (tutorial != null)
            {
                TutorialHints.HintChanged -= OnHintChanged;
            }
        }

        /// <summary>Устанавливает новую контрольную точку.</summary>
        public void SetCheckpoint(Vector3 position)
        {
            checkpointPosition = position;
            if (player != null)
            {
                checkpointRotation = player.rotation;
            }

            RefreshHud();
        }

        /// <summary>Возвращает игрока на последнюю контрольную точку и восстанавливает здоровье.</summary>
        public void RespawnPlayerAtCheckpoint()
        {
            if (player == null)
            {
                ResolvePlayer();
            }

            if (player != null)
            {
                player.position = checkpointPosition;
                player.rotation = checkpointRotation;

                if (playerController != null)
                {
                    playerController.ResetMovement();
                }
            }

            if (playerHealth != null)
            {
                playerHealth.Restore();
            }

            if (hud != null)
            {
                hud.SetResult(string.Empty);
            }

            Respawned?.Invoke();
            RefreshHud();
        }

        private void WireUi()
        {
            hud = FindAnyObjectByType<HUDController>();
            tutorial = FindAnyObjectByType<TutorialHints>();

            if (tutorial != null)
            {
                TutorialHints.HintChanged -= OnHintChanged;
                TutorialHints.HintChanged += OnHintChanged;
                if (hud != null)
                {
                    hud.SetHint(tutorial.CurrentHint);
                }
            }
        }

        private void OnHintChanged(string hint)
        {
            if (hud != null)
            {
                hud.SetHint(hint);
            }
        }

        private void OnHearthActivated(HearthNode hearth)
        {
            HearthActivated?.Invoke(hearth);
            RefreshHud();
        }

        private void OnPlayerDefeated()
        {
            Defeat?.Invoke();
            if (hud != null)
            {
                hud.SetResult(respawnText);
            }
        }

        private void OnEnemyDied(EnemyAI enemy)
        {
            if (isVictory)
            {
                return;
            }

            killedCount++;
            RefreshHud();

            if (currentWaveIndex >= 0 && currentWaveIndex < registeredEnemies.Count)
            {
                List<EnemyAI> waveEnemies = registeredEnemies[currentWaveIndex];
                bool allDead = true;
                for (int i = 0; i < waveEnemies.Count; i++)
                {
                    if (waveEnemies[i] != null && waveEnemies[i].State != EnemyState.Dead)
                    {
                        allDead = false;
                        break;
                    }
                }

                if (allDead && !wavePending)
                {
                    CompleteCurrentWave();
                }
            }
        }

        private void BuildWaves()
        {
            registeredEnemies.Clear();

            if (waves != null && waves.Length > 0)
            {
                for (int i = 0; i < waves.Length; i++)
                {
                    List<EnemyAI> wave = new List<EnemyAI>();
                    WaveConfig config = waves[i];

                    if (config.sceneEnemies != null)
                    {
                        for (int j = 0; j < config.sceneEnemies.Length; j++)
                        {
                            GameObject enemyObject = config.sceneEnemies[j];
                            if (enemyObject == null)
                            {
                                continue;
                            }

                            EnemyAI enemy = enemyObject.GetComponent<EnemyAI>();
                            if (enemy != null)
                            {
                                wave.Add(enemy);
                            }
                        }
                    }

                    if (config.spawnPoints != null && config.enemyPrefabs != null)
                    {
                        int count = Mathf.Min(config.spawnPoints.Length, config.enemyPrefabs.Length);
                        for (int j = 0; j < count; j++)
                        {
                            if (config.spawnPoints[j] == null || config.enemyPrefabs[j] == null)
                            {
                                continue;
                            }

                            EnemyAI enemy = SpawnEnemy(config.enemyPrefabs[j], config.spawnPoints[j].position);
                            if (enemy != null)
                            {
                                wave.Add(enemy);
                                enemy.gameObject.SetActive(false); // включается с началом своей волны
                            }
                        }
                    }

                    // Скрываем сценных монстров будущих волн до их активации
                    if (i > 0)
                    {
                        for (int j = 0; j < wave.Count; j++)
                        {
                            if (wave[j] != null)
                            {
                                wave[j].gameObject.SetActive(false);
                            }
                        }
                    }

                    registeredEnemies.Add(wave);
                    totalEnemies += wave.Count;
                }

                return;
            }

            // Авторазбиение всех EnemyAI в сцене (по 2 монстра на волну)
            EnemyAI[] all = FindObjectsByType<EnemyAI>();
            int perWave = Mathf.Max(1, enemiesPerWave);
            for (int i = 0; i < all.Length; i++)
            {
                int waveIndex = i / perWave;
                while (registeredEnemies.Count <= waveIndex)
                {
                    registeredEnemies.Add(new List<EnemyAI>());
                }

                registeredEnemies[waveIndex].Add(all[i]);
                if (waveIndex > 0)
                {
                    all[i].gameObject.SetActive(false);
                }
            }

            totalEnemies = all.Length;
        }

        private EnemyAI SpawnEnemy(GameObject prefab, Vector3 position)
        {
            Vector3 spawnPosition = position;
            if (NavMesh.SamplePosition(position, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            {
                spawnPosition = hit.position;
            }

            GameObject instance = Instantiate(prefab, spawnPosition, Quaternion.identity);
            return instance.GetComponent<EnemyAI>();
        }

        private void StartWave(int index)
        {
            if (index >= registeredEnemies.Count)
            {
                TriggerVictory();
                return;
            }

            currentWaveIndex = index;
            wavePending = false;
            List<EnemyAI> wave = registeredEnemies[index];

            activeWaveObjects.Clear();
            for (int i = 0; i < wave.Count; i++)
            {
                EnemyAI enemy = wave[i];
                if (enemy == null)
                {
                    continue;
                }

                enemy.gameObject.SetActive(true);
                activeWaveObjects.Add(enemy.gameObject);
            }

            RefreshHud();
        }

        private void CompleteCurrentWave()
        {
            wavePending = true;
            WaveCleared?.Invoke(currentWaveIndex + 1);

            // Активируем соответствующий очаг (открывает проход/ворота и ставит контрольную точку)
            HearthNode hearth = GetOrCreateHearth(currentWaveIndex);
            if (hearth != null)
            {
                hearth.Activate();
            }

            RefreshHud();
            Invoke(nameof(StartNextWave), interWaveDelay);
        }

        private HearthNode GetOrCreateHearth(int index)
        {
            if (hearths != null && index < hearths.Length && hearths[index] != null)
            {
                return hearths[index];
            }

            if (!createMissingHearths)
            {
                return null;
            }

            GameObject hearthObject = new GameObject("AutoHearth_" + (index + 1));
            Vector3 position = checkpointPosition + Vector3.forward * 3f;
            if (NavMesh.SamplePosition(position, out NavMeshHit hit, 3f, NavMesh.AllAreas))
            {
                position = hit.position;
            }

            hearthObject.transform.position = position;
            HearthNode node = hearthObject.AddComponent<HearthNode>();
            node.Activate(); // авто-очаг не требует подхода игрока, т.к. ставится после зачистки
            runtimeHearths.Add(node);
            return node;
        }

        private void StartNextWave()
        {
            StartWave(currentWaveIndex + 1);
        }

        private void TriggerVictory()
        {
            if (isVictory)
            {
                return;
            }

            isVictory = true;
            if (hud != null)
            {
                hud.SetResult(victoryText);
            }

            RefreshHud();
            Victory?.Invoke();
        }

        private void RefreshHud()
        {
            if (hud == null)
            {
                return;
            }

            hud.SetWaveInfo("ВОЛНА " + Mathf.Max(1, WaveNumber) + " / " + Mathf.Max(1, WaveCount)
                + "    УНИЧТОЖЕНО: " + killedCount + " / " + totalEnemies);
            hud.SetStatus(isVictory
                ? "Все очаги зажжены"
                : "Очаг загорается после зачистки волны");
        }

        private void ResolvePlayer()
        {
            if (player == null)
            {
                GameObject tagged = GameObject.FindWithTag("Player");
                if (tagged != null)
                {
                    player = tagged.transform;
                }
                else
                {
                    playerController = FindAnyObjectByType<PlayerController>();
                    if (playerController != null)
                    {
                        player = playerController.transform;
                    }
                }
            }

            if (player != null)
            {
                if (playerHealth == null)
                {
                    playerHealth = player.GetComponentInChildren<PlayerHealth>();
                }

                if (playerController == null)
                {
                    playerController = player.GetComponentInChildren<PlayerController>();
                }
            }
        }
    }
}
