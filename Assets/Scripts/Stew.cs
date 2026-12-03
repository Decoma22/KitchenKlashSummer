using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Stew : MonoBehaviour
{
    public enum WaterState { Empty, Heating, Boiled, Overflowed}
    public enum StewCookState {  Raw, Done, Overcooked }
    [System.Serializable]
    public class StewEntry
    {
        public IngredientDefinition definition;
        public float seconds;
        public StewCookState state;
    }

    [Header("Time on lit burner")]
    [SerializeField] private float boilSeconds = 5f;
    [SerializeField] private float overflowSeconds = 120f;

    [Header("Testing")]
    [SerializeField] private bool startFilled;
    [SerializeField] private IngredientDefinition testIngredient;

    //TEMP TEMP
    [SerializeField] private Transform lid;
    [SerializeField] private float lidRaiseAtSeconds = 15f;
    [SerializeField] private float lidRaiseAmound = 2f;
    private bool lidRaised;

    [Header("Live data in play")]
    [SerializeField] private bool hasWater;
    [SerializeField] private float heatSeconds;
    [SerializeField] private WaterState water;
    [SerializeField] private List<StewEntry> entries = new List<StewEntry>();

    private Ingredients potItem;
    private WaterState lastLoggedWater;

    public bool HasWater => hasWater;
    public float HeatSeconds => heatSeconds;
    public bool Overflowed => water == WaterState.Overflowed;
    public bool IsBoilingNow => hasWater && heatSeconds >= boilSeconds && IsHeated();
    public IReadOnlyList<StewEntry> Entries => entries;

    void Start()
    {
        potItem = GetComponent<Ingredients>();
        if (potItem == null )
        {
            Debug.LogWarning(name + "Stew need ing on same object", this);
        }
        if (startFilled) Fill();
        Refresh();
    }

    // Update is called once per frame
    void Update()
    {
        if (!hasWater) return;
        if (!IsHeated()) return;

        float dt = Time.deltaTime;
        heatSeconds += dt;
        if (heatSeconds >= boilSeconds)
        {
            foreach (StewEntry e in entries) e.seconds += dt;
        }
        Refresh();
    }

    public bool Fill()
    {
        if (hasWater) return false;
        hasWater = true;
        heatSeconds = 0f;
        entries.Clear();
        LowerLid();
        Refresh();
        return true;
    }

    public void Dump()
    {
        hasWater = false;
        heatSeconds = 0f;
        entries.Clear();
        LowerLid();
        Refresh();
    }

    public bool AddIngredient(IngredientDefinition def)
    {
        if (!hasWater || def == null) return false;
        entries.Add(new StewEntry { definition = def });
        Refresh();
        return true;
    }
    private bool IsHeated()
    {
        return potItem != null && potItem.CurrentState == Ingredients.IngredientState.Placed && potItem.CurrentSnapPoint != null && potItem.CurrentSnapPoint.IsHeated;
    }

    private StewCookState Evaluate(StewEntry e)
    {
        if (e.definition == null) return StewCookState.Raw;
        if (e.seconds >= e.definition.boilOvercookSeconds) return StewCookState.Overcooked;
        if (e.seconds >= e.definition.boilDoneSeconds) return StewCookState.Done;
        return StewCookState.Raw;
    }

    //TESTING
    private void RaiseLid()
    {
        if (lid == null|| lidRaised) return;
        lid.position += Vector3.up * lidRaiseAmound;
        lidRaised = true;
    }

    private void LowerLid()
    {
        if (lid == null || !lidRaised) return;
        lid.position -= Vector3.up * lidRaiseAmound;
        lidRaised = false;
    }
    private void Refresh()
    {
        if (hasWater && heatSeconds >= lidRaiseAtSeconds) RaiseLid();
        if (!hasWater) water = WaterState.Empty;
        else if (heatSeconds >= overflowSeconds) water = WaterState.Overflowed;
        else if (heatSeconds >= boilSeconds) water = WaterState.Boiled;
        else water = WaterState.Heating;

        if (water != lastLoggedWater)
        {
            lastLoggedWater = water;
            Debug.Log(name + ": water is now" + water + " at " + heatSeconds.ToString("F1") + "s seconds", this);
        }
        foreach (StewEntry e in this.entries)
        {
            StewCookState s = Evaluate(e);
            if (s != e.state)
            {
                e.state = s;
                string label = e.definition != null ? e.definition.displayName : "?";
                Debug.Log(name + label + s + e.seconds.ToString("F1"), this);
            }
        }
    }

    [ContextMenu("Test: fill with water")]
    private void TestFill() { Fill(); }
    [ContextMenu("Test: add test Ing")]
    private void TestAdd()
    {
        if (!AddIngredient(testIngredient)) Debug.LogWarning("needs water and test ing assigned", this);
    }

    [ContextMenu("Test: add 30 heat seconds")]
    private void TestHeat()
    {
        if (!hasWater) return;
        heatSeconds += 30f;
        Refresh();
    }
}
