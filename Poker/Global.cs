using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.IO;

namespace Poker
{
    internal class Global
    {
        private static int nRound = 0;
        private static Label roundLabel;
        private static int nGamble = 0;
        private static Label gambleLabel;
        private static int nCurrBet = 0;
        private static Label currBetLabel;

        private static TextBox myBetLabel;
        private static TextBox log;
        private static ComboBox playersCombo;

        // how many people see the cards and are still in play
        public static int nPeople = 0;
        public static Player[] players = new Player[6];
        public static bool gameOver = true;

        public static int initialMoney
        {
            get { return 100; }
        }

        public static int maxBet
        {
            get { return 50000; }
        }

        private static int[] playtimes = new int[6];

        public static string fileDataPath
        {
            get { return "_DATA"; }
        }

        public struct PropertyRange
        {
            public int low;
            public int high;
        }

        public static PropertyRange blindLimitRange
        {
            get { return new PropertyRange { low = 5, high = 10 }; }
        }

        public static PropertyRange betLimitRange
        {
            get { return new PropertyRange { low = 1, high = 10 }; }
        }

        public static PropertyRange roundLimitRange
        {
            get { return new PropertyRange { low = 8, high = 15 }; }
        }

        public static void SetMyBetLabel(TextBox l)
        {
            myBetLabel = l;
        }

        public static void SetLog(TextBox l)
        {
            log = l;
        }

        public static void LogText(string text)
        {
            if (log != null)
            {
                if (log.Text.Length > 0)
                {
                    log.Text = log.Text + Environment.NewLine + text;
                }
                else
                {
                    log.Text = text;
                }
                GoToLastLineOfTextBox(log);
            }
        }

        /// <summary>
        /// Reusable method to move cursor/scroll to last line of any TextBox
        /// </summary>
        /// <param name="textBox">Target TextBox</param>
        private static void GoToLastLineOfTextBox(TextBox textBox)
        {
            if (string.IsNullOrEmpty(textBox.Text))
            {
                // If TextBox is empty, cursor is already at the only line
                return;
            }

            // Step 1: Set cursor to the end of the text (last character of last line)
            textBox.SelectionStart = textBox.Text.Length;
            textBox.SelectionLength = 0; // No text selected

            // Step 2: Scroll the TextBox to make the cursor (last line) visible
            textBox.ScrollToCaret();

            // Optional: Set focus to the TextBox so the cursor is visible
            textBox.Focus();
        }

        public static void ClearLog()
        {
            if (log != null)
            {
                log.Text = "";
            }
            // reset play times data here
            for (int i = 0; i < playtimes.Length; i++)
            {
                playtimes[i] = 0;
            }
        }

        public static void SetRoundLabel(Label r)
        {
            roundLabel = r;
        }

        public static int GetRound() { return nRound; }

        public static void SetRound(int round)
        {
            nRound = round;
            if (roundLabel != null)
            {
                roundLabel.Text = "Round: " + nRound.ToString();
            }
            LogText("Round " + nRound.ToString());
        }

        private static void CheckRound(int idx)
        {
            if (idx < 0 || idx >= playtimes.Length)
                return;

            playtimes[idx]++;
            if (nRound < playtimes[idx]) {
                nRound = playtimes[idx];
                LogText("Round " + nRound.ToString());
                if (roundLabel != null)
                {
                    roundLabel.Text = "Round: " + nRound.ToString();
                }
            }
        }

        public static void SetCurrBetLabel(Label r)
        {
            currBetLabel = r;
        }

        public static int GetCurrBet() { return nCurrBet; }

        public static void SetCurrBet(int currBet)
        {
            nCurrBet = currBet;
            if (currBetLabel != null)
            {
                currBetLabel.Text = "Curr Bet: " + nCurrBet.ToString();
            }
            if (myBetLabel != null && players[0].on)
            {
                if (players[0].blind)
                    myBetLabel.Text = nCurrBet.ToString();
                else
                    myBetLabel.Text = (2 * nCurrBet).ToString();
            }
        }

        public static void UpdateCurrBet()
        {
            if (myBetLabel != null)
            {
                myBetLabel.Text = (2 * nCurrBet).ToString();
            }
        }

        public static void SetGambleLabel(Label g)
        {
            gambleLabel = g;
        }

        public static int GetGamble() { return nGamble; }

        public static void SetGamble(int gamble)
        {
            nGamble = gamble;
            if (gambleLabel != null)
            {
                gambleLabel.Text = "Stake: " + nGamble.ToString();
            }
        }

        public static void AddGamble(int gamble)
        {
            nGamble += gamble;
            if (gambleLabel != null)
            {
                gambleLabel.Text = "Stake: " + nGamble.ToString();
            }
        }

        public static List<int> GetAvailablePlayersOtherThan(int idx)
        {
            List<int> l = new List<int>();
            for (int i = 0; i < players.Length; i++)
            {
                if (i == idx || !players[i].on)
                    continue;
                l.Add(i);
            }
            return l;
        }

        public static Player GetFighterOtherThan(int idx)
        {
            List<int> l = GetAvailablePlayersOtherThan(idx);

            if (l.Count == 0)
                return null;

            if (l.Count == 1)
                return players[l[0]];

            Random random = new Random();
            int r = random.Next(l.Count);
            return players[l[r]];
        }

        public static void Play(int idx)
        {
            if (idx <= 0 || idx >= players.Length)
                return;
            int bet = players[idx].Play(nCurrBet);
            if (bet > 0)
                SetCurrBet(bet);
        }

        public static void Save()
        {
            // Step 1: Collect and validate six integers from text boxes
            int[] integers = new int[6];
            for (int i = 0; i <  integers.Length; i++)
            {
                integers[i] = players[i].GetMoney();
            }
            // Step 2: Write integers to file (separated by commas for easy parsing)
            File.WriteAllText(fileDataPath, string.Join(",", integers));
        }

        // return the player who is going to play
        // -1: means no player available
        public static int GetNextPlayer(int idx)
        {
            if (gameOver)
                return -1;

            // randomly select one player to start
            if (idx == -1)
            {
                Random random = new Random();
                int x = random.Next(players.Length);
                CheckRound(x);
                players[x].Focus(true);
                players[x].Hint();
                return x;
            }

            // check if only one player left
            int s = -1;
            for (int j = 0; j < players.Length; j++)
            {
                if (!players[j].on)
                    continue;

                if (s >= 0) {
                    s = -2;
                    break;
                }

                s = j;
            }

            // then claim the victory
            if (s >= 0)
            {
                players[idx].Focus(false);
                LogText("Game ended.");
                LogText("Winner: " + players[s].name + " (" + nGamble.ToString() + ")");
                players[s].Receive(nGamble);
                gameOver = true;
                Save();
                return -1;
            }

            if (s == -1)
                throw new Exception("No players left? Why?");

            int i = idx;
            while(true)
            {
                i++;
                if (i >= players.Length)
                {
                    i -= players.Length;
                }

                if (i == idx)
                {
                    throw new Exception("Should not be hit");
                }

                if (players[i].on)
                {
                    CheckRound(i);
                    players[idx].Focus(false);
                    players[i].Focus(true);
                    players[i].Hint();
                    return i;
                }
            }
        }

        // 0: too small
        // -1: should be an even number after viewing the cards
        // -2: too large
        // -3: invalid player
        // positive number: the new bet
        public static int IsBetAllowed(int bet, int idx)
        {
            if (gameOver || idx < 0 || idx >= players.Length || !players[idx].on)
                return -3;
            if (players[idx].blind)
                return bet > maxBet ? -2 : (bet >= nCurrBet ? bet : 0);
            if (bet % 2 != 0)
                return -1;
            return bet > 2 * maxBet ? - 2 : (bet >= 2 * nCurrBet ? (bet / 2) : 0);
        }

        public static void SetPlayersCombo(ComboBox box)
        {
            playersCombo = box;
        }

        public static void UpdatePlayersCombo()
        {
            if (playersCombo == null)
                return;

            playersCombo.Items.Clear();
            List<ComboBoxItem> items = new List<ComboBoxItem>();
            foreach (Player player in players)
            {
                if (player.idx == 0 || !player.on)
                    continue;
                items.Add(new ComboBoxItem { Key = player.idx, Text = player.name });
            }

            if (items.Count == 0)
                return;

            items = items.OrderBy(item => item.Text).ToList();

            ComboBoxItem selectedItem = null;
            if (playersCombo.SelectedItem != null)
                selectedItem = (ComboBoxItem)playersCombo.SelectedItem;

            int selectedIdx = 0;

            if (selectedItem != null)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    if (items[i].Key == selectedItem.Key)
                    {
                        selectedIdx = i;
                        break;
                    }
                }
            }

            // Add all items to the ComboBox
            playersCombo.Items.AddRange(items.ToArray());
            playersCombo.SelectedIndex = selectedIdx;
        }
    }

    // Step 1: Create a custom class to hold Key and Text
    public class ComboBoxItem
    {
        // Hidden key (e.g., database ID, numeric value)
        public int Key { get; set; }
        // Visible text (what the user sees)
        public string Text { get; set; }

        // Override ToString() to control what is displayed in the ComboBox
        public override string ToString()
        {
            return Text; // This ensures the ComboBox shows the Text property
        }
    }
}
