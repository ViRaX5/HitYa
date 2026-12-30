using System;
using System.Collections;
using UnityEngine;

// On the Bat prefab in Level. Shows the equipped bat and takes practice swings beside the stickman's head (BatReady clip),
// then ButtonClickHandler calls Swing on HIT and the stickman is launched when the bat reaches the head.
public class BatSwing : MonoBehaviour
{
    [SerializeField] Animator animator;
    [SerializeField] SpriteRenderer batRenderer;
    [SerializeField] Sprite[] batSprites;            // one picture per bat, in BatCatalog order (IDs 0..5)
    [SerializeField] TrailRenderer trail;            // drawn only during the hit
    [SerializeField] float swingSpeed = 2.5f;        // how much faster than the clip the hit plays
    [SerializeField] float contactPoint = 0.533f;    // how far into the BatHit clip (0-1) the bat touches the head

    void Start()
    {
        trail.emitting = false;

        int bat = BatCatalog.Equipped;
        if (bat < 0 || bat >= batSprites.Length || !BatCatalog.Owns(bat)) bat = BatCatalog.ClassicWood;
        batRenderer.sprite = batSprites[bat];
    }

    public void Swing(Action onContact)
    {
        StartCoroutine(SwingRoutine(onContact));
    }

    private IEnumerator SwingRoutine(Action onContact)
    {
        trail.emitting = true;
        animator.speed = swingSpeed;
        animator.Play("BatHit", 0, 0f);

        // Follow the clip itself, so the launch matches the bat on a slow frame and waits while paused
        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        while (!state.IsName("BatHit") || state.normalizedTime < contactPoint)
        {
            yield return null;
            state = animator.GetCurrentAnimatorStateInfo(0);
        }

        onContact();
    }
}
