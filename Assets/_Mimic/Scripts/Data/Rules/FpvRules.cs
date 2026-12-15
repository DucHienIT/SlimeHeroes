using System;

// First-person projection constants (SPEC.md section 0).
[Serializable]
public class FpvRules
{
    public float H0;
    public float F;
    public float D0;
    public float Hgt;
    public float Kx;
    public float Near;
    public float DMin;
    public float K0;
    public float K1;
    public float KExp;
    public float WallH;
    public float TorchH;
    public float GateW;
    public float GateH;
    public float ViewBot;
    public float JawSnap;
    public float CamFollow;
}
