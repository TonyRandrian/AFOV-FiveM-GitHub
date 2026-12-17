using CitizenFX.Core;
using System;
using System.Threading.Tasks;
using static CitizenFX.Core.Native.API;

namespace metabolism.Client.Animations
{
    // Injury / gauge animations sent by the server (rules of animations.json):
    // PERMANENT (looped, e.g. lying on the ground) or PERIODIC (replayed every Interval seconds)
    public class InjuryAnimationService
    {
        private readonly AnimationGuard _guard;

        private string _currentAnimationKey = string.Empty;
        // incremented on every change: the running loops of an older animation stop by themselves
        private int _animationGeneration = 0;
        private string _pendingDictionary = string.Empty;
        private string _pendingAnimation = string.Empty;
        private string _pendingEnterAnimation = string.Empty;
        private string _pendingExitAnimation = string.Empty;
        private string _pendingPlaybackType = string.Empty;
        private int _pendingInterval = 0;
        // the animation couldn't be played (vehicle, ragdoll...): retried when possible
        private bool _isAnimationBlocked = false;
        public bool HasActiveAnimation => !string.IsNullOrEmpty(_pendingDictionary);


        public InjuryAnimationService(AnimationGuard guard)
        {
            _guard = guard;
        }

        public void OnAnimationUpdated(
            string dictionary,
            string animation,
            string enterAnimation,
            string exitAnimation,
            string playbackType,
            int interval)
        {
            string animationName = !string.IsNullOrEmpty(animation)
                ? animation
                : enterAnimation;

            string key = $"{dictionary}:{animationName}:{exitAnimation}:{playbackType}:{interval}";

            if (key == _currentAnimationKey)
                return;

            _currentAnimationKey = key;
            _pendingDictionary = dictionary;
            _pendingAnimation = animation;
            _pendingEnterAnimation = enterAnimation;
            _pendingExitAnimation = exitAnimation;
            _pendingPlaybackType = playbackType;
            _pendingInterval = interval;

            ApplyPendingAnimation();
        }

        // every 100 ms: a PERMANENT animation that was blocked is played as soon as it is possible
        public async Task OnTick()
        {
            await BaseScript.Delay(100);

            int ped = PlayerPedId();

            if (_isAnimationBlocked
                && _pendingPlaybackType == "PERMANENT"
                && _guard.IsSafeToPlay(ped))
            {
                ApplyPendingAnimation();
            }
        }

        // forgets the current animation (death, respawn): the server will send it again
        public void Reset()
        {
            _animationGeneration++;
            _currentAnimationKey = string.Empty;
            _pendingDictionary = string.Empty;
            _pendingAnimation = string.Empty;
            _pendingEnterAnimation = string.Empty;
            _pendingExitAnimation = string.Empty;
            _pendingPlaybackType = string.Empty;
            _pendingInterval = 0;
            _isAnimationBlocked = false;
        }

        private async void ApplyPendingAnimation()
        {
            int generation = ++_animationGeneration;
            int ped = PlayerPedId();

            ClearPedSecondaryTask(ped);

            if (string.IsNullOrEmpty(_pendingDictionary))
            {
                _isAnimationBlocked = false;
                return;
            }

            if (!_guard.IsSafeToPlay(ped))
            {
                _isAnimationBlocked = true;
                return;
            }

            _isAnimationBlocked = false;

            RequestAnimDict(_pendingDictionary);

            int attempts = 0;

            while (!HasAnimDictLoaded(_pendingDictionary) && attempts < 100)
            {
                await BaseScript.Delay(10);
                attempts++;
            }

            if (generation != _animationGeneration)
                return;

            if (!HasAnimDictLoaded(_pendingDictionary))
            {
                Debug.WriteLine($"[Metabolism] Animation dictionary not loaded: {_pendingDictionary}");
                return;
            }

            ped = PlayerPedId();
            string animationName = !string.IsNullOrEmpty(_pendingAnimation)
                ? _pendingAnimation
                : _pendingEnterAnimation;

            if (_pendingPlaybackType == "PERMANENT")
            {
                // optional transition played once before the loop (e.g. collapsing to the ground)
                bool hasTransition = !string.IsNullOrEmpty(_pendingAnimation)
                    && !string.IsNullOrEmpty(_pendingEnterAnimation);

                if (hasTransition)
                {
                    AnimationPlayer.SplitClip(_pendingEnterAnimation, _pendingDictionary, out string enterDictionary, out string enterClip);

                    if (await AnimationPlayer.LoadAnimDict(enterDictionary))
                    {
                        await AnimationPlayer.PlayClipAndHold(ped, enterDictionary, enterClip);

                        // another animation was requested during the transition
                        if (generation != _animationGeneration)
                            return;
                    }
                }

                TaskPlayAnim(
                    ped, _pendingDictionary, animationName,
                    hasTransition ? 2f : 8f, -8f, -1, 1, 0f,   // slower blend after a transition: smoother
                    false, false, false
                );
            }
            else if (_pendingPlaybackType == "PERIODIC")
            {
                _ = RunPeriodicAnimation(
                    generation,
                    _pendingDictionary,
                    _pendingAnimation,
                    _pendingEnterAnimation,
                    _pendingExitAnimation,
                    _pendingInterval
                );
            }
        }

        private async Task RunPeriodicAnimation(
            int generation,
            string dictionary,
            string animation,
            string enterAnimation,
            string exitAnimation,
            int interval)
        {
            int ped = PlayerPedId();

            while (generation == _animationGeneration)
            {
                if (!_guard.IsSafeToPlay(ped))
                {
                    _isAnimationBlocked = true;
                    await BaseScript.Delay(500);
                    continue;
                }

                _isAnimationBlocked = false;

                if (!string.IsNullOrEmpty(enterAnimation))
                {
                    await PlayAndWaitAnimation(
                        ped, dictionary, enterAnimation, generation
                    );
                }

                if (generation != _animationGeneration)
                    break;

                if (!string.IsNullOrEmpty(exitAnimation))
                {
                    await PlayAndWaitAnimation(
                        ped, dictionary, exitAnimation, generation
                    );
                }

                if (generation != _animationGeneration)
                    break;

                if (!string.IsNullOrEmpty(animation))
                {
                    await PlayAndWaitAnimation(
                        ped, dictionary, animation, generation
                    );
                }

                if (generation != _animationGeneration)
                    break;

                await BaseScript.Delay(Math.Max(interval, 1) * 1000);
            }
        }

        private async Task PlayAndWaitAnimation(
            int ped,
            string dictionary,
            string animation,
            int generation)
        {
            TaskPlayAnim(
                ped,
                dictionary,
                animation,
                8f,
                -8f,
                -1,
                0,
                0f,
                false,
                false,
                false
            );

            while (generation == _animationGeneration
                && IsEntityPlayingAnim(ped, dictionary, animation, 3))
            {
                await BaseScript.Delay(100);
            }
        }
    }
}