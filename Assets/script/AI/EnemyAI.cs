using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace FPS
{
    public enum EnemyState
    {
        Idle,
        Hiding,
        Flanking,
        Dead
    }

    [RequireComponent(typeof(NavMeshAgent))]
    [DisallowMultipleComponent]
    public class EnemyAI : MonoBehaviour, IDamageable
    {
        [Header("Ссылки")]
        [Tooltip("Игрок. Если пусто — ищется по тегу Player или компоненту PlayerController.")]
        [SerializeField] private Transform player;

        [Tooltip("Укрытия сцены (ящики, бочки, машина): за ними монстр прячется.")]
        [SerializeField] private Transform[] coverPoints;

        [Tooltip("Слой укрытий/окружения для проверки прямой видимости до игрока.")]
        [SerializeField] private LayerMask coverMask = ~0;

        [Header("Здоровье и подсветка")]
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private Color highlightColor = new Color(1f, 0.38f, 0.12f, 1f);
        [SerializeField] private Color deadColor = new Color(0.06f, 0.06f, 0.07f, 1f);
        [SerializeField] private Light indicatorLight;
        [SerializeField] private ParticleSystem hitSparks;
        [SerializeField] private ParticleSystem deathSparks;

        [Header("Движение и укрытия")]
        [SerializeField] private float moveSpeed = 3f;
        [SerializeField] private float turnSpeed = 360f;
        [SerializeField] private bool canTakeCover = true;
        [SerializeField] private float coverOffset = 1.2f;
        [SerializeField] private float coverDuration = 3f;
        [SerializeField] private float coverCooldownDuration = 5f;
        [SerializeField] private float flankDistance = 3f;
        [SerializeField] private float destinationRefresh = 0.5f;

        [Header("Атака")]
        [SerializeField] private float attackRange = 2f;
        [SerializeField] private float attackDamage = 15f;
        [SerializeField] private float attackCooldown = 1.2f;
        [SerializeField] private float hitHeight = 1.2f;

        [Header("Анимация")]
        [SerializeField] private Animator animator;
        [SerializeField] private string speedParam = "Speed";
        [SerializeField] private string attackTrigger = "Attack";
        [SerializeField] private string deadParam = "IsDead";

        [Header("Звук (при отсутствии клипов — заглушки)")]
        [SerializeField] private AudioClip hurtClip;
        [SerializeField] private AudioClip attackClip;
        [SerializeField] private AudioClip deathClip;
        [SerializeField] private float corpseDuration = 2.5f;

        [Header("Отладка")]
        [Tooltip("Писать в Console причину, по которой монстр не двигается (только один раз на монстра).")]
        [SerializeField] private bool debugWhyStopped = true;

        private static readonly List<EnemyAI> activeEnemies = new List<EnemyAI>();
        private static int nextEnemyIndex;
        private static float lastRoleEvaluation;
        private const float RoleEvaluationInterval = 0.4f;
        private const int MaxSimultaneousHiders = 1;

        private NavMeshAgent agent;
        private AudioSource audioSource;
        private Light sparkLight;
        private Renderer[] renderers;
        private MaterialPropertyBlock propertyBlock;

        private EnemyState state = EnemyState.Idle;
        private float health;
        private float hideTimer;
        private float coverCooldown;
        private float nextDestinationTime;
        private float nextAttackTime;
        private float hurtFlashTimer;
        private float sparkTimer;
        private readonly int spawnIndex = nextEnemyIndex++;
        private int flankSide = 1;
        private bool isHighlighted;
        private bool hasDied;
        private bool warnedNoNav;
        private bool warnedNoPlayer;
        private bool warnedNoPath;
        private bool warnedIdle;

        private AudioClip placeholderHurt;
        private AudioClip placeholderAttack;
        private AudioClip placeholderDeath;

        public EnemyState State => state;
        public float Health => health;
        public float MaxHealth => maxHealth;
        public bool IsHighlighted => isHighlighted;
        public bool CanSeePlayer => HasLineOfSightToPlayer();

        public static event Action<EnemyAI, float, Vector3> AnyEnemyAttacked;
        public static event Action<EnemyAI> AnyEnemyDied;
        public event Action<EnemyAI> OnDied;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            if (agent != null)
            {
                agent.speed = moveSpeed;
                agent.stoppingDistance = attackRange * 0.7f;
                agent.updateRotation = false;
                agent.isStopped = false;
            }

            health = maxHealth;
            flankSide = (spawnIndex % 2 == 0) ? 1 : -1;
            renderers = GetComponentsInChildren<Renderer>(true);
            propertyBlock = new MaterialPropertyBlock();

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>(true);
            }

            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 1f;
            }

            if (indicatorLight == null)
            {
                GameObject indicator = new GameObject("TargetIndicator");
                indicator.transform.SetParent(transform, false);
                indicator.transform.localPosition = new Vector3(0f, 2.2f, 0f);
                indicatorLight = indicator.AddComponent<Light>();
                indicatorLight.type = LightType.Point;
                indicatorLight.color = highlightColor;
                indicatorLight.range = 2.5f;
                indicatorLight.intensity = 1.2f;
            }

            GameObject sparks = new GameObject("EnemySparksLight");
            sparkLight = sparks.AddComponent<Light>();
            sparkLight.type = LightType.Point;
            sparkLight.color = highlightColor;
            sparkLight.range = 3f;
            sparkLight.intensity = 0f;

            ApplyVisualTint(highlightColor);
        }

        private void Start()
        {
            ResolvePlayer();
            TryWarpToNavMesh();
            ForceFlankIfNeeded();
        }

        private void OnEnable()
        {
            if (!activeEnemies.Contains(this))
            {
                activeEnemies.Add(this);
            }

            // При включении волны заново ставим агента на NavMesh и сбрасываем состояние
            if (agent != null)
            {
                agent.isStopped = false;
                agent.ResetPath();
                TryWarpToNavMesh();
            }

            ResolvePlayer();
            ForceFlankIfNeeded();
        }

        private void OnDisable()
        {
            activeEnemies.Remove(this);
        }

        private void OnDestroy()
        {
            activeEnemies.Remove(this);
            if (sparkLight != null)
            {
                Destroy(sparkLight.gameObject);
            }
        }

        private void ForceFlankIfNeeded()
        {
            if (state == EnemyState.Idle)
            {
                SetState(EnemyState.Flanking);
            }
        }

        private void Update()
        {
            if (state == EnemyState.Dead)
            {
                return;
            }

            if (player == null)
            {
                ResolvePlayer();
            }

            if (player == null && !warnedNoPlayer)
            {
                warnedNoPlayer = true;
                if (debugWhyStopped)
                {
                    Debug.LogWarning($"[EnemyAI] {name}: НЕ НАЙДЕН ИГРОК (нет тега Player / PlayerController / Scavenger Variant).", this);
                }
                return;
            }

            if (agent == null)
            {
                return;
            }

            if (!agent.enabled)
            {
                return;
            }

            if (!agent.isOnNavMesh)
            {
                if (!warnedNoNav)
                {
                    warnedNoNav = true;
                    if (debugWhyStopped)
                    {
                        Debug.LogWarning($"[EnemyAI] {name}: NavMeshAgent НЕ НА NAVMESH (isOnNavMesh=false). Перепеките NavMesh или подвиньте монстра на синюю сетку.", this);
                    }
                }
                TryWarpToNavMesh();
                UpdateAnimation();
                return;
            }

            UpdateEffects();
            UpdateAnimation();

            if (coverCooldown > 0f)
            {
                coverCooldown -= Time.deltaTime;
            }

            EvaluateRoles();

            switch (state)
            {
                case EnemyState.Hiding:
                    UpdateHiding();
                    break;
                case EnemyState.Flanking:
                    UpdateFlanking();
                    break;
                case EnemyState.Idle:
                    if (!warnedIdle)
                    {
                        warnedIdle = true;
                        if (debugWhyStopped)
                        {
                            Debug.LogWarning($"[EnemyAI] {name}: остаётся в Idle (EvaluateRoles не перевёл в Flanking/Hiding).", this);
                        }
                    }
                    break;
                default:
                    RotateTowards(player != null ? player.position - transform.position : Vector3.zero);
                    break;
            }
        }

        private void UpdateAnimation()
        {
            if (animator == null)
            {
                return;
            }

            float speed = (agent != null && agent.enabled && agent.isOnNavMesh) ? agent.velocity.magnitude : 0f;
            animator.SetFloat(speedParam, speed, 0.1f, Time.deltaTime);
        }

        public void TakeDamage(float amount, Vector3 hitPoint)
        {
            if (state == EnemyState.Dead || hasDied)
            {
                return;
            }

            health = Mathf.Max(0f, health - amount);
            hurtFlashTimer = 0.15f;
            SpawnSparks(hitPoint, (transform.position - hitPoint).normalized, false, false);
            PlaySound(hurtClip != null ? hurtClip : GetPlaceholderHurt());

            if (health <= 0f)
            {
                Die();
            }
        }

        public void SetHighlighted(bool highlighted)
        {
            isHighlighted = highlighted;
            if (state != EnemyState.Dead && indicatorLight != null)
            {
                indicatorLight.intensity = highlighted ? 3f : 1.2f;
            }
        }

        private static void EvaluateRoles()
        {
            if (Time.time - lastRoleEvaluation < RoleEvaluationInterval)
            {
                return;
            }

            lastRoleEvaluation = Time.time;

            int hidingCount = 0;
            for (int i = 0; i < activeEnemies.Count; i++)
            {
                if (activeEnemies[i] != null && activeEnemies[i].state == EnemyState.Hiding)
                {
                    hidingCount++;
                }
            }

            for (int i = 0; i < activeEnemies.Count; i++)
            {
                EnemyAI enemy = activeEnemies[i];
                if (enemy == null || enemy.state == EnemyState.Dead || enemy.state == EnemyState.Hiding)
                {
                    continue;
                }

                if (hidingCount < MaxSimultaneousHiders
                    && enemy.canTakeCover
                    && enemy.coverCooldown <= 0f
                    && enemy.TryEnterCover())
                {
                    hidingCount++;
                }
                else
                {
                    enemy.SetState(EnemyState.Flanking);
                }
            }
        }

        private bool TryEnterCover()
        {
            if (coverPoints == null || coverPoints.Length == 0 || player == null || agent == null || !agent.isOnNavMesh)
            {
                return false;
            }

            Vector3 playerPosition = player.position;
            float bestDistance = float.MaxValue;
            Vector3 bestPosition = default;
            bool found = false;

            for (int i = 0; i < coverPoints.Length; i++)
            {
                Transform cover = coverPoints[i];
                if (cover == null)
                {
                    continue;
                }

                Vector3 awayFromPlayer = cover.position - playerPosition;
                awayFromPlayer.y = 0f;
                if (awayFromPlayer.sqrMagnitude < 0.01f)
                {
                    continue;
                }

                awayFromPlayer.Normalize();
                Vector3 candidate = cover.position + awayFromPlayer * coverOffset;
                if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 1.5f, agent.areaMask))
                {
                    float distance = Vector3.Distance(hit.position, transform.position);
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        bestPosition = hit.position;
                        found = true;
                    }
                }
            }

            if (!found)
            {
                return false;
            }

            agent.isStopped = false;
            agent.SetDestination(bestPosition);
            hideTimer = coverDuration;
            SetState(EnemyState.Hiding);
            return true;
        }

        private void UpdateHiding()
        {
            hideTimer -= Time.deltaTime;
            RotateTowards(player != null ? player.position - transform.position : agent.velocity);

            if (hideTimer <= 0f)
            {
                coverCooldown = coverCooldownDuration;
                flankSide = -flankSide;
                SetState(EnemyState.Flanking);
            }
        }

        private void UpdateFlanking()
        {
            if (player == null || agent == null || !agent.isOnNavMesh)
            {
                return;
            }

            TryAttack();

            if (Time.time < nextDestinationTime)
            {
                RotateTowards(agent.velocity.sqrMagnitude > 0.05f ? agent.velocity : player.position - transform.position);
                return;
            }

            nextDestinationTime = Time.time + destinationRefresh;

            float distance = Vector3.Distance(transform.position, player.position);
            bool hasLineOfSight = HasLineOfSightToPlayer();

            Vector3 destination;
            if (!hasLineOfSight)
            {
                destination = GetFlankDestination();
            }
            else if (distance > attackRange * 0.8f)
            {
                destination = player.position;
            }
            else
            {
                destination = transform.position;
            }

            agent.isStopped = false;
            bool pathFound = agent.SetDestination(destination);

            if (!pathFound && !warnedNoPath)
            {
                warnedNoPath = true;
                if (debugWhyStopped)
                {
                    Debug.LogWarning($"[EnemyAI] {name}: SetDestination({destination}) вернул false — путь не построен (цель вне NavMesh?).", this);
                }
            }

            RotateTowards(agent.velocity.sqrMagnitude > 0.05f ? agent.velocity : player.position - transform.position);
        }

        private Vector3 GetFlankDestination()
        {
            Vector3 toPlayer = player.position - transform.position;
            toPlayer.y = 0f;
            float distance = toPlayer.magnitude;
            if (distance < 0.01f)
            {
                return player.position;
            }

            toPlayer /= distance;
            Vector3 side = Vector3.Cross(Vector3.up, toPlayer).normalized * flankSide;
            Vector3 candidate = player.position + side * flankDistance - toPlayer * Mathf.Min(2f, distance * 0.3f);

            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2f, agent.areaMask))
            {
                return hit.position;
            }

            return player.position;
        }

        private void TryAttack()
        {
            if (player == null || Time.time < nextAttackTime)
            {
                return;
            }

            if (Vector3.Distance(transform.position, player.position) > attackRange)
            {
                return;
            }

            if (!HasLineOfSightToPlayer())
            {
                return;
            }

            nextAttackTime = Time.time + attackCooldown;
            Vector3 hitPoint = player.position + Vector3.up * hitHeight;

            if (animator != null)
            {
                animator.SetTrigger(attackTrigger);
            }

            IDamageable damageable = player.GetComponentInChildren<IDamageable>();
            if (damageable != null)
            {
                damageable.TakeDamage(attackDamage, hitPoint);
            }

            PlaySound(attackClip != null ? attackClip : GetPlaceholderAttack());
            SpawnSparks(hitPoint, Vector3.up, false, true);
            AnyEnemyAttacked?.Invoke(this, attackDamage, hitPoint);
        }

        private bool HasLineOfSightToPlayer()
        {
            if (player == null)
            {
                return false;
            }

            Vector3 origin = transform.position + Vector3.up * hitHeight;
            Vector3 target = player.position + Vector3.up * hitHeight;
            Vector3 offset = target - origin;
            float distance = offset.magnitude;
            if (distance < 0.01f)
            {
                return true;
            }

            RaycastHit[] hits = Physics.RaycastAll(
                origin,
                offset / distance,
                distance,
                coverMask,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hits.Length; i++)
            {
                Collider collider = hits[i].collider;
                if (collider == null
                    || collider.transform.IsChildOf(transform.root)
                    || collider.transform.IsChildOf(player))
                {
                    continue;
                }

                if (hits[i].distance < distance - 0.25f)
                {
                    return false;
                }
            }

            return true;
        }

        private void Die()
        {
            hasDied = true;
            SetState(EnemyState.Dead);

            if (animator != null)
            {
                animator.SetFloat(speedParam, 0f);
                animator.SetBool(deadParam, true);
            }

            if (agent != null)
            {
                agent.ResetPath();
                agent.enabled = false;
            }

            Collider collider = GetComponent<Collider>();
            if (collider != null)
            {
                collider.enabled = false;
            }

            if (indicatorLight != null)
            {
                indicatorLight.intensity = 0f;
            }

            isHighlighted = false;
            ApplyVisualTint(deadColor);
            SpawnSparks(transform.position + Vector3.up * hitHeight, Vector3.up, true, false);
            PlaySound(deathClip != null ? deathClip : GetPlaceholderDeath());

            OnDied?.Invoke(this);
            AnyEnemyDied?.Invoke(this);
            Destroy(gameObject, corpseDuration);
        }

        private void SetState(EnemyState newState)
        {
            if (state == newState)
            {
                return;
            }

            state = newState;
            nextDestinationTime = 0f;
        }

        private void RotateTowards(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f)
            {
                return;
            }

            Quaternion target = Quaternion.LookRotation(direction.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
        }

        private void ResolvePlayer()
        {
            if (player != null)
            {
                return;
            }

            GameObject tagged = GameObject.FindWithTag("Player");
            if (tagged != null)
            {
                player = tagged.transform;
                return;
            }

            PlayerController controller = FindAnyObjectByType<PlayerController>();
            if (controller != null)
            {
                player = controller.transform;
                return;
            }

            GameObject scavenger = GameObject.Find("Scavenger Variant");
            if (scavenger != null)
            {
                player = scavenger.transform;
            }
        }

        private void TryWarpToNavMesh()
        {
            if (agent == null || !agent.enabled || agent.isOnNavMesh)
            {
                return;
            }

            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 5f, NavMesh.AllAreas))
            {
                agent.Warp(hit.position);
                if (agent.isOnNavMesh)
                {
                    warnedNoNav = false;
                }
            }
        }

        private void ApplyVisualTint(Color color)
        {
            if (renderers == null)
            {
                return;
            }

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null)
                {
                    continue;
                }

                propertyBlock.Clear();
                Material shared = renderer.sharedMaterial;
                if (shared != null && shared.HasProperty("_BaseColor"))
                {
                    propertyBlock.SetColor("_BaseColor", color);
                }
                else if (shared != null && shared.HasProperty("_Color"))
                {
                    propertyBlock.SetColor("_Color", color);
                }

                if (state != EnemyState.Dead && shared != null && shared.HasProperty("_EmissionColor"))
                {
                    propertyBlock.SetColor("_EmissionColor", color * (hurtFlashTimer > 0f ? 2.5f : 0.35f));
                }
                else if (shared != null && shared.HasProperty("_EmissionColor"))
                {
                    propertyBlock.SetColor("_EmissionColor", Color.black);
                }

                renderer.SetPropertyBlock(propertyBlock);
            }
        }

        private void SpawnSparks(Vector3 point, Vector3 normal, bool onDeath, bool isPlayerDamage)
        {
            ParticleSystem vfx = onDeath ? deathSparks : hitSparks;
            if (vfx != null)
            {
                ParticleSystem instance = Instantiate(vfx, point, Quaternion.LookRotation(normal));
                instance.Play();
                Destroy(instance.gameObject, instance.main.duration + 0.2f);
            }
            else if (sparkLight != null)
            {
                sparkLight.transform.position = point;
                sparkLight.color = isPlayerDamage ? Color.red : highlightColor;
                sparkLight.intensity = onDeath ? 5f : 3f;
                sparkLight.range = onDeath ? 4f : 2.5f;
                sparkTimer = onDeath ? 0.25f : 0.1f;
            }
        }

        private void UpdateEffects()
        {
            if (hurtFlashTimer > 0f)
            {
                hurtFlashTimer -= Time.deltaTime;
                if (hurtFlashTimer <= 0f)
                {
                    ApplyVisualTint(highlightColor);
                }
            }

            if (sparkTimer > 0f && sparkLight != null)
            {
                sparkTimer -= Time.deltaTime;
                if (sparkTimer <= 0f)
                {
                    sparkLight.intensity = 0f;
                }
            }
        }

        private void PlaySound(AudioClip clip)
        {
            if (clip != null && audioSource != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }

        private AudioClip GetPlaceholderHurt()
        {
            return placeholderHurt != null
                ? placeholderHurt
                : placeholderHurt = CreatePlaceholderClip("EnemyHurtPlaceholder", 520f, 0.12f, 0.55f);
        }

        private AudioClip GetPlaceholderAttack()
        {
            return placeholderAttack != null
                ? placeholderAttack
                : placeholderAttack = CreatePlaceholderClip("EnemyAttackPlaceholder", 110f, 0.28f, 0.35f);
        }

        private AudioClip GetPlaceholderDeath()
        {
            return placeholderDeath != null
                ? placeholderDeath
                : placeholderDeath = CreatePlaceholderClip("EnemyDeathPlaceholder", 180f, 0.45f, 0.7f);
        }

        private static AudioClip CreatePlaceholderClip(string name, float frequency, float duration, float noise)
        {
            int sampleRate = 22050;
            int sampleCount = (int)(sampleRate * duration);
            float[] samples = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleCount;
                float envelope = Mathf.Pow(1f - t, 2f);
                float tone = Mathf.Sin(2f * Mathf.PI * frequency * (1f - 0.35f * t) * (i / (float)sampleRate));
                samples[i] = (tone * (1f - noise) + (UnityEngine.Random.value * 2f - 1f) * noise) * envelope * 0.5f;
            }

            AudioClip clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}