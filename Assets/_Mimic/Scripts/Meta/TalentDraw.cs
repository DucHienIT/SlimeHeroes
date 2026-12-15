// One step of the talent draw path: the talent it gives, the level that talent reaches, and its price.
public struct TalentDraw
{
    // Index in GameData.TalentPath.
    public int Step;
    public string Id;
    public int Level;
    public int Cost;

    // False once the path is used up.
    public bool IsValid => Id != null;
}
