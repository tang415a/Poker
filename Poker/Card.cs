using System.Linq;

namespace Poker
{
    // Enum to represent card suits (hearts, diamonds, clubs, spades)
    public enum Suit
    {
        Spades,    // Spades
        Hearts,    // Hearts
        Clubs,     // Clubs
        Diamonds,  // Diamonds
    }

    // Enum to represent card ranks (2-Ace)
    public enum Rank
    {
        Two = 2,
        Three, Four, Five, Six, Seven, Eight, Nine, Ten,
        Jack, Queen, King, Ace
    }

    // Card class to represent a single poker card
    public class Card
    {
        public Suit suit { get; }
        public Rank rank { get; }

        public Card(Suit s, Rank r)
        {
            suit = s;
            rank = r;
        }

        // Override ToString to display card info clearly
        public override string ToString()
        {
            string s = "";
            if (rank < Rank.Jack)
            {
                s += "_" + (int)rank;
            }
            else
            {
                switch (rank)
                {
                    case Rank.Jack:
                        s += "J";
                        break;
                    case Rank.Queen:
                        s += "Q";
                        break;
                    case Rank.King:
                        s += "K";
                        break;
                    case Rank.Ace:
                        s += "A";
                        break;
                }
            }
            switch (suit)
            {
                case Suit.Hearts:
                    s += "H";
                    break;
                case Suit.Diamonds:
                    s += "D";
                    break;
                case Suit.Clubs:
                    s += "C";
                    break;
                case Suit.Spades:
                    s += "S";
                    break;
            }
            return s;
        }
    }

    public class CardSet
    {
        public Card[] cards = new Card[3];

        public void Specify(Card card, int idx)
        {
            if (idx >= 0 && idx < cards.Length)
            {
                cards[idx] = card;
            }
        }

        public void Sort()
        {
            cards = cards.OrderBy(card => (int)card.rank).ThenBy(card => (int)card.suit).ToArray();
        }

        public enum Type
        {
            BaoZi,
            TongHuaShun,
            TongHua,
            Shun,
            DuiZi,
            Dan,
            TwoThreeFive,
        }

        public Type Check()
        {
            if (cards[0].rank == cards[1].rank && cards[0].rank == cards[2].rank)
                return Type.BaoZi;

            bool isTongHua = cards[0].suit == cards[1].suit && cards[0].suit == cards[2].suit;
            bool isShunZi = cards[0].rank == cards[1].rank - 1 && cards[0].rank == cards[2].rank - 2;
            if (isTongHua && isShunZi)
                return Type.TongHuaShun;
            if (isTongHua)
                return Type.TongHua;
            if (isShunZi)
                return Type.Shun;

            if (cards[0].rank == cards[1].rank || cards[1].rank == cards[2].rank)
                return Type.DuiZi;

            if (cards[0].rank == Rank.Two && cards[1].rank == Rank.Three && cards[2].rank == Rank.Five)
                return Type.TwoThreeFive;

            return Type.Dan;
        }

        int CompareRanks(CardSet rhs)
        {
            for (int i = 0; i < 3; i++) {
                if (cards[2 - i].rank > rhs.cards[2 - i].rank)
                    return 1;
                if (cards[2 - i].rank < rhs.cards[2 - i].rank)
                    return -1;
            }
            return 0;
        }

        bool GreaterThanForDuiZi(CardSet rhs, bool suitCounts = false)
        {
            // find out the pair
            int myRank = 0;
            if (cards[0].rank == cards[1].rank)
            {
                myRank = (int)cards[0].rank;
            }
            else if (cards[1].rank == cards[2].rank)
            {
                myRank = (int)cards[1].rank;
            }
            if (myRank == 0)
                return false;

            int yourRank = 0;
            if (rhs.cards[0].rank == rhs.cards[1].rank)
            {
                yourRank = (int)rhs.cards[0].rank;
            }
            else if (rhs.cards[1].rank == rhs.cards[2].rank)
            {
                yourRank = (int)rhs.cards[1].rank;
            }
            if (yourRank == 0)
                return true;

            if (myRank > yourRank)
                return true;

            if (myRank < yourRank)
                return false;

            // compare the third card
            int rankCompare = CompareRanks(rhs);
            if (rankCompare > 0)
                return true;

            // if suit doesn't count, then the one who initiates the comparison can only win
            // by being greater than the other; even being equal counts as a loss.
            if (rankCompare < 0 || !suitCounts)
                return false;

            return GreaterThanInSuits(rhs);
        }

        bool GreaterThanInSuits(CardSet rhs)
        {
            for (int i = 0; i < 3; i++)
            {
                if (cards[2 - i].suit > rhs.cards[2 - i].suit)
                    return false;
                if (cards[2 - i].suit < rhs.cards[2 - i].suit)
                    return true;
            }
            return false;
        }

        public bool GreaterThan(CardSet rhs, bool suitCounts = false)
        {
            Type mine = Check();
            Type yours = rhs.Check();
            if (mine == yours)
            {
                if (mine == Type.DuiZi)
                {
                    return GreaterThanForDuiZi(rhs, suitCounts);
                }

                int rankCompare = CompareRanks(rhs);
                if (rankCompare > 0)
                {
                    return true;
                }

                // if suit doesn't count, then the one who initiates the comparison can only win
                // by being greater than the other; even being equal counts as a loss.
                if (rankCompare < 0 || !suitCounts)
                {
                    return false;
                }

                return GreaterThanInSuits(rhs);
            }

            if (mine < yours)
            {
                return mine != Type.BaoZi || yours != Type.TwoThreeFive;
            }

            return mine == Type.TwoThreeFive && yours == Type.BaoZi;
        }
    }
}
