namespace Kadenz.Core
{
    public readonly struct FallConfig
    {
        /// <summary>Time the body shrinks away (falling into the depth).</summary>
        public readonly float ShrinkTime;

        /// <summary>Length of the fade to black and of the fade back in.</summary>
        public readonly float FadeTime;

        /// <summary>Time the screen stays black; the player is moved to the respawn point at its start.</summary>
        public readonly float BlackHold;

        /// <summary>Time the body takes to pop back to full size at the respawn point.</summary>
        public readonly float AppearTime;

        public FallConfig(float shrinkTime, float fadeTime, float blackHold, float appearTime)
        {
            ShrinkTime = shrinkTime;
            FadeTime = fadeTime;
            BlackHold = blackHold;
            AppearTime = appearTime;
        }

        public float TeleportTime => ShrinkTime;
        public float AppearStart => ShrinkTime + BlackHold;
        public float TotalTime => AppearStart + (FadeTime > AppearTime ? FadeTime : AppearTime);
    }

    public readonly struct FallFrame
    {
        /// <summary>Body scale, 1 = normal, 0 = gone.</summary>
        public readonly float BodyScale;

        /// <summary>Black screen overlay, 0 = clear, 1 = black.</summary>
        public readonly float FadeAlpha;

        /// <summary>True in exactly one frame: move the player to the respawn point now.</summary>
        public readonly bool TeleportNow;

        public readonly bool Finished;

        public FallFrame(float bodyScale, float fadeAlpha, bool teleportNow, bool finished)
        {
            BodyScale = bodyScale;
            FadeAlpha = fadeAlpha;
            TeleportNow = teleportNow;
            Finished = finished;
        }
    }

    /// <summary>
    /// Timeline of "fell out of the level": shrink away, fade to black, respawn, fade in and pop back up.
    /// </summary>
    public sealed class FallSequence
    {
        private readonly FallConfig _config;
        private float _elapsed;
        private bool _teleported;

        public FallSequence(FallConfig config)
        {
            _config = config;
        }

        public bool IsActive { get; private set; }

        public void Start()
        {
            IsActive = true;
            _elapsed = 0f;
            _teleported = false;
        }

        public void Stop() => IsActive = false;

        public FallFrame Tick(float deltaTime)
        {
            if (!IsActive) return new FallFrame(1f, 0f, false, true);

            _elapsed += deltaTime;
            var t = _elapsed;
            var teleportNow = false;
            if (!_teleported && t >= _config.TeleportTime)
            {
                _teleported = true;
                teleportNow = true;
            }

            var finished = t >= _config.TotalTime;
            if (finished) IsActive = false;
            return new FallFrame(finished ? 1f : BodyScale(t), finished ? 0f : FadeAlpha(t), teleportNow, finished);
        }

        private float BodyScale(float t)
        {
            if (t < _config.ShrinkTime)
            {
                // Accelerating shrink, like something dropping away from the camera.
                var u = t / _config.ShrinkTime;
                return 1f - u * u;
            }
            if (t < _config.AppearStart || _config.AppearTime <= 0f) return t < _config.AppearStart ? 0f : 1f;
            var v = Clamp01((t - _config.AppearStart) / _config.AppearTime);
            // Ease out with a small overshoot, so the respawn "pops".
            var eased = 1f - (1f - v) * (1f - v);
            return eased + 0.2f * (float)System.Math.Sin(System.Math.PI * v);
        }

        private float FadeAlpha(float t)
        {
            if (_config.FadeTime <= 0f) return t >= _config.TeleportTime && t < _config.AppearStart ? 1f : 0f;
            var fadeOutStart = _config.TeleportTime - _config.FadeTime;
            if (t < fadeOutStart) return 0f;
            if (t < _config.TeleportTime) return (t - fadeOutStart) / _config.FadeTime;
            if (t < _config.AppearStart) return 1f;
            return 1f - Clamp01((t - _config.AppearStart) / _config.FadeTime);
        }

        private static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;
    }
}
