using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ScoringSystem : MonoBehaviour
{
    [SerializeField] private Transform ingPoint;
    [SerializeField] private GameObject successPanel;
    [SerializeField] private GameObject failurePanel;

    private bool submitted = false;

    void Awake()
    {
        successPanel.SetActive(false);
        failurePanel.SetActive(false);
    }

    void Update()
    {
        if (submitted) return;
        Transform plate = FindPlate();
        if (plate == null) return;
        Ingredients[] found = plate.GetComponentsInChildren<Ingredients>();
        Ingredients plateOwn = plate.GetComponentInChildren<Ingredients>();
        int ingredientCount = 0;
        foreach (Ingredients ing in found)
        {
            if (ing != plateOwn) ingredientCount++;
        }

        Debug.Log("Submit" + plate.name + ingredientCount);
        submitted = true;
        if (ingredientCount > 0)
        {
            successPanel.SetActive(true);
        }
        else
        {
            failurePanel.SetActive(true);
        }
    }

    private Transform FindPlate()
    {
        foreach (Transform child in ingPoint.GetComponentsInChildren<Transform>())
        {
            if (child == ingPoint) continue;
            if (child.name.Contains("plate")) return child;
        }
        return null;
    }

    public void SwitchText()
    {

    }
}
