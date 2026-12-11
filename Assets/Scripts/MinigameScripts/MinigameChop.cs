using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

public class MinigameChop : MonoBehaviour
{
    [SerializeField] private Collider chopBoard;
    [SerializeField] private Collider knifeBlade;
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

        pieces.RemoveAll(p => p == null);
        IngredientSlicer first = ingredient != null ? ingredient.GetComponentInChildren<IngredientSlicer>() : null;
        if (first == null) pieces.Clear();
        else if (!pieces.Contains(first)) { pieces.Clear(); pieces.Add(first); }

        bool cutReady = true;
        float cutY = 0f;

        float knifeTargetY = knife.position.y;
        float knifeVelocityY = 0f;

            while (true)
            {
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
                TryCut(blade);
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

                SlideIngredient(ingredient, moveX);
            }
                if (Input.GetKey(KeyCode.D))
                {
                float moveX = slideRate;
                SlideIngredient(ingredient, moveX);
                }

                yield return null;
            }  
    }
    private void SlideIngredient(Transform ingredient, float moveX)
    {
        Vector3 pos = ingredient.position;
        float oldX = pos.x;
        pos.x = Mathf.Clamp(pos.x + moveX, -6.85f, -6.3f);
        ingredient.position = pos;
        float delta = pos.x - oldX; 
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