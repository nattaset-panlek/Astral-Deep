using UnityEngine;

public class PlanetOrbit : MonoBehaviour
{
    public Transform center_;
    public float orbitRadius = 5f;
    public float orbitSpeed = 10f;

    private float angle;

    void Start()
    {
        Vector3 offset = transform.position - center_.position;
        angle = Mathf.Atan2(offset.z, offset.x);
    }

    void Update()
    {
        angle += orbitSpeed * Time.deltaTime;

        float x = Mathf.Cos(angle) * orbitRadius;
        float z = Mathf.Sin(angle) * orbitRadius;
        Vector3 newPosition = new Vector3(x, transform.position.y, z) + center_.position;

        transform.position = newPosition;
    }
}
