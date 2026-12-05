using UnityEngine;

/// <summary>
/// Faz obstáculos girarem lentamente no eixo Y para um efeito visual dinâmico.
/// </summary>
public class ObstacleRotator : MonoBehaviour
{
    public Vector3 rotationSpeed = new Vector3(0f, 15f, 5f);
    public Vector3 rotateSpeed { get => rotationSpeed; set => rotationSpeed = value; }

    void Update()
    {
        transform.Rotate(rotationSpeed * Time.deltaTime, Space.Self);
    }
}
