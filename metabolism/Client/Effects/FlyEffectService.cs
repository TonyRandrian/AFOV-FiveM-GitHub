using CitizenFX.Core;
using System;
using System.Threading.Tasks;
using static CitizenFX.Core.Native.API;

namespace metabolism.Client.Effects
{
    // Low hygiene: fly swarms around the player, more and bigger as hygiene drops
    public class FlyEffectService
    {
        private const string FlyAsset = "core";
        private const string FlyEffect = "ent_amb_fly_swarm";
        // networked = other players see the flies too (set to false to test locally only)
        private static readonly bool NetworkedFlies = true;
        // one swarm per stage: intensity above which it appears, and its offset on the ped (side, front, height)
        private static readonly float[] FlyStageThresholds = { 0f, 0f, 0.2f, 0.35f, 0.5f, 0.65f, 0.8f, 0.9f };
        private static readonly float[,] FlyOffsets =
        {
            { 0f, 0f, 0.7f },
            { 0.2f, 0.1f, 0.5f },
            { -0.2f, 0.1f, 0.5f },
            { 0f, -0.2f, 0.4f },
            { 0.25f, -0.1f, 0.2f },
            { -0.25f, -0.1f, 0.2f },
            { 0f, 0.2f, 0.2f },
            { 0f, 0f, 0.9f }
        };
        private const float FlyBaseScale = 0.8f;
        private const float FlyExtraScale = 0.5f;

        private readonly int[] _flyHandles = new int[FlyStageThresholds.Length];
        private float _flyIntensity = 0f;
        private int _flyPed = 0;


        public void OnFlyEffectUpdated(float intensity)
        {
            _flyIntensity = Math.Max(0f, Math.Min(1f, intensity));
        }

        public void Reset()
        {
            _flyIntensity = 0f;
            StopFlies();
        }

        public async Task OnTick()
        {
            await BaseScript.Delay(500);

            int ped = PlayerPedId();

            // new ped (respawn, model change): the swarms were attached to the old one
            if (ped != _flyPed)
            {
                StopFlies();
                _flyPed = ped;
            }

            if (_flyIntensity <= 0f || IsEntityDead(ped))
            {
                StopFlies();
                return;
            }

            if (!await LoadFlyAsset())
                return;

            // swarms get bigger as hygiene drops
            float scale = FlyBaseScale + FlyExtraScale * _flyIntensity;

            for (int i = 0; i < _flyHandles.Length; i++)
            {
                bool wanted = _flyIntensity > FlyStageThresholds[i];
                bool running = _flyHandles[i] != 0 && DoesParticleFxLoopedExist(_flyHandles[i]);

                if (wanted && !running)
                {
                    _flyHandles[i] = StartFlySwarm(ped, i, scale);
                }
                else if (!wanted && running)
                {
                    StopParticleFxLooped(_flyHandles[i], false);
                    _flyHandles[i] = 0;
                }
                else if (running)
                {
                    SetParticleFxLoopedScale(_flyHandles[i], scale);
                }
            }
        }

        private void StopFlies()
        {
            for (int i = 0; i < _flyHandles.Length; i++)
            {
                if (_flyHandles[i] != 0 && DoesParticleFxLoopedExist(_flyHandles[i]))
                    StopParticleFxLooped(_flyHandles[i], false);

                _flyHandles[i] = 0;
            }
        }

        private async Task<bool> LoadFlyAsset()
        {
            if (HasNamedPtfxAssetLoaded(FlyAsset))
                return true;

            RequestNamedPtfxAsset(FlyAsset);

            int attempts = 0;
            while (!HasNamedPtfxAssetLoaded(FlyAsset) && attempts < 100)
            {
                await BaseScript.Delay(10);
                attempts++;
            }

            return HasNamedPtfxAssetLoaded(FlyAsset);
        }

        private int StartFlySwarm(int ped, int index, float scale)
        {
            float x = FlyOffsets[index, 0];
            float y = FlyOffsets[index, 1];
            float z = FlyOffsets[index, 2];

            UseParticleFxAsset(FlyAsset);

            if (NetworkedFlies)
                return StartNetworkedParticleFxLoopedOnEntity(FlyEffect, ped, x, y, z, 0f, 0f, 0f, scale, false, false, false);

            return StartParticleFxLoopedOnEntity(FlyEffect, ped, x, y, z, 0f, 0f, 0f, scale, false, false, false);
        }
    }
}