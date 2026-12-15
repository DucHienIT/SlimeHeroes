using System.Collections.Generic;
using UnityEngine;

// The Daily Login week (docs/Mimic/ui.md, "Daily Login"): what each day of it gives, day 1 first. The last day is the
// big one (the popup's wide card). Tuned here; not in config.json.
[CreateAssetMenu(menuName = "Mimic/Daily Login Table", fileName = "DailyLogin")]
public class DailyLoginTable : ScriptableObject
{
    [SerializeField] private List<DailyLoginDay> _days = new List<DailyLoginDay>();
    // The play session (1-based) the feature opens on (the unlock table, 2026-12-04: the second).
    [SerializeField] private int _fromSession;
    // A session is an app launch, or a return from the background after this long away (30, as analytics count one).
    [SerializeField] private int _sessionGapMinutes;

    public List<DailyLoginDay> Days => _days;
    public int Count => _days.Count;
    public int FromSession => _fromSession;
    public int SessionGapMinutes => _sessionGapMinutes;
}
