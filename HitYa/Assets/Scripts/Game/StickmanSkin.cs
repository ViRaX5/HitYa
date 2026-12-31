using UnityEngine;

// On the stickman in Level, next to Launcher. Draws him with the equipped skin's material.
// Only the look changes: the hit, the flight and the coins stay the same.
public class StickmanSkin : MonoBehaviour
{
    [SerializeField] SpriteRenderer[] stickmanRenderers;   // the afraid and the flying stickman
    [SerializeField] Material[] skinMaterials;             // one per skin, in SkinCatalog order; the Classic is empty and keeps the normal look

    void Start()
    {
        int skin = SkinCatalog.Equipped;
        if (skin >= skinMaterials.Length || skinMaterials[skin] == null) return;

        foreach (SpriteRenderer stickman in stickmanRenderers)
            stickman.sharedMaterial = skinMaterials[skin];
    }
}
