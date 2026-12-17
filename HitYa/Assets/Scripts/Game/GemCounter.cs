// GemCounter.cs (Assets/Scripts/Game): on your gem text in the HUD
using TMPro;
using UnityEngine;

public class GemCounter : MonoBehaviour
{
    [SerializeField] TMP_Text label;         // drag your gem text here

    void Start() => Show();

    public void Show() => label.text = (GameSystems.Gems?.Balance ?? 0).ToString();
}
