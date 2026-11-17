using System;
using UnityEngine;

namespace Hydrosphere.Dialogue
{
    [Serializable]
    public class DialogueVoice
    {
        public AudioClip[] Clips;

        [Range(0.5f, 2f)] public float Pitch = 1f;
        // Random around Pitch on every blip.
        [Range(0f, 0.3f)] public float PitchJitter = 0.05f;
        [Range(0f, 1f)] public float Volume = 0.5f;

        // A blip every Min to Max letters.
        [Min(1)] public int MinLettersPerBlip = 2;
        [Min(1)] public int MaxLettersPerBlip = 3;

        [NonSerialized] private int _lastIndex = -1;

        public bool HasClips => Clips != null && Clips.Length > 0;

        public int NextBlipGap()
            => UnityEngine.Random.Range(MinLettersPerBlip, Mathf.Max(MinLettersPerBlip, MaxLettersPerBlip) + 1);

        public float NextPitch()
            => Pitch + UnityEngine.Random.Range(-PitchJitter, PitchJitter);

        public AudioClip NextClip()
        {
            if (!HasClips) return null;

            int index;
            if (Clips.Length > 1 && _lastIndex >= 0)
            {
                index = UnityEngine.Random.Range(0, Clips.Length - 1);
                if (index >= _lastIndex) index++;
            }
            else index = UnityEngine.Random.Range(0, Clips.Length);

            _lastIndex = index;
            return Clips[index];
        }
    }
}
