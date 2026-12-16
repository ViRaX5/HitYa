// BackgroundLayer.cs (Assets/Scripts/Game): settings for one layer of the Level background
// Not a component: each layer is one entry in the Layers list on FlightBackground.
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class BackgroundLayer
{
    public string name;
    public Sprite[] sprites;                 // one sprite repeats side by side; with Scatter Count, these are scattered (clouds)
    public int sortingOrder;                 // lower = further back
    [Range(0f, 1f)] public float parallax;   // 0 = moves with the ground, 1 = stays with the camera
    [Range(0f, 1f)] public float zoomResist; // 0 = zooms like the ground, 1 = keeps its size on screen
    public float height;                     // top of the layer above the ground line (scattered: bottom of the band)
    public float scale = 1f;

    [Header("Scatter (clouds)")]
    public int scatterCount;                 // 0 = repeat the sprite; more = sprites scattered in each repeat
    public float scatterWidth = 30f;         // width of one repeat
    public float scatterHeight = 40f;        // height of the band above Height
    public Vector2 scatterScale = new Vector2(0.7f, 1.3f);

    // Built at runtime by FlightBackground, not saved
    [System.NonSerialized] public Transform root;
    [System.NonSerialized] public GameObject tile;
    [System.NonSerialized] public float tileWidth;
    [System.NonSerialized] public List<Transform> copies = new List<Transform>();
}
