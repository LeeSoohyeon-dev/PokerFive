using System;


public static class BettingLogic
{
    public static readonly int[] BetOptions = { 200, 250, 300 };

    public const int MinBet = 200;

    public const int MaxBet = 300;

    public static int WhoNeedsResponse(int myBet, int opponentBet)
    {
        if (opponentBet == MaxBet && myBet < MaxBet)
            return 1;
        if (myBet == MaxBet && opponentBet < MaxBet)
            return -1;
        return 0;
    }

    public static BetAmount ToBetAmount(int amount)
    {
        return amount switch
        {
            200 => BetAmount.TwoHundred,
            250 => BetAmount.TwoFifty,
            300 => BetAmount.ThreeHundred,
            _ => BetAmount.TwoHundred
        };
    }
}
