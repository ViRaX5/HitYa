using UnityEngine;

public static class GameSystems
{
    public static ICoinService Coins
    {
        get => Services.Coins;
        set => Services.Coins = value;
    }

    public static IGemService Gems
    {
        get => Services.Gems;
        set => Services.Gems = value;
    }
}
