using System;
using UnityEngine;

namespace FPS
{
    /// <summary>
    /// Здоровье/энергия деда: реализует IDamageable, получает урон от монстров
    /// и по запросу GameManager восстанавливается при респауне. Крови нет — только вспышка VFX.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerHealth : MonoBehaviour, IDamageable
    {
        [Header("Здоровье")]
        [Tooltip("Максимальный запас энергии/здоровья деда.")]
        [SerializeField] private float maxHealth = 100f;

        [Tooltip("Задержка перед респауном после обнуления, сек.")]
        [SerializeField] private float respawnDelay = 0.8f;

        [Header("Визуал урона")]
        [Tooltip("Цвет вспышки при получении урона (отличается от попадания по монстру).")]
        [SerializeField] private Color damageFlashColor = new Color(1f, 0.25f, 0.25f, 1f);

        [Tooltip("Опциональный префаб VFX урона игроку.")]
        [SerializeField] private ParticleSystem playerHitVfx;

        [Tooltip("Звук урона игроку (если пусто — процедурная заглушка).")]
        [SerializeField] private AudioClip playerHitClip;

        private float currentHealth;
        private AudioSource audioSource;
        private AudioClip placeholderClip;
        private Light flashLight;
        private float flashTimer;
        private bool isDead;

        /// <summary>Текущее здоровье (для UI).</summary>
        public float CurrentHealth => currentHealth;

        /// <summary>Максимальное здоровье (для UI).</summary>
        public float MaxHealth => maxHealth;

        /// <summary>Игрок временно выведен из строя (ожидает респауна).</summary>
        public bool IsDead => isDead;

        /// <summary>Вызывается при получении урона (для UI/камеры).</summary>
        public static event Action<float, Vector3> PlayerDamaged;

        /// <summary>Вызывается при обнулении здоровья, сразу запускает респаун через GameManager.</summary>
        public static event Action PlayerDefeated;

        private void Awake()
        {
            currentHealth = maxHealth;

            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f;
            }

            GameObject lightObject = new GameObject("PlayerDamageFlash");
            flashLight = lightObject.AddComponent<Light>();
            flashLight.type = LightType.Point;
            flashLight.color = damageFlashColor;
            flashLight.range = 2f;
            flashLight.intensity = 0f;
        }

        private void Update()
        {
            if (flashTimer <= 0f || flashLight == null)
            {
                return;
            }

            flashTimer -= Time.deltaTime;
            if (flashTimer <= 0f)
            {
                flashLight.intensity = 0f;
            }
        }

        /// <summary>Реализация IDamageable: урон от атаки монстра.</summary>
        public void TakeDamage(float amount, Vector3 hitPoint)
        {
            if (isDead || amount <= 0f)
            {
                return;
            }

            currentHealth = Mathf.Max(0f, currentHealth - amount);
            ShowDamageVfx(hitPoint);
            PlayerDamaged?.Invoke(amount, hitPoint);

            if (currentHealth <= 0f)
            {
                isDead = true;
                PlayerDefeated?.Invoke();
                Invoke(nameof(Respawn), respawnDelay);
            }
        }

        /// <summary>Полное восстановление на контрольной точке.</summary>
        public void Restore()
        {
            isDead = false;
            CancelInvoke(nameof(Respawn));
            currentHealth = maxHealth;
        }

        private void Respawn()
        {
            GameManager manager = FindAnyObjectByType<GameManager>();
            if (manager != null)
            {
                manager.RespawnPlayerAtCheckpoint();
            }
        }

        private void ShowDamageVfx(Vector3 hitPoint)
        {
            if (playerHitVfx != null)
            {
                ParticleSystem ps = Instantiate(playerHitVfx, hitPoint, Quaternion.identity);
                ps.Play();
                Destroy(ps.gameObject, ps.main.duration + 0.2f);
            }
            else if (flashLight != null)
            {
                flashLight.transform.position = hitPoint;
                flashLight.intensity = 3f;
                flashTimer = 0.18f;
            }

            AudioClip clip = playerHitClip != null ? playerHitClip : GetPlaceholderClip();
            if (clip != null && audioSource != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }

        private AudioClip GetPlaceholderClip()
        {
            if (placeholderClip != null)
            {
                return placeholderClip;
            }

            int sampleRate = 22050;
            int sampleCount = (int)(sampleRate * 0.2f);
            float[] samples = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleCount;
                samples[i] = (Mathf.Sin(2f * Mathf.PI * 150f * (1f - 0.4f * t) * (i / (float)sampleRate)) * 0.6f
                    + (UnityEngine.Random.value * 2f - 1f) * 0.3f) * Mathf.Pow(1f - t, 2f) * 0.5f;
            }

            placeholderClip = AudioClip.Create("PlayerHitPlaceholder", sampleCount, 1, sampleRate, false);
            placeholderClip.SetData(samples, 0);
            return placeholderClip;
        }
    }
}
