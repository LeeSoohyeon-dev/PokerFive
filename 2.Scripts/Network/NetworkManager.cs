using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;
using Cysharp.Threading.Tasks;

public class NetworkManager : MonoBehaviour, INetworkClient
{

    
    public static NetworkManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }


    [SerializeField] private string serverAddress = "127.0.0.1";
    [SerializeField] private int serverPort = 10000;
    [SerializeField] private float connectionTimeout = 1.5f; 

    [SerializeField] private float simulatedLatency = 0.3f;


    private Socket socketServer;
    private Socket socketClient;

    private PacketQueue sendQueue;
    private PacketQueue receiveQueue;


    private bool isServerMode;
    private bool isConnected;
    private bool isThreadRunning;
    private Thread networkThread;
    private List<Card> deck;
    private System.Random random;
    private Card[] hostCards;         private Card[] clientCards;   
    private int hostBet;
    private int clientBet;
    private bool hostBetReceived;
    private bool clientBetReceived;
    
    private Card[] hostSubmittedCards;      

    private Card[] clientSubmittedCards;   
    private bool hostCardsSubmitted;
    private bool clientCardsSubmitted;

    public bool IsConnected => isConnected;
    public bool IsServerMode => isServerMode;


    public event Action<ushort, byte[]> OnPacketReceived;
    public event Action<bool> OnConnectionChanged;
    public event Action<string> OnConnectionError;

    private void Start()
    {
        sendQueue = new PacketQueue();
        receiveQueue = new PacketQueue();
        random = new System.Random();

        Application.runInBackground = true;

        MainThreadDispatcher.Initialize();


        if (GameConfig.Instance != null)
        {
            serverAddress = GameConfig.Instance.ServerAddress;
            serverPort = GameConfig.Instance.ServerPort;
        }
    }

    private void Update()
    {
        ProcessReceivedPackets();
    }

    private void OnDestroy()
    {
        Disconnect();
    }

    private void OnApplicationQuit()
    {
        Disconnect();
    }
    public void StartHost()
    {
        if (isServerMode || isConnected)
        {
            return;
        }

        try
        {
            socketServer = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            socketServer.Bind(new IPEndPoint(IPAddress.Any, serverPort));
            socketServer.Listen(1);

            isServerMode = true;

            StartNetworkThread();
        }
        catch (Exception e)
        {
            Debug.LogError($"[NetworkManager] 호스트 시작 실패: {e.Message}");
            isServerMode = false;
            OnConnectionError?.Invoke(e.Message);
            GameEvents.InvokeConnectionError(e.Message);
        }
    }

    public void Connect(string address, int port)
    {
        if (isServerMode || isConnected)
        {
            return;
        }

        if (!string.IsNullOrEmpty(address))
            serverAddress = address;
        if (port > 0)
            serverPort = port;

        try
        {
            socketClient = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            
            socketClient.Connect(serverAddress, serverPort);
            isConnected = true;

            OnConnectionChanged?.Invoke(true);
            GameEvents.InvokeConnected();

            StartNetworkThread();
        }
        catch (Exception e)
        {
            Debug.LogError($"[NetworkManager] 연결 실패: {e.Message}");
            isConnected = false;
            OnConnectionError?.Invoke(e.Message);
            GameEvents.InvokeConnectionError(e.Message);
        }
    }

    public void Connect()
    {
        Connect(serverAddress, serverPort);
    }

    public void Disconnect()
    {
        isThreadRunning = false;

        if (networkThread != null && networkThread.IsAlive)
        {
            networkThread.Join(1000);
            networkThread = null;
        }

        if (socketClient != null)
        {
            try
            {
                if (socketClient.Connected)
                    socketClient.Shutdown(SocketShutdown.Both);
                socketClient.Close();
            }
            catch { }
            socketClient = null;
        }

        if (socketServer != null)
        {
            try { socketServer.Close(); }
            catch { }
            socketServer = null;
        }

        if (isConnected || isServerMode)
        {
            isConnected = false;
            isServerMode = false;
            OnConnectionChanged?.Invoke(false);
            GameEvents.InvokeDisconnected("Disconnected");
        }

        sendQueue?.Clear();
        receiveQueue?.Clear();
    }

    private void StartNetworkThread()
    {
        if (networkThread != null && networkThread.IsAlive)
            return;

        isThreadRunning = true;
        networkThread = new Thread(NetworkUpdate);
        networkThread.IsBackground = true;
        networkThread.Start();
    }

    private void NetworkUpdate()
    {
        while (isThreadRunning)
        {
            try
            {
                if (isServerMode && !isConnected)
                {
                    WaitForClient();
                }

                if (socketClient != null && isConnected)
                {
                    UpdateSend();
                    UpdateReceive();
                }

                Thread.Sleep(5);
            }
            catch (Exception e)
            {
                Debug.LogError($"[NetworkManager] 네트워크 스레드 오류: {e.Message}");
                HandleDisconnection();
                break;
            }
        }
    }

    private void WaitForClient()
    {
        if (socketServer == null) return;

        try
        {
            if (socketServer.Poll(0, SelectMode.SelectRead))
            {
                socketClient = socketServer.Accept();
                isConnected = true;

                MainThreadDispatcher.Enqueue(() =>
                {
                    OnConnectionChanged?.Invoke(true);
                    GameEvents.InvokeConnected();
                    
                });
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[NetworkManager] 클라이언트 대기 오류: {e.Message}");
        }
    }

    private void UpdateSend()
    {
        if (socketClient == null || !socketClient.Connected) return;

        try
        {
            if (socketClient.Poll(0, SelectMode.SelectWrite))
            {
                byte[] packet = sendQueue.Pop();
                while (packet != null)
                {
                    socketClient.Send(packet);
                    packet = sendQueue.Pop();
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[NetworkManager] 전송 오류: {e.Message}");
            HandleDisconnection();
        }
    }

    private void UpdateReceive()
    {
        if (socketClient == null || !socketClient.Connected) return;

        try
        {
            while (socketClient.Poll(0, SelectMode.SelectRead))
            {
                byte[] lengthBuffer = new byte[4];
                int received = socketClient.Receive(lengthBuffer, 4, SocketFlags.None);

                if (received == 0)
                {
                    HandleDisconnection();
                    break;
                }

                if (received < 4) continue;

                int packetLength = BitConverter.ToInt32(lengthBuffer, 0);
                if (packetLength <= 0 || packetLength > 65535)
                {
                    Debug.LogError($"[NetworkManager] 잘못된 패킷 길이: {packetLength}");
                    continue;
                }

                byte[] packetData = new byte[packetLength];
                int totalReceived = 0;

                while (totalReceived < packetLength)
                {
                    int bytes = socketClient.Receive(packetData, totalReceived, packetLength - totalReceived, SocketFlags.None);
                    if (bytes == 0)
                    {
                        HandleDisconnection();
                        return;
                    }
                    totalReceived += bytes;
                }

                receiveQueue.Add(packetData);
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[NetworkManager] 수신 오류: {e.Message}");
            HandleDisconnection();
        }
    }

    private void HandleDisconnection()
    {
        if (isConnected || isServerMode)
        {
            isConnected = false;

            MainThreadDispatcher.Enqueue(() =>
            {
                OnConnectionChanged?.Invoke(false);
                GameEvents.InvokeDisconnected("Connection lost");
            });
        }
    }

    public void SendPacket(byte[] packet)
    {
            if (!isConnected)
            {
                return;
            }

        sendQueue.Add(packet);
    }

    private void ProcessReceivedPackets()
    {
        while (true)
        {
            byte[] packet = receiveQueue.Pop();
            if (packet == null) break;

            try
            {
                ushort packetId = PacketSerializer.GetPacketId(packet);
                byte[] payload = PacketSerializer.GetPacketData(packet);

                OnPacketReceived?.Invoke(packetId, payload);

                if (isServerMode)
                {
                    ProcessClientPacket(packetId, payload);
                }
                else
                {
                    ProcessServerPacket(packetId, payload);
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[NetworkManager] 패킷 처리 오류: {e.Message}");
            }
        }
    }



    private void ProcessClientPacket(ushort packetId, byte[] payload)
    {
        switch (packetId)
        {
            case PacketID.C_RequestMatch:
                HandleClientRequestMatch(payload);
                break;
            case PacketID.C_CancelMatch:
                HandleClientCancelMatch();
                break;
            case PacketID.C_SelectBet:
                HandleClientSelectBet(payload);
                break;
            case PacketID.C_CallOrFold:
                HandleClientCallOrFold(payload);
                break;
            case PacketID.C_SubmitCards:
                HandleClientSubmitCards(payload);
                break;
            case PacketID.C_Heartbeat:
                break;
            default:
                break;
        }
    }

    private PlayerInfo cachedClientInfo;

    private void HandleClientRequestMatch(byte[] payload)
    {
        if (payload != null && payload.Length > 0)
        {
            cachedClientInfo = PacketSerializer.ParseRequestMatch(payload);
        }
        else
        {
            cachedClientInfo = new PlayerInfo
            {
                PlayerId = "Client_" + random.Next(1000, 9999),
                Nickname = "Client",
                AvatarIndex = 0,
                Chips = 1000
            };
        }

        ProcessMatchAsync().Forget();
    }

    private async UniTaskVoid ProcessMatchAsync()
    {
        await UniTask.Delay(TimeSpan.FromSeconds(simulatedLatency));

        if (!isConnected) return;

        var hostInfo = GameManager.Instance?.CurrentState?.MyProfile ?? new PlayerInfo
        {
            PlayerId = "Host_" + random.Next(1000, 9999),
            Nickname = "Host",
            AvatarIndex = 0,
            Chips = 1000
        };

        var matchPacket = CreateMatchFoundPacket(hostInfo);
        SendPacket(matchPacket);

        var clientInfo = cachedClientInfo ?? new PlayerInfo
        {
            PlayerId = "Client_" + random.Next(1000, 9999),
            Nickname = "Client",
            AvatarIndex = 0,
                Chips = 1000
            };
        GameEvents.InvokeMatchFound(clientInfo);

        await UniTask.Delay(TimeSpan.FromSeconds(1f));
        StartRound();
    }

    private void HandleClientCancelMatch()
    {
        GameEvents.InvokeMatchingCancelled();
    }

    public void ResetRoundState()
    {
        hostBet = 0;
        clientBet = 0;
        hostBetReceived = false;
        clientBetReceived = false;
        
        hostSubmittedCards = null;
        clientSubmittedCards = null;
        hostCardsSubmitted = false;
        clientCardsSubmitted = false;
    }
    
    private void StartRound()
    {
        deck = PokerHandEvaluator.CreateFullDeck();
        PokerHandEvaluator.ShuffleDeck(deck, random);

        hostCards = new Card[8];
        clientCards = new Card[8];

        for (int i = 0; i < 8; i++)
        {
            hostCards[i] = deck[i];
            clientCards[i] = deck[i + 8];
        }

        hostBet = 0;
        clientBet = 0;
        hostBetReceived = false;
        clientBetReceived = false;
        
        hostSubmittedCards = null;
        clientSubmittedCards = null;
        hostCardsSubmitted = false;
        clientCardsSubmitted = false;

        var clientCardsPacket = CreateDealCardsPacket(clientCards);
        SendPacket(clientCardsPacket);

        var dummyEvaluation = new HandEvaluation { Rank = HandRank.HighCard };
        GameEvents.InvokeCardsDealt(hostCards, dummyEvaluation);
    }

    private void HandleClientSelectBet(byte[] payload)
    {
        using var ms = new MemoryStream(payload);
        using var reader = new BinaryReader(ms);
        clientBet = reader.ReadInt32();
        clientBetReceived = true;

        CheckBothBetsReceived();
    }

    public void HostSelectBet(int amount)
    {
        hostBet = amount;
        hostBetReceived = true;

        CheckBothBetsReceived();
    }

    private void CheckBothBetsReceived()
    {
        if (!hostBetReceived || !clientBetReceived) return;

        ProcessBetsAsync().Forget();
    }

    private async UniTaskVoid ProcessBetsAsync()
    {
        await UniTask.Delay(TimeSpan.FromSeconds(simulatedLatency));

        int responderForClient = BettingLogic.WhoNeedsResponse(clientBet, hostBet);
        var betsPacketForClient = CreateBetsRevealedPacket(clientBet, hostBet, responderForClient);
        SendPacket(betsPacketForClient);

        int responderForHost = BettingLogic.WhoNeedsResponse(hostBet, clientBet);
        GameEvents.InvokeBetsRevealed(hostBet, clientBet);

        if (responderForHost == 1)
        {
            GameEvents.InvokeResponseRequired(300, GameConfig.Instance.ResponseTimerDuration);
        }
        else if (responderForHost == -1)
        {
            GameEvents.InvokeWaitingOpponentResponse();
        }
        else
        {
        }
    }

    private void HandleClientCallOrFold(byte[] payload)
    {
        using var ms = new MemoryStream(payload);
        using var reader = new BinaryReader(ms);
        bool isCall = reader.ReadByte() == 1;

        if (isCall)
        {
            clientBet = 300;
        }
        else
        {

            var foldPacket = CreateFoldResultPacket(true);
            SendPacket(foldPacket);

            GameEvents.InvokeFoldResult(false);
        }
    }

    public void HostCallOrFold(bool isCall)
    {
        if (isCall)
        {
            hostBet = 300;
        }
        else
        {

            var foldPacket = CreateFoldResultPacket(false);
            SendPacket(foldPacket);

            GameEvents.InvokeFoldResult(true);
        }
    }
    
    private void HandleClientSubmitCards(byte[] payload)
    {
        clientSubmittedCards = PacketSerializer.ParseSubmitCards(payload);
        clientCardsSubmitted = true;
        
        GameEvents.InvokeOpponentCardSubmitted(clientSubmittedCards.Length);
        
        CheckBothPlayersReady();
    }
    
    public void HostSubmitCards(Card[] cards)
    {
        hostSubmittedCards = cards;
        hostCardsSubmitted = true;
        
        var opponentReadyPacket = CreateOpponentReadyPacket(cards.Length);
        SendPacket(opponentReadyPacket);
        
        CheckBothPlayersReady();
    }
    
    private byte[] CreateOpponentReadyPacket(int cardCount)
    {
        using var ms = new MemoryStream();
        using var writer = new BinaryWriter(ms);
        
        writer.Write(PacketID.S_OpponentReady);
        writer.Write((byte)cardCount);
        
        return WrapPacket(ms.ToArray());
    }
    
    private void CheckBothPlayersReady()
    {
        if (!hostCardsSubmitted || !clientCardsSubmitted)
        {
            return;
        }
        
        var bothReadyPacket = CreateBothReadyPacket(hostSubmittedCards);
        SendPacket(bothReadyPacket);
        
        GameEvents.InvokeBothPlayersReady(clientSubmittedCards);
        
        hostCardsSubmitted = false;
        clientCardsSubmitted = false;
    }
    
    private byte[] CreateBothReadyPacket(Card[] opponentCards)
    {
        using var ms = new MemoryStream();
        using var writer = new BinaryWriter(ms);
        
        writer.Write(PacketID.S_BothReady);
        writer.Write((byte)opponentCards.Length);
        
        foreach (var card in opponentCards)
        {
            writer.Write((byte)card.Suit);
            writer.Write((byte)card.Rank);
        }
        
        return WrapPacket(ms.ToArray());
    }



    private void ProcessServerPacket(ushort packetId, byte[] payload)
    {
        switch (packetId)
        {
            case PacketID.S_ConnectResult:
                HandleConnectResult(payload);
                break;
            case PacketID.S_MatchFound:
                HandleMatchFound(payload);
                break;
            case PacketID.S_MatchTimeout:
                GameEvents.InvokeMatchTimeout();
                break;
            case PacketID.S_DealCards:
                HandleDealCards(payload);
                break;
            case PacketID.S_BetsRevealed:
                HandleBetsRevealed(payload);
                break;
            case PacketID.S_FoldResult:
                HandleFoldResult(payload);
                break;
            case PacketID.S_BothReady:
                HandleBothReady(payload);
                break;
            case PacketID.S_OpponentReady:
                HandleOpponentReady(payload);
                break;
            case PacketID.S_Showdown:
                HandleShowdown(payload);
                break;
            case PacketID.S_RoundResult:
                HandleRoundResult(payload);
                break;
            case PacketID.S_MatchResult:
                HandleMatchResult(payload);
                break;
            case PacketID.S_OpponentDisconnect:
                GameEvents.InvokeOpponentDisconnected();
                break;
            default:
                break;
        }
    }

    private void HandleConnectResult(byte[] data)
    {
        var (success, playerId, message) = PacketSerializer.ParseConnectResult(data);
    }

    private void HandleMatchFound(byte[] data)
    {
        var opponent = PacketSerializer.ParseMatchFound(data);
        GameEvents.InvokeMatchFound(opponent);
    }

    private void HandleDealCards(byte[] data)
    {
        var cards = ParseDealCards8(data);
        var dummyEvaluation = new HandEvaluation { Rank = HandRank.HighCard };
        GameEvents.InvokeCardsDealt(cards, dummyEvaluation);
    }

    private void HandleBetsRevealed(byte[] data)
    {
        var (myBet, opponentBet, responder) = PacketSerializer.ParseBetsRevealed(data);
        GameEvents.InvokeBetsRevealed(myBet, opponentBet);

        if (responder == 1)
        {
            GameEvents.InvokeResponseRequired(300, GameConfig.Instance.ResponseTimerDuration);
        }
        else if (responder == -1)
        {
            GameEvents.InvokeWaitingOpponentResponse();
        }
    }

    private void HandleFoldResult(byte[] data)
    {
        using var ms = new MemoryStream(data);
        using var reader = new BinaryReader(ms);
        bool iDidFold = reader.ReadBoolean();
        GameEvents.InvokeFoldResult(iDidFold);
    }

    private void HandleBothReady(byte[] data)
    {
        var opponentCards = PacketSerializer.ParseBothReady(data);
        GameEvents.InvokeBothPlayersReady(opponentCards);
    }
    
    private void HandleOpponentReady(byte[] data)
    {
        using var ms = new MemoryStream(data);
        using var reader = new BinaryReader(ms);
        int cardCount = reader.ReadByte();
        GameEvents.InvokeOpponentCardSubmitted(cardCount);
    }
    
    private void HandleShowdown(byte[] data)
    {
        var (myCards, opponentCards, result) = PacketSerializer.ParseShowdown(data);
        var myEval = PokerHandEvaluator.Evaluate(myCards);
        var oppEval = PokerHandEvaluator.Evaluate(opponentCards);
        GameEvents.InvokeShowdown(myCards, opponentCards, myEval, oppEval);
    }

    private void HandleRoundResult(byte[] data)
    {
        var (result, chipChange, myWins, oppWins) = PacketSerializer.ParseRoundResult(data);
        GameEvents.InvokeScoreUpdate(myWins, oppWins);
    }

    private void HandleMatchResult(byte[] data)
    {
        var (isWinner, totalChipChange, myWins, oppWins) = PacketSerializer.ParseMatchResult(data);
        var resultInfo = new MatchResultInfo
        {
            IsWinner = isWinner,
            TotalChipChange = totalChipChange,
            MyFinalWins = myWins,
            OpponentFinalWins = oppWins
        };
        GameEvents.InvokeGameEnd(resultInfo);
    }



    private byte[] CreateMatchFoundPacket(PlayerInfo player)
    {
        using var ms = new MemoryStream();
        using var writer = new BinaryWriter(ms);

        writer.Write(PacketID.S_MatchFound);
        writer.Write(player.PlayerId ?? "");
        writer.Write(player.Nickname ?? "");
        writer.Write(player.AvatarIndex);
        writer.Write(player.Chips);

        return WrapPacket(ms.ToArray());
    }

    private byte[] CreateDealCardsPacket(Card[] cards)
    {
        using var ms = new MemoryStream();
        using var writer = new BinaryWriter(ms);

        writer.Write(PacketID.S_DealCards);
        writer.Write(cards.Length);
        foreach (var card in cards)
        {
            writer.Write(card.CardId);
        }

        return WrapPacket(ms.ToArray());
    }

    private byte[] CreateBetsRevealedPacket(int myBet, int opponentBet, int responder)
    {
        using var ms = new MemoryStream();
        using var writer = new BinaryWriter(ms);

        writer.Write(PacketID.S_BetsRevealed);
        writer.Write(myBet);
        writer.Write(opponentBet);
        writer.Write(responder);

        return WrapPacket(ms.ToArray());
    }

    private byte[] CreateFoldResultPacket(bool iDidFold)
    {
        using var ms = new MemoryStream();
        using var writer = new BinaryWriter(ms);

        writer.Write(PacketID.S_FoldResult);
        writer.Write(iDidFold);

        return WrapPacket(ms.ToArray());
    }

    private byte[] WrapPacket(byte[] payload)
    {
        using var ms = new MemoryStream();
        using var writer = new BinaryWriter(ms);

        writer.Write(payload.Length);
        writer.Write(payload);

        return ms.ToArray();
    }

    private Card[] ParseDealCards8(byte[] data)
    {
        using var ms = new MemoryStream(data);
        using var reader = new BinaryReader(ms);

        int count = reader.ReadInt32();
        var cards = new Card[count];
        for (int i = 0; i < count; i++)
        {
            int cardId = reader.ReadInt32();
            cards[i] = Card.FromId(cardId);
        }
        return cards;
    }



    public void StartMatchmaking()
    {
        if (isConnected || isServerMode)
        {
            return;
        }

        StartMatchmakingAsync().Forget();
    }

    private async UniTaskVoid StartMatchmakingAsync()
    {
        GameEvents.InvokeMatchingStarted();

        bool connected = await TryConnectAsClientAsync();

        if (connected)
        {
            RequestMatch();
        }
        else
        {
            StartHost();
            
            GameEvents.InvokeMatchingStarted();
        }
    }

    private async UniTask<bool> TryConnectAsClientAsync()
    {
        try
        {
            socketClient = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            socketClient.Blocking = false;

            var connectResult = socketClient.BeginConnect(serverAddress, serverPort, null, null);

            float waited = 0f;
            while (!connectResult.IsCompleted && waited < connectionTimeout)
            {
                await UniTask.Delay(100);
                waited += 0.1f;
            }

            if (connectResult.IsCompleted)
            {
                try
                {
                    socketClient.EndConnect(connectResult);
                    
                    if (socketClient.Connected)
                    {
                        socketClient.Blocking = true;
                        isConnected = true;
                        
                        OnConnectionChanged?.Invoke(true);
                        GameEvents.InvokeConnected();
                        
                        StartNetworkThread();
                        return true;
                    }
                }
                catch (SocketException)
                {
                }
            }

            CleanupClientSocket();
            return false;
        }
        catch (Exception e)
        {
            CleanupClientSocket();
            return false;
        }
    }

    private void CleanupClientSocket()
    {
        if (socketClient != null)
        {
            try
            {
                socketClient.Close();
            }
            catch { }
            socketClient = null;
        }
        isConnected = false;
    }

    public void RequestMatch()
    {
        if (isServerMode)
        {
            ProcessMatchAsync().Forget();
        }
        else
        {
            var myProfile = GameManager.Instance?.CurrentState?.MyProfile;
            var packet = PacketSerializer.CreateRequestMatchPacket(myProfile);
            SendPacket(packet);
        }
    }

    public void CancelMatch()
    {
        var packet = PacketSerializer.CreateCancelMatchPacket();
        SendPacket(packet);
        GameEvents.InvokeMatchingCancelled();
    }

    public void SelectBet(BetAmount amount)
    {
        if (isServerMode)
        {
            HostSelectBet((int)amount);
        }
        else
        {
            var packet = PacketSerializer.CreateSelectBetPacket((int)amount);
            SendPacket(packet);
        }
        GameEvents.InvokeMyBetSelected(amount);
    }

    public void Respond(BettingResponse response)
    {
        if (isServerMode)
        {
            HostCallOrFold(response == BettingResponse.Call);
        }
        else
        {
            var packet = PacketSerializer.CreateCallOrFoldPacket(response);
            SendPacket(packet);
        }
        GameEvents.InvokeMyResponseSelected(response);
    }

}


public class PacketQueue
{
    private readonly Queue<byte[]> queue = new Queue<byte[]>();
    private readonly object lockObj = new object();

    public void Add(byte[] data)
    {
        if (data == null || data.Length == 0) return;

        lock (lockObj)
        {
            queue.Enqueue(data);
        }
    }

    public byte[] Pop()
    {
        lock (lockObj)
        {
            return queue.Count > 0 ? queue.Dequeue() : null;
        }
    }

    public void Clear()
    {
        lock (lockObj)
        {
            queue.Clear();
        }
    }
}

public static class MainThreadDispatcher
{
    private static readonly Queue<Action> actions = new Queue<Action>();
    private static readonly object lockObj = new object();
    private static bool initialized;

    public static void Initialize()
    {
        if (initialized) return;

        var go = new GameObject("MainThreadDispatcher");
        go.AddComponent<MainThreadDispatcherBehaviour>();
        UnityEngine.Object.DontDestroyOnLoad(go);
        initialized = true;
    }

    public static void Enqueue(Action action)
    {
        if (action == null) return;
        
        lock (lockObj)
        {
            actions.Enqueue(action);
        }
    }

    public static void ProcessQueue()
    {
        lock (lockObj)
        {
            while (actions.Count > 0)
            {
                actions.Dequeue()?.Invoke();
            }
        }
    }
}

public class MainThreadDispatcherBehaviour : MonoBehaviour
{
    private void Update()
    {
        MainThreadDispatcher.ProcessQueue();
    }
}

