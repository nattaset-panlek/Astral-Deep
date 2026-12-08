using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class CircleDrawer : MonoBehaviour
{
    public Transform center;
    public float radius = 1f;
    public int numPoints = 160;

    private LineRenderer lineRenderer;

    void Start()
    {
        lineRenderer = GetComponent<LineRenderer>();
        lineRenderer.positionCount = numPoints;
    }

    private void LateUpdate()
    {
        DrawCircle();
    }

    void DrawCircle()
    {
        Vector3[] points = new Vector3[numPoints];

        for (int i = 0; i < numPoints; i++)
        {
            float angle = i * (360f / numPoints);
            Vector3 position = center.position + Quaternion.Euler(0f, angle, 0f) * Vector3.right * radius;
            points[i] = position;
        }

        points[numPoints - 1] = points[0];


        lineRenderer.SetPositions(points);
    }

    private void OnDrawGizmos()
    {
        Gizmos.DrawWireSphere(gameObject.transform.position, radius);
    }
}
