using System;

namespace Kadenz.Core
{
    /// <summary>Flight of a thrown body under gravity with linear damping (as a rigidbody's linear damping).</summary>
    public static class ThrowArc
    {
        /// <summary>
        /// Distance covered along one axis after <paramref name="time"/> s, starting at speed <paramref name="startSpeed"/>
        /// with constant <paramref name="acceleration"/> (e.g. -gravity) and damping <paramref name="damping"/> (1/s).
        /// </summary>
        public static float Displacement(float startSpeed, float acceleration, float damping, float time)
        {
            if (damping < 1e-6f) return startSpeed * time + 0.5f * acceleration * time * time;
            // In double: for small damping the two terms are large and nearly cancel.
            var k = (double)damping;
            var terminal = acceleration / k;
            var decayed = 1.0 - Math.Exp(-k * time);
            return (float)(terminal * time + (startSpeed - terminal) * decayed / k);
        }

        /// <summary>Speed along one axis after <paramref name="time"/> s; parameters as in <see cref="Displacement"/>.</summary>
        public static float SpeedAt(float startSpeed, float acceleration, float damping, float time)
        {
            if (damping < 1e-6f) return startSpeed + acceleration * time;
            var terminal = acceleration / (double)damping;
            return (float)(terminal + (startSpeed - terminal) * Math.Exp(-(double)damping * time));
        }

        /// <summary>
        /// Start speed along one axis so the body covers <paramref name="displacement"/> in exactly
        /// <paramref name="time"/> s: the inverse of <see cref="Displacement"/>.
        /// </summary>
        public static float StartSpeed(float displacement, float acceleration, float damping, float time)
        {
            if (time <= 0f) throw new ArgumentOutOfRangeException(nameof(time), "flight time must be positive");
            if (damping < 1e-6f) return (displacement - 0.5f * acceleration * time * time) / time;
            var k = (double)damping;
            var terminal = acceleration / k;
            var decayed = 1.0 - Math.Exp(-k * time);
            return (float)((displacement - terminal * time) * k / decayed + terminal);
        }

        /// <summary>Seconds until a body thrown from <paramref name="height"/> m above the floor lands on it.</summary>
        public static float LandingTime(float upSpeed, float height, float gravity, float damping, float maxTime = 5f)
        {
            if (gravity <= 0f) return maxTime;
            const float step = 0.02f;
            var previous = 0f;
            for (var t = step; t <= maxTime; t += step)
            {
                if (height + Displacement(upSpeed, -gravity, damping, t) > 0f)
                {
                    previous = t;
                    continue;
                }
                // Bisect between the last time above the floor and this one.
                float low = previous, high = t;
                for (var i = 0; i < 20; i++)
                {
                    var mid = 0.5f * (low + high);
                    if (height + Displacement(upSpeed, -gravity, damping, mid) > 0f) low = mid;
                    else high = mid;
                }
                return 0.5f * (low + high);
            }
            return maxTime;
        }
    }
}
