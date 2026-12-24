using UnityEngine;

namespace FPS
{
    /// <summary>
    /// Не даёт камере третьего лица проходить сквозь стены и укрытия.
    /// Делает SphereCast от плеча игрока к желаемой позиции камеры и приближает камеру к препятствию.
    /// Вызывается из MouseLook, поэтому не зависит от порядка выполнения Update.
    /// </summary>
    [DisallowMultipleComponent]
    public class CameraCollision : MonoBehaviour
    {
        [Header("Ссылки")]
        [Tooltip("Корневой объект игрока: его собственные коллайдеры игнорируются при проверке.")]
        [SerializeField] private Transform playerRoot;

        [Header("Проверка препятствий")]
        [Tooltip("Маска слоёв, которые считаются препятствиями. По умолчанию — все, кроме триггеров.")]
        [SerializeField] private LayerMask obstructionMask = ~0;

        /// <summary>Приближена ли камера из-за препятствия.</summary>
        public bool IsColliding { get; private set; }

        private void Awake()
        {
            if (playerRoot == null)
            {
                playerRoot = transform.root;
            }
        }

        /// <summary>
        /// Возвращает скорректированную позицию камеры: если на линии от плеча до камеры
        /// есть препятствие, камера сдвигается перед ним с учётом радиуса сферы.
        /// </summary>
        /// <param name="pivot">Точка вращения орбиты (плечо игрока).</param>
        /// <param name="desiredPosition">Желаемая позиция камеры без учёта стен.</param>
        /// <param name="radius">Радиус сферы для SphereCast.</param>
        /// <param name="minDistance">Минимально допустимая дистанция от игрока.</param>
        public Vector3 Resolve(Vector3 pivot, Vector3 desiredPosition, float radius, float minDistance)
        {
            Vector3 offset = desiredPosition - pivot;
            float distance = offset.magnitude;
            if (distance < 0.001f)
            {
                return desiredPosition;
            }

            Vector3 direction = offset / distance;
            float closestHit = distance;

            // SphereCastAll вместо SphereCast позволяет отфильтровать собственные коллайдеры
            // игрока, не требуя заводить отдельный слой Player
            RaycastHit[] hits = Physics.SphereCastAll(
                pivot,
                radius,
                direction,
                distance,
                obstructionMask,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hits.Length; i++)
            {
                Collider collider = hits[i].collider;
                if (collider == null || collider.transform.IsChildOf(playerRoot))
                {
                    continue;
                }

                if (hits[i].distance < closestHit)
                {
                    closestHit = hits[i].distance;
                }
            }

            IsColliding = closestHit < distance;
            if (!IsColliding)
            {
                return desiredPosition;
            }

            float safeDistance = Mathf.Clamp(closestHit - radius, minDistance, distance);
            return pivot + direction * safeDistance;
        }
    }
}
