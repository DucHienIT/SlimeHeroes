using System.Collections.Generic;

// One item in the belly or on the shelf (demo: makeItem / itemEvo / itemFx / itemAct / itemName).
public class ItemInstance
{
    private static readonly EvoFxDef NoFx = new EvoFxDef();
    private static int _nextUid = 1;

    public readonly int Uid;
    public readonly ItemDef Def;
    public readonly List<Cell> Cells = new List<Cell>(4);
    // Passive items buffing this one (Bag.Recompute).
    public readonly List<ItemInstance> Buffs = new List<ItemInstance>(4);
    public readonly OnHitDef GrantOnHit = new OnHitDef();

    public int Star { get; private set; }
    public int Rot { get; private set; }
    public EvoDef Evo { get; private set; }
    // Belly cell of the shape origin; -1 = not in the belly.
    public int Gx = -1;
    public int Gy = -1;
    // Charge progress 0..1.
    public float Charge;
    // Seconds left turned to stone / plague-sick.
    public float Stun;
    public float Sick;
    // The look of the last hex that stunned it, and of the last that made it sick (TeleDef.Look): what ItemView draws
    // while Stun / Sick > 0 (a coat; plague, frost or mud). Not saved: a run is saved in prep, when neither runs.
    public HexLook StunLook;
    public HexLook SickLook;
    public float Flash;
    public float Pop;
    // Seconds left of the bounce a merge gives it when it has a twin to merge with next (RunManager.Merge): it stands
    // still for HopDelay, then hops for HopTime (HopLift).
    public float Hop;
    public const float HopDelay = 0.12f;
    public const float HopTime = 0.55f;
    // How high this bounce goes, 1 for a merge's: a top-star landing's quake throws the items near it higher
    // (RunManager.Quake). A merge's bounce goes up the screen; the quake's toward the camera (HopToCamera: the item
    // grows about its centre, the user's call 2026-12-07: "toward the camera instead of up").
    public float HopHigh = 1f;
    public bool HopToCamera;
    // The bounce: a hop, then a lower one, as if dropped (the first FirstHop of HopTime; the second SecondHop high).
    private const float FirstHop = 0.6f;
    private const float SecondHop = 0.45f;
    // A top-star item's stomp as it lands from the showcase (RunManager.Quake; the user's call, 2026-12-07): Stomp
    // seconds left of StompTime, pressed down into its cells, then springing back at the camera, then settling (Press).
    public float Stomp;
    public const float StompTime = 0.45f;
    private const float StompWobbles = 3f;
    // A swap's move to its new place (BellyGestures.DropSwap, drawn by ItemFlight; the user's call, 2026-11-11): Fly
    // seconds left of a FlyFor-long flight from (FlyX, FlyY), the logical px its grid's centre showed at before, to
    // where it lies now, bowing FlyArc cells high and turning FlyTurn degrees (its old turn to its new one). The other
    // item hops over in SwapFlyTime, SwapFlyArc high; the held one settles in from its ghost in SwapSettleTime.
    public float Fly;
    public float FlyFor, FlyX, FlyY, FlyArc, FlyTurn;
    public const float SwapFlyTime = 0.32f;
    public const float SwapFlyArc = 0.55f;
    public const float SwapSettleTime = 0.16f;
    public const float SwapSettleArc = 0.12f;
    // An evolution (RunManager.Merge; the user's calls, 2026-11-12, from reference videos): the item goes up into the
    // evolve banner (HudBanner; star 4) or the top star's showcase (HudShowcase, FromShowcase) and is not drawn where it
    // lies for BannerHold seconds, then its flight (FromBanner, EvolveFlyTime long) brings it down from the picture
    // there into its place (ItemFlight.Arrive), where RunManager lands it with a slam. The showcase holds it until it
    // closes (RunManager.CloseShowcase): the run stands still meanwhile, so its hold does not run out.
    public float BannerHold;
    public bool FromBanner;
    public bool FromShowcase;
    public const float EvolveHold = 1.9f;
    public const float EvolveFlyTime = 0.6f;
    // A reward card's item (RunManager.PickReward; the user's call, 2026-12-09: a picked item just appeared in the tray):
    // it flies out of the card's picture, as big as it showed there (FlyBox, logical px on its longer side), to its
    // place, bowing CardFlyArc cells high and turning from upright to its own turn, then lands with a pop
    // (RunManager.Catch). 0 for every other flight.
    public float FlyBox;
    public const float CardFlyTime = 0.6f;
    public const float CardFlyArc = 1f;
    // The fight (2026-12-15, the user's call, after a reference video: at FIGHT the belly goes and its items fly out
    // to float in a half ring over the slime, where they fight from): where BellyView last drew it, its grid's centre
    // and its cell (logical px), so its shots leave from it (ShotView, FieldFx). ShowCell 0: not drawn yet.
    public float ShowX, ShowY, ShowCell;
    // Its place in that ring (BellyView.LayRing): its centre from the ring's middle and its cell there, laid for the
    // fight numbered RingLaid (it keeps it through the fight: a theft does not move the others).
    public float RingX, RingY, RingCell;
    public int RingLaid;
    // The damage it has dealt this wave (from 0 at FIGHT, RunManager.StartWave): its hits (HitOpts.By), the burn and the
    // poison it left on foes, its fire pools. Read by the fight's damage ranking (HudFightPanel); counts in nothing.
    public float Dealt;
    // Its own picture thrown at a foe (a Throw, Pierce or Lob shot: Projectile.From): how many are in flight. It is away
    // from its place meanwhile (BellyView does not draw it there) and flies back from where the last one ended (Dash).
    public int Thrown;
    // Seconds left of a dash from its place out to the floor point (DashX, DashY) and back, DashFor long: a bite (it
    // winds up, strikes the foe at the slime's feet and comes home: BellyView.Strike), or only the way back from a thrown
    // copy's end (DashBack). View only. A bite lands about 0.13 s in, when the sim's bite snaps shut (ChompView).
    public float Dash, DashFor, DashX, DashY;
    public bool DashBack;
    public const float BiteDashTime = 0.42f;
    public const float ThrowBackTime = 0.3f;
    // The floor point it last shot at from where it floats (an arrow, a fireball, a bolt; Kicked): it recoils away from
    // it as it fires, while its Pop lasts (BellyView.Recoil). View only.
    public float KickX, KickY;
    public bool Kicked;
    public float DmgMul = 1f;
    public float SpdMul = 1f;
    // Crit chance and crit damage the passives touching it give (a Lucky Clover).
    public float CritAdd;
    public float CritDmgAdd;
    // Touching items of its type (Bag.Recompute): each adds Combat.Resonance to DmgMul.
    public int Resonance;
    public bool Warded;
    public bool HasGrant;
    public bool GrantPierce;

    public ItemInstance(ItemDef def, int star, float charge)
    {
        Uid = _nextUid++;
        Def = def;
        Charge = charge;
        SetStar(star);
        SetRot(0);
    }

    public string Id => Def.Id;
    public bool InBag => Gx >= 0;
    public EvoFxDef Fx => Evo != null ? Evo.Fx : NoFx;
    public ActDef Act => Evo != null && Evo.Act.IsActive ? Evo.Act : Def.Act;
    public bool IsActive => Act.IsActive;
    // A booster that never attacks (the Lucky Clover, the Anvil, the Pocket Watch...; the user's call, 2026-12-16): it
    // does not fly out to the ring in a fight but stays in the belly (BellyView), and its buff shows on each item it
    // buffs instead, its picture flying into them and staying as a badge (ItemView.DrawBuffs).
    public bool BuffOnly => !IsActive && Def.Passive.IsPassive;
    public string Name => Evo != null ? Evo.Name : Def.Name;

    // How high the bounce lifts it now, 0..1 (ItemView): 0 before it starts and once it is over.
    public float HopLift
    {
        get
        {
            if (Hop <= 0f || Hop > HopTime) return 0f;
            float u = 1f - Hop / HopTime;
            if (u < FirstHop) return Arc(u / FirstHop);
            return SecondHop * Arc((u - FirstHop) / (1f - FirstHop));
        }
    }

    // How far the stomp presses it into its cells now (ItemView: smaller), below 0 springing back at the camera (bigger),
    // 0 as it lands and once it is over: it goes on down as it came (its flight shrinks it into its cells), then a spring
    // dying out: down, up, a little down, still.
    public float Press
    {
        get
        {
            if (Stomp <= 0f) return 0f;
            float u = 1f - Stomp / StompTime, left = 1f - u;
            return left * left * (float)System.Math.Sin(u * StompWobbles * System.Math.PI);
        }
    }

    // Bounces after `delay` seconds, `high` times a merge's bounce, up the screen or toward the camera (see Hop).
    public void StartHop(float delay, float high, bool toCamera)
    {
        Hop = delay + HopTime;
        HopHigh = high;
        HopToCamera = toCamera;
    }

    // A thrown thing's height over its flight, 0..1..0.
    private static float Arc(float t) => 4f * t * (1f - t);

    // Up in the evolve banner or the showcase: it waits there, not drawn where it lies (BannerHold).
    public bool InBanner => BannerHold > 0f;
    // On its way from a reward card (FlyBox).
    public bool FromCard => FlyBox > 0f;

    // Starts a flight to where it lies from (x, y), the centre it showed at (see Fly).
    public void StartFly(float x, float y, float time, float arc, float turn)
    {
        Fly = FlyFor = time;
        FlyX = x;
        FlyY = y;
        FlyArc = arc;
        FlyTurn = turn;
        FlyBox = 0f;
        BannerHold = 0f;
        FromBanner = false;
        FromShowcase = false;
    }

    // Out of a reward card's picture, centred at (x, y) and `box` px on its longer side, into its place (see FlyBox).
    public void StartFromCard(float x, float y, float box)
    {
        StartFly(x, y, CardFlyTime, CardFlyArc, TurnBack(0, Rot));
        FlyBox = box;
    }

    // Up into the evolve banner (or the showcase), then down into its place from there, shown upright up there (see
    // BannerHold).
    public void StartFromBanner(bool showcase)
    {
        StartFly(0f, 0f, EvolveFlyTime, 0f, TurnBack(0, Rot));
        BannerHold = EvolveHold;
        FromBanner = true;
        FromShowcase = showcase;
    }

    // Out to the floor point (x, y) and back (a bite), or only back from there (a thrown copy's end), over `time`.
    public void StartDash(float x, float y, float time, bool back)
    {
        Dash = DashFor = time;
        DashX = x;
        DashY = y;
        DashBack = back;
    }

    // A fight ends: nothing is away any more.
    public void StopDash()
    {
        Thrown = 0;
        Dash = 0f;
        Kicked = false;
    }

    // It shot at the floor point (x, y) from where it floats: it recoils away from it (see KickX).
    public void Kick(float x, float y)
    {
        KickX = x;
        KickY = y;
        Kicked = true;
    }

    // Wherever it was going, it is there now (lifted by a finger, dropped on the floor).
    public void StopFly()
    {
        Fly = 0f;
        FlyBox = 0f;
        Stomp = 0f;
        BannerHold = 0f;
        FromBanner = false;
        FromShowcase = false;
    }

    // Degrees clockwise that show a `to`-turned item as it was at `from`, the short way round.
    public static float TurnBack(int from, int to)
    {
        int d = (from - to) & 3;
        return (d == 3 ? -1 : d) * 90f;
    }

    public void SetStar(int star)
    {
        Star = star;
        Evo = null;
        foreach (var e in Def.Evos) if (e.Star == star) Evo = e;
    }

    public void SetRot(int rot)
    {
        // A shape the same from every side stays at 0 (ItemDef.Turns), so its picture never turns either.
        Rot = Def.Turns ? rot & 3 : 0;
        ShapeMath.Rotate(Def.Shape, Rot, Cells);
    }

    public void ClearBuffs()
    {
        DmgMul = 1f;
        SpdMul = 1f;
        CritAdd = CritDmgAdd = 0f;
        Resonance = 0;
        Buffs.Clear();
        HasGrant = false;
        GrantPierce = false;
        GrantOnHit.Clear();
        Warded = false;
    }
}
