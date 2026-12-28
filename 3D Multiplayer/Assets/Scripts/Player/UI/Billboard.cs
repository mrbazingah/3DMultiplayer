using UnityEngine;

[DefaultExecutionOrder(100)]
public class Billboard : MonoBehaviour
{
    void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam == null) { return; }

        transform.rotation = cam.transform.rotation;
    }
}
