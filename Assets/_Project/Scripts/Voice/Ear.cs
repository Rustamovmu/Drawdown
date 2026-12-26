using System;
using UnityEngine;

namespace Drawdown
{
    /// <summary>Something that hears the room the player sits in. Tests bring one that only pretends.</summary>
    public interface IEar
    {
        /// <summary>Samples a second.</summary>
        int Rate { get; }
        /// <summary>Whether there is a microphone at all.</summary>
        bool There { get; }
        /// <summary>Whether the computer allows it.</summary>
        void Ask(Action<bool> answer);
        bool Open();
        void Close();
        /// <summary>Fills in what has been heard since the last time, and says how much that was.</summary>
        int Read(float[] into);
    }

    /// <summary>The player's own microphone. It keeps one second at a time, in memory, and writes over it.</summary>
    public class Ear : IEar
    {
        const int Wanted = 16000;

        AudioClip second;
        int next;

        public int Rate { get; private set; } = Wanted;

        public bool There => Microphone.devices.Length > 0;

        public void Ask(Action<bool> answer)
        {
            if (!There)
            {
                answer(false);
                return;
            }
            // Some computers only ask once it is opened, and then hand out silence until somebody has said yes.
            AsyncOperation asking = Application.RequestUserAuthorization(UserAuthorization.Microphone);
            asking.completed += _ => answer(Application.HasUserAuthorization(UserAuthorization.Microphone));
        }

        public bool Open()
        {
            Close();
            Microphone.GetDeviceCaps(null, out int least, out int most);
            Rate = most == 0 ? Wanted : Mathf.Clamp(Wanted, least, most);
            second = Microphone.Start(null, true, 1, Rate);
            next = 0;
            return second != null;
        }

        public void Close()
        {
            if (second == null) return;
            Microphone.End(null);
            UnityEngine.Object.Destroy(second);
            second = null;
        }

        public int Read(float[] into)
        {
            if (second == null) return 0;
            int waiting = (Microphone.GetPosition(null) - next + second.samples) % second.samples;
            if (waiting < into.Length || !second.GetData(into, next)) return 0;
            next = (next + into.Length) % second.samples;
            return into.Length;
        }
    }
}
