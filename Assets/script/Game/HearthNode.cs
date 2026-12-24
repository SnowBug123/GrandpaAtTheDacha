using System;
using UnityEngine;

namespace FPS
{
    /// <summary>
    /// Очаг (узел цели по ТЗ): активируется после зачистки волны,
    /// подсвечивает проход/ворота и служит контрольной точкой.
    /// Символ очага — светящийся кристалл/колонна, без крови.
    /// </summary>
    [DisallowMultipleComponent]
    public class HearthNode : MonoBehaviour
    {
        [Header("Очаг")]
        [Tooltip("Имя очага для UI/подсказок.")]
        [SerializeField] private string hearthName = "Очаг";

        [Tooltip("Объект прохода/ворот, который открывается при активации (можно оставить пустым).")]
        [SerializeField] private GameObject gateToOpen;

        [Tooltip("Триггер, который включается при активации (если проход был выключен).")]
        [SerializeField] private Collider gateCollider;

        [Tooltip("Цвет активного очага / подсветки выхода.")]
        [SerializeField] private Color activeColor = new Color(1f, 0.72f, 0.28f, 1f);

        [Tooltip("Радиус триггера активации игроком, м.")]
        [SerializeField] private float activationRadius = 2.5f;

        [Tooltip("Создать видимый символ очага (светящийся столб) и триггер, если их нет.")]
        [SerializeField] private bool createVisualAndTrigger = true;

        [Tooltip("Делать ли этот очаг контрольной точкой при активации.")]
        [SerializeField] private bool updateCheckpointOnActivate = true;

        private Light hearthLight;
        private Collider trigger;
        private bool isActive;

        /// <summary>Имя очага.</summary>
        public string HearthName => hearthName;

        /// <summary>Активирован ли очаг.</summary>
        public bool IsActive => isActive;

        /// <summary>Вызывается при активации очага (для GameManager / счёта).</summary>
        public static event Action<HearthNode> AnyHearthActivated;

        private void Awake()
        {
            if (createVisualAndTrigger)
            {
                EnsureVisual();
                EnsureTrigger();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (isActive || other == null || !other.transform.IsChildOf(FindPlayerRoot()))
            {
                return;
            }

            if (Vector3.Distance(transform.position, other.transform.position) > activationRadius + 1f)
            {
                return;
            }

            Activate();
        }

        /// <summary>Активирует очаг: открывает проход, подсвечивает выход, обновляет контрольную точку.</summary>
        public void Activate()
        {
            if (isActive)
            {
                return;
            }

            isActive = true;

            if (hearthLight != null)
            {
                hearthLight.color = activeColor;
                hearthLight.intensity = 3.5f;
                hearthLight.range = 7f;
            }

            if (gateToOpen != null)
            {
                gateToOpen.SetActive(false);
            }

            if (gateCollider != null)
            {
                gateCollider.enabled = false;
            }

            if (updateCheckpointOnActivate)
            {
                GameManager manager = FindAnyObjectByType<GameManager>();
                if (manager != null)
                {
                    manager.SetCheckpoint(transform.position + Vector3.back * 1.5f);
                }
            }

            AnyHearthActivated?.Invoke(this);
        }

        private void EnsureVisual()
        {
            hearthLight = GetComponentInChildren<Light>();
            if (hearthLight != null)
            {
                return;
            }

            GameObject symbol = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            symbol.name = "HearthSymbol";
            symbol.transform.SetParent(transform, false);
            symbol.transform.localPosition = Vector3.up * 0.9f;
            symbol.transform.localScale = new Vector3(0.35f, 1.8f, 0.35f);

            Collider collider = symbol.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            if (shader != null)
            {
                Material material = new Material(shader);
                if (material.HasProperty("_BaseColor"))
                {
                    material.SetColor("_BaseColor", activeColor);
                }
                else
                {
                    material.color = activeColor;
                }
                symbol.GetComponent<Renderer>().material = material;
            }

            GameObject lightObject = new GameObject("HearthLight");
            lightObject.transform.SetParent(transform, false);
            lightObject.transform.localPosition = Vector3.up * 1.9f;
            hearthLight = lightObject.AddComponent<Light>();
            hearthLight.type = LightType.Point;
            hearthLight.color = activeColor;
            hearthLight.range = 7f;
            hearthLight.intensity = 3.5f;
        }

        private void EnsureTrigger()
        {
            trigger = GetComponent<Collider>();
            if (trigger == null)
            {
                SphereCollider sphere = gameObject.AddComponent<SphereCollider>();
                sphere.isTrigger = true;
                sphere.radius = activationRadius;
                trigger = sphere;
            }
            else
            {
                trigger.isTrigger = true;
            }
        }

        private static Transform FindPlayerRoot()
        {
            GameObject tagged = GameObject.FindWithTag("Player");
            if (tagged != null)
            {
                return tagged.transform;
            }

            PlayerController controller = FindAnyObjectByType<PlayerController>();
            return controller != null ? controller.transform : null;
        }
    }
}
