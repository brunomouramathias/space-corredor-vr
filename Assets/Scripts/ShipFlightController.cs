using UnityEngine;

/// <summary>
/// Controlador de voo da nave para corredor espacial 3D arcade.
/// Suporta controle direto por W/S/A/D, Setas direcionais (↑/↓/←/→) e InputManager.
/// Movimenta a nave horizontalmente e verticalmente no tubo do corredor com limites físicos,
/// mantendo avanço contínuo para frente e estabilidade total contra rotações descontroladas.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class ShipFlightController : MonoBehaviour
{
    [Header("Forward Flight")]
    public float cruiseSpeed     = 35f;
    public float baseThrust      = 25f;
    public float boostMultiplier = 2.0f;
    public float brakeMultiplier = 0.5f;
    public float maxSpeed        = 120f;
    public float brakeDamping    = 0.88f;

    [Header("Steering (Guia)")]
    public float horizontalSpeed = 22f;
    public float verticalSpeed   = 18f;
    public float responsiveness  = 14f;
    [Tooltip("Raio do corredor cilíndrico estreito (arcade intenso com esquivas precisas)")]
    public float corridorRadius  = 5.0f;

    [Header("Visual Tilt / Roll")]
    public float tiltAngle  = 28f;
    public float pitchAngle = 14f;
    public float tiltSmooth = 10f;

    [Header("References")]
    public Transform      shipVisual;
    public ParticleSystem thrusterFX;
    public ParticleSystem boostFX;
    public AudioSource    thrusterAudio;

    public float CurrentSpeed  { get; private set; }
    public bool  IsBoosting    { get; private set; }
    public bool  IsBraking     { get; private set; }

    private Rigidbody _rb;
    private float _horizontalInput;
    private float _verticalInput;
    private float _invulnerableTimer;

    public bool IsInvulnerable => _invulnerableTimer > 0f;

#if UNITY_EDITOR
    // Piloto automático dos testes no editor
    [System.NonSerialized] public Vector2? debugSteer;
    [System.NonSerialized] public bool debugGodMode;
    [System.NonSerialized] public int  debugHits;
#endif

    void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _rb.useGravity     = false;
        _rb.linearDamping  = 0.2f;
        _rb.angularDamping = 10f;
        _rb.interpolation  = RigidbodyInterpolation.Interpolate;
        _rb.constraints    = RigidbodyConstraints.FreezeRotation;

        // Garante que a nave tem a tag correta para ser detectada por inimigos e projéteis
        if (!gameObject.CompareTag("Player"))
            gameObject.tag = "Player";

        // Garante colisor justo e milimétrico ao casco da nave (sem colisões fantasmas à distância)
        var col = GetComponent<CapsuleCollider>();
        if (col != null)
        {
            col.radius = 0.28f;
            col.height = 1.9f;
            col.direction = 2; // Z-axis
            col.center = new Vector3(0f, 0.08f, 0.3f);
        }

        // Garante que campos não serializados na cena nunca fiquem zerados
        if (horizontalSpeed <= 0.1f) horizontalSpeed = 22f;
        if (verticalSpeed <= 0.1f)   verticalSpeed   = 18f;
        if (cruiseSpeed <= 0.1f)     cruiseSpeed     = 35f;
        if (corridorRadius <= 0.1f || corridorRadius > 6.0f) corridorRadius = 5.0f;
        if (responsiveness <= 0.1f)  responsiveness  = 14f;
        if (boostMultiplier <= 0.1f) boostMultiplier = 2.0f;
        if (brakeMultiplier <= 0.1f) brakeMultiplier = 0.5f;
    }

    void Update()
    {
        GatherInput();
        HandleFocus();
        HandleVisualTilt();
        HandleParticles();
        HandleAudio();

        if (_invulnerableTimer > 0f)
            _invulnerableTimer -= Time.deltaTime;
    }

    void HandleFocus()
    {
        // Se clicar na tela do jogo, garante que o cursor fica preso e o jogo recebe foco
        if (UniversalInput.GetMouseButtonDown(0))
        {
            Cursor.visible   = false;
            Cursor.lockState = CursorLockMode.Confined;
        }
    }

    void FixedUpdate()
    {
        if (GameManager.Instance != null && (GameManager.Instance.GameOver || GameManager.Instance.Victory))
        {
            _rb.linearVelocity = Vector3.zero;
            return;
        }

        ApplyMovement();
        ClampToCorridor();
    }

    void GatherInput()
    {
        // 1. Suporte a Realidade Virtual (VR) e Controle Bluetooth
        if (VRInputProvider.Instance != null && VRInputProvider.Instance.isEnabled)
        {
            _horizontalInput = VRInputProvider.Instance.MoveInput.x;
            _verticalInput   = VRInputProvider.Instance.MoveInput.y;

            IsBoosting = VRInputProvider.Instance.IsBoosting;
            IsBraking  = VRInputProvider.Instance.IsBraking;
        }
        else
        {
            // 2. Modo Clássico (Teclado e Eixos Tradicionais)
            float h = UniversalInput.GetAxisRaw("Horizontal");
            float v = UniversalInput.GetAxisRaw("Vertical");

            IsBoosting = UniversalInput.GetKey(KeyCode.LeftShift) || UniversalInput.GetKey(KeyCode.RightShift);
            IsBraking  = UniversalInput.GetKey(KeyCode.Space);

            _horizontalInput = Mathf.Clamp(h, -1f, 1f);
            _verticalInput   = Mathf.Clamp(v, -1f, 1f);
        }

#if UNITY_EDITOR
        if (debugSteer.HasValue)
        {
            _horizontalInput = debugSteer.Value.x;
            _verticalInput   = debugSteer.Value.y;
            IsBoosting = IsBraking = false;
        }
#endif
    }

    void ApplyMovement()
    {
        // Velocidade para frente (Z)
        float targetFwd = cruiseSpeed;
        if (IsBoosting) targetFwd *= boostMultiplier;
        else if (IsBraking) targetFwd *= brakeMultiplier;

        // Velocidades laterais (X) e verticais (Y)
        float targetX = _horizontalInput * horizontalSpeed;
        float targetY = _verticalInput   * verticalSpeed;

        Vector3 targetVelocity = new Vector3(targetX, targetY, targetFwd);

        // Interpolação suave e imediata da velocidade
        _rb.linearVelocity = Vector3.Lerp(_rb.linearVelocity, targetVelocity, Time.fixedDeltaTime * responsiveness);

        // Estabilização: zera rotação física e angular para manter direção frontal
        _rb.angularVelocity = Vector3.zero;
        transform.rotation  = Quaternion.identity;

        CurrentSpeed = _rb.linearVelocity.magnitude;
    }

    void ClampToCorridor()
    {
        // Mantém a nave estritamente dentro do cilindro do corredor
        Vector3 pos = transform.position;
        Vector2 xy = new Vector2(pos.x, pos.y);
        if (xy.magnitude > corridorRadius)
        {
            xy = xy.normalized * corridorRadius;
            transform.position = new Vector3(xy.x, xy.y, pos.z);

            // Zera qualquer componente de velocidade que queira empurrar para fora do tubo
            Vector2 velXY = new Vector2(_rb.linearVelocity.x, _rb.linearVelocity.y);
            float dot = Vector2.Dot(velXY, xy.normalized);
            if (dot > 0f)
            {
                velXY -= dot * xy.normalized;
                _rb.linearVelocity = new Vector3(velXY.x, velXY.y, _rb.linearVelocity.z);
            }
        }
    }

    void HandleVisualTilt()
    {
        // Inclinação visual da malha da nave:
        // Vira para o lado (roll) e empina levemente (pitch) ao guiar
        float targetRoll  = -_horizontalInput * tiltAngle;
        float targetPitch = -_verticalInput   * pitchAngle;
        Quaternion targetRot = Quaternion.Euler(targetPitch, 0f, targetRoll);

        if (shipVisual != null)
        {
            shipVisual.localRotation = Quaternion.Slerp(shipVisual.localRotation, targetRot, Time.deltaTime * tiltSmooth);
        }
    }

    void HandleParticles()
    {
        if (thrusterFX != null && !thrusterFX.isPlaying) thrusterFX.Play();
        if (boostFX != null)
        {
            if (IsBoosting  && !boostFX.isPlaying) boostFX.Play();
            if (!IsBoosting &&  boostFX.isPlaying) boostFX.Stop();
        }
    }

    void HandleAudio()
    {
        if (thrusterAudio == null) return;
        float t = Mathf.Clamp01(CurrentSpeed / maxSpeed);
        thrusterAudio.volume = Mathf.Lerp(thrusterAudio.volume, 0.3f + t * 0.5f, Time.deltaTime * 3f);
        thrusterAudio.pitch  = Mathf.Lerp(thrusterAudio.pitch,  0.9f + t * 0.4f, Time.deltaTime * 3f);
    }

    /// <summary>
    /// Ponto único de dano na nave (tiros, minas, colisões). Abre uma janela de invulnerabilidade
    /// para um mesmo ataque não tirar várias vidas de uma vez. Retorna true se houve dano.
    /// </summary>
    public bool TryTakeHit(float window = 1.5f, string source = "")
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.WaitingToStart || gm.GameOver || gm.Victory) return false;
        if (_invulnerableTimer > 0f) return false;
        _invulnerableTimer = window;
#if UNITY_EDITOR
        debugHits++;
        Debug.Log($"[Combate] Nave atingida: {source}");
        if (debugGodMode) { gm.hud?.FlashDamage(); return true; }
#endif
        gm.OnShipCollision();
        return true;
    }

    void OnCollisionEnter(Collision col)
    {
        HandleObstacleHit(col.gameObject, col.collider);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Obstacle"))
            HandleObstacleHit(other.gameObject, other);
    }

    void HandleObstacleHit(GameObject go, Collider col)
    {
        if (go.CompareTag("Obstacle"))
        {
            // Desativa colisor do obstáculo para que a nave NÃO fique fisicamente bloqueada
            // e para evitar que OnCollision + OnTrigger disparem duas vezes para o mesmo objeto
            if (col != null) col.enabled = false;
            Destroy(go, 0.15f);

            TryTakeHit(2.5f, "obstáculo");   // janela confortável de invulnerabilidade pós-impacto
        }
    }
}
