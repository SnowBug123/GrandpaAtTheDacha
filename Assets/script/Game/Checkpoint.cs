using System;
using UnityEngine;

namespace FPS
{
    /// <summary>
    /// Контрольная точка: при входе игрока сохраняет позицию для респауна.
    /// Визуальный маркер — спокойный светящийся столбик (без крови).
    /// </summary>
    [DisallowMultipleComponent]
    public class Checkpoint : MonoBehaviour
    {
        [Tooltip("Имя контрольной точки.")]
        [SerializeField] private string checkpointName = "Контрольная точка";

        [Tooltip("Радиус триггера, м.")]
        [SerializeField] private float radius = 2f;

        [Tooltip("Создать триггер и подсветку, если их нет.")]
        [SerializeField] private bool createVisualAndTrigger = true;

        private bool wasReached;

        /// <summary>Имя точки.</summary>
        public string CheckpointName => checkpointName;

        /// <summary>Вызывается при первом достижении контрольной точки.</summary>
        public static event Action<Checkpoint> AnyCheckpointReached;

        private void Awake()
        {
            if (!createVisualAndTrigger)
            {
                return;
            }

            Collider collider = GetComponent<Collider>();
            if (collider == null)
            {
                SphereCollider sphere = gameObject.AddComponent<SphereCollider>();
                sphere.isTrigger = true;
                sphere.radius = radius;
            }
            else
            {
                collider.isTrigger = true;
            }

            if (GetComponentInChildren<Light>() == null)
            {
                GameObject beacon = new GameObject("CheckpointLight");
                beacon.transform.SetParent(transform, false);
                beacon.transform.localPosition = Vector3.up * 1.4f;
                Light light = beacon.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(0.4f, 0.8f, 1f, 1f);
                light.range = 4f;
                light.intensity = 1.2f;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (wasReached || other == null)
            {
                return;
            }

            Transform playerRoot = FindPlayerRoot();
            if (playerRoot == null || !other.transform.IsChildOf(playerRoot))
            {
                return;
            }

            wasReached = true;
            GameManager manager = FindAnyObjectByType<GameManager>();
            if (manager != null)
            {
                manager.SetCheckpoint(transform.position);
            }

            AnyCheckpointReached?.Invoke(this);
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
