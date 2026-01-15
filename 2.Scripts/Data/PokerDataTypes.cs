using System;


public enum Suit
{
    Spade = 0,
    Heart = 1,
    Diamond = 2,
    Club = 3
}

public enum Rank
{
    Two = 2,
    Three = 3,
    Four = 4,
    Five = 5,
    Six = 6,
    Seven = 7,
    Eight = 8,
    Nine = 9,
    Ten = 10,
    Jack = 11,
    Queen = 12,
    King = 13,
    Ace = 14
}

public enum HandRank
{
    HighCard = 0,
    OnePair = 1,
    TwoPair = 2,
    ThreeOfAKind = 3,
    Straight = 4,
    Flush = 5,
    FullHouse = 6,
    FourOfAKind = 7,
    StraightFlush = 8,
    RoyalFlush = 9
}

public enum BetAmount
{
    TwoHundred = 200,
    TwoFifty = 250,
    ThreeHundred = 300
}

public enum BettingResponse
{
    Call,
    Fold
}

public enum RoundResult
{
    Win,
    Lose,
    Draw
}

[Serializable]
public struct Card : IEquatable<Card>, IComparable<Card>
{
    public Suit Suit;
    public Rank Rank;

    public int CardId => (int)Suit * 13 + (int)Rank - 2;

    public Card(Suit suit, Rank rank)
    {
        Suit = suit;
        Rank = rank;
    }

    public static Card FromId(int cardId)
    {
        var suit = (Suit)(cardId / 13);
        var rank = (Rank)(cardId % 13 + 2);
        return new Card(suit, rank);
    }

    public bool Equals(Card other) => Suit == other.Suit && Rank == other.Rank;
    public override bool Equals(object obj) => obj is Card card && Equals(card);
    public override int GetHashCode() => CardId;

    public int CompareTo(Card other) => ((int)Rank).CompareTo((int)other.Rank);

    public static bool operator ==(Card left, Card right) => left.Equals(right);
    public static bool operator !=(Card left, Card right) => !left.Equals(right);

    public override string ToString()
    {
        var rankStr = Rank switch
        {
            Rank.Ace => "A",
            Rank.King => "K",
            Rank.Queen => "Q",
            Rank.Jack => "J",
            Rank.Ten => "10",
            _ => ((int)Rank).ToString()
        };

        var suitStr = Suit switch
        {
            Suit.Spade => "♠",
            Suit.Heart => "♥",
            Suit.Diamond => "♦",
            Suit.Club => "♣",
            _ => "?"
        };

        return $"{rankStr}{suitStr}";
    }

    public string ToCode()
    {
        var rankCode = Rank switch
        {
            Rank.Ace => "A",
            Rank.King => "K",
            Rank.Queen => "Q",
            Rank.Jack => "J",
            Rank.Ten => "T",
            _ => ((int)Rank).ToString()
        };

        var suitCode = Suit switch
        {
            Suit.Spade => "S",
            Suit.Heart => "H",
            Suit.Diamond => "D",
            Suit.Club => "C",
            _ => "?"
        };

        return $"{rankCode}{suitCode}";
    }
}

[Serializable]
public struct HandEvaluation : IComparable<HandEvaluation>
{
    public HandRank Rank;

    public int[] Kickers;


    public int CompareTo(HandEvaluation other)
    {
        int rankCompare = Rank.CompareTo(other.Rank);
        if (rankCompare != 0) return rankCompare;

        if (Kickers == null || other.Kickers == null) return 0;

        int minLen = Math.Min(Kickers.Length, other.Kickers.Length);
        for (int i = 0; i < minLen; i++)
        {
            int kickerCompare = Kickers[i].CompareTo(other.Kickers[i]);
            if (kickerCompare != 0) return kickerCompare;
        }

        return 0;
    }

    public override string ToString()
    {
        var rankName = Rank switch
        {
            HandRank.RoyalFlush => "로얄 플러시",
            HandRank.StraightFlush => "스트레이트 플러시",
            HandRank.FourOfAKind => "포카드",
            HandRank.FullHouse => "풀하우스",
            HandRank.Flush => "플러시",
            HandRank.Straight => "스트레이트",
            HandRank.ThreeOfAKind => "트리플",
            HandRank.TwoPair => "투페어",
            HandRank.OnePair => "원페어",
            _ => "하이카드"
        };

        return rankName;
    }
}

[Serializable]
public class PlayerInfo
{
    public string PlayerId;
    public string Nickname;
    public int AvatarIndex;
    public int Chips;

    public PlayerInfo() { }

    public PlayerInfo(string playerId, string nickname, int avatarIndex, int chips)
    {
        PlayerId = playerId;
        Nickname = nickname;
        AvatarIndex = avatarIndex;
        Chips = chips;
    }
}
