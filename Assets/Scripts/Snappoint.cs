using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Snappoint : MonoBehaviour
{
    public enum AcceptedType { Ingredient, Cookware, Plate, Both }

    [SerializeField] private AcceptedType accepts = AcceptedType.Ingredient;
    [SerializeField] private Transform placePoint;
    [SerializeField] private GameObject targetMarker;
    [SerializeField] private float hoverHeight = 0.15f;
    [SerializeField] private Burner burner;
    
    public Ingredients Occupant {  get; private set; }
    public bool IsFree => Occupant == null;
    public Transform PlacePoint => placePoint != null ? placePoint : transform;
    public Vector3 HoverPosition => PlacePoint.position + Vector3.up * hoverHeight;
    public bool IsHeated => burner != null && burner.IsOn;

    private Collider[] clickColliders;
    private bool markerVisible;
    private const string CookwareTag = "Cookware";
    private const string PlateTag = "Plate";

    private void Awake()
    {
        if (targetMarker != null) targetMarker.SetActive(false);
    }
    
    public bool CanAccept(Ingredients ingredient)
    {
        if (ingredient == null || Occupant != null) return false;
        bool isCookware = ingredient.CompareTag(CookwareTag);
        bool isPlate = ingredient.CompareTag(PlateTag);
        switch (accepts)
        {
            case AcceptedType.Cookware: return isCookware;
            case AcceptedType.Ingredient: return !isCookware && !isPlate;
            case AcceptedType.Plate: return isPlate;
            default: return true;
        }
    }

    public bool Claim(Ingredients ingredient)
    {
        if (!CanAccept(ingredient)) return false;
        Occupant = ingredient;
        ingredient.CurrentSnapPoint = this;
        return true;
    }

    public void Release(Ingredients ingredient)
    {
        if (Occupant != ingredient) return;
        Occupant = null;
        if (ingredient != null && ingredient.CurrentSnapPoint == this)
        {
            ingredient.CurrentSnapPoint = null;
        }
    }

    public void SetTargetVisible(bool visible)
    {
        if (targetMarker == null || markerVisible == visible) return;
        markerVisible = visible;
        targetMarker.SetActive(visible);
    }

    public void SetClickable(bool clickable)
    {
        if (clickColliders == null) clickColliders = GetComponents<Collider>();

        foreach (Collider c in clickColliders)
        {
            if (c != null) c.enabled = clickable;
        }
    }
}
