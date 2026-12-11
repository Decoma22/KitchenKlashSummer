using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

public class MinigameChop : MonoBehaviour
{
    [SerializeField] private Collider chopBoard;
    [SerializeField] private Collider knifeBlade;
    [SerializeField] private Snappoint chopSnapPoint;
    [SerializeField] private float liftMin = 0.05f;
    [SerializeField] private float sliceMin = 0.02f;
    
    [SerializeField] private float mouseSensitivity = 0.004f;
    [SerializeField] private float knifeSmoothTime = 0.05f;
    [SerializeField] private float knifeTopY = 1.8f;
    [SerializeField] private float knifeFallbackBottomY = 1.32f;
    [SerializeField] private float contactTolerance = 0.01f;

    private readonly List<IngredientSlicer> pieces = new List<IngredientSlicer>();
    public IReadOnlyList<IngredientSlicer> Pieces => pieces;



    public IEnumerator Mini_Chop(Transform knife, Transform ingredient)
    {
       //DEBUG print("chopping");
        Vector3 lastMousePosition = Input.mousePosition;
        float slideRate = 0.001f;
       
        Collider blade = knifeBlade != null ? knifeBlade : knife.GetComponentInChildren<Collider>();
        if (blade == null) Debug.LogWarning("MinigameChop: no knife", this);
        if (chopBoard == null) Debug.LogWarning("MinigameChop: no board", this);
        if (chopSnapPoint == null) Debug.LogWarning("MinigameChop: snap empty", this);

        
        Transform activeIng = null;
        Transform lastIng = null;

        bool cutReady = true;
        float cutY = 0f;

        float knifeTargetY = knife.position.y;
        float knifeVelocityY = 0f;

            while (true)
            {

            activeIng = FindActiveIngredient(ingredient);
            if (activeIng != lastIng)
            {
                lastIng = activeIng;
                RefreshPieces(activeIng);
            }

            Physics.SyncTransforms();
            float lowestY = knifeFallbackBottomY;
            if (blade != null && chopBoard != null)
            {
                float bladeBottomOffset = knife.position.y - blade.bounds.min.y;
                lowestY = chopBoard.bounds.max.y + bladeBottomOffset;
            }

            Vector3 mouseDelta = Input.mousePosition - lastMousePosition;
            lastMousePosition = Input.mousePosition;

            if (Input.GetMouseButton(0))
            {
                knifeTargetY += mouseDelta.y * mouseSensitivity;
            }
            knifeTargetY = Mathf.Clamp(knifeTargetY, lowestY, knifeTopY);
            Vector3 newPosition = knife.position;
            newPosition.y = Mathf.SmoothDamp(newPosition.y, knifeTargetY, ref knifeVelocityY, knifeSmoothTime);
            newPosition.y = Mathf.Clamp(newPosition.y, lowestY, knifeTopY);
            knife.position = newPosition;

            Physics.SyncTransforms();
            bool touching = false;
            if (blade != null && chopBoard != null)
            {
                Bounds boardZone = chopBoard.bounds;
                boardZone.Expand(contactTolerance * 2f);
                touching = blade.bounds.Intersects(boardZone);
            }
            //Debug print("Touching" + touching);
            if (touching && cutReady)
            {
                if (activeIng != null) TryCut(blade);
                cutReady = false;
                cutY = knife.position.y;
            }
            else if (!touching && !cutReady && knife.position.y > cutY + liftMin)
            {
                cutReady = true;
            }

                if (Input.GetKey(KeyCode.A))
            {
                float moveX = -slideRate;

                if (activeIng != null) SlideIngredient(ingredient, blade, moveX);
            }
                if (Input.GetKey(KeyCode.D))
                {
                float moveX = slideRate;
                if (activeIng != null) SlideIngredient(ingredient, blade, moveX);
                }

                yield return null;
            }  
    }

    private Transform FindActiveIngredient(Transform fallback)
    {
        if (chopSnapPoint == null) return fallback;
        Ingredients occupant = chopSnapPoint.Occupant;
        if (occupant != null && occupant.CurrentState == Ingredients.IngredientState.Placed) return occupant.transform;
        return null;
    }
    private void RefreshPieces(Transform active)
    {
        pieces.RemoveAll(p => p == null);
        if (active == null) return;
        IngredientSlicer first = active.GetComponentInChildren<IngredientSlicer>();
        if (first == null) pieces.Clear();
        else if (!pieces.Contains(first)) { pieces.Clear(); pieces.Add(first); }
    }

    private bool TryGetIngredientBounds(Transform ing, out Bounds combined)
    {
        combined = new Bounds();
        bool found = false;
        foreach (IngredientSlicer piece in pieces)
        {
            if (piece == null) continue;
            Renderer rend = piece.GetComponent<Renderer>();
            if (rend == null) continue;
            if (!found) { combined = rend.bounds; found = true; }
            else combined.Encapsulate(rend.bounds);
        }
        if (found) return true;
        foreach(Renderer rend in ing.GetComponentsInChildren<Renderer>())
        {
            if (!found) { combined = rend.bounds; found = true; }
            else combined.Encapsulate(rend.bounds);
        }
        return found;
    }
    private void SlideIngredient(Transform ingredient, Collider blade, float moveX)
    {
        float delta = moveX;
        if (blade != null && TryGetIngredientBounds(ingredient, out Bounds b))
        {
            float bladeX = blade.bounds.center.x;
            if (delta > 0f && b.min.x + delta > bladeX) delta = Mathf.Max(0f, bladeX - b.min.x);
            if (delta < 0f && b.max.x + delta > bladeX) delta = Mathf.Min(0f, bladeX - b.max.x);
        }

        ingredient.position += Vector3.right * delta;
        foreach (IngredientSlicer piece in pieces)
        {
            if (piece == null || piece.transform == ingredient) continue;
            piece.transform.position += Vector3.right * delta;
        }
    }

    private void TryCut(Collider blade)
    {
        float bladeX = blade.bounds.center.x;
        IngredientSlicer target = null;
        foreach (IngredientSlicer piece in pieces)
        {
            if (piece == null) continue;
            Renderer rend = piece.GetComponent<Renderer>();
            if (rend == null) continue;
            Bounds b = rend.bounds;
            if (bladeX > b.min.x + sliceMin && bladeX < b.max.x - sliceMin)
            {
                target = piece;
                break;
            }
            
        }
        if (target == null) return;

        Vector3 planePoint = target.GetComponent<Renderer>().bounds.center;
        planePoint.x = bladeX;

        if (target.Slice(planePoint, Vector3.right, out GameObject positive, out GameObject negative))
        {
            IngredientSlicer newPiece = negative.GetComponent<IngredientSlicer>();
            if (newPiece != null) pieces.Add(newPiece);
        }
    }
}