using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Drawdown
{
    /// <summary>What a machine has behind its glass, and what it costs. Nothing creeps up on her while she chooses.</summary>
    public class Shop : MonoBehaviour
    {
        const string Enough = "I HAVE ALL I NEED";

        [SerializeField] Menu list;
        [SerializeField] HandLettering beside, has;
        [SerializeField] Purse purse;
        [SerializeField] AudioSource hand;
        [SerializeField] AudioClip no;

        Machine from;
        Armed armed;
        Wounds wounds;
        Ware[] wares = new Ware[0];
        string news = "";

        public Menu List => list;
        public bool IsOpen => list.IsOpen;
        /// <summary>What stands beside the list, and under it.</summary>
        public string Tells => beside.Words;
        public string Has => has.Words;

        void Awake()
        {
            armed = purse.GetComponent<Armed>();
            wounds = purse.GetComponent<Wounds>();
        }

        public void Open(Machine at)
        {
            if (IsOpen) return;
            from = at;
            opened = Time.frameCount;
            news = "";
            Time.timeScale = 0f;
            Fill(null);
        }

        public void Close()
        {
            list.Close();
            Time.timeScale = 1f;
        }

        public void Tick(MenuKeys keys)
        {
            if (Time.frameCount <= opened) return; // the press that woke the machine must not buy anything
            list.Tick(keys);
            if (!IsOpen) return;
            if (keys.Back)
            {
                Close();
                return;
            }
            beside.Words = news != "" ? news : list.Selected < wares.Length ? wares[list.Selected].Tells : "";
            has.Words = purse.Coins == 1 ? "YOU HAVE 1 COIN" : "YOU HAVE " + purse.Coins + " COINS";
            if (list.Selected != asked) news = "";
        }

        int asked, opened;

        void Fill(string on)
        {
            wares = Wares.For(armed).ToArray();
            var rows = new List<Menu.Row>();
            foreach (Ware one in wares) rows.Add(new Menu.Row(one.Name + ", " + one.Price, () => Buy(one)));
            rows.Add(new Menu.Row(Enough, Close));
            list.Open(rows.ToArray());
            if (on != null) list.Select(on);
            asked = list.Selected;
        }

        void Buy(Ware one)
        {
            bool dear = purse.Coins < one.Price;
            if (Wares.Buy(one, purse, armed, wounds))
            {
                if (from != null) from.Pays();
                news = "HERE YOU ARE.";
            }
            else
            {
                hand.PlayOneShot(no);
                news = dear ? "THAT IS " + (one.Price - purse.Coins) + " COINS TOO FEW." : "YOU CANNOT CARRY MORE OF THEM.";
            }
            string said = news;
            Fill(one.Name);
            news = said;
        }
    }
}
