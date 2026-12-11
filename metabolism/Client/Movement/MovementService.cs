using CitizenFX.Core;
using metabolism.Shared;
using System;
using System.Threading.Tasks;
using static CitizenFX.Core.Native.API;

namespace metabolism.Client.Movement
{
    // Action restrictions (sprint, jump, aim...), movement speed, climbing and walk style (clipset)
    public class MovementService
    {
        private const float SlowMovementRate = 0.75f;
        private const float ClimbBlockThreshold = 0.5f;

        private ActionRestriction _restrictions = ActionRestriction.NONE;
        private float _movementSpeedMultiplier = 1f;
        private string _currentClipset = null;


        public void OnRestrictionsUpdated(int restrictions)
        {
            _restrictions = (ActionRestriction)restrictions;
        }

        public void OnMovementSpeedUpdated(float multiplier)
        {
            _movementSpeedMultiplier = Math.Max(0f, Math.Min(1f, multiplier));
        }

        public async void OnMovementClipsetUpdated(string clipset)
        {
            if (clipset == _currentClipset)
                return;

            int ped = PlayerPedId();

            if (string.IsNullOrEmpty(clipset))
            {
                ResetPedMovementClipset(ped, 0f);
            }
            else
            {
                RequestClipSet(clipset);

                int attempts = 0;
                while (!HasClipSetLoaded(clipset) && attempts < 100)
                {
                    await BaseScript.Delay(10);
                    attempts++;
                }

                if (HasClipSetLoaded(clipset))
                {
                    SetPedMovementClipset(ped, clipset, 1f);
                }
            }

            _currentClipset = clipset;
        }

        // forgets the current walk style (death, respawn): the server will send it again
        public void ResetClipset()
        {
            _currentClipset = null;
        }

        // every frame: the disabled controls and the move rate only last one frame
        public Task OnTick()
        {
            int ped = PlayerPedId();

            if (_restrictions.HasFlag(ActionRestriction.NO_SPRINT))
            {
                DisableControlAction(0, 21, true);
            }

            if (_restrictions.HasFlag(ActionRestriction.NO_JUMP))
                DisableControlAction(0, 22, true);

            if (_restrictions.HasFlag(ActionRestriction.NO_WALK))
            {
                DisableControlAction(0, 30, true);
                DisableControlAction(0, 31, true);
            }

            if (_restrictions.HasFlag(ActionRestriction.NO_AIM))
                DisableControlAction(0, 25, true);

            if (_restrictions.HasFlag(ActionRestriction.NO_FIRE))
            {
                DisableControlAction(0, 24, true);
                DisableControlAction(0, 257, true);
            }

            // global movement speed: applied every frame (the native resets each frame)
            float moveRate = _movementSpeedMultiplier;

            if (_restrictions.HasFlag(ActionRestriction.SLOW_MOVEMENT))
                moveRate = Math.Min(moveRate, SlowMovementRate);

            SetPedMoveRateOverride(ped, moveRate);
            ApplyClimbBlock(ped, moveRate);

            return Task.FromResult(0);
        }

        private void ApplyClimbBlock(int ped, float moveRate)
        {
            bool tooWeak = moveRate < ClimbBlockThreshold;

            // reset flags only last one frame: they must be set every frame
            if (tooWeak)
            {
                SetPedResetFlag(ped, 47, true);  // DisablePlayerVaulting (climb / vault)
                SetPedResetFlag(ped, 102, true); // DisablePlayerAutoVaulting
            }

            // config flag persists on the ped: set it both ways
            SetPedConfigFlag(ped, 146, tooWeak); // DisableLadderClimbing
        }
    }
}