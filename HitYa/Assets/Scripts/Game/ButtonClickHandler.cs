using System;
using UnityEngine;
using UnityEngine.Splines;
using TMPro;

public class ButtonClickHandler : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI distance;
    [SerializeField] TextMeshProUGUI buttonText;
    [SerializeField] GameObject button;
    [SerializeField] GameObject angleGauge;
    [SerializeField] GameObject powerBar;

    [SerializeField] SplineAnimate angleArrow;
    [SerializeField] SplineAnimate powerArrow;

    [SerializeField] Launcher stickmanLauncher;
    [SerializeField] BatSwing bat;           // swings on HIT, the launch waits until it reaches the head

    [SerializeField] double strength = 100;

    private double angleHit = 0;

    private double powerHit = 0;


    public bool playing = false;
    public SplineAnimate AngleArrow => angleArrow;
    public SplineAnimate PowerArrow => powerArrow;
    public GameObject HitButtonObject => button;
    public event Action OnAngleSet;
    public event Action OnHitPressed;

    private int dis = 0;
    private bool runStarted = false;
    private bool runFinished = false;

    void Start()
    {
        powerBar.SetActive(false);
        powerArrow.gameObject.SetActive(false);

        if (!ScreenFlow.IsTutorialReplay)
        {
            int equippedBat = BatCatalog.Equipped;
            int coinsBalance = Services.Coins?.Balance ?? 0;
            Services.Analytics?.LevelStarted(
                ScreenFlow.CurrentLevelIndex,
                equippedBat,
                BatCatalog.Name(equippedBat),
                coinsBalance);
        }
    }
    void Update()
    {
        if (playing && stickmanLauncher != null)
        {
            int newDis = stickmanLauncher.CurrentDistance;
            if (newDis != dis)
            {
                dis = newDis;
                distance.SetText("Distance: {0}", dis);
            }
        }
    }

    public void OnButtonClick()
    {
        if (buttonText == null)
        {
            return;
        }
        if (buttonText.text == "SET")
        {
            float angleClamped = angleArrow.NormalizedTime;
            angleHit = angleClamped * 90.0;

            buttonText.text = "HIT";
            angleGauge.SetActive(false);
            angleArrow.gameObject.SetActive(false);
            powerBar.SetActive(true);
            powerArrow.gameObject.SetActive(true);
            Services.Haptics?.Play(Haptic.Click);
            OnAngleSet?.Invoke();
        }
        else
        {
            float powerClamped = powerArrow.NormalizedTime;
            powerHit = (1 - powerClamped) * strength;
            button.SetActive(false);
            powerBar.SetActive(false);
            powerArrow.gameObject.SetActive(false);
            distance.SetText("Distance: {0}", dis);
            OnHitPressed?.Invoke();

            if (bat != null) bat.Swing(LaunchStickman);
            else LaunchStickman();

            GameLog.Log($"Angle Hit: {angleHit} | Power Hit: {powerHit}");
        }

    }

    private void LaunchStickman()            // called by BatSwing when the bat touches the head
    {
        float power01 = strength > 0.0 ? Mathf.Clamp01((float)(powerHit / strength)) : 1f;

        stickmanLauncher.Launch(angleHit, powerHit);
        Services.Haptics?.PlayScaled(power01);
        runStarted = true;
        playing = true;
    }

    public void PausedClicked()
    {
        playing = false;
    }

    public void ResumeClicked()
    {
        playing = runStarted && !runFinished;
    }
}
