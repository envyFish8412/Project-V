using UnityEngine;

namespace Unity.FPS.Game
{
    public interface IProjectileDamageReceiver
    {
        void ReceiveProjectileDamage(float damage, GameObject source);
    }

    public class Damageable : MonoBehaviour
    {
        [Tooltip("Multiplier to apply to the received damage")]
        public float DamageMultiplier = 1f;

        [Range(0, 1)] [Tooltip("Multiplier to apply to self damage")]
        public float SensibilityToSelfdamage = 0.5f;

        public Health Health { get; private set; }

        void Awake()
        {
            // find the health component either at the same level, or higher in the hierarchy
            Health = GetComponent<Health>();
            if (!Health)
            {
                Health = GetComponentInParent<Health>();
            }
        }

        public void InflictDamage(float damage, bool isExplosionDamage, GameObject damageSource)
        {
            if (Health)
            {
                // Ignore friendly fire between different actors of the same affiliation
                if (damageSource != null && damageSource != Health.gameObject)
                {
                    var targetActor = Health.GetComponent<Actor>();
                    var sourceActor = damageSource.GetComponentInParent<Actor>();
                    if (targetActor != null && sourceActor != null && targetActor.Affiliation == sourceActor.Affiliation)
                    {
                        return;
                    }
                }

                var totalDamage = damage;

                // skip the crit multiplier if it's from an explosion
                if (!isExplosionDamage)
                {
                    totalDamage *= DamageMultiplier;
                }

                // potentially reduce damages if inflicted by self
                if (Health.gameObject == damageSource)
                {
                    totalDamage *= SensibilityToSelfdamage;
                }

                // apply the damages
                Health.TakeDamage(totalDamage, damageSource);
            }
        }
    }
}