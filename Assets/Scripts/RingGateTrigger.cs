using UnityEngine;

/// <summary>
/// Trigger do anel de passagem. Ao cruzar, concede pontuação e dispara feedback visual.
/// </summary>
public class RingGateTrigger : MonoBehaviour
{
    public int  bonusScore    = 100;
    public bool rotateRing    = true;
    public float rotateSpeed  = 30f;
    public ParticleSystem passFX;
    public Light ringLight;

    private bool _passed = false;

    void Update()
    {
        if (rotateRing) transform.Rotate(0f, 0f, rotateSpeed * Time.deltaTime);
    }

    void OnTriggerEnter(Collider other)
    {
        if (_passed) return;
        if (!other.CompareTag("Player")) return;

        _passed = true;
        GameManager.Instance?.OnRingPassed(bonusScore);

        if (passFX != null) passFX.Play();
        if (ringLight != null) StartCoroutine(FlashLight());

        Invoke(nameof(Reactivate), 2f);
    }

    System.Collections.IEnumerator FlashLight()
    {
        if (ringLight == null) yield break;
        float orig = ringLight.intensity;
        ringLight.intensity = 8f;
        yield return new WaitForSeconds(0.2f);
        ringLight.intensity = orig;
    }

    void Reactivate() => _passed = false;
}
