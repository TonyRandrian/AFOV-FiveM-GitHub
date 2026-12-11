using static CitizenFX.Core.Native.API;

namespace metabolism.Client.Animations
{
    public class AnimationGuard
    {
        public bool IsAccidentPlaying { get; set; }


        public bool IsSafeToPlay(int ped)
        {
            return !IsPedInAnyVehicle(ped, false)
                && !IsPedFalling(ped)
                && !IsPedRagdoll(ped)
                && !IsPedClimbing(ped)
                && !IsPedSwimming(ped)
                && !IsEntityDead(ped)
                && !IsAccidentPlaying;
        }
    }
}
