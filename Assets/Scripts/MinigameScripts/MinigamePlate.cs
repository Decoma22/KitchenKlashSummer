using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class MinigamePlate : MonoBehaviour
{
    private Rigidbody rb;
    private MeshCollider MeshCollider;
    private Camera cam;
    [SerializeField] private float liftHeight = 0.5f;
    
    public IEnumerator Mini_Plate(Transform plate, Transform ingredient)
    {
        rb = ingredient.GetComponentInChildren<Rigidbody>();
        MeshCollider = ingredient.GetComponentInChildren<MeshCollider>();
        print("plating");
        float basicY = plate.position.y + liftHeight;
        bool hasFinished = false;
        Transform body = rb.transform;

        CameraSwitch cameraSwitch = FindFirstObjectByType<CameraSwitch>();
        cam = (cameraSwitch != null) ? cameraSwitch.CurrentWorkstationCamera : null;
        if (cam == null) cam = Camera.main;
        Plane dragPlane = new Plane(Vector3.up, new Vector3(0f, basicY, 0f));

        while (true)
        {
            if (Input.GetMouseButton(0))
            {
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
            }
            if (Input.GetKeyDown(KeyCode.F))
            {
                if (!hasFinished) {
                    ingredient.SetParent(plate, true);
                Workstation workstation = plate.GetComponentInParent<Workstation>();
                if (workstation != null)
                {
                    Destroy(workstation);
                }
                plate.SetParent(null, true);
                if (plate.GetComponent<Ingredients>() == null)
                {
                    plate.AddComponent<Ingredients>();
                }
            }
            }
            yield return null;
        }
    }
}