using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class MinigamePlate : MonoBehaviour
{
    private Camera cam;
    [SerializeField] private float liftHeight = 0.5f;
    [SerializeField] private float settleDelay = 0.3f;
    [SerializeField] private float settleTimeout = 3f;
    [SerializeField] private float pickRadius = 120f;
    [SerializeField] private float looseRange = 3f;
    [SerializeField] private float fallDistance = 1f;

    
    public IEnumerator Mini_Plate(Transform plate, Transform ingredient)
    {
        
        print("plating");


        float basicY = plate.position.y + liftHeight;
        Ingredients plateIng = plate.GetComponentInParent<Ingredients>();
        

        foreach (Collider c in plate.GetComponentsInChildren<Collider>())
        {
            if (c.GetComponentInParent<Ingredients>() == plateIng) c.enabled = true;
        }



        CameraSwitch cameraSwitch = FindFirstObjectByType<CameraSwitch>();
        cam = (cameraSwitch != null) ? cameraSwitch.CurrentWorkstationCamera : null;
        if (cam == null) cam = Camera.main;
        Plane dragPlane = new Plane(Vector3.up, new Vector3(0f, basicY, 0f));

        Workstation station = (cameraSwitch != null) ? cameraSwitch.CurrentWorkstation : null;
        Ingredients dragged = null;
        Rigidbody dragRb = null;
        bool dragging = false;
        bool released = false;
        float releaseTime = 0f;

        while (true)
        {
            
            if (Input.GetMouseButtonDown(0))
            {
                Ingredients picked = FindNearest(plate, plateIng, station);
                if (picked != null)
                {
                    Rigidbody pickedRb = picked.GetComponent<Rigidbody>();
                    if (pickedRb == null)
                    {
                        Debug.LogWarning("ingredient is phlacid");
                    } 
                    else
                    {
                        if (dragged != null && dragged != picked && released) Resolve(dragged, plate, station);
                        dragged = picked;
                        dragRb = pickedRb;
                        if (dragged.CurrentState == Ingredients.IngredientState.OnPlate) dragged.DetachFromPlate();
                        dragRb.isKinematic = false;
                        dragging = true;
                        released = false;
                    }
                }
            }

            if (dragging && Input.GetMouseButton(0))
            {
                SetColliders(dragged, false);
                dragRb.useGravity = false;
                dragRb.velocity = Vector3.zero;
                Ray ray = cam.ScreenPointToRay(Input.mousePosition);
                if (dragPlane.Raycast(ray, out float enter))
                {
                    dragRb.transform.position = ray.GetPoint(enter);
                }
            }
            if (dragging && Input.GetMouseButtonUp(0))
            {
                print("dropped");
                dragging = false;
                SetColliders(dragged, true);
                dragRb.isKinematic = false;
                dragRb.WakeUp();
                dragRb.useGravity = true;
                released = true;
                releaseTime = Time.time;
            }
            if(released && dragged != null)
            {
                float elapsed = Time.time - releaseTime;
                bool settled = elapsed > settleDelay && (dragRb.velocity.sqrMagnitude < 0.01f || elapsed > settleTimeout);
                if (HasFallen(dragged, plate) || settled)
                {
                    Resolve(dragged, plate, station);
                    dragged = null;
                    dragRb = null;
                    released = false;
                }
            }
            yield return null;
        }
    }

    private void Resolve(Ingredients ing, Transform plate, Workstation station)
    {
        //temp debug
        bool dbgFallen = HasFallen(ing, plate);
        bool dbgOver = IsOverPlate(plate, ing.transform.position);
        Debug.Log("[PlateDebug] Resolve called: " + ing.name + " | fallen=" + dbgFallen + " | overPlate=" + dbgOver + " | ingY=" + ing.transform.position.y + " | plateY=" + plate.position.y + " | parent=" + (ing.transform.parent != null ? ing.transform.parent.name : "none"));
        //temp debug end
        if (HasFallen(ing, plate))
        {
            if (SnapBack(ing, station)) print("snapped back");
            else Debug.LogWarning("fell no snap");
            return;
        }
        //Debug replaces...
        if (IsOverPlate(plate, ing.transform.position))
        {
            Debug.Log("[PlateDebug] state BEFORE attach = " + ing.CurrentState
                + " | snapPoint = " + (ing.CurrentSnapPoint != null ? ing.CurrentSnapPoint.name : "none"));
            bool ok = ing.AttachToPlate(plate);
            Debug.Log("[PlateDebug] AttachToPlate returned " + ok
                + " | state AFTER = " + ing.CurrentState
                + " | parent now = " + (ing.transform.parent != null ? ing.transform.parent.name : "none"));
            if (ok) print("attached");
        }
        // Debug replaces the following code
        //if (IsOverPlate(plate, ing.transform.position) && ing.AttachToPlate(plate))
        //{
        //    print("attached");
        //}
    }

    private bool SnapBack(Ingredients ing, Workstation station)
    {
        if (station == null) return false;
        Snappoint target = ing.LastSnapPoint;
        if (target != null && target.GetComponentInParent<Workstation>() == station && ing.ForcePlaceAt(target)) return true;
        foreach (Snappoint s in station.SnapPoints)
        {
            if (s != null && s.IsFree && ing.ForcePlaceAt(s)) return true;
        }
        return false;
    }

    private bool HasFallen(Ingredients ing, Transform plate)
    {
        return ing.transform.position.y < plate.position.y - fallDistance;
    }

    private Ingredients FindNearest(Transform plate, Ingredients plateIng, Workstation station)
    {
        Ingredients best = null;
        float bestDist = pickRadius;
        foreach (Ingredients ing in FindObjectsByType<Ingredients>(FindObjectsSortMode.None))
        {
            if (ing == null || ing == plateIng) continue;
            if (ing.CompareTag("Plate")) continue;
            if (!IsDraggable(ing, plate, station)) continue;
            Vector3 sp = cam.WorldToScreenPoint(ing.transform.position);
            if (sp.z <= 0f) continue;
            float d = Vector2.Distance((Vector2)sp, (Vector2)Input.mousePosition);
            if (d < bestDist)
            {
                bestDist = d;
                best = ing;
            }
        }
        return best;
    }

    private bool IsDraggable(Ingredients ing, Transform plate, Workstation station)
    {
        switch (ing.CurrentState)
        {
            case Ingredients.IngredientState.OnPlate:
                return ing.transform.IsChildOf(plate);
            case Ingredients.IngredientState.Placed:
                return station != null && ing.CurrentSnapPoint != null && ing.CurrentSnapPoint.GetComponentInParent<Workstation>() == station;
            case Ingredients.IngredientState.World:
                return Vector3.Distance(ing.transform.position, plate.position) <= looseRange;
            default:
                return false;
        }
    }

    private void SetColliders(Ingredients ing, bool enabled)
    {
        foreach (Collider c in ing.GetComponentsInChildren<Collider>())
        {
            c.enabled = enabled;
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