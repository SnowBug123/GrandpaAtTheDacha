using UnityEngine;

namespace FPS
{
    /// <summary>
    /// Оружие на основе запаса энергии (без патронов и крови).
    /// Стреляет Raycast из центра экрана (камера орбиты), рисует импульсный трассер
    /// от дула до точки попадания и передаёт урон через интерфейс IDamageable.
    /// </summary>
    [DisallowMultipleComponent]
    public class WeaponSystem : MonoBehaviour
    {
        [Header("Ссылки")]
        [Tooltip("Ввод игрока. Если пусто — ищется на корне игрока.")]
        [SerializeField] private FPSInput input;

        [Tooltip("Орбитальная камера: от неё берётся направление выстрела. Если пусто — ищется на корне.")]
        [SerializeField] private MouseLook cameraLook;

        [Tooltip("Камера для расчёта луча. Если пусто — берётся камера из MouseLook или Camera.main.")]
        [SerializeField] private Camera aimCamera;

        [Tooltip("Точка крепления оружия на игроке (рука/плечо, повёрнута стволом вперёд по +Z).")]
        [SerializeField] private Transform weaponMount;

        [Tooltip("Пустой объект у дула ствола. Если не назначен — ищется ребёнком Muzzle или создаётся.")]
        [SerializeField] private Transform muzzle;

        [Header("Стрельба")]
        [Tooltip("Слои, по которым может пройти импульс (враги, укрытия, окружение).")]
        [SerializeField] private LayerMask hitMask = ~0;

        [Tooltip("Максимальная дистанция выстрела, м.")]
        [SerializeField] private float maxRange = 100f;

        [Tooltip("Задержка между выстрелами, сек.")]
        [SerializeField] private float fireRate = 0.35f;

        [Tooltip("Урон по IDamageable за один выстрел.")]
        [SerializeField] private float damage = 35f;

        [Tooltip("Разброс без прицеливания, градусы.")]
        [SerializeField] private float hipSpread = 2f;

        [Tooltip("Разброс при прицеливании, градусы.")]
        [SerializeField] private float aimSpread = 0.2f;

        [Tooltip("Если true — стрельба удерживанием ЛКМ, иначе по одному нажатию.")]
        [SerializeField] private bool automatic;

        [Header("Запас энергии")]
        [Tooltip("Максимальный запас энергии.")]
        [SerializeField] private float maxEnergy = 100f;

        [Tooltip("Расход энергии на один выстрел.")]
        [SerializeField] private float energyPerShot = 10f;

        [Tooltip("Длительность перезарядки по R, сек.")]
        [SerializeField] private float reloadDuration = 1.6f;

        [Tooltip("Пассивное восстановление энергии, ед./сек (0 = только перезарядка R).")]
        [SerializeField] private float energyRegenPerSecond = 0f;

        [Header("Визуал выстрела")]
        [Tooltip("Цвет импульса/трассера (без крови).")]
        [SerializeField] private Color tracerColor = new Color(1f, 0.78f, 0.3f, 1f);

        [Tooltip("Время жизни трассера, сек.")]
        [SerializeField] private float tracerDuration = 0.07f;

        [Tooltip("Опциональный VFX вспышки из дула.")]
        [SerializeField] private ParticleSystem muzzleFlash;

        [Tooltip("Опциональный VFX искр в точке попадания. Если пусто — используется вспышка Light.")]
        [SerializeField] private ParticleSystem hitVfx;

        [Header("Звук (если клипов нет — создаётся placeholder)")]
        [SerializeField] private AudioClip shotClip;
        [SerializeField] private AudioClip reloadClip;
        [SerializeField] private AudioClip hitClip;

        [Tooltip("Создать простую модель-заглушку с точкой Muzzle, если на креплении нет префаба.")]
        [SerializeField] private bool createPlaceholderIfEmpty = true;

        private float currentEnergy;
        private float nextFireTime;
        private float reloadTimer;
        private bool isReloading;
        private bool currentAimState;

        private LineRenderer tracer;
        private float tracerTimer;
        private AudioSource audioSource;
        private Light flashLight;
        private float flashTimer;
        private Light hitLight;
        private float hitLightTimer;
        private AudioClip placeholderShotClip;

        /// <summary>Текущий запас энергии (для UI).</summary>
        public float CurrentEnergy => currentEnergy;

        /// <summary>Максимальный запас энергии (для UI).</summary>
        public float MaxEnergy => maxEnergy;

        /// <summary>Идёт ли перезарядка (для UI).</summary>
        public bool IsReloading => isReloading;

        /// <summary>Находится ли игрок в прицеле (для UI).</summary>
        public bool CurrentAimState => currentAimState;

        /// <summary>Вызывается при каждом выстреле (для обучения и UI).</summary>
        public static event System.Action OnShot;

        private void Awake()
        {
            if (input == null)
            {
                input = GetComponentInParent<FPSInput>();
            }

            if (cameraLook == null)
            {
                cameraLook = GetComponentInParent<MouseLook>();
            }

            if (input == null)
            {
                Debug.LogError("[WeaponSystem] Не найден компонент FPSInput.", this);
            }

            currentEnergy = maxEnergy;

            EnsureWeaponVisual();
            SetupTracer();
            SetupAudio();
            SetupFlashLights();
        }

        private void Update()
        {
            if (input == null)
            {
                return;
            }

            UpdateAim();
            UpdateWeaponPitch();
            UpdateReload();
            UpdateFire();
            UpdateEffects();

            if (!isReloading && energyRegenPerSecond > 0f)
            {
                currentEnergy = Mathf.Min(maxEnergy, currentEnergy + energyRegenPerSecond * Time.deltaTime);
            }
        }

        /// <summary>Запускает перезарядку (можно вызвать из обучения или GameManager).</summary>
        public void StartReload()
        {
            if (isReloading || currentEnergy >= maxEnergy)
            {
                return;
            }

            isReloading = true;
            reloadTimer = reloadDuration;
            SetAimState(false);
            PlaySound(reloadClip);
        }

        private void UpdateAim()
        {
            // В прицеле нельзя перезаряжаться
            SetAimState(input.AimHeld && !isReloading);
        }

        private void SetAimState(bool aiming)
        {
            if (currentAimState == aiming)
            {
                return;
            }

            currentAimState = aiming;
            if (cameraLook != null)
            {
                cameraLook.SetAiming(aiming);
            }
        }

        private void UpdateWeaponPitch()
        {
            if (weaponMount == null || cameraLook == null || cameraLook.CameraTransform == null)
            {
                return;
            }

            // Наклоняем ствол вслед за камерой (в прицеле — полностью, от бедра — частично)
            float pitch = cameraLook.CameraTransform.eulerAngles.x;
            if (pitch > 180f)
            {
                pitch -= 360f;
            }

            float targetPitch = currentAimState ? pitch : pitch * 0.35f;
            Quaternion targetRotation = Quaternion.Euler(targetPitch, 0f, 0f);
            weaponMount.localRotation = Quaternion.Slerp(
                weaponMount.localRotation,
                targetRotation,
                Mathf.Clamp01(12f * Time.deltaTime));
        }

        private void UpdateReload()
        {
            if (!isReloading)
            {
                return;
            }

            reloadTimer -= Time.deltaTime;
            if (reloadTimer <= 0f)
            {
                isReloading = false;
                currentEnergy = maxEnergy;
            }
        }

        private void UpdateFire()
        {
            if (isReloading || Time.time < nextFireTime)
            {
                return;
            }

            bool wantsFire = automatic ? input.FireHeld : input.FirePressed;
            if (!wantsFire)
            {
                return;
            }

            if (currentEnergy < energyPerShot)
            {
                StartReload();
                return;
            }

            currentEnergy -= energyPerShot;
            nextFireTime = Time.time + fireRate;
            FireOnce();

            if (currentEnergy <= 0.001f)
            {
                StartReload();
            }
        }

        /// <summary>Выполняет один выстрел: Raycast из камеры, урон, трассер, вспышка и звук.</summary>
        private void FireOnce()
        {
            Transform view = cameraLook != null && cameraLook.CameraTransform != null
                ? cameraLook.CameraTransform
                : (aimCamera != null ? aimCamera.transform : Camera.main != null ? Camera.main.transform : null);

            if (view == null)
            {
                Debug.LogWarning("[WeaponSystem] Не найдена камера для выстрела.", this);
                return;
            }

            float spread = currentAimState ? aimSpread : hipSpread;
            Vector3 direction = ApplySpread(view.forward, spread);
            Vector3 origin = view.position;

            Vector3 hitPoint = origin + direction * maxRange;
            if (TryRaycast(origin, direction, out RaycastHit hit))
            {
                hitPoint = hit.point;

                // Ищем IDamageable на самом объекте или на родителе (например, на корне монстра)
                IDamageable damageable = hit.collider.GetComponentInParent<IDamageable>();
                if (damageable != null)
                {
                    damageable.TakeDamage(damage, hit.point);
                    SpawnHitVfx(hit.point, hit.normal);
                    PlaySound(hitClip);
                }
            }

            Vector3 muzzlePosition = muzzle != null ? muzzle.position : transform.position;
            ShowTracer(muzzlePosition, hitPoint);
            ShowMuzzleFlash();
            PlaySound(shotClip != null ? shotClip : GetPlaceholderShotClip());
            OnShot?.Invoke();
        }

        /// <summary>
        /// Ищет ближайшее попадание по hitMask, пропуская собственные коллайдеры игрока и оружия.
        /// </summary>
        private bool TryRaycast(Vector3 origin, Vector3 direction, out RaycastHit closest)
        {
            RaycastHit[] hits = Physics.RaycastAll(
                origin,
                direction,
                maxRange,
                hitMask,
                QueryTriggerInteraction.Ignore);

            closest = default;
            bool found = false;
            float bestDistance = maxRange;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider collider = hits[i].collider;
                if (collider == null || collider.transform.IsChildOf(transform.root))
                {
                    continue;
                }

                if (hits[i].distance < bestDistance)
                {
                    bestDistance = hits[i].distance;
                    closest = hits[i];
                    found = true;
                }
            }

            return found;
        }

        /// <summary>Добавляет случайный разброс в пределах конуса вокруг направления взгляда.</summary>
        private static Vector3 ApplySpread(Vector3 forward, float spreadDegrees)
        {
            if (spreadDegrees <= 0f)
            {
                return forward.normalized;
            }

            Quaternion rotation = Quaternion.LookRotation(forward.normalized, Vector3.up);
            rotation *= Quaternion.Euler(
                Random.Range(-spreadDegrees, spreadDegrees),
                Random.Range(-spreadDegrees, spreadDegrees),
                0f);

            return rotation * Vector3.forward;
        }

        private void ShowTracer(Vector3 from, Vector3 to)
        {
            if (tracer == null)
            {
                return;
            }

            tracer.SetPosition(0, from);
            tracer.SetPosition(1, to);
            tracer.gameObject.SetActive(true);
            tracerTimer = tracerDuration;
        }

        private void ShowMuzzleFlash()
        {
            if (muzzleFlash != null)
            {
                muzzleFlash.Play();
            }

            if (flashLight != null)
            {
                flashLight.transform.position = muzzle != null ? muzzle.position : transform.position;
                flashLight.intensity = 3f;
                flashTimer = 0.05f;
            }
        }

        private void SpawnHitVfx(Vector3 point, Vector3 normal)
        {
            if (hitVfx != null)
            {
                ParticleSystem ps = Instantiate(hitVfx, point, Quaternion.LookRotation(normal));
                ps.Play();
                Destroy(ps.gameObject, ps.main.duration + 0.2f);
            }
            else if (hitLight != null)
            {
                // Процедурная вспышка-искра без крови, если VFX-префаб не назначен
                hitLight.transform.position = point + normal * 0.05f;
                hitLight.intensity = 2.5f;
                hitLightTimer = 0.08f;
            }
        }

        private void UpdateEffects()
        {
            if (tracerTimer > 0f)
            {
                tracerTimer -= Time.deltaTime;
                if (tracerTimer <= 0f && tracer != null)
                {
                    tracer.gameObject.SetActive(false);
                }
            }

            if (flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                if (flashTimer <= 0f && flashLight != null)
                {
                    flashLight.intensity = 0f;
                }
            }

            if (hitLightTimer > 0f)
            {
                hitLightTimer -= Time.deltaTime;
                if (hitLightTimer <= 0f && hitLight != null)
                {
                    hitLight.intensity = 0f;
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

        /// <summary>Если в проекте нет аудиоклипов, генерирует короткий шумовой импульс-заглушку.</summary>
        private AudioClip GetPlaceholderShotClip()
        {
            if (placeholderShotClip != null)
            {
                return placeholderShotClip;
            }

            int sampleRate = 22050;
            int sampleCount = (int)(sampleRate * 0.12f);
            float[] samples = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleCount;
                float decay = Mathf.Pow(1f - t, 3f);
                samples[i] = (Random.value * 2f - 1f) * decay * 0.6f;
            }

            placeholderShotClip = AudioClip.Create("PlaceholderImpulseShot", sampleCount, 1, sampleRate, false);
            placeholderShotClip.SetData(samples, 0);
            return placeholderShotClip;
        }

        private void EnsureWeaponVisual()
        {
            if (weaponMount == null)
            {
                return;
            }

            if (muzzle == null)
            {
                Transform existing = weaponMount.Find("Muzzle");
                if (existing != null)
                {
                    muzzle = existing;
                }
            }

            // Если модель оружия ещё не привязана, ставим простую заглушку, чтобы можно было тестировать бой
            if (weaponMount.childCount == 0 && createPlaceholderIfEmpty)
            {
                GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                body.name = "WeaponPlaceholder";
                body.transform.SetParent(weaponMount, false);
                body.transform.localPosition = new Vector3(0f, 0f, 0.25f);
                body.transform.localScale = new Vector3(0.08f, 0.1f, 0.55f);
                Collider collider = body.GetComponent<Collider>();
                if (collider != null)
                {
                    Destroy(collider);
                }

                GameObject muzzleObject = new GameObject("Muzzle");
                muzzleObject.transform.SetParent(weaponMount, false);
                muzzleObject.transform.localPosition = new Vector3(0f, 0f, 0.55f);
                muzzle = muzzleObject.transform;
            }

            if (muzzle == null)
            {
                // Префаб есть, но точка дула не отмечена — ставим её перед стволом по умолчанию
                GameObject muzzleObject = new GameObject("Muzzle");
                muzzleObject.transform.SetParent(weaponMount, false);
                muzzleObject.transform.localPosition = new Vector3(0f, 0.05f, 0.6f);
                muzzle = muzzleObject.transform;
            }
        }

        private void SetupTracer()
        {
            GameObject tracerObject = new GameObject("WeaponTracer");
            tracerObject.SetActive(false);
            tracer = tracerObject.AddComponent<LineRenderer>();
            tracer.useWorldSpace = true;
            tracer.positionCount = 2;
            tracer.startWidth = 0.035f;
            tracer.endWidth = 0.015f;
            tracer.startColor = tracerColor;
            tracer.endColor = tracerColor;

            // URP-совместимый неосвещённый шейдер с запасными вариантами
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Sprites/Default")
                ?? Shader.Find("Unlit/Color");
            if (shader != null)
            {
                Material material = new Material(shader);
                if (material.HasProperty("_BaseColor"))
                {
                    material.SetColor("_BaseColor", tracerColor);
                }
                else
                {
                    material.color = tracerColor;
                }
                tracer.material = material;
            }
        }

        private void SetupAudio()
        {
            audioSource = GetComponentInParent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f;
            }
        }

        private void SetupFlashLights()
        {
            // Вспышки живут в отдельных дочерних объектах: не конфликтуют с уже
            // наличием Light на корне игрока и не дают NullReferenceException.
            flashLight = GetOrCreateFlashLight("WeaponMuzzleFlashLight", 4f);
            hitLight = GetOrCreateFlashLight("WeaponHitSparkLight", 2.5f);
        }

        private Light GetOrCreateFlashLight(string childName, float lightRange)
        {
            Transform existing = transform.Find(childName);
            GameObject lightObject;
            if (existing != null)
            {
                lightObject = existing.gameObject;
            }
            else
            {
                lightObject = new GameObject(childName);
                lightObject.transform.SetParent(transform, false);
            }

            Light light = lightObject.GetComponent<Light>();
            if (light == null)
            {
                light = lightObject.AddComponent<Light>();
            }

            if (light == null)
            {
                return null;
            }

            light.type = LightType.Point;
            light.color = tracerColor;
            light.range = lightRange;
            light.intensity = 0f;
            return light;
        }
    }
}
