using System;

// The demo's Math.round rounds halves up; C# Math.Round rounds them to even. Parity needs the former.
public static class JsMath
{
    public static int Round(float v) => (int)Math.Floor(v + 0.5f);
    public static int Round(double v) => (int)Math.Floor(v + 0.5);
}
