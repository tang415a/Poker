using System;
using System.Drawing;
using System.Windows.Forms;

namespace Poker
{
    internal class Player
    {
        public string name { get; }
        private int money;
        private CardSet cards;
        private int blindLimit;
        private int betLimit;
        public bool blind { get; private set; }
        private int bet;
        public bool on { get; private set; }
        public int idx { get; }
        private int roundLimit;

        private Label moneyLabel;
        private Label label;
        private PictureBox profile;
        private PictureBox eye;
        private Label focusLabel;
        private Image profileImg;

        public Player(in string n, in int m, PictureBox p, PictureBox e,
                Label l, Label fl, Label ml, in int i)
        {
            name = n;
            money = m;
            idx = i;

            moneyLabel = ml;
            if (moneyLabel != null)
            {
                moneyLabel.Text = money.ToString();
            }

            label = l;
            if (label != null) 
            {
                label.Text = name;
            }

            profile = p;
            if (profile != null)
            {
                profileImg = profile.Image;
            }

            eye = e;

            focusLabel = fl;
            if (focusLabel != null)
                focusLabel.Visible = false;

            Random random = new Random();
            blindLimit = random.Next(Global.blindLimitRange.low, Global.blindLimitRange.high) * 100;
            betLimit = random.Next(Global.betLimitRange.low, Global.betLimitRange.high) * 10000;
            roundLimit = random.Next(Global.roundLimitRange.low, Global.roundLimitRange.high);

            blind = true;
            OpenEyes(false);
            bet = 0;
            on = false;
        }

        public void Start(in CardSet c)
        {
            cards = c;
            cards.Sort();
            blind = true;
            OpenEyes(false);
            if (profile != null)
                profile.Image = profileImg;
            on = true;
            bet = 0;
            BetMoney(Global.initialMoney);
        }

        public string Cards()
        {
            string s = String.Empty;
            foreach (Card c in cards.cards)
            {
                s += c.ToString() + "\r\n";
            }
            return s;
        }

        private static System.Drawing.Bitmap LoadImage(in string image)
        {
            System.Resources.ResourceManager rm = Properties.Resources.ResourceManager;
            System.Drawing.Bitmap myImage = (System.Drawing.Bitmap)rm.GetObject(image);
            return myImage;
        }

        public void ShowCards(PictureBox c1, PictureBox c2, PictureBox c3,
            bool show)
        {
            if (cards == null)
            {
                return;
            }

            var img = LoadImage(show ? cards.cards[0].ToString() : "cardbg");
            if (img != null && c1 != null)
            {
                c1.Image = img;
            }
            img = LoadImage(show ? cards.cards[1].ToString() : "cardbg");
            if (img != null && c2 != null)
            {
                c2.Image = img;
            }
            img = LoadImage(show ? cards.cards[2].ToString() : "cardbg");
            if (img != null && c3 != null)
            {
                c3.Image = img;
            }
        }

        public void Receive(int m)
        {
            money += m;
            if (moneyLabel != null)
            {
                moneyLabel.Text = money.ToString();
            }
        }

        public int GetMoney() {  return money; }

        public int GetBet() {  return bet; }
        public bool GreaterThan(Player rhs)
        {
            return cards.GreaterThan(rhs.cards);
        }

        // true: fight completed
        // false: no player available
        public bool Fight(int currBet, int opponent)
        {
            Player player = opponent < 0 ? 
                Global.GetFighterOtherThan(idx) : Global.players[opponent];
            if (player == null)
            {
                return false;
            }

            string prompt = "PK: " + name + " v.s. " + player.name + " - Winner: ";
            BetMoney(2 * currBet);
            if (GreaterThan(player))
            {
                prompt += name + ".";
                Global.LogText(prompt);
                player.Quit();
            }
            else
            {
                prompt += player.name + ".";
                Global.LogText(prompt);
                Quit();
            }
            if (idx == 0 || player.idx == 0)
                MessageBox.Show(prompt);
            return true;
        }

        public void Focus(bool f)
        {
            if (focusLabel != null)
            {
                focusLabel.Visible = f;
            }
        }

        // assume it is a DuiZi (pair)
        private Rank FindDuiZiRank()
        {
            Rank r = cards.cards[0].rank;
            if (r == cards.cards[1].rank || r == cards.cards[2].rank)
                return r;
            return cards.cards[1].rank;
        }

        enum Action
        {
            ViewOrQuit,
            Follow,
            MoreBet,
            MoreMoreBet,
            PK
        }

        private Action Evaluate(int currBet)
        {
            int moreBet = bet + (blind ? currBet : 2 * currBet);
            if (blind)
            {
                if (moreBet > blindLimit)
                    return Action.ViewOrQuit;
                Random rand = new Random();
                int r = rand.Next(blindLimit);
                if (r > 4 * moreBet)
                    return Action.MoreBet;
                return r > moreBet ? Action.Follow : Action.ViewOrQuit;
            }

            CardSet.Type type = cards.Check();
            if (type < CardSet.Type.Shun)
                return moreBet > betLimit ? (Global.GetRound() > 2 ? Action.PK : Action.Follow)
                                            : Action.MoreMoreBet;

            if (type == CardSet.Type.Shun)
            {
                Rank m = cards.cards[2].rank;
                float scaler = 1F;
                if (m < Rank.Five)
                {
                    scaler = 0.4F;
                }
                else if (m < Rank.Ten)
                {
                    scaler = 0.8F;
                }
                return moreBet > scaler * betLimit ? (Global.GetRound() > 2 ? Action.PK : Action.Follow)
                                                     : Action.MoreMoreBet;
            }

            if (type == CardSet.Type.DuiZi)
            {
                Rank r = FindDuiZiRank();
                // we would like to give up if it is too risky;
                // but if only a few players are playing, give it a shot
                if (r < Rank.Five && moreBet > 0.8 * betLimit)
                {
                    return Global.nPeople > 3 ? Action.ViewOrQuit : Action.PK;
                }

                if (r < Rank.Ten && moreBet > betLimit)
                {
                    return Global.nPeople > 3 ? Action.ViewOrQuit : Action.PK;
                }

                int nRounds = Global.GetRound();
                if (nRounds > roundLimit)
                    return Action.PK;

                if (moreBet > 0.8 * betLimit && nRounds > 2)
                    return Action.PK;

                if (Global.nPeople < 3)
                    return Action.MoreMoreBet;
                if (Global.nPeople < 5)
                    return Action.MoreBet;
                return Action.Follow;
            }

            if (type == CardSet.Type.TwoThreeFive)
            {
                // give it a shot in case the other guy holds BaoZi
                // fortune favors the bold
                if (Global.nPeople < 3 && moreBet < 5 * betLimit)
                    return Global.GetRound() > 2 ? Action.PK : Action.Follow;

                return Action.ViewOrQuit;
            }

            if (cards.cards[2].rank > Rank.King)
            {
                // in case it is too risky
                if (moreBet > 0.6 * betLimit)
                    return Action.ViewOrQuit;

                int nRounds = Global.GetRound();
                if (nRounds > roundLimit)
                    return Action.PK;

                if (Global.nPeople < 3 || nRounds < 3)
                    return Action.Follow;

                return Action.PK;
            }

            if (cards.cards[2].rank == Rank.King)
            {
                if (Global.nPeople > 3 || moreBet > 0.4 * betLimit)
                    return Action.ViewOrQuit;

                int nRounds = Global.GetRound();
                if (nRounds > roundLimit || (nRounds > 2 && moreBet > 0.3 * betLimit))
                    return Action.PK;
                return Action.Follow;
            }

            return Action.ViewOrQuit;
        }

        public void BetMoney(int amount)
        {
            Global.LogText(name + " bet money: " + amount.ToString() + ".");
            money -= amount;
            if (moneyLabel != null)
            {
                moneyLabel.Text = money.ToString();
            }
            bet += amount;
            Global.AddGamble(amount);
        }

        public void SeeCards()
        {
            if (!blind)
                return;
            Global.LogText(name + " view the cards.");
            blind = false;
            OpenEyes(true);
            Global.nPeople++;
        }

        public void Quit()
        {
            Global.LogText(name + " quit.");
            on = false;
            if (blind)
                Global.nPeople--;
            Global.UpdatePlayersCombo();
            if (profile != null)
                profile.Image = LoadImage("out");
        }

        static int RoundUpToNearestHundredThousandTenThousand(int number)
        {
            int absNumber = Math.Abs(number);
            int divisor;

            if (absNumber < 1000)
            {
                divisor = 100;
            }
            else if (absNumber < 10000)
            {
                divisor = 1000;
            }
            else
            {
                divisor = 10000;
            }

            // Core algorithm for integer rounding up to the nearest multiple: (number + divisor - 1) / divisor * divisor
            // e.g., 320 + 100 - 1 = 419 → 419 / 100 = 4 → 4 * 100 = 400
            int roundedValue = ((absNumber + divisor - 1) / divisor) * divisor;

            // consider if the original number is negative
            return number < 0 ? -roundedValue : roundedValue;
        }

        private int IncreaseBet(int currBet, float scaler)
        {
            currBet = RoundUpToNearestHundredThousandTenThousand((int)(currBet * scaler));
            if (currBet > Global.maxBet)
                currBet = Global.maxBet;
            return currBet;
        }

        // returns the new current bet
        public int Play(int currBet)
        {
            if (!on)
                return 0;

            int scaler = blind ? 1 : 2;
            float inc = 1F;
            switch(Evaluate(currBet))
            {
                case Action.ViewOrQuit:
                    if (blind)
                    {
                        SeeCards();
                        return Play(currBet);
                    }
                    Quit();
                    return 0;
                case Action.Follow:
                    BetMoney(scaler * currBet);
                    return currBet;
                case Action.MoreBet:
                    inc = 2F;
                    break;
                case Action.MoreMoreBet:
                    inc = 5F;
                    break;
                case Action.PK:
                    // randomly select an opponent for npc
                    if (!Fight(currBet, -1))
                    {
                        BetMoney(scaler * currBet);
                    }
                    return currBet;
                default:
                    return 0;
            }
            currBet = IncreaseBet(currBet, inc);
            BetMoney(scaler * currBet);
            return currBet;
        }

        public void Hint()
        {
            if (idx == 0)
                Global.LogText("It is your turn.");
            else
                Global.LogText("It is " + name + "'s turn.");
        }

        private void OpenEyes(bool open)
        {
            if (eye == null)
            {
                return;
            }

            var img = LoadImage(open ? "openeye" : "closedeye");
            if (img != null)
            {
                eye.Image = img;
            }
        }
    }
}
