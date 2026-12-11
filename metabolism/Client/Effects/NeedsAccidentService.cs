using CitizenFX.Core;
using metabolism.Client.Animations;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using static CitizenFX.Core.Native.API;

namespace metabolism.Client.Effects
{
    // Needs accident: every client shows it on the concerned player (wet trousers + growing puddle),
    // the concerned player also plays the animation (synced to the others by the game)
    public class NeedsAccidentService
    {
        private const float AccidentWetHeight = 1.0f;        // wetness height on the ped, from the feet
        private const int AccidentWetDurationMs = 120000;    // trousers stay wet 2 min, then dry naturally
        private const float AccidentPuddleLifetime = 120f;
        // growing puddle: starts at this fraction of its final size, then spreads until the end of the animation
        private const float AccidentPuddleStartScale = 0.2f;
        private const int AccidentPuddleGrowStepMs = 400;
        private const int AccidentPuddleGrowFallbackMs = 4000; // used if the animation duration can't be read
        private const int AccidentPuddleDecal = 9000;
        private const float AccidentPuddleWidth = 1.0f;
        private const float AccidentPuddleLength = 0.8f;
        private const string AccidentAnimDict = "anim@scripted@ulp_missions@injured_agent@";
        private static readonly AccidentAnimStep[] AccidentAnimSteps =
        {
            new AccidentAnimStep("enter"),
            new AccidentAnimStep("idle", 3000),
            new AccidentAnimStep("exit")
        };

        private readonly AnimationGuard _guard;
        // server id -> wet until (game timer)
        private readonly Dictionary<int, int> _wetPlayers = new Dictionary<int, int>();


        public NeedsAccidentService(AnimationGuard guard)
        {
            _guard = guard;
        }

        public void OnNeedsAccident(string serverIdText)
        {
            if (!int.TryParse(serverIdText, out int serverId))
                return;

            // -1 : that player is not loaded around us: too far to see it anyway
            int player = GetPlayerFromServerId(serverId);
            if (player == -1)
                return;

            int ped = GetPlayerPed(player);
            if (!DoesEntityExist(ped))
                return;

            // yellowish puddle at his feet (decals are local: every client draws its own)
            _ = GrowPuddle(ped);

            // wet trousers, kept wet for a while by OnWetnessTick
            SetPedWetnessHeight(ped, AccidentWetHeight);
            _wetPlayers[serverId] = GetGameTimer() + AccidentWetDurationMs;

            // only the concerned player plays the animation: the game syncs it to the others
            if (serverId == GetPlayerServerId(PlayerId()))
                _ = PlayAccidentAnimation(ped);
        }

        // every 500 ms: keeps the trousers of the concerned players wet until the end of the delay
        public async Task OnWetnessTick()
        {
            await BaseScript.Delay(500);

            if (_wetPlayers.Count == 0)
                return;

            int now = GetGameTimer();

            foreach (int serverId in new List<int>(_wetPlayers.Keys))
            {
                if (now >= _wetPlayers[serverId])
                {
                    _wetPlayers.Remove(serverId);
                    continue;
                }

                int player = GetPlayerFromServerId(serverId);
                if (player == -1)
                    continue;

                int ped = GetPlayerPed(player);
                if (DoesEntityExist(ped))
                    SetPedWetnessHeight(ped, AccidentWetHeight);
            }
        }

        private async Task PlayAccidentAnimation(int ped)
        {
            // in a vehicle, swimming, falling...: no animation (puddle and wet trousers still apply)
            if (_guard.IsAccidentPlaying || !_guard.IsSafeToPlay(ped))
                return;

            if (!await AnimationPlayer.LoadAnimDict(AccidentAnimDict))
                return;

            _guard.IsAccidentPlaying = true;

            try
            {
                foreach (AccidentAnimStep step in AccidentAnimSteps)
                {
                    if (step.LoopMs > 0)
                        await AnimationPlayer.PlayClipLooped(ped, AccidentAnimDict, step.Clip, step.LoopMs);
                    else if (step.Clip != "exit")
                        await AnimationPlayer.PlayClipAndHold(ped, AccidentAnimDict, step.Clip);
                    else
                        await AnimationPlayer.PlayClipAndWait(ped, AccidentAnimDict, step.Clip);
                }
            }
            finally
            {
                // hand control back to the gauge/injury animation system
                _guard.IsAccidentPlaying = false;
            }
        }

        // Puddle centred under the ped, aligned with the direction he faces
        // (a fixed side vector would point every puddle north, whatever the ped's orientation).
        private void GetPuddlePlacement(int ped, out Vector3 position, out float forwardX, out float forwardY)
        {
            position = GetEntityCoords(ped, true);
            float groundZ = 0f;

            if (!GetGroundZFor_3dCoord(position.X, position.Y, position.Z, ref groundZ, false))
                groundZ = position.Z - 1f;

            position.Z = groundZ + 0.05f;

            // GTA forward vector from the heading (degrees)
            double heading = GetEntityHeading(ped) * Math.PI / 180.0;
            forwardX = (float)-Math.Sin(heading);
            forwardY = (float)Math.Cos(heading);
        }

        private int AddPuddleDecal(int decalType, Vector3 position, float forwardX, float forwardY, float width, float length)
        {
            return AddDecal(
                decalType,
                position.X, position.Y, position.Z,
                0f, 0f, -1f,               // projected straight down onto the ground
                forwardX, forwardY, 0f,    // decal orientation follows the ped
                width, length,
                1f, 0.85f, 0.2f, 1f,       // yellowish tint
                AccidentPuddleLifetime,
                false, false, false);
        }

        // A decal can't be resized once placed: the puddle "grows" by replacing it
        // with a slightly bigger one at each step, over the duration of the accident animation.
        private async Task GrowPuddle(int ped)
        {
            // place it where the ped stands when it starts, even if he moves a bit afterwards
            GetPuddlePlacement(ped, out Vector3 position, out float forwardX, out float forwardY);

            int durationMs = AccidentPuddleGrowFallbackMs;

            if (await AnimationPlayer.LoadAnimDict(AccidentAnimDict))
            {
                // the puddle spreads over the whole sequence
                float seconds = 0f;
                foreach (AccidentAnimStep step in AccidentAnimSteps)
                {
                    seconds += step.LoopMs > 0
                        ? step.LoopMs / 1000f
                        : GetAnimDuration(AccidentAnimDict, step.Clip);
                }

                if (seconds > 0f)
                    durationMs = (int)(seconds * 1000f);
            }

            int steps = Math.Max(1, durationMs / AccidentPuddleGrowStepMs);
            int previous = 0;

            for (int i = 1; i <= steps; i++)
            {
                // fast at first, then slower: like a liquid spreading
                float t = (float)i / steps;
                float eased = 1f - (1f - t) * (1f - t);
                float scale = AccidentPuddleStartScale + (1f - AccidentPuddleStartScale) * eased;

                int decal = AddPuddleDecal(
                    AccidentPuddleDecal, position, forwardX, forwardY,
                    AccidentPuddleWidth * scale, AccidentPuddleLength * scale);

                // new one first, then remove the old one: no frame without a puddle
                if (previous != 0)
                    RemoveDecal(previous);

                previous = decal;

                if (i < steps)
                    await BaseScript.Delay(AccidentPuddleGrowStepMs);
            }
        }

        private class AccidentAnimStep
        {
            public string Clip { get; }
            public int LoopMs { get; } // 0 = play the clip once until its end, > 0 = loop it for that long

            public AccidentAnimStep(string clip, int loopMs = 0)
            {
                Clip = clip;
                LoopMs = loopMs;
            }
        }
    }
}