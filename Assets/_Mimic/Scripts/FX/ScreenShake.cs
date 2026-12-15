using UnityEngine;

// Shakes the world root by the sim's shake pulse (demo: G.shake, translate by +-shake/2 each frame).
// Field and belly views sit under that root and never move it themselves.
[DefaultExecutionOrder(200)]
public class ScreenShake : MonoBehaviour
{
    [SerializeField] private MimicGameManager _game;
    [SerializeField] private Transform _worldRoot;

    private void LateUpdate()
    {
        var run = _game.Run;
        if (run == null || _game.IsPaused || run.Shake <= 0f)
        {
            _worldRoot.localPosition = Vector3.zero;
            return;
        }
        float s = LogicalFrame.Units(run.Shake * 0.5f);
        _worldRoot.localPosition = new Vector3(Random.Range(-s, s), Random.Range(-s, s), 0f);
    }
}
