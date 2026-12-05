using UnityEngine;

/// <summary>
/// Câmera em terceira pessoa com suavização de posição e rotação Cinemachine-like manual.
/// </summary>
public class ShipCamera : MonoBehaviour
{
    [Header("Target")]
    public Transform target;

    [Header("Follow Settings")]
    public Vector3 offset           = new Vector3(0f, 2.5f, -9f);
    public float   positionSmooth   = 8f;
    public float   rotationSmooth   = 6f;
    public float   boostFOVIncrease = 15f;
    public float   baseFOV          = 65f;
    public float   fovSmooth        = 5f;

    [Header("Camera Shake")]
    public float shakeOnBoost     = 0.05f;
    public float shakeDecay       = 5f;

    private Camera     _cam;
    private float      _currentShake;
    private ShipFlightController _ship;

    void Start()
    {
        _cam  = GetComponent<Camera>();
        _ship = target != null ? target.GetComponent<ShipFlightController>() : null;
    }

    [Header("Menu Settings")]
    public Vector3 menuOffset = new Vector3(0f, 1.5f, -6f);

    void LateUpdate()
    {
        if (target == null) return;

        // Se o modo VR estiver ativo e gerenciando a visão, cede o controle ao VRCockpitView
        if (VRCockpitView.Instance != null && VRCockpitView.Instance.enabled) return;

        bool waiting = GameManager.Instance != null && GameManager.Instance.WaitingToStart;
        Vector3 activeOffset = waiting ? menuOffset : offset;

        // Position
        Vector3 desiredPos = target.TransformPoint(activeOffset);
        transform.position = Vector3.Lerp(transform.position, desiredPos, Time.deltaTime * positionSmooth);

        // Rotation — durante menu, mira ligeiramente à frente da nave para ver os obstáculos
        Quaternion desiredRot = Quaternion.LookRotation(target.forward, target.up);
        transform.rotation = Quaternion.Lerp(transform.rotation, desiredRot,
            Time.deltaTime * rotationSmooth);

        // FOV boost
        if (_cam != null && _ship != null)
        {
            float targetFOV = baseFOV + (_ship.IsBoosting ? boostFOVIncrease : 0f);
            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFOV, Time.deltaTime * fovSmooth);
        }

        // Shake
        if (_ship != null && _ship.IsBoosting)
            _currentShake = shakeOnBoost;
        _currentShake = Mathf.MoveTowards(_currentShake, 0f, Time.deltaTime * shakeDecay);
        if (_currentShake > 0f)
            transform.position += Random.insideUnitSphere * _currentShake;
    }
}
