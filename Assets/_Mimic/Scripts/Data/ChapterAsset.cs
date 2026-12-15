using UnityEngine;

// One chapter: its map theme, its horde scaling, its ten waves.
[CreateAssetMenu(menuName = "Mimic/Chapter", fileName = "Chapter")]
public class ChapterAsset : ScriptableObject
{
    [SerializeField] private ChapterDef _chapter = new ChapterDef();

    public ChapterDef Chapter => _chapter;
}
