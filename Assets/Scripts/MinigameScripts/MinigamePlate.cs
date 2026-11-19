using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class MinigamePlate : MonoBehaviour
{
    private Rigidbody rb;
    private MeshCollider MeshCollider;
    private Camera cam;
    [SerializeField] private float liftHeight = 0.5f;
    [SerializeField] private float settleDelay = 0.3f;
    [SerializeField] private float settleTimeout = 3f;

    
    public IEnumerator Mini_Plate(Transform plate, Transform ingredient)
    {
        print("meep");
        rb = ingredient.GetComponentInChildren<Rigidbody>();
        MeshCollider = ingredient.GetComponentInChildren<MeshCollider>();
        print("plating");

        if (rb == null || MeshCollider == null)
        {

            Debug.LogWarning("MinigamePlate: no ingredient");
            yield break;
        }

        float basicY = plate.position.y + liftHeight;
        Ingredients draggedIng = rb.GetComponentInParent<Ingredients>();
        Ingredients plateIng = plate.GetComponentInParent<Ingredients>();
        bool attached = false;
        bool released = false;
        float releaseTime = 0f;

        foreach (Collider c in plate.GetComponentsInChildren<Collider>())
        {
            if (c.GetComponentInParent<Ingredients>() == plateIng) c.enabled = true;
        }


        Transform body = rb.transform;

        CameraSwitch cameraSwitch = FindFirstObjectByType<CameraSwitch>();
        cam = (cameraSwitch != null) ? cameraSwitch.CurrentWorkstationCamera : null;
        if (cam == null) cam = Camera.main;
        Plane dragPlane = new Plane(Vector3.up, new Vector3(0f, basicY, 0f));

        while (true)
        {
            if (attached)
            {
                yield return null;
                continue;
            }

            if (Input.GetMouseButton(0))
            {
                print("plate drag click | cam = " + (cam != null ? cam.name : "NULL") + " | body = " + body.name);
                released = false;
                rb.useGravity = false;
                MeshCollider.enabled = false;
                rb.velocity = Vector3.zero;
                float xScreenScale = Input.mousePosition.x / Screen.width;
                float yScreenScale = (Input.mousePosition.y / Screen.height);
                Ray ray = cam.ScreenPointToRay(Input.mousePosition);
                if (dragPlane.Raycast(ray, out float enter))
                {
                    body.position = ray.GetPoint(enter);
                }
            }
            if (Input.GetMouseButtonUp(0))
            {
                print("dropped");
                rb.isKinematic = false;
                rb.WakeUp();
                rb.useGravity = true;
                MeshCollider.enabled = true;
                released = true;
                releaseTime = Time.time;
            }
            if(released)
            {
                float elapsed = Time.time - releaseTime;
                bool settled = elapsed > settleDelay && (rb.velocity.sqrMagnitude < 0.01f || elapsed > settleTimeout);
                if (settled)
                {
                    released = false;
                    if (draggedIng != null && IsOverPlate(plate, body.position))
                    {
                        if (draggedIng.AttachToPlate(plate))
                        {
                            print("attached");
                            attached = true;
                        }
                    }
                }
            }
            yield return null;
        }
    }

    private bool IsOverPlate(Transform plate, Vector3 point)
    {
        Ingredients plateIng = plate.GetComponent<Ingredients>();
        bool found = false;
        Bounds b = new Bounds();

        foreach (Renderer r in plate.GetComponentsInChildren<Renderer>())
        {
            if (r.GetComponentInParent<Ingredients>() != plateIng ) continue;
            if (!found) { b = r.bounds; found = true; }
            else b.Encapsulate(r.bounds);
        }
        if (!found) return false;
        return point.x >= b.min.x && point.x <= b.max.x && point.z >= b.min.z && point.z <= b.max.z && point.y >= b.min.y;
    }
}