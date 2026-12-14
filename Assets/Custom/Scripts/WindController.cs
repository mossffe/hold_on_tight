using UnityEngine;

class WindController : MonoBehaviour
{
    Vector3 windDirection;
    [SerializeField] float baseForce = 0f;
    [SerializeField] float gustStrength = 100f;
    [SerializeField] float gustFrequency = 0.5f;

    [SerializeField] Rigidbody rb;
    float noiseSeed = 0f;

    [SerializeField] bool windEnabled = false;
    [SerializeField] ParticleSystem particles;

    void Awake()
    {
        windDirection = rb.transform.right;
        particles.transform.rotation = rb.transform.rotation;
        particles.gameObject.SetActive(false);
    }

    void FixedUpdate()
    {
        if(!windEnabled)
        {
            return;
        }

        float noise = Mathf.PerlinNoise(noiseSeed, Time.time * gustFrequency) * 2.0f - 1.0f;
        float currentWindForce = baseForce + (noise * gustStrength);

        Vector3 worldForce = windDirection.normalized * currentWindForce;
        rb.AddForce(worldForce, ForceMode.Force);

        var particlesForce = particles.forceOverLifetime;
        particlesForce.x = worldForce.x * 4;
        particlesForce.y = worldForce.y * 4;
        particlesForce.z = worldForce.z * 4;
    }

    public void SetWindEnabled(bool value)
    {
        particles.gameObject.SetActive(value);
        windEnabled = value;
    }
}