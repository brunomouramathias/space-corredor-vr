using UnityEngine;
using System.Runtime.InteropServices;
using System.Collections.Generic;

/// <summary>
/// Provedor universal de input para Unity.
/// Resolve em definitivo o erro:
/// "InvalidOperationException: You are trying to read Input using the UnityEngine.Input class,
/// but you have switched active Input handling to Input System package in Player Settings."
///
/// Lê entradas via Win32 API (user32.dll) no Windows de forma nativa e direta,
/// completamente imune a conflitos do Unity Input System ou ActiveInputHandler.
/// </summary>
public static class UniversalInput
{
    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);

    private static readonly Dictionary<KeyCode, int> KeyToVk = new()
    {
        { KeyCode.A, 0x41 },
        { KeyCode.B, 0x42 },
        { KeyCode.C, 0x43 },
        { KeyCode.D, 0x44 },
        { KeyCode.E, 0x45 },
        { KeyCode.F, 0x46 },
        { KeyCode.G, 0x47 },
        { KeyCode.H, 0x48 },
        { KeyCode.I, 0x49 },
        { KeyCode.J, 0x4A },
        { KeyCode.K, 0x4B },
        { KeyCode.L, 0x4C },
        { KeyCode.M, 0x4D },
        { KeyCode.N, 0x4E },
        { KeyCode.O, 0x4F },
        { KeyCode.P, 0x50 },
        { KeyCode.Q, 0x51 },
        { KeyCode.R, 0x52 },
        { KeyCode.S, 0x53 },
        { KeyCode.T, 0x54 },
        { KeyCode.U, 0x55 },
        { KeyCode.V, 0x56 },
        { KeyCode.W, 0x57 },
        { KeyCode.X, 0x58 },
        { KeyCode.Y, 0x59 },
        { KeyCode.Z, 0x5A },
        { KeyCode.LeftArrow,    0x25 },
        { KeyCode.UpArrow,      0x26 },
        { KeyCode.RightArrow,   0x27 },
        { KeyCode.DownArrow,    0x28 },
        { KeyCode.Space,        0x20 },
        { KeyCode.LeftShift,    0x10 },
        { KeyCode.RightShift,   0x10 },
        { KeyCode.LeftControl,  0x11 },
        { KeyCode.RightControl, 0x11 },
        { KeyCode.Escape,       0x1B },
        { KeyCode.Return,       0x0D },
        { KeyCode.Tab,          0x09 }
    };

    private static readonly HashSet<KeyCode> _prevKeys = new();
    private static readonly HashSet<KeyCode> _keysHeldThisFrame = new();
    private static int _lastUpdateFrame = -1;

    private static bool IsWindows => Application.platform == RuntimePlatform.WindowsEditor || Application.platform == RuntimePlatform.WindowsPlayer;

    public static bool GetKey(KeyCode key)
    {
        // 1. Consulta nativa Windows OS (100% imune a erros do Unity Input System quando em Windows)
        if (IsWindows && KeyToVk.TryGetValue(key, out int vk))
        {
            try
            {
                if ((GetAsyncKeyState(vk) & 0x8000) != 0)
                    return true;
            }
            catch {}
        }

        // 2. Fallback seguro para UnityEngine.Input (nativo no macOS e Linux com activeInputHandler: 2)
        try
        {
            return Input.GetKey(key);
        }
        catch
        {
            return false;
        }
    }

    public static bool GetKeyDown(KeyCode key)
    {
        UpdateFrameState();

        bool isHeld = GetKey(key);
        bool wasHeld = _prevKeys.Contains(key);

        if (isHeld) _keysHeldThisFrame.Add(key);

        return isHeld && !wasHeld;
    }

    public static bool GetMouseButtonDown(int button)
    {
        if (IsWindows)
        {
            try
            {
                int vk = button == 0 ? 0x01 : (button == 1 ? 0x02 : 0x04);
                if ((GetAsyncKeyState(vk) & 0x8000) != 0) return true;
            }
            catch {}
        }

        try
        {
            if (Input.GetMouseButtonDown(button)) return true;
        }
        catch {}

        return false;
    }

    public static bool GetMouseButton(int button)
    {
        if (IsWindows)
        {
            try
            {
                int vk = button == 0 ? 0x01 : (button == 1 ? 0x02 : 0x04);
                if ((GetAsyncKeyState(vk) & 0x8000) != 0) return true;
            }
            catch {}
        }

        try
        {
            if (Input.GetMouseButton(button)) return true;
        }
        catch {}

        return false;
    }

    public static float GetAxisRaw(string axis)
    {
        float keyVal = 0f;
        if (axis == "Horizontal")
        {
            if (GetKey(KeyCode.A) || GetKey(KeyCode.LeftArrow))  keyVal -= 1f;
            if (GetKey(KeyCode.D) || GetKey(KeyCode.RightArrow)) keyVal += 1f;
        }
        else if (axis == "Vertical")
        {
            if (GetKey(KeyCode.W) || GetKey(KeyCode.UpArrow))   keyVal += 1f;
            if (GetKey(KeyCode.S) || GetKey(KeyCode.DownArrow)) keyVal -= 1f;
        }

        // Também consulta o InputManager nativo para capturar analógicos e D-Pad de controles Bluetooth no Android!
        float joyVal = 0f;
        try
        {
            joyVal = Input.GetAxisRaw(axis);
        }
        catch {}

        // Direcional (D-pad) dos controles no Android chega em eixos próprios
        if (Application.platform == RuntimePlatform.Android)
        {
            try
            {
                float pad = Input.GetAxisRaw(axis == "Horizontal" ? "DPadX" : "DPadY");
                if (Mathf.Abs(pad) > Mathf.Abs(joyVal)) joyVal = pad;
            }
            catch {}
        }

        return Mathf.Abs(keyVal) >= Mathf.Abs(joyVal) ? keyVal : joyVal;
    }

    private static void UpdateFrameState()
    {
        if (Time.frameCount != _lastUpdateFrame)
        {
            _prevKeys.Clear();
            foreach (var k in _keysHeldThisFrame)
                _prevKeys.Add(k);
            _keysHeldThisFrame.Clear();
            _lastUpdateFrame = Time.frameCount;
        }
    }

    // =========================================================================
    // SUPORTE A CONTROLE BLUETOOTH / GAMEPAD (Android, Windows, iOS)
    // =========================================================================

    /// <summary>
    /// Retorna verdadeiro se houver pelo menos um controle Bluetooth ou Gamepad conectado.
    /// </summary>
    public static bool IsGamepadConnected()
    {
        try
        {
            string[] joysticks = Input.GetJoystickNames();
            if (joysticks == null || joysticks.Length == 0) return false;
            foreach (string name in joysticks)
            {
                if (!string.IsNullOrEmpty(name)) return true;
            }
        }
        catch {}
        return false;
    }

    /// <summary>
    /// Verifica se um botão de joystick/controle Bluetooth está pressionado continuamente.
    /// Ex: 0 = Botão A / X, 1 = B / O, 5 = R1, 7 = R2 (Gatilho).
    /// </summary>
    public static bool GetJoystickButton(int buttonIndex)
    {
        if (buttonIndex < 0 || buttonIndex > 19) return false;
        KeyCode kc = (KeyCode)((int)KeyCode.JoystickButton0 + buttonIndex);
        try
        {
            return Input.GetKey(kc);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Verifica se um botão de joystick/controle Bluetooth acabou de ser pressionado neste frame.
    /// </summary>
    public static bool GetJoystickButtonDown(int buttonIndex)
    {
        if (buttonIndex < 0 || buttonIndex > 19) return false;
        KeyCode kc = (KeyCode)((int)KeyCode.JoystickButton0 + buttonIndex);
        try
        {
            return Input.GetKeyDown(kc);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Retorna verdadeiro se QUALQUER botão do controle Bluetooth foi pressionado neste frame.
    /// Útil para iniciar partidas, pular menus ou confirmar telas de Game Over no óculos VR.
    /// </summary>
    public static bool GetAnyJoystickButtonDown()
    {
        try
        {
            for (int i = 0; i <= 15; i++)
            {
                KeyCode kc = (KeyCode)((int)KeyCode.JoystickButton0 + i);
                if (Input.GetKeyDown(kc)) return true;
            }
        }
        catch {}
        return false;
    }

    /// <summary>
    /// Retorna verdadeiro se algum botão de disparo do controle Bluetooth estiver pressionado continuamente.
    /// Cobre A, B, X, Y (0-3), R1 (5) e R2 (7): em qualquer controle o botão principal atira.
    /// </summary>
    public static bool GetGamepadFireButton()
    {
        return GetJoystickButton(0) || GetJoystickButton(1) || GetJoystickButton(2) || GetJoystickButton(3) || GetJoystickButton(5) || GetJoystickButton(7);
    }

    /// <summary>
    /// Retorna verdadeiro apenas no frame em que um botão de ação/disparo foi pressionado (ideal para menus).
    /// </summary>
    public static bool GetGamepadFireButtonDown()
    {
        return GetJoystickButtonDown(0) || GetJoystickButtonDown(1) || GetJoystickButtonDown(2) || GetJoystickButtonDown(3) || GetJoystickButtonDown(5) || GetJoystickButtonDown(7);
    }

    /// <summary>
    /// Retorna verdadeiro se houve toque na tela (Android) OU clique com o botão esquerdo do mouse,
    /// devolvendo a posição em pixels na tela.
    /// </summary>
    public static bool TryGetTapDown(out Vector2 screenPos)
    {
        try
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began)
                {
                    screenPos = t.position;
                    return true;
                }
            }
        }
        catch {}

        if (GetMouseButtonDown(0))
        {
            try
            {
                screenPos = Input.mousePosition;
                return true;
            }
            catch {}
        }

        screenPos = Vector2.zero;
        return false;
    }
}
