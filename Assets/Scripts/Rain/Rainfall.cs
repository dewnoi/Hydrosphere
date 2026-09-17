using UnityEngine;

namespace Hydrosphere.Weather
{
    // Holds one rain event. Created when rain starts, discarded when it stops.
    public class Rainfall
    {
        private const float k_MinutesPerHour = 60f;

        public float Intensity { get; }
        public float DurationMinutes { get; }
        public float ElapsedMinutes { get; private set; }
        public float Depth { get; private set; }

        public bool IsFinished => ElapsedMinutes >= DurationMinutes;

        public Rainfall(float intensity, float durationMinutes)
        {
            Intensity = intensity;
            DurationMinutes = durationMinutes;
        }

        // Return the added depth so the manager can keep a running total.
        public float Advance(float minutes)
        {
            // Clamp so the last step never runs past the event duration.
            float step = Mathf.Min(minutes, DurationMinutes - ElapsedMinutes);
            if (step <= 0f)
            {
                return 0f;
            }

            ElapsedMinutes += step;
            float addedDepth = Intensity * (step / k_MinutesPerHour);
            Depth += addedDepth;
            return addedDepth;
        }
    }
}