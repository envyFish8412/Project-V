using Unity.FPS.Game;
using UnityEngine;

namespace Unity.FPS.Gameplay
{
    public class AmmoPickup : Pickup
    {
        [Tooltip("Weapon those bullets are for (leave empty to refill the active finite-magazine weapon)")]
        public WeaponController Weapon;

        [Tooltip("Number of spare magazines granted when the target weapon uses finite magazines")]
        [Min(1)] public int MagazineCount = 1;

        [Tooltip("Number of bullets the player gets (legacy physical bullets mode)")]
        public int BulletCount = 30;

        protected override void OnPicked(PlayerCharacterController byPlayer)
        {
            PlayerWeaponsManager playerWeaponsManager = byPlayer.GetComponent<PlayerWeaponsManager>();
            if (playerWeaponsManager)
            {
                WeaponController weapon = Weapon != null
                    ? playerWeaponsManager.HasWeapon(Weapon)
                    : playerWeaponsManager.GetActiveWeapon();

                if (weapon != null)
                {
                    if (weapon.UseFiniteMagazines)
                    {
                        if (!weapon.AddMagazines(MagazineCount))
                            return;
                    }
                    else
                    {
                        weapon.AddCarriablePhysicalBullets(BulletCount);
                    }

                    AmmoPickupEvent evt = Events.AmmoPickupEvent;
                    evt.Weapon = weapon;
                    EventManager.Broadcast(evt);

                    PlayPickupFeedback();
                    Destroy(gameObject);
                }
            }
        }
    }
}
