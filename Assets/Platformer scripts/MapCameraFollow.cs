using UnityEngine;

/// <summary>
/// Camera follow player trên map — smooth, có giới hạn biên.
/// Gắn vào Main Camera của Map scene.
/// </summary>
public class MapCameraFollow : MonoBehaviour
{
    [Header("Target")]
    public Transform target;

    [Header("Follow Settings")]
    public float smoothTime = 0.15f;
    public Vector3 offset = new Vector3(0, 1.5f, -10f);

    [Header("Map Bounds (để 0 = không giới hạn)")]
    public float boundLeft = 0f;
    public float boundRight = 0f;
    public float boundBottom = 0f;
    public float boundTop = 0f;
    public bool useBounds = false;

    private Vector3 velocity = Vector3.zero;
    private Camera cam;

    private void Awake() => cam = GetComponent<Camera>();

    private void LateUpdate()
    {
        if (target == null) return;

        Vector3 desired = target.position + offset;

        // Clamp trong bounds nếu bật
        if (useBounds && cam != null)
        {
            float halfH = cam.orthographicSize;
            float halfW = halfH * cam.aspect;
            desired.x = Mathf.Clamp(desired.x, boundLeft + halfW, boundRight - halfW);
            desired.y = Mathf.Clamp(desired.y, boundBottom + halfH, boundTop - halfH);
        }

        desired.z = offset.z; // giữ nguyên Z

        transform.position = Vector3.SmoothDamp(
            transform.position, desired, ref velocity, smoothTime);
    }
}