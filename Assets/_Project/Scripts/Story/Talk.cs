using System;
using System.Threading;
using UnityEngine;
using Yarn.Unity;

namespace Drawdown
{
    /// <summary>
    /// Writes a talk on the screen, in Wren's hand. Face to face it waits for her; over the air it goes on by itself while she walks.
    /// </summary>
    public class Talk : DialoguePresenterBase
    {
        const float LettersPerSecond = 52f, Shortest = 1.6f, EachLetter = 0.052f, FadePerSecond = 5f;
        const float NotBefore = 0.2f; // the key that began the talk must not also end its first line

        [SerializeField] CanvasGroup all;
        [SerializeField] HandLettering who, more;
        [SerializeField] HandLettering[] rows = new HandLettering[2], numbers = new HandLettering[3], choices = new HandLettering[3];
        [SerializeField] Color plain = Color.white, chosen = Color.yellow;
        [Tooltip("Face to face she says when to go on.")]
        [SerializeField] bool waits;
        [Tooltip("A walkie-talkie clicks before and after, and hisses in between.")]
        [SerializeField] AudioSource keys, bed;
        [SerializeField] AudioClip pressed, released;

        float shownFor, stays;
        bool onScreen, onAir, hungUp;
        int picked = -1, letters;

        public string Speaker { get; private set; } = "";
        public string Words { get; private set; } = "";
        public string[] Choices { get; private set; } = new string[0];
        public int Selected { get; private set; }
        public bool Choosing => Choices.Length > 0;
        /// <summary>She is looking at something else, a map for instance. It waits until she is back.</summary>
        public bool Quiet { get; set; }
        /// <summary>Somebody begins to say something that takes about so many seconds.</summary>
        public event Action<string, float> Speaks;

        // ---- what Yarn Spinner asks for ----

        public override async YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
        {
            if (hungUp) return;
            string said = line.TextWithoutCharacterName.Text;
            Show(line.CharacterName ?? "", said, Shortest + said.Length * EachLetter);
            await YarnTask.WaitUntil(() => this == null || !onScreen || token.IsNextContentRequested);
        }

        public override async YarnTask<DialogueOption> RunOptionsAsync(DialogueOption[] options, LineCancellationToken token)
        {
            picked = -1;
            Selected = 0;
            shownFor = 0f;
            Choices = Array.ConvertAll(options, o => o.Line.TextWithoutCharacterName.Text.ToUpperInvariant());
            await YarnTask.WaitUntil(() => this == null || picked >= 0 || token.IsNextContentRequested);
            Choices = new string[0];
            return picked >= 0 && picked < options.Length ? options[picked] : null;
        }

        public override YarnTask OnDialogueStartedAsync(CancellationToken token)
        {
            hungUp = false;
            return YarnTask.CompletedTask;
        }

        public override YarnTask OnDialogueCompleteAsync(CancellationToken token)
        {
            if (this != null) Clear();
            return YarnTask.CompletedTask;
        }

        // ---- what everybody else asks for ----

        /// <summary>From now on it comes out of the walkie-talkie.</summary>
        public void PressTheKey()
        {
            onAir = true;
            if (keys == null) return;
            keys.PlayOneShot(pressed);
            bed.Play();
        }

        public void Show(string speaker, string words, float seconds)
        {
            Speaker = speaker.ToUpperInvariant();
            Words = words.ToUpperInvariant();
            who.Words = Speaker;
            string[] parts = Lines.Wrap(Words, Lines.RowLength);
            for (int i = 0; i < rows.Length; i++) rows[i].Words = i < parts.Length ? parts[i] : "";
            letters = Words.Length;
            shownFor = 0f;
            stays = seconds;
            onScreen = true;
            Speaks?.Invoke(Speaker, letters / LettersPerSecond + 0.5f + letters * 0.02f);
        }

        /// <summary>She has read it: first the rest of the line, then the next one.</summary>
        public void Next()
        {
            if (Choosing)
            {
                Pick(Selected);
                return;
            }
            if (!onScreen || shownFor < NotBefore) return;
            if (shownFor * LettersPerSecond < letters) shownFor = letters / LettersPerSecond;
            else onScreen = false;
        }

        public void Select(int by)
        {
            if (Choosing) Selected = (Selected + by + Choices.Length) % Choices.Length;
        }

        public void Pick(int choice)
        {
            if (Choosing && choice >= 0 && choice < Choices.Length && shownFor >= NotBefore) picked = choice;
        }

        /// <summary>In the middle of a sentence. What is left of the talk runs through without a word.</summary>
        public void HangUp()
        {
            hungUp = true;
            Clear();
        }

        public void Clear()
        {
            onScreen = false;
            Speaker = Words = "";
            Choices = new string[0];
            if (onAir && keys != null)
            {
                bed.Stop();
                keys.PlayOneShot(released);
            }
            onAir = false;
        }

        void Update()
        {
            shownFor += Time.deltaTime;
            if (onScreen && !waits && shownFor >= stays) onScreen = false;
            all.alpha = Mathf.MoveTowards(all.alpha, (onScreen || Choosing) && !Quiet ? 1f : 0f, FadePerSecond * Menu.Passing);

            int written = Mathf.FloorToInt(shownFor * LettersPerSecond);
            rows[0].Written = Choosing ? int.MaxValue : written;
            rows[1].Written = Choosing ? int.MaxValue : written - rows[0].Words.Length;
            if (more != null) more.Words = waits && onScreen && !Choosing && written > letters ? "E" : "";
            for (int i = 0; i < choices.Length; i++)
            {
                bool there = i < Choices.Length;
                numbers[i].Words = there ? (i + 1).ToString() : "";
                choices[i].Words = there ? Choices[i] : "";
                choices[i].color = i == Selected ? chosen : plain;
            }
        }
    }
}
