using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Poker
{
    public partial class GameBoard : Form
    {
        private int currIdx = -1;
        public GameBoard()
        {
            // Enable double buffering for the form
            DoubleBuffered = true;
            InitializeComponent();
        }
        private void GameBoard_Load(object sender, EventArgs e)
        {
            priceBox.Text = "0";
            Global.SetGambleLabel(MoneyLoadLabel);
            Global.SetRoundLabel(roundLabel);
            Global.SetCurrBetLabel(currBetLabel);
            Global.SetMyBetLabel(priceBox);
            Global.SetPlayersCombo(playersCombo);
            Global.SetLog(logBox);
            Global.SetGamble(0);
            InitializePlayers();
        }

        private void InitializePlayers()
        {
            string[] names = { "You", "FunnyElephant", "CleverFox", "BraveTiger", "SmoothVampire", "WildAlien" };
            int[] money = { 1000000, 1000000, 1000000, 1000000, 1000000, 1000000 };

            // Step 1: Check if the file exists
            if (File.Exists(Global.fileDataPath))
            {
                // Step 2: Read file content and split into string array
                string fileContent = File.ReadAllText(Global.fileDataPath);
                string[] stringNumbers = fileContent.Split(',');
                if (stringNumbers.Length == 6)
                {
                    try
                    {
                        for (int i = 0; i < 6; i++)
                        {
                            money[i] = Convert.ToInt32(stringNumbers[i]);
                        }
                    }
                    catch
                    {
                        MessageBox.Show("Warning: invalid save!");
                    }
                }
            }

            Global.players[0] = new Player(names[0], money[0], pictureBox5, pictureBox11, label5, label10, m5, 0);
            Global.players[1] = new Player(names[1], money[1], pictureBox6, pictureBox12, label6, label11, m6, 1);
            Global.players[2] = new Player(names[2], money[2], pictureBox1, pictureBox7, Player1Label, label1, m1, 2);
            Global.players[3] = new Player(names[3], money[3], pictureBox2, pictureBox8, label2, label7, m2, 3);
            Global.players[4] = new Player(names[4], money[4], pictureBox3, pictureBox9, label3, label8, m3, 4);
            Global.players[5] = new Player(names[5], money[5], pictureBox4, pictureBox10, label4, label9, m4, 5);
        }
        private void StartBtn_Click(object sender, EventArgs e)
        {
            if (!Global.gameOver)
                return;
            ShowAllCards(false);
            Global.ClearLog();
            Global.LogText("Game started.");
            Global.SetRound(1);
            Global.SetGamble(0);
            DealCards();
            Global.SetCurrBet(Global.initialMoney);
            Global.gameOver = false;
            StartBtn.Enabled = false;
            Global.nPeople = 0;
            InitPlayersCombo();
            UpdateTotalBet();
            NextStep();
        }

        private void InitPlayersCombo()
        {
            playersCombo.Items.Clear();

            List<ComboBoxItem> items = new List<ComboBoxItem>();
            foreach (Player player in Global.players)
            {
                if (player.idx == 0)
                    continue;
                items.Add(new ComboBoxItem { Key = player.idx, Text = player.name });
            }

            items = items.OrderBy(item => item.Text).ToList();

            // Add all items to the ComboBox
            playersCombo.Items.AddRange(items.ToArray());
            playersCombo.SelectedIndex = 0;
        }

        private void EnableCtrls(bool enable)
        {
            BetBtn.Enabled = enable;
            ViewBtn.Enabled = enable && Global.players[0].blind;
            FoldBtn.Enabled = enable;
            PKBtn.Enabled = enable && Global.GetRound() >= 3;
        }

        private async void NextStep()
        {
            if (Global.gameOver)
            {
                StartBtn.Enabled = true;
                return;
            }

            currIdx = Global.GetNextPlayer(currIdx);
            if (currIdx == 0)
            {
                EnableCtrls(true);
                return;
            }

            if (currIdx < 0)
            {
                StartBtn.Enabled = true;
                if (Global.gameOver)
                {
                    // game is over
                    // Wait for 1 second to show all the cards asynchronously
                    await Task.Delay(TimeSpan.FromSeconds(1));
                    ShowAllCards(true);
                }
                return;
            }

            EnableCtrls(false);

            // Wait for 1 second asynchronously
            await Task.Delay(TimeSpan.FromSeconds(1));

            Global.Play(currIdx);
            NextStep();
        }

        private void FoldBtn_Click(object sender, EventArgs e)
        {
            if (Global.gameOver || currIdx != 0)
                return;
            Global.players[0].Quit();
            NextStep();
        }

        private void UpdateTotalBet()
        {
            totalBetLabel.Text = "Your Total Bet in Game: " + Global.players[0].GetBet();
        }

        private void BetBtn_Click(object sender, EventArgs e)
        {
            if (Global.gameOver || currIdx != 0)
                return;
            try
            {
                int actualMoney = Convert.ToInt32(priceBox.Text);
                int bet = Global.IsBetAllowed(actualMoney, 0);
                if (bet <= 0)
                {
                    switch (bet)
                    {
                        case 0:
                            MessageBox.Show("Minimum bet not met. Please try it again!");
                            return;
                        case -1:
                            MessageBox.Show("Odd bets are not allowed after viewing the cards. Please try it again!");
                            return;
                        case -2:
                            MessageBox.Show("Maximum bet exceeded. Please try it again!");
                            return;
                        case -3:
                            MessageBox.Show("Not valid to bet. Please try it again!");
                            return;
                        default:
                            MessageBox.Show("Bet not allowed. Please try it again!");
                            return;
                    }
                }

                Global.players[0].BetMoney(actualMoney);
                Global.SetCurrBet(bet);
                UpdateTotalBet();
                NextStep();
            }
            catch
            {
                MessageBox.Show("Invalid input. Please try it again!");
                return;
            }
        }

        private void ShowAllCards(bool show)
        {
            Global.players[0].ShowCards(Card01, Card02, Card03, show);
            Global.players[1].ShowCards(Card11, Card12, Card13, show);
            Global.players[2].ShowCards(Card21, Card22, Card23, show);
            Global.players[3].ShowCards(Card31, Card32, Card33, show);
            Global.players[4].ShowCards(Card41, Card42, Card43, show);
            Global.players[5].ShowCards(Card51, Card52, Card53, show);
        }

        static void DealCards()
        {
            // Step 1: Create a complete deck of 52 cards
            List<Card> deck = CreateDeck();

            // Step 2: Shuffle the deck randomly
            ShuffleDeck(deck);

            // Step 3: Deal 3 cards to each of 6 players
            Dictionary<int, CardSet> playersWithCards = DealCards(deck, numberOfPlayers: 6, cardsPerPlayer: 3);
            for (int i = 0; i < playersWithCards.Count; i++)
            {
                Global.players[i].Start(playersWithCards[i + 1]);
            }
        }

        // Create a standard 52-card poker deck
        static List<Card> CreateDeck()
        {
            List<Card> deck = new List<Card>();

            // Iterate through all suits and ranks to create cards
            foreach (Suit suit in Enum.GetValues(typeof(Suit)))
            {
                foreach (Rank rank in Enum.GetValues(typeof(Rank)))
                {
                    deck.Add(new Card(suit, rank));
                }
            }

            return deck;
        }

        // Shuffle the deck using Fisher-Yates algorithm (fair random shuffle)
        static void ShuffleDeck(List<Card> deck)
        {
            Random random = new Random();
            int deckSize = deck.Count;

            // Shuffle from last card to first
            for (int i = deckSize - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                // Swap cards at positions i and j
                (deck[i], deck[j]) = (deck[j], deck[i]);
            }
        }

        // Deal specified number of cards to each player
        static Dictionary<int, CardSet> DealCards(List<Card> deck, int numberOfPlayers, int cardsPerPlayer)
        {
            // Validate input to avoid errors
            int totalCardsNeeded = numberOfPlayers * cardsPerPlayer;
            if (totalCardsNeeded > deck.Count)
            {
                throw new ArgumentException($"Not enough cards in deck! Need {totalCardsNeeded} cards, but only {deck.Count} available.");
            }

            Dictionary<int, CardSet> players = new Dictionary<int, CardSet>();

            // Initialize empty card list for each player
            for (int i = 1; i <= numberOfPlayers; i++)
            {
                players.Add(i, new CardSet());
            }

            int currentCardIndex = 0;
            // Deal cards round-robin style (more realistic to real card dealing)
            for (int cardNum = 0; cardNum < cardsPerPlayer; cardNum++)
            {
                for (int playerNum = 1; playerNum <= numberOfPlayers; playerNum++)
                {
                    players[playerNum].Specify(deck[currentCardIndex], cardNum);
                    currentCardIndex++;
                }
            }

            return players;
        }

        private void ViewBtn_Click(object sender, EventArgs e)
        {
            if (Global.gameOver || currIdx != 0)
                return;
            Global.players[0].ShowCards(Card01, Card02, Card03, true);
            Global.players[0].SeeCards();
            Global.UpdateCurrBet();
            ViewBtn.Enabled = false;
        }

        private void PKBtn_Click(object sender, EventArgs e)
        {
            if (Global.gameOver || currIdx != 0)
            {
                return;
            }

            int opponent = -1;
            if (!randCheck.Checked && playersCombo.SelectedItem != null)
            {
                // Cast the selected item back to our custom ComboBoxItem class
                ComboBoxItem selectedItem = (ComboBoxItem)playersCombo.SelectedItem;
                if (selectedItem != null) 
                {
                    opponent = selectedItem.Key;
                }
            }

            if (!Global.players[0].Fight(Global.GetCurrBet(), opponent))
            {
                MessageBox.Show("PK not allowed at the moment.");
                return;
            }

            UpdateTotalBet();

            NextStep();
        }

        private void showAllBtn_Click(object sender, EventArgs e)
        {
            ShowAllCards(true);
        }
    }
}
