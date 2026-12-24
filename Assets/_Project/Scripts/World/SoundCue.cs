using System;
using UnityEngine;

namespace Drawdown
{
    /// <summary>A sound that means something in the story, such as the dog's bark. The recorder can keep it.</summary>
    [CreateAssetMenu(menuName = "Drawdown/Sound cue")]
    public class SoundCue : ScriptableObject
    {
        [Tooltip("Written on the tape by hand. Capital letters and numbers.")]
        public string label;
        [Tooltip("Different takes of the same sound.")]
        public AudioClip[] clips = new AudioClip[0];
        [Tooltip("How far away it can be heard, in metres.")]
        public float carry = 30f;
        [Tooltip("Which town makes this sound. Played in the other one, where the street is thin, it opens the way.")]
        public Town town = Town.Both;

        /// <summary>The player's own voice. It is never written down.</summary>
        [NonSerialized] public bool spoken;
        /// <summary>Seconds it can be heard for. Nothing if it is one noise and over.</summary>
        [NonSerialized] public float lasts;
    }
}
