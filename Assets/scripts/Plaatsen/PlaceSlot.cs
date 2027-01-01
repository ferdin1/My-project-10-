using System.Collections.Generic;
using UnityEngine;

public class PlaceSlot : MonoBehaviour
{
    public string blockId;            // uniek en vast, bv. "deck_03"
    public Transform attachPoint;     // optioneel
    [SerializeField] GameObject highlight;

    public static readonly Dictionary<string, PlaceSlot> All = new();

    [HideInInspector] public PlacedItem occupant;
    public bool IsFree => occupant == null;
    public Transform Anchor => attachPoint ? attachPoint : transform;

    void OnEnable()  { if (!string.IsNullOrEmpty(blockId)) All[blockId] = this; }
    void OnDisable() { if (All.TryGetValue(blockId, out var s) && s == this) All.Remove(blockId); }

    public void SetHighlight(bool on) { if (highlight) highlight.SetActive(on); }
}