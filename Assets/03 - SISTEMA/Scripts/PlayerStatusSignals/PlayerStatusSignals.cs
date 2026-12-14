using System;

public static class PlayerStatusSignals
{
    public static event Action Hit;

    public static void ReportHit() => Hit?.Invoke();
}
