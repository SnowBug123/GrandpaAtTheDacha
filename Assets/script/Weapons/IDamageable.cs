using UnityEngine;

namespace FPS
{
    /// <summary>
    /// Контракт для объектов, которым можно нанести урон: монстры, мишени, разрушаемые очаги.
    /// Реализуется в EnemyAI на ШАГЕ 3. Крови и расчленения нет — только искры/индикаторы.
    /// </summary>
    public interface IDamageable
    {
        /// <summary>
        /// Нанести урон в точку попадания луча.
        /// </summary>
        /// <param name="amount">Величина урона.</param>
        /// <param name="hitPoint">Мировая точка попадания (для VFX/искр).</param>
        void TakeDamage(float amount, Vector3 hitPoint);
    }
}
