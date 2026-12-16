using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float smoothTime = 0.03f;   // Much snappier
    [SerializeField] private float minY = 0f;

    [Header("Dynamic Zoom")]
    [SerializeField] private float baseZoom = 5f;        // Match your Main Camera's starting Size
    [SerializeField] private float maxZoom = 12f;        // Furthest it will zoom out
    [SerializeField] private float zoomPerHeight = 0.3f; // How much to zoom out per unit of height
    [SerializeField] private float zoomSmoothTime = 0.25f;
    [SerializeField] private Rigidbody2D targetRb;
    [SerializeField] private float zoomPerSpeed = 0.3f;

    [SerializeField] private float lookAheadFactor = 0.08f; // How far ahead to shift based on X speed
    [SerializeField] private float maxLookAhead = 2.5f;     // Cap so the stickman stays on screen

    [Header("Landing")]
    [SerializeField] private Collider2D landingGround;
    [SerializeField] private float landingZoom = 3.5f;
    [SerializeField] private float landingApproachHeight = 5f;

    private const float LandingContactHeight = 1.25f;

    private float yVelocity = 0f;
    private float currentLookAhead = 0f;
    private float lookAheadVelocity = 0f;

    private Camera cam;
    private Vector3 offset;
    private Vector3 velocity = Vector3.zero;
    private float zoomVelocity = 0f;
    private float startY;

    void Start()
    {
        cam = GetComponent<Camera>();
        if (cam != null) baseZoom = cam.orthographicSize;

        if (target == null) return;
        offset = transform.position - target.position;
        startY = target.position.y;
    }

    void LateUpdate()
    {
        if (target == null) return;

        float desiredY = Mathf.Max(target.position.y + offset.y, minY);
        float landingBlend = 0f;
        if (landingGround != null)
        {
            var groundBounds = landingGround.bounds;
            if (target.position.x >= groundBounds.min.x && target.position.x <= groundBounds.max.x)
            {
                // Pull in toward the ground as the stickman enters the landing area.
                float groundY = groundBounds.max.y;
                float heightAboveGround = target.position.y - groundY;
                landingBlend = Mathf.InverseLerp(landingApproachHeight, LandingContactHeight, heightAboveGround);
                landingBlend = Mathf.SmoothStep(0f, 1f, landingBlend);
                desiredY = Mathf.Lerp(desiredY, groundY + landingZoom * 0.6f, landingBlend);
            }
        }

        // Lock X to the target with less look-ahead for the landing close-up.
        float speedX = targetRb != null ? targetRb.linearVelocity.x : 0f;
        float desiredLookAhead = Mathf.Clamp(speedX * lookAheadFactor, 0f, maxLookAhead);
        currentLookAhead = Mathf.SmoothDamp(currentLookAhead, desiredLookAhead, ref lookAheadVelocity, 0.2f);

        float targetX = target.position.x + offset.x + currentLookAhead * (1f - landingBlend);

        float targetY = Mathf.SmoothDamp(transform.position.y, desiredY, ref yVelocity, smoothTime);

        transform.position = new Vector3(targetX, targetY, transform.position.z);

        // Blend the flight zoom into a close-up at ground level.
        if (cam != null)
        {
            float heightAboveStart = Mathf.Max(0f, target.position.y - startY);
            float speed = targetRb != null ? targetRb.linearVelocity.magnitude : 0f;
            float targetZoom = Mathf.Clamp(
                baseZoom + (heightAboveStart * zoomPerHeight) + (speed * zoomPerSpeed),
                baseZoom,
                maxZoom
            );
            targetZoom = Mathf.Lerp(targetZoom, landingZoom, landingBlend);
            cam.orthographicSize = Mathf.SmoothDamp(cam.orthographicSize, targetZoom, ref zoomVelocity, zoomSmoothTime);
        }
    }

    //void LateUpdate()
    //{
    //    if (target == null) return;

    //    // 1. Snappy position follow
    //    Vector3 desiredPosition = target.position + offset;
    //    desiredPosition.y = Mathf.Max(desiredPosition.y, minY);
    //    desiredPosition.z = transform.position.z;

    //    transform.position = Vector3.SmoothDamp(
    //        transform.position,
    //        desiredPosition,
    //        ref velocity,
    //        smoothTime
    //    );

    //    // 2. Zoom out as the stickman flies higher
    //    if (cam != null)
    //    {
    //        float heightAboveStart = Mathf.Max(0f, target.position.y - startY);
    //        float speed = targetRb != null ? targetRb.linearVelocity.magnitude : 0f;

    //        float targetZoom = Mathf.Clamp(
    //            baseZoom + (heightAboveStart * zoomPerHeight) + (speed * zoomPerSpeed),
    //            baseZoom,
    //            maxZoom
    //        );

    //        cam.orthographicSize = Mathf.SmoothDamp(cam.orthographicSize, targetZoom, ref zoomVelocity, zoomSmoothTime);
    //    }
    //}
}