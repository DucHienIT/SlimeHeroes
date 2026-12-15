using System.Collections.Generic;

// What one Daily Login claim gave (DailyLoginManager.TryClaim), for the popup.
public class DailyLoginClaim
{
    // The day of the week claimed, 0-based.
    public int Day;
    public int Coins;
    // The Equipment items put in the bag (empty: none).
    public readonly List<string> Gear = new List<string>(2);
    // The blueprints given (0: none), all of BlueprintType.
    public int Blueprints;
    public Imba.Equipment.TypeEquipment BlueprintType;
}
