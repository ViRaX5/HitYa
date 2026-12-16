// FlightBackground.cs (Assets/Scripts/Game): on an empty "Flight Background Layers" object in the Level scene
// Builds the sky and the background layers at start, then moves them with the camera every frame:
// far layers move and zoom less than near ones (parallax), and every layer repeats sideways forever.
// Also fades the art from sketch to color as the stickman flies farther.
using UnityEngine;

[DefaultExecutionOrder(100)]   // runs after CameraFollow has moved the camera this frame
public class FlightBackground : MonoBehaviour
{
    [SerializeField] Camera cam;                  // the Main Camera
    [SerializeField] Transform stickman;          // the stickman, its X position drives the color fade
    [SerializeField] Material skyMaterial;        // Materials/BackgroundSky
    [SerializeField] Material layerMaterial;      // Materials/BackgroundSketch
    [SerializeField] float groundY = -6.63f;      // top of the Ground collider
    [SerializeField] float cameraHeightAboveGround = 2.5f;  // camera height where the layers sit exactly at their Height
    [SerializeField] int skySortingOrder = -40;

    [Header("Sketch To Color")]
    [SerializeField] float colorStartX = 5f;      // stickman X where color starts to appear
    [SerializeField] float colorEndX = 150f;      // stickman X where the art is in full color

    [SerializeField] BackgroundLayer[] layers =
    {
        new BackgroundLayer { name = "Clouds Far", sortingOrder = -38, parallax = 0.9f, zoomResist = 0.6f, height = 3f, scale = 0.5f,
                              scatterCount = 22, scatterWidth = 30f, scatterHeight = 45f, scatterScale = new Vector2(0.6f, 1.2f) },
        new BackgroundLayer { name = "Mountains", sortingOrder = -36, parallax = 0.85f, zoomResist = 0.5f, height = 3.2f, scale = 0.5f },
        new BackgroundLayer { name = "Hills Far", sortingOrder = -34, parallax = 0.65f, zoomResist = 0.35f, height = 1.8f, scale = 0.6f },
        new BackgroundLayer { name = "Clouds Near", sortingOrder = -32, parallax = 0.5f, zoomResist = 0.2f, height = 4f, scale = 0.9f,
                              scatterCount = 8, scatterWidth = 30f, scatterHeight = 40f, scatterScale = new Vector2(0.8f, 1.3f) },
        new BackgroundLayer { name = "Hills Mid", sortingOrder = -30, parallax = 0.35f, zoomResist = 0.15f, height = 1f, scale = 0.8f },
        new BackgroundLayer { name = "Ground", sortingOrder = -28, parallax = 0f, zoomResist = 0f, height = 0f, scale = 0.8f },
    };

    const string ColorAmount = "_BackgroundColorAmount";   // read by both background shaders
    const string HorizonY = "_BackgroundHorizonY";         // read by the sky shader

    Transform sky;
    float startCamX;
    float referenceZoom;

    void Start()
    {
        startCamX = cam.transform.position.x;
        referenceZoom = cam.orthographicSize;
        Shader.SetGlobalFloat(HorizonY, groundY);
        Shader.SetGlobalFloat(ColorAmount, 0f);

        CreateSky();
        for (int i = 0; i < layers.Length; i++)
        {
            CreateLayer(layers[i], i);
        }
        LateUpdate();
    }

    void LateUpdate()
    {
        Vector3 camPos = cam.transform.position;
        float viewHeight = 2f * cam.orthographicSize;
        float viewWidth = viewHeight * cam.aspect;

        // The sky always fills the screen
        sky.position = new Vector3(camPos.x, camPos.y, 0f);
        sky.localScale = new Vector3(viewWidth * 1.1f, viewHeight * 1.1f, 1f);

        float cameraRefY = groundY + cameraHeightAboveGround;
        foreach (var layer in layers)
        {
            if (layer.tile == null) continue;

            // How much this layer zooms and follows the camera
            float scale = Mathf.Pow(cam.orthographicSize / referenceZoom, layer.zoomResist);
            float follow = 1f - layer.parallax;

            float offsetY = groundY + layer.height - cameraRefY;
            float y = camPos.y + scale * (offsetY - (camPos.y - cameraRefY) * follow);

            // Repeat sideways: place enough copies to cover the view, wrapped around the camera
            float width = layer.tileWidth * scale;
            float wrapped = Mathf.Repeat(-(camPos.x - startCamX) * follow * scale, width);
            int copiesPerSide = Mathf.CeilToInt(viewWidth * 0.5f / width) + 1;
            EnsureCopies(layer, copiesPerSide * 2);

            layer.root.position = new Vector3(camPos.x + wrapped - copiesPerSide * width, y, 0f);
            layer.root.localScale = new Vector3(scale, scale, 1f);
        }

        if (stickman != null)
        {
            Shader.SetGlobalFloat(ColorAmount, Mathf.InverseLerp(colorStartX, colorEndX, stickman.position.x));
        }
    }

    void CreateSky()
    {
        // A 1x1 unit white sprite, colored by the sky shader
        Texture2D white = Texture2D.whiteTexture;
        Sprite sprite = Sprite.Create(white, new Rect(0, 0, white.width, white.height), new Vector2(0.5f, 0.5f), white.width);
        sky = CreateSprite("Sky", sprite, skyMaterial, skySortingOrder, transform).transform;
    }

    void CreateLayer(BackgroundLayer layer, int index)
    {
        if (layer.sprites == null || layer.sprites.Length == 0 || layer.sprites[0] == null) return;

        layer.root = new GameObject(layer.name).transform;
        layer.root.SetParent(transform, false);
        layer.tile = new GameObject("Tile 0");
        layer.tile.transform.SetParent(layer.root, false);

        if (layer.scatterCount > 0)
        {
            // Scatter the sprites over one repeat, the same way every run
            var random = new System.Random(index * 7919 + 17);
            for (int i = 0; i < layer.scatterCount; i++)
            {
                Sprite sprite = layer.sprites[i % layer.sprites.Length];
                float size = layer.scale * Mathf.Lerp(layer.scatterScale.x, layer.scatterScale.y, (float)random.NextDouble());
                var piece = CreateSprite(sprite.name, sprite, layerMaterial, layer.sortingOrder, layer.tile.transform);
                piece.transform.localPosition = new Vector3((float)random.NextDouble() * layer.scatterWidth,
                                                            (float)random.NextDouble() * layer.scatterHeight, 0f);
                piece.transform.localScale = new Vector3(size, size, 1f);
            }
            layer.tileWidth = layer.scatterWidth;
        }
        else
        {
            // One sprite, moved so its top-left corner sits at the tile origin
            Sprite sprite = layer.sprites[0];
            var piece = CreateSprite(sprite.name, sprite, layerMaterial, layer.sortingOrder, layer.tile.transform);
            Bounds bounds = sprite.bounds;
            piece.transform.localScale = new Vector3(layer.scale, layer.scale, 1f);
            piece.transform.localPosition = new Vector3(-bounds.min.x * layer.scale, -bounds.max.y * layer.scale, 0f);
            layer.tileWidth = bounds.size.x * layer.scale;
        }

        layer.copies.Clear();
        layer.copies.Add(layer.tile.transform);
    }

    void EnsureCopies(BackgroundLayer layer, int count)
    {
        while (layer.copies.Count < count)
        {
            var copy = Instantiate(layer.tile, layer.root);
            copy.name = "Tile " + layer.copies.Count;
            layer.copies.Add(copy.transform);
        }
        for (int i = 0; i < layer.copies.Count; i++)
        {
            layer.copies[i].localPosition = new Vector3(i * layer.tileWidth, 0f, 0f);
        }
    }

    GameObject CreateSprite(string objectName, Sprite sprite, Material material, int sortingOrder, Transform parent)
    {
        var go = new GameObject(objectName);
        go.transform.SetParent(parent, false);
        var spriteRenderer = go.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = sprite;
        spriteRenderer.sharedMaterial = material;
        spriteRenderer.sortingOrder = sortingOrder;
        return go;
    }
}
