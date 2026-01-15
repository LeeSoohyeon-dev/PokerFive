using System;
using System.Collections.Generic;
using System.Linq;


public static class PokerHandEvaluator
{

    public static HandEvaluation Evaluate(Card[] cards)
    {
        if (cards == null || cards.Length == 0 || cards.Length > 5)
            throw new ArgumentException("카드는 1~5장이어야 합니다.");

        var sortedCards = cards.OrderByDescending(c => (int)c.Rank).ToArray();
        
        if (cards.Length == 5)
        {
            var result = CheckRoyalFlush(sortedCards);
            if (result.HasValue) return result.Value;

            result = CheckStraightFlush(sortedCards);
            if (result.HasValue) return result.Value;
        }

        if (cards.Length >= 4)
        {
            var result = CheckFourOfAKind(sortedCards);
            if (result.HasValue) return result.Value;
        }

        if (cards.Length == 5)
        {
            var result = CheckFullHouse(sortedCards);
            if (result.HasValue) return result.Value;

            result = CheckFlush(sortedCards);
            if (result.HasValue) return result.Value;

            result = CheckStraight(sortedCards);
            if (result.HasValue) return result.Value;
        }

        if (cards.Length >= 3)
        {
            var result = CheckThreeOfAKind(sortedCards);
            if (result.HasValue) return result.Value;
        }

        if (cards.Length >= 4)
        {
            var result = CheckTwoPair(sortedCards);
            if (result.HasValue) return result.Value;
        }

        if (cards.Length >= 2)
        {
            var result = CheckOnePair(sortedCards);
            if (result.HasValue) return result.Value;
        }

        return CreateHighCard(sortedCards);
    }

    public static int CompareHands(HandEvaluation hand1, HandEvaluation hand2)
    {
        return hand1.CompareTo(hand2);
    }



    private static HandEvaluation? CheckRoyalFlush(Card[] cards)
    {
        if (!IsFlush(cards)) return null;
        if (!IsStraight(cards)) return null;

        var ranks = cards.Select(c => (int)c.Rank).OrderByDescending(r => r).ToArray();
        if (ranks[0] == (int)Rank.Ace && ranks[1] == (int)Rank.King &&
            ranks[2] == (int)Rank.Queen && ranks[3] == (int)Rank.Jack &&
            ranks[4] == (int)Rank.Ten)
        {
            return new HandEvaluation
            {
                Rank = HandRank.RoyalFlush,
                Kickers = new int[] { 14 }
            };
        }

        return null;
    }

    private static HandEvaluation? CheckStraightFlush(Card[] cards)
    {
        if (!IsFlush(cards)) return null;
        if (!IsStraight(cards)) return null;

        var highCard = GetStraightHighCard(cards);

        return new HandEvaluation
        {
            Rank = HandRank.StraightFlush,
            Kickers = new int[] { highCard }
        };
    }

    private static HandEvaluation? CheckFourOfAKind(Card[] cards)
    {
        var groups = GroupByRank(cards);
        var fourKind = groups.FirstOrDefault(g => g.Count == 4);

        if (fourKind.Count == 0) return null;

        var kickerGroup = groups.FirstOrDefault(g => g.Count == 1);
        
        var kickers = kickerGroup.Count > 0
            ? new int[] { (int)fourKind.Rank, (int)kickerGroup.Rank }
            : new int[] { (int)fourKind.Rank };

        return new HandEvaluation
        {
            Rank = HandRank.FourOfAKind,
            Kickers = kickers
        };
    }

    private static HandEvaluation? CheckFullHouse(Card[] cards)
    {
        var groups = GroupByRank(cards);
        var triple = groups.FirstOrDefault(g => g.Count == 3);
        var pair = groups.FirstOrDefault(g => g.Count == 2);

        if (triple.Count == 0 || pair.Count == 0) return null;

        return new HandEvaluation
        {
            Rank = HandRank.FullHouse,
            Kickers = new int[] { (int)triple.Rank, (int)pair.Rank }
        };
    }

    private static HandEvaluation? CheckFlush(Card[] cards)
    {
        if (!IsFlush(cards)) return null;

        var kickers = cards.Select(c => (int)c.Rank).OrderByDescending(r => r).ToArray();

        return new HandEvaluation
        {
            Rank = HandRank.Flush,
            Kickers = kickers
        };
    }

    private static HandEvaluation? CheckStraight(Card[] cards)
    {
        if (!IsStraight(cards)) return null;

        var highCard = GetStraightHighCard(cards);

        return new HandEvaluation
        {
            Rank = HandRank.Straight,
            Kickers = new int[] { highCard }
        };
    }

    private static HandEvaluation? CheckThreeOfAKind(Card[] cards)
    {
        var groups = GroupByRank(cards);
        var triple = groups.FirstOrDefault(g => g.Count == 3);

        if (triple.Count == 0) return null;

        if (groups.Any(g => g.Count == 2)) return null;

        var kickers = groups.Where(g => g.Count == 1)
                           .Select(g => (int)g.Rank)
                           .OrderByDescending(r => r)
                           .ToArray();

        return new HandEvaluation
        {
            Rank = HandRank.ThreeOfAKind,
            Kickers = new int[] { (int)triple.Rank }.Concat(kickers).ToArray()
        };
    }

    private static HandEvaluation? CheckTwoPair(Card[] cards)
    {
        var groups = GroupByRank(cards);
        var pairs = groups.Where(g => g.Count == 2).OrderByDescending(g => (int)g.Rank).ToList();

        if (pairs.Count != 2) return null;

        var kickerGroup = groups.FirstOrDefault(g => g.Count == 1);
        var kickers = kickerGroup.Count > 0
            ? new int[] { (int)pairs[0].Rank, (int)pairs[1].Rank, (int)kickerGroup.Rank }
            : new int[] { (int)pairs[0].Rank, (int)pairs[1].Rank };

        return new HandEvaluation
        {
            Rank = HandRank.TwoPair,
            Kickers = kickers
        };
    }

    private static HandEvaluation? CheckOnePair(Card[] cards)
    {
        var groups = GroupByRank(cards);
        var pairs = groups.Where(g => g.Count == 2).ToList();

        if (pairs.Count != 1) return null;

        var pair = pairs[0];
        var kickers = groups.Where(g => g.Count == 1)
                           .Select(g => (int)g.Rank)
                           .OrderByDescending(r => r)
                           .ToArray();

        return new HandEvaluation
        {
            Rank = HandRank.OnePair,
            Kickers = new int[] { (int)pair.Rank }.Concat(kickers).ToArray()
        };
    }

    private static HandEvaluation CreateHighCard(Card[] cards)
    {
        var kickers = cards.Select(c => (int)c.Rank).OrderByDescending(r => r).ToArray();

        return new HandEvaluation
        {
            Rank = HandRank.HighCard,
            Kickers = kickers
        };
    }



    private static bool IsFlush(Card[] cards)
    {
        var suit = cards[0].Suit;
        return cards.All(c => c.Suit == suit);
    }

    private static bool IsStraight(Card[] cards)
    {
        var ranks = cards.Select(c => (int)c.Rank).OrderByDescending(r => r).ToArray();

        bool isNormalStraight = true;
        for (int i = 0; i < 4; i++)
        {
            if (ranks[i] - ranks[i + 1] != 1)
            {
                isNormalStraight = false;
                break;
            }
        }
        if (isNormalStraight) return true;

        var sortedRanks = ranks.OrderBy(r => r).ToArray();
        if (sortedRanks[0] == 2 && sortedRanks[1] == 3 && sortedRanks[2] == 4 &&
            sortedRanks[3] == 5 && sortedRanks[4] == 14)
        {
            return true;
        }

        return false;
    }

    private static int GetStraightHighCard(Card[] cards)
    {
        var ranks = cards.Select(c => (int)c.Rank).OrderByDescending(r => r).ToArray();

        var sortedRanks = ranks.OrderBy(r => r).ToArray();
        if (sortedRanks[0] == 2 && sortedRanks[1] == 3 && sortedRanks[2] == 4 &&
            sortedRanks[3] == 5 && sortedRanks[4] == 14)
        {
            return 5;
        }

        return ranks[0];
    }

    private static List<(Rank Rank, int Count)> GroupByRank(Card[] cards)
    {
        return cards.GroupBy(c => c.Rank)
                   .Select(g => (Rank: g.Key, Count: g.Count()))
                   .OrderByDescending(g => g.Count)
                   .ThenByDescending(g => (int)g.Rank)
                   .ToList();
    }




    public static string GetHandRankName(HandRank rank)
    {
        return rank switch
        {
            HandRank.RoyalFlush => "Royal Flush",
            HandRank.StraightFlush => "Straight Flush",
            HandRank.FourOfAKind => "Four of a Kind",
            HandRank.FullHouse => "Full House",
            HandRank.Flush => "Flush",
            HandRank.Straight => "Straight",
            HandRank.ThreeOfAKind => "Three of a Kind",
            HandRank.TwoPair => "Two Pair",
            HandRank.OnePair => "One Pair",
            HandRank.HighCard => "High Card",
            _ => "Unknown"
        };
    }

    public static string GetHandDescription(HandEvaluation eval)
    {
        string rankName = GetHandRankName(eval.Rank);

        if (eval.Kickers == null || eval.Kickers.Length == 0)
            return rankName;

        string RankToChar(int r) => r switch
        {
            14 => "A",
            13 => "K",
            12 => "Q",
            11 => "J",
            _ => r.ToString()
        };

        switch (eval.Rank)
        {
            case HandRank.FourOfAKind:
                var fourRank = RankToChar(eval.Kickers[0]);
                return $"{rankName} {fourRank}{fourRank}{fourRank}{fourRank}";

            case HandRank.FullHouse:
                var tripleRank = RankToChar(eval.Kickers[0]);
                var pairRank = RankToChar(eval.Kickers[1]);
                return $"{rankName} {tripleRank}{tripleRank}{tripleRank}-{pairRank}{pairRank}";

            case HandRank.ThreeOfAKind:
                var threeRank = RankToChar(eval.Kickers[0]);
                return $"{rankName} {threeRank}{threeRank}{threeRank}";

            case HandRank.TwoPair:
                var highPair = RankToChar(eval.Kickers[0]);
                var lowPair = RankToChar(eval.Kickers[1]);
                return $"{rankName} {highPair}{highPair}-{lowPair}{lowPair}";

            case HandRank.OnePair:
                var pRank = RankToChar(eval.Kickers[0]);
                return $"{rankName} {pRank}{pRank}";

            case HandRank.Straight:
            case HandRank.StraightFlush:
                var high = RankToChar(eval.Kickers[0]);
                return $"{rankName} {high} High";

            case HandRank.Flush:
            case HandRank.HighCard:
                var kickerStrs = eval.Kickers.Take(3).Select(k => RankToChar(k));
                return $"{rankName} {string.Join("-", kickerStrs)}";

            default:
                return rankName;
        }
    }

    public static List<Card> CreateFullDeck()
    {
        var deck = new List<Card>();
        foreach (Suit suit in Enum.GetValues(typeof(Suit)))
        {
            foreach (Rank rank in Enum.GetValues(typeof(Rank)))
            {
                deck.Add(new Card(suit, rank));
            }
        }
        return deck;
    }

    public static void ShuffleDeck(List<Card> deck, System.Random random = null)
    {
        random ??= new System.Random();
        int n = deck.Count;
        while (n > 1)
        {
            n--;
            int k = random.Next(n + 1);
            (deck[n], deck[k]) = (deck[k], deck[n]);
        }
    }

}
