using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class ChasquiCameraFollow : MonoBehaviour
{
    public Transform target;
    [SerializeField, Min(.01f)] float smoothTime = .18f;
    Vector3 velocity;
    Vector3 shakeOffset;
    float shakeUntil, shakeDuration, shakeAmplitude;
    Camera view;
    Rect world = Rect.MinMaxRect(-18f, -12f, 18f, 12f);
    internal void SetWorldBounds(Rect bounds) => world = bounds;
    void Awake() { view = GetComponent<Camera>(); }
    void Start() { if (target != null) transform.position = DesiredPosition(); }
    Vector3 DesiredPosition()
    {
        float h = view.orthographicSize, w = h * view.aspect;
        return new Vector3(w * 2 >= world.width ? world.center.x : Mathf.Clamp(target.position.x, world.xMin + w, world.xMax - w),
            h * 2 >= world.height ? world.center.y : Mathf.Clamp(target.position.y + .6f, world.yMin + h, world.yMax - h), -10);
    }
    internal void Shake(float duration, float amplitude)
    {
        shakeDuration = duration;
        shakeUntil = Time.time + duration;
        shakeAmplitude = amplitude;
    }
    void LateUpdate()
    {
        if (target == null) return;
        Vector3 steady = Vector3.SmoothDamp(transform.position - shakeOffset, DesiredPosition(), ref velocity, smoothTime);
        float remaining = shakeUntil - Time.time;
        shakeOffset = remaining > 0 ? new Vector3(Mathf.Sin(Time.time * 102f), Mathf.Cos(Time.time * 134f) * .56f, 0) *
            (shakeAmplitude * remaining / shakeDuration) : Vector3.zero;
        transform.position = steady + shakeOffset;
    }
}
