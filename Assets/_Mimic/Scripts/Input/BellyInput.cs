using UnityEngine;
using UnityEngine.EventSystems;

// Turns the legacy touch / mouse input into BellyGestures calls in logical coordinates. One finger at a time;
// a press that starts over UI is ignored, and one that takes no item goes to the stats bar (its tooltips). Polled by
// BellyView.Update.
public class BellyInput
{
    private const int MousePointer = -1;

    private readonly MimicGameManager _game;
    private readonly BellyGestures _gestures;
    private readonly FpvEye _eye;
    private readonly Camera _camera;
    // The belly's root: screen points are read in its space, so a shaking world still lines up.
    private readonly Transform _root;
    private readonly MimicStatsView _stats;

    public BellyInput(MimicGameManager game, BellyGestures gestures, FpvEye eye, Camera camera, Transform root, MimicStatsView stats)
    {
        _game = game;
        _gestures = gestures;
        _eye = eye;
        _camera = camera;
        _root = root;
        _stats = stats;
    }

    public void Poll()
    {
        if (_game.Frozen) return;
        if (Input.touchCount > 0) PollTouches();
        else if (_gestures.Pressed && _gestures.PointerId != MousePointer) _gestures.Cancel();
        else PollMouse();
        _gestures.Tick(Time.unscaledTime);
        if (Input.GetKeyDown(KeyCode.R)) _gestures.RotateHeld();
    }

    private void PollTouches()
    {
        bool held = false;
        for (int i = 0; i < Input.touchCount; i++)
        {
            var t = Input.GetTouch(i);
            if (_gestures.Pressed && t.fingerId == _gestures.PointerId)
            {
                held = true;
                Track(t.position, t.phase, t.fingerId);
                continue;
            }
            if (t.phase == TouchPhase.Began && !_gestures.Pressed && !OverUi(t.fingerId))
                held = Down(t.position, t.fingerId) && _gestures.Pressed;
        }
        // The finger vanished without an end phase (the app lost focus): put the item back.
        if (_gestures.Pressed && _gestures.PointerId != MousePointer && !held) _gestures.Cancel();
    }

    private void Track(Vector2 screen, TouchPhase phase, int id)
    {
        var p = Logical(screen);
        if (phase == TouchPhase.Ended || phase == TouchPhase.Canceled)
        {
            _gestures.Move(p.x, p.y, id);
            _gestures.Up(id, phase == TouchPhase.Canceled, _eye.CamX, _eye.Bob);
            return;
        }
        _gestures.Move(p.x, p.y, id);
    }

    private void PollMouse()
    {
        if (Input.GetMouseButtonDown(0) && !OverUi(MousePointer))
        {
            Down(Input.mousePosition, MousePointer);
            return;
        }
        if (!_gestures.Pressed || _gestures.PointerId != MousePointer) return;
        var m = Logical(Input.mousePosition);
        _gestures.Move(m.x, m.y, MousePointer);
        if (Input.GetMouseButtonUp(0) || !Input.GetMouseButton(0)) _gestures.Up(MousePointer, false, _eye.CamX, _eye.Bob);
    }

    private static bool OverUi(int pointer)
    {
        var es = EventSystem.current;
        if (es == null) return false;
        return pointer == MousePointer ? es.IsPointerOverGameObject() : es.IsPointerOverGameObject(pointer);
    }

    // A new press: an item takes it (BellyGestures.Down), else the stats bar may (a number's tooltip).
    private bool Down(Vector2 screen, int pointer)
    {
        var world = World(screen);
        var p = LogicalFrame.ToLogical(_root.InverseTransformPoint(world));
        if (_gestures.Down(p.x, p.y, Time.unscaledTime, pointer, _eye.CamX, _eye.Bob)) return true;
        _stats.Press(world);
        return false;
    }

    private Vector2 Logical(Vector2 screen) => LogicalFrame.ToLogical(_root.InverseTransformPoint(World(screen)));

    private Vector3 World(Vector2 screen) =>
        _camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -_camera.transform.position.z));
}
