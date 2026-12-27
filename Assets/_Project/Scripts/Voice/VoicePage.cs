using System;
using UnityEngine;

namespace Drawdown
{
    /// <summary>Where the player is asked whether the game may listen, told what it does with that, and can take it back. And the sign that it is listening.</summary>
    public class VoicePage : MonoBehaviour
    {
        const float FadePerSecond = 4f;

        /// <summary>What it says, in this order. It has to stay true.</summary>
        public static readonly string[] Lines =
        {
            "WITH A MICROPHONE, PELL LAKE CAN HEAR YOU.",
            "WHAT YOU SAY OUT LOUD IS SAID THERE TOO. THEY HEAR IT, AND YOUR TAPES KEEP IT.",
            "SOMETHING OUT THERE MAY CALL YOU WITH IT.",
            "",
            "IT IS ONLY LISTENED TO WHILE THIS GAME IS IN FRONT OF YOU.",
            "IT STAYS ON THIS COMPUTER. IT IS NEVER SENT, AND NEVER WRITTEN DOWN.",
            "WHEN THE GAME CLOSES IT IS GONE. NEXT TIME YOU ARE ASKED AGAIN.",
            "THE GAME IS WHOLE WITHOUT IT."
        };

        [SerializeField] Voice voice;
        [SerializeField] Menu menu;
        [SerializeField] CanvasGroup page, sign;
        public const string NoMicrophone = "THERE IS NO MICROPHONE HERE. YOU DO NOT NEED ONE.";
        public static string NotAllowed => Here("YOUR COMPUTER DOES NOT LET IT. ALLOW IT IN ITS SETTINGS, UNDER PRIVACY, MICROPHONE.");

        /// <summary>A phone is not a computer to anybody who holds one.</summary>
        static string Here(string words) => Phone.Here ? words.Replace("COMPUTER", "PHONE") : words;

        [SerializeField] HandLettering state;

        Action afterwards;
        bool shown, asked;

        public Voice Voice => voice;
        public bool IsOpen { get; private set; }
        /// <summary>For the list that leads here.</summary>
        public string Row => voice.On ? "YOUR VOICE  ON" : "YOUR VOICE  OFF";

        void Awake()
        {
            page.alpha = sign.alpha = 0f;
            foreach (var line in page.GetComponentsInChildren<HandLettering>(true))
                if (line.Words != null) line.Words = Here(line.Words);
            Drawdown.Voice.Keen = PlayerPrefs.GetInt("keen", 5);
        }

        /// <param name="whenDone">Back to where the player came from.</param>
        public void Open(Action whenDone)
        {
            IsOpen = true;
            asked = false;
            afterwards = whenDone;
            Offer();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            afterwards?.Invoke();
        }

        /// <summary>No comes first: whoever only presses on has not said yes.</summary>
        void Offer()
        {
            shown = voice.On;
            if (!shown)
                menu.Open(new Menu.Row("NO, LEAVE IT OFF", No), new Menu.Row("YES, LISTEN TO ME", Yes));
            else
                menu.Open(new Menu.Row("GO BACK", Close), new Menu.Row(() => "HOW WELL IT HEARS  " + Drawdown.Voice.Keen, Sharpen), new Menu.Row("STOP LISTENING", () => voice.TurnOff()));
        }

        void No()
        {
            voice.TurnOff();
            Close();
        }

        void Yes()
        {
            asked = true;
            voice.TurnOn();
        }

        static void Sharpen(int by)
        {
            int value = Drawdown.Voice.Keen + by;
            Drawdown.Voice.Keen = value > 10 ? 1 : value < 1 ? 10 : value;
            PlayerPrefs.SetInt("keen", Drawdown.Voice.Keen);
        }

        void Update()
        {
            page.alpha = Mathf.MoveTowards(page.alpha, IsOpen ? 1f : 0f, FadePerSecond * Menu.Passing);
            sign.alpha = Mathf.MoveTowards(sign.alpha, voice.On ? 1f : 0f, FadePerSecond * Menu.Passing);
            if (!IsOpen) return;
            if (shown != voice.On) Offer();
            state.Words = voice.Missing ? NoMicrophone
                : voice.Refused ? NotAllowed
                : voice.On ? "IT IS LISTENING. SAY SOMETHING, AND LOOK UP TO THE RIGHT."
                : asked ? Here("YOUR COMPUTER ASKS YOU, TOO.") : "";
        }
    }
}
