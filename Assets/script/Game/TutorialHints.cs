using System;
using UnityEngine;

namespace FPS
{
    /// <summary>
    /// Обучение через действие: показывает одну подсказку за раз с клавишей
    /// и убирает её сразу после выполнения шага.
    /// Последовательность: WASD → ЛКМ (выстрел) → укрытие за ящиком.
    /// </summary>
    [DisallowMultipleComponent]
    public class TutorialHints : MonoBehaviour
    {
        [Header("Подсказки")]
        [SerializeField] private string moveHint = "WASD — двигайся";
        [SerializeField] private string shootHint = "ЛКМ — стреляй по монстрам";
        [SerializeField] private string coverHint = "Забеги за ящик — монстр потеряет тебя из виду";
        [SerializeField] private string completeHint = "Готово. Найди и зажги очаг";

        [Tooltip("Сколько нужно пройти, чтобы засчитать движение, м.")]
        [SerializeField] private float requiredMoveDistance = 1.5f;

        [Tooltip("Максимальная дистанция до укрытия для шага «спрячься», м.")]
        [SerializeField] private float coverProximity = 2.5f;

        [Tooltip("Слой укрытий для проверки, что игрок действительно скрылся.")]
        [SerializeField] private LayerMask coverMask = ~0;

        private enum Step { Move, Shoot, Cover, Done }

        private Step step = Step.Move;
        private Vector3 startPosition;
        private bool started;
        private Transform player;
        private PlayerController playerController;

        /// <summary>Текущая подсказка (пустая строка = подсказок больше нет).</summary>
        public string CurrentHint
        {
            get
            {
                switch (step)
                {
                    case Step.Move: return moveHint;
                    case Step.Shoot: return shootHint;
                    case Step.Cover: return coverHint;
                    case Step.Done: return completeHint;
                    default: return string.Empty;
                }
            }
        }

        /// <summary>Обучение полностью пройдено.</summary>
        public bool IsCompleted => step == Step.Done;

        /// <summary>Вызывается при смене подсказки (HUD обновляет текст).</summary>
        public static event Action<string> HintChanged;

        private void Start()
        {
            ResolvePlayer();
            if (player != null)
            {
                startPosition = player.position;
                started = true;
            }

            WeaponSystem.OnShot += OnShot;
            HintChanged?.Invoke(CurrentHint);
        }

        private void OnDestroy()
        {
            WeaponSystem.OnShot -= OnShot;
        }

        private void Update()
        {
            if (!started)
            {
                ResolvePlayer();
                if (player == null)
                {
                    return;
                }

                startPosition = player.position;
                started = true;
            }

            if (step == Step.Move)
            {
                if (Vector3.Distance(startPosition, player.position) >= requiredMoveDistance
                    || (playerController != null && playerController.IsSprinting))
                {
                    Advance(Step.Shoot);
                }
            }
            else if (step == Step.Cover)
            {
                if (IsPlayerHiddenBehindCover())
                {
                    Advance(Step.Done);
                }
            }
        }

        private void OnShot()
        {
            if (step == Step.Shoot)
            {
                Advance(Step.Cover);
            }
        }

        private void Advance(Step next)
        {
            step = next;
            HintChanged?.Invoke(CurrentHint);
        }

        /// <summary>Игрок рядом с укрытием, и живой монстр не видит его напрямую.</summary>
        private bool IsPlayerHiddenBehindCover()
        {
            Vector3 playerPosition = player.position;

            EnemyAI[] enemies = FindObjectsByType<EnemyAI>();
            bool anyEnemyBlind = false;
            for (int i = 0; i < enemies.Length; i++)
            {
                if (enemies[i] != null && enemies[i].State != EnemyState.Dead && !enemies[i].CanSeePlayer)
                {
                    anyEnemyBlind = true;
                    break;
                }
            }

            if (!anyEnemyBlind)
            {
                return false;
            }

            // Проверяем близость к любому коллайдеру укрытия/окружения
            Collider[] nearby = Physics.OverlapSphere(playerPosition, coverProximity, coverMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < nearby.Length; i++)
            {
                if (nearby[i] != null && !nearby[i].transform.IsChildOf(player))
                {
                    return true;
                }
            }

            return false;
        }

        private void ResolvePlayer()
        {
            GameObject tagged = GameObject.FindWithTag("Player");
            if (tagged != null)
            {
                player = tagged.transform;
            }
            else
            {
                PlayerController controller = FindAnyObjectByType<PlayerController>();
                if (controller != null)
                {
                    player = controller.transform;
                }
            }

            playerController = player != null ? player.GetComponent<PlayerController>() : null;
        }
    }
}
