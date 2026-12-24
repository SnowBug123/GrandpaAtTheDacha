using UnityEngine;
using UnityEngine.UI;

namespace FPS
{
    [DisallowMultipleComponent]
    public class HUDController : MonoBehaviour
    {
        [Header("Цвета")]
        [SerializeField] private Color energyColor = new Color(1f, 0.78f, 0.3f, 1f);
        [SerializeField] private Color healthColor = new Color(0.35f, 0.9f, 0.65f, 1f);
        [SerializeField] private Color crosshairColor = new Color(1f, 1f, 1f, 0.9f);

        [Tooltip("Создать Canvas и элементы HUD при старте, если их ещё нет.")]
        [SerializeField] private bool createHudAutomatically = true;

        private Canvas canvas;
        private Image crosshairHorizontal;
        private Image crosshairVertical;
        private Image energyFill;
        private Image healthFill;
        private Text energyText;
        private Text healthText;
        private Text targetText;
        private Text statusText;
        private Text hintText;
        private Text waveText;
        private Text resultText;

        private WeaponSystem weapon;
        private PlayerHealth playerHealth;
        private EnemyAI currentTarget;

        private void Start()
        {
            ResolveReferences();
            if (createHudAutomatically)
            {
                BuildHud();
            }
        }

        private void Update()
        {
            if (weapon == null)
            {
                ResolveReferences();
            }

            UpdateBars();
            UpdateCrosshair();
            UpdateTarget();
        }

        private void ResolveReferences()
        {
            if (weapon == null)
            {
                weapon = FindAnyObjectByType<WeaponSystem>();
            }

            if (playerHealth == null)
            {
                playerHealth = FindAnyObjectByType<PlayerHealth>();
            }
        }

        private void UpdateBars()
        {
            if (weapon != null)
            {
                float ratio = weapon.MaxEnergy > 0f ? weapon.CurrentEnergy / weapon.MaxEnergy : 0f;
                if (energyFill != null)
                {
                    energyFill.fillAmount = Mathf.Clamp01(ratio);
                    energyFill.color = weapon.IsReloading ? Color.white : energyColor;
                }

                if (energyText != null)
                {
                    energyText.text = weapon.IsReloading
                        ? "ЭНЕРГИЯ: ПЕРЕЗАРЯДКА..."
                        : "ЭНЕРГИЯ: " + Mathf.CeilToInt(weapon.CurrentEnergy) + " / " + Mathf.CeilToInt(weapon.MaxEnergy);
                }
            }

            if (playerHealth != null)
            {
                float ratio = playerHealth.MaxHealth > 0f ? playerHealth.CurrentHealth / playerHealth.MaxHealth : 0f;
                if (healthFill != null)
                {
                    healthFill.fillAmount = Mathf.Clamp01(ratio);
                }

                if (healthText != null)
                {
                    healthText.text = "ЗДОРОВЬЕ: " + Mathf.CeilToInt(playerHealth.CurrentHealth) + " / " + Mathf.CeilToInt(playerHealth.MaxHealth);
                }
            }
        }

        private void UpdateCrosshair()
        {
            if (crosshairHorizontal == null || crosshairVertical == null)
            {
                return;
            }

            bool aiming = weapon != null && weapon.CurrentAimState;
            float scale = aiming ? 0.55f : 1f;
            crosshairHorizontal.rectTransform.localScale = new Vector3(scale, 1f, 1f);
            crosshairVertical.rectTransform.localScale = new Vector3(1f, scale, 1f);
        }

        private void UpdateTarget()
        {
            EnemyAI best = null;
            float bestDistance = float.MaxValue;

            EnemyAI[] enemies = FindObjectsByType<EnemyAI>(FindObjectsInactive.Exclude);
            PlayerController player = FindAnyObjectByType<PlayerController>();
            Vector3 playerPosition = player != null ? player.transform.position : Vector3.zero;

            for (int i = 0; i < enemies.Length; i++)
            {
                EnemyAI enemy = enemies[i];
                if (enemy == null || enemy.State == EnemyState.Dead)
                {
                    continue;
                }

                float distance = Vector3.Distance(playerPosition, enemy.transform.position);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = enemy;
                }
            }

            if (best != currentTarget)
            {
                if (currentTarget != null)
                {
                    currentTarget.SetHighlighted(false);
                }

                currentTarget = best;
                if (currentTarget != null)
                {
                    currentTarget.SetHighlighted(true);
                }
            }

            if (targetText != null)
            {
                targetText.text = best != null
                    ? "ЦЕЛЬ: " + Mathf.CeilToInt(best.Health) + " / " + Mathf.CeilToInt(best.MaxHealth) + "  (" + Mathf.RoundToInt(bestDistance) + " м)"
                    : "ЦЕЛЬ: нет";
            }
        }

        public void SetHint(string text)
        {
            if (hintText != null)
            {
                hintText.text = text ?? string.Empty;
            }
        }

        public void SetWaveInfo(string text)
        {
            if (waveText != null)
            {
                waveText.text = text;
            }
        }

        public void SetStatus(string text)
        {
            if (statusText != null)
            {
                statusText.text = text;
            }
        }

        public void SetResult(string text)
        {
            if (resultText != null)
            {
                resultText.text = text ?? string.Empty;
                resultText.gameObject.SetActive(!string.IsNullOrEmpty(text));
            }
        }

        private void BuildHud()
        {
            canvas = GetComponentInChildren<Canvas>();
            if (canvas == null)
            {
                GameObject canvasObject = new GameObject("FPS_HUD_Canvas");
                canvasObject.transform.SetParent(transform, false);
                canvas = canvasObject.AddComponent<Canvas>();
            }

            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null)
            {
                scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            }

            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            // Прицел
            crosshairHorizontal = CreateImage("Crosshair_H", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(26f, 3f), Vector2.zero, crosshairColor);
            crosshairVertical = CreateImage("Crosshair_V", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(3f, 26f), Vector2.zero, crosshairColor);

            // Левый нижний угол: здоровье деда (отступ 60 слева)
            CreateImage("Health_BG", new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(360f, 20f), new Vector2(240f, 90f), new Color(0f, 0f, 0f, 0.55f));
            healthFill = CreateFilledImage("Health_Fill", new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(360f, 20f), new Vector2(240f, 90f), healthColor);
            healthText = CreateText("Health_Text", new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(400f, 36f), new Vector2(240f, 124f), 28, Color.white, TextAnchor.MiddleLeft);

            // Правый нижний угол: энергия (отступ 80 справа)
            CreateImage("Energy_BG", new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(360f, 20f), new Vector2(-260f, 90f), new Color(0f, 0f, 0f, 0.55f));
            energyFill = CreateFilledImage("Energy_Fill", new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(360f, 20f), new Vector2(-260f, 90f), energyColor);
            energyText = CreateText("Energy_Text", new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(420f, 36f), new Vector2(-280f, 124f), 28, Color.white, TextAnchor.MiddleRight);

            // Левый верхний угол: волна/статус с отступом 60
            waveText = CreateText("Wave_Text", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(800f, 44f), new Vector2(440f, -44f), 32, Color.white, TextAnchor.UpperLeft);
            statusText = CreateText("Status_Text", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(800f, 40f), new Vector2(440f, -92f), 28, new Color(1f, 0.85f, 0.55f), TextAnchor.UpperLeft);

            // Правый верхний угол: цель (отступ 60 справа)
            targetText = CreateText("Target_Text", new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(640f, 44f), new Vector2(-380f, -44f), 32, new Color(1f, 0.6f, 0.35f), TextAnchor.UpperRight);

            // Центр снизу: подсказка обучения
            hintText = CreateText("Hint_Text", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(1400f, 60f), new Vector2(0f, 200f), 42, Color.white, TextAnchor.MiddleCenter);

            // Крупный результат
            resultText = CreateText("Result_Text", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(1400f, 180f), Vector2.zero, 72, Color.white, TextAnchor.MiddleCenter);
            resultText.gameObject.SetActive(false);
        }

        private Image CreateImage(string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 size, Vector2 offset, Color color)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(canvas.transform, false);
            Image image = obj.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;

            RectTransform rect = image.rectTransform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = offset;
            return image;
        }

        private Image CreateFilledImage(string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 size, Vector2 offset, Color color)
        {
            Image image = CreateImage(name, anchorMin, anchorMax, size, offset, color);
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            image.fillOrigin = (int)Image.OriginHorizontal.Left;
            image.fillAmount = 1f;
            return image;
        }

        private Text CreateText(string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 size, Vector2 offset,
            int fontSize, Color color, TextAnchor alignment)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(canvas.transform, false);
            Text text = obj.AddComponent<Text>();
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.font = font;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            RectTransform rect = text.rectTransform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = offset;
            return text;
        }
    }
}