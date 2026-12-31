using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public float fixedY = 3.5f;
    public float smooth = 8f;

    void LateUpdate()
    {
        if (target == null) return;
        Vector3 p = transform.position;
        p.x = Mathf.Lerp(p.x, target.position.x, Time.deltaTime * smooth);
        p.y = fixedY;
        transform.position = p;
    }
}
