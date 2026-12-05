using UnityEngine;

/// <summary>
/// Mantém a decoração do menu (cubos, naves e losango) enquadrada igual à cena montada no editor,
/// mesmo com a câmera do jogo em outra posição, com outro campo de visão ou dividida para os óculos.
/// </summary>
[DefaultExecutionOrder(9000)]
public class MenuDecoFollow : MonoBehaviour
{
    private Vector3    _localPosition;
    private Quaternion _localRotation;
    private float      _tan, _aspect;
    private bool       _captured;

    public void Capture(Camera cam)
    {
        if (cam == null) return;
        _localPosition = cam.transform.InverseTransformPoint(transform.position);
        _localRotation = Quaternion.Inverse(cam.transform.rotation) * transform.rotation;
        _tan    = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        _aspect = Mathf.Max(1.6f, cam.aspect);
        _captured = true;
    }

    void LateUpdate()
    {
        var view = VRCockpitView.Instance;
        if (!_captured || view == null) return;
        Camera cam = view.renderStereo && view.leftEyeCamera != null ? view.leftEyeCamera : view.mainCamera;
        if (cam == null) return;

        Transform eye = cam.transform;
        Vector3 local = _localPosition;
        if (view.renderStereo && view.rightEyeCamera != null)
            local.x += eye.InverseTransformPoint(view.rightEyeCamera.transform.position).x * 0.5f;

        // Afasta o conjunto quando a tela é mais estreita ou o campo de visão é outro
        float tan = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float fit = (_tan / tan) * Mathf.Max(1f, _aspect / cam.aspect);
        Quaternion rotation = eye.rotation * _localRotation;

        Vector3 pivot = ContentOffset;
        Vector3 pivotInCamera = local + _localRotation * pivot;
        pivotInCamera.z *= fit;
        transform.SetPositionAndRotation(eye.TransformPoint(pivotInCamera) - rotation * pivot, rotation);
    }

    private Vector3? _content;

    /// <summary>Centro visual do conjunto, no espaço local do próprio objeto.</summary>
    private Vector3 ContentOffset
    {
        get
        {
            if (_content.HasValue) return _content.Value;
            var renderers = GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return Vector3.zero;
            Bounds b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            _content = Quaternion.Inverse(transform.rotation) * (b.center - transform.position);
            return _content.Value;
        }
    }
}
