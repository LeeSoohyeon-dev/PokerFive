using System;
using System.IO;
using System.Text;


public static class PacketID
{
    public const ushort C_Connect = 0x0001;
    public const ushort S_ConnectResult = 0x0002;
    public const ushort C_Heartbeat = 0x0003;

    public const ushort C_RequestMatch = 0x0100;
    public const ushort C_CancelMatch = 0x0101;
    public const ushort S_MatchFound = 0x0102;
    public const ushort S_MatchTimeout = 0x0103;

    public const ushort S_GameStart = 0x0200;
    public const ushort S_RoundStart = 0x0201;
    public const ushort S_DealCards = 0x0202;

    public const ushort C_SelectBet = 0x0210;
    public const ushort S_WaitingOpponent = 0x0211;
    public const ushort S_BetsRevealed = 0x0212;
    public const ushort C_CallOrFold = 0x0213;
    public const ushort S_FoldResult = 0x0214;
    
    public const ushort C_SubmitCards = 0x0230;
    public const ushort S_WaitingForPlay = 0x0231;
    public const ushort S_BothReady = 0x0232;
    public const ushort S_OpponentReady = 0x0233;

    public const ushort S_Showdown = 0x0220;
    public const ushort S_RoundResult = 0x0221;
    public const ushort S_MatchResult = 0x0222;

    public const ushort S_GameState = 0x0300;
    public const ushort S_OpponentDisconnect = 0x0301;
}

public interface INetworkClient
{
    bool IsConnected { get; }

    void Connect(string address, int port);

    void Disconnect();

    void SendPacket(byte[] packet);

    event Action<ushort, byte[]> OnPacketReceived;

    event Action<bool> OnConnectionChanged;

    event Action<string> OnConnectionError;
}

public static class PacketSerializer
{
    public const int HeaderSize = 6;


    public static byte[] CreateConnectPacket(string nickname, int avatarIndex)
    {
        using var ms = new MemoryStream();
        using var writer = new BinaryWriter(ms);

        writer.Write(PacketID.C_Connect);
        writer.Write(nickname);
        writer.Write(avatarIndex);

        return WrapPacket(ms.ToArray());
    }

    public static byte[] CreateHeartbeatPacket()
    {
        using var ms = new MemoryStream();
        using var writer = new BinaryWriter(ms);

        writer.Write(PacketID.C_Heartbeat);
        writer.Write(DateTime.UtcNow.Ticks);

        return WrapPacket(ms.ToArray());
    }

    public static byte[] CreateRequestMatchPacket(PlayerInfo playerInfo = null)
    {
        using var ms = new MemoryStream();
        using var writer = new BinaryWriter(ms);

        writer.Write(PacketID.C_RequestMatch);
        
        if (playerInfo != null)
        {
            writer.Write(playerInfo.PlayerId ?? "");
            writer.Write(playerInfo.Nickname ?? "");
            writer.Write(playerInfo.AvatarIndex);
            writer.Write(playerInfo.Chips);
        }
        else
        {
            writer.Write("");
            writer.Write("Player");
            writer.Write(0);
            writer.Write(1000);
        }

        return WrapPacket(ms.ToArray());
    }
    
    public static PlayerInfo ParseRequestMatch(byte[] data)
    {
        using var ms = new MemoryStream(data);
        using var reader = new BinaryReader(ms);
        
        return new PlayerInfo
        {
            PlayerId = reader.ReadString(),
            Nickname = reader.ReadString(),
            AvatarIndex = reader.ReadInt32(),
            Chips = reader.ReadInt32()
        };
    }

    public static byte[] CreateCancelMatchPacket()
    {
        using var ms = new MemoryStream();
        using var writer = new BinaryWriter(ms);

        writer.Write(PacketID.C_CancelMatch);

        return WrapPacket(ms.ToArray());
    }

    public static byte[] CreateSelectBetPacket(int betAmount)
    {
        using var ms = new MemoryStream();
        using var writer = new BinaryWriter(ms);

        writer.Write(PacketID.C_SelectBet);
        writer.Write(betAmount);

        return WrapPacket(ms.ToArray());
    }

    public static byte[] CreateCallOrFoldPacket(BettingResponse response)
    {
        using var ms = new MemoryStream();
        using var writer = new BinaryWriter(ms);

        writer.Write(PacketID.C_CallOrFold);
        writer.Write((byte)(response == BettingResponse.Call ? 1 : 0));

        return WrapPacket(ms.ToArray());
    }
    
    public static byte[] CreateSubmitCardsPacket(Card[] cards)
    {
        using var ms = new MemoryStream();
        using var writer = new BinaryWriter(ms);

        writer.Write(PacketID.C_SubmitCards);
        writer.Write(cards.Length);
        foreach (var card in cards)
        {
            writer.Write(card.CardId);
        }

        return WrapPacket(ms.ToArray());
    }



    public static (bool success, string playerId, string message) ParseConnectResult(byte[] data)
    {
        using var ms = new MemoryStream(data);
        using var reader = new BinaryReader(ms);

        bool success = reader.ReadBoolean();
        string playerId = reader.ReadString();
        string message = reader.ReadString();

        return (success, playerId, message);
    }

    public static PlayerInfo ParseMatchFound(byte[] data)
    {
        using var ms = new MemoryStream(data);
        using var reader = new BinaryReader(ms);

        return new PlayerInfo
        {
            PlayerId = reader.ReadString(),
            Nickname = reader.ReadString(),
            AvatarIndex = reader.ReadInt32(),
            Chips = reader.ReadInt32()
        };
    }

    public static Card[] ParseDealCards(byte[] data)
    {
        using var ms = new MemoryStream(data);
        using var reader = new BinaryReader(ms);

        var cards = new Card[5];
        for (int i = 0; i < 5; i++)
        {
            int cardId = reader.ReadInt32();
            cards[i] = Card.FromId(cardId);
        }

        return cards;
    }

    public static (int myBet, int opponentBet, int responder) ParseBetsRevealed(byte[] data)
    {
        using var ms = new MemoryStream(data);
        using var reader = new BinaryReader(ms);

        int myBet = reader.ReadInt32();
        int opponentBet = reader.ReadInt32();
        int responder = reader.ReadInt32();

        return (myBet, opponentBet, responder);
    }

    public static (Card[] myCards, Card[] opponentCards, int result) ParseShowdown(byte[] data)
    {
        using var ms = new MemoryStream(data);
        using var reader = new BinaryReader(ms);

        var myCards = new Card[5];
        var opponentCards = new Card[5];

        for (int i = 0; i < 5; i++)
            myCards[i] = Card.FromId(reader.ReadInt32());

        for (int i = 0; i < 5; i++)
            opponentCards[i] = Card.FromId(reader.ReadInt32());

        int result = reader.ReadInt32();

        return (myCards, opponentCards, result);
    }
    
    public static Card[] ParseSubmitCards(byte[] data)
    {
        using var ms = new MemoryStream(data);
        using var reader = new BinaryReader(ms);

        int count = reader.ReadInt32();
        var cards = new Card[count];
        for (int i = 0; i < count; i++)
        {
            cards[i] = Card.FromId(reader.ReadInt32());
        }

        return cards;
    }
    
    public static Card[] ParseBothReady(byte[] data)
    {
        using var ms = new MemoryStream(data);
        using var reader = new BinaryReader(ms);

        int cardCount = reader.ReadByte();
        var opponentCards = new Card[cardCount];
        
        for (int i = 0; i < cardCount; i++)
        {
            var suit = (Suit)reader.ReadByte();
            var rank = (Rank)reader.ReadByte();
            opponentCards[i] = new Card(suit, rank);
        }

        return opponentCards;
    }

    public static (int result, int chipChange, int myWins, int oppWins) ParseRoundResult(byte[] data)
    {
        using var ms = new MemoryStream(data);
        using var reader = new BinaryReader(ms);

        int result = reader.ReadInt32();
        int chipChange = reader.ReadInt32();
        int myWins = reader.ReadInt32();
        int oppWins = reader.ReadInt32();

        return (result, chipChange, myWins, oppWins);
    }

    public static (bool isWinner, int totalChipChange, int myWins, int oppWins) ParseMatchResult(byte[] data)
    {
        using var ms = new MemoryStream(data);
        using var reader = new BinaryReader(ms);

        bool isWinner = reader.ReadBoolean();
        int totalChipChange = reader.ReadInt32();
        int myWins = reader.ReadInt32();
        int oppWins = reader.ReadInt32();

        return (isWinner, totalChipChange, myWins, oppWins);
    }



    private static byte[] WrapPacket(byte[] payload)
    {
        using var ms = new MemoryStream();
        using var writer = new BinaryWriter(ms);

        writer.Write(payload.Length);
        writer.Write(payload);

        return ms.ToArray();
    }

    public static ushort GetPacketId(byte[] data)
    {
        if (data.Length < 2) return 0;
        return BitConverter.ToUInt16(data, 0);
    }

    public static byte[] GetPacketData(byte[] data)
    {
        if (data.Length <= 2) return Array.Empty<byte>();

        var result = new byte[data.Length - 2];
        Array.Copy(data, 2, result, 0, result.Length);
        return result;
    }

}
