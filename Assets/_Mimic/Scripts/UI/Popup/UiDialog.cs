using UnityEngine;
using UnityEngine.UI;

// One popup panel under UiDialogs. The host shows one at a time; Close (the X) hands back to it.
public abstract class UiDialog : MonoBehaviour
{
    [SerializeField] private RectTransform _panel;
    [SerializeField] private Button _close;

    protected UiContext Ctx { get; private set; }
    public RectTransform Panel => _panel;
    // A modal popup has to be answered by its own buttons: a tap outside does nothing.
    public virtual bool Modal => false;

    public void Init(UiContext ctx)
    {
        Ctx = ctx;
        if (_close != null) _close.onClick.AddListener(Dismiss);
        OnInit();
    }

    protected virtual void OnInit() { }

    // The X and a tap outside: close with the tap sound.
    public void Dismiss()
    {
        UiSfx.Play(UiSfx.Tap);
        Ctx.Dialogs.Close();
    }
}
