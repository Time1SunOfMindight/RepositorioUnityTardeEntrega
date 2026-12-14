using System.Collections.Generic;
using UnityEngine;
public enum VenusPuzzle19 { Mina, Laboratorio, Usina, Fortaleza }
public static class VenusPuzzleProgress19
{
    static readonly HashSet<VenusPuzzle19> solved = new HashSet<VenusPuzzle19>();
    public static bool IsComplete(VenusPuzzle19 puzzle) => solved.Contains(puzzle);
    public static bool AllComplete => solved.Contains(VenusPuzzle19.Mina) && solved.Contains(VenusPuzzle19.Laboratorio) && solved.Contains(VenusPuzzle19.Usina) && solved.Contains(VenusPuzzle19.Fortaleza);
    public static void Complete(VenusPuzzle19 puzzle) { solved.Add(puzzle); }
    public static string MissingPuzzles
    {
        get { var missing = new List<string>(); foreach (VenusPuzzle19 p in System.Enum.GetValues(typeof(VenusPuzzle19))) if (!solved.Contains(p)) missing.Add(p.ToString()); return string.Join(", ", missing); }
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession() { solved.Clear(); }
}
