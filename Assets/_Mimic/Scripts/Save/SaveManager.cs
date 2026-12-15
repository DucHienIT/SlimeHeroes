using UnityEngine;

// Holds the one save document (SaveFile, JSON in PlayerPrefs through SaveStore), loaded on first use. The
// meta managers read and change their part of it here; a player action saves at once (Write), a run
// saves through MimicGame when it asks to.
public class SaveManager : MonoBehaviour
{
    private SaveFile _file;
    private bool _inMemory;

    public SaveFile File => _file ?? (_file = SaveStore.Load());
    public MetaSave Meta => File.Meta;

    public void Write()
    {
        if (!_inMemory) SaveStore.Write(File);
    }

    // Tests and previews: a document that never touches PlayerPrefs.
    public void UseInMemory(SaveFile file)
    {
        _file = file;
        _inMemory = true;
    }
}
