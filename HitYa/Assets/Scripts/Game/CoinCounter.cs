// CoinCounter.cs (Assets/Scripts/Game): on your coin text in the HUD
using TMPro;
using UnityEngine;

public class CoinCounter : MonoBehaviour
{
    [SerializeField] TMP_Text label;         // drag your coin text here

    void Start() => Show();

    public void Add(int amount)              // a button: On Click () → CoinCounter.Add, 10
    {
        GameSystems.Coins.AddCoins(amount);
        Show();
    }

    public void Show() => label.text = GameSystems.Coins.Balance.ToString();   // RoundOver calls it again after the run's coins are added
}
