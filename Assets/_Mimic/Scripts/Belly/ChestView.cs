using System.Collections.Generic;
using UnityEngine;

// The chest the belly sits in (demo: R.buildBg's stage behind everything, R.drawMimic): wood body, wet flesh
// that breathes, one socket or locked plank per cell, gold corners, the wood rim under the lower jaw, the red carpet
// under it all (the stage's, per theme, cut out of the stage picture so it follows the chest). Hurt swaps
// body and flesh for their red variants while the Mimic's hurt flash lasts. It is drawn for ItemView.BakedCell cells
// and scaled as a whole to BellyFrame's, its first socket on the frame's top-left corner. Cells the belly grows
// (FxKind.Grow) stay locked while the reward cards are up and unlock with CellUnlockFx once the belly is in play again.
public class ChestView : MonoBehaviour
{
    [SerializeField] private BellyArt _art;
    [SerializeField] private SpriteRenderer _stage;
    // The same picture mirrored under the 1280 frame, for screens taller than 9:16 (FrameCamera puts the spare height below).
    [SerializeField] private SpriteRenderer _stageBelow;
    [SerializeField] private SpriteRenderer _carpet;
    [SerializeField] private GameObject _body;
    [SerializeField] private GameObject _bodyHurt;
    [SerializeField] private GameObject _flesh;
    [SerializeField] private GameObject _fleshHurt;
    [SerializeField] private SpriteRenderer _breathe;
    // Both indexed y * cols + x.
    [SerializeField] private GameObject[] _sockets;
    [SerializeField] private GameObject[] _locked;
    [SerializeField] private Color _plain;
    [SerializeField] private CellUnlockFx _unlock;

    private ChapterDef _chapter;
    private bool[] _open;
    private int _hurt = -1;
    private int _laidOut;
    // Grown cells still shown locked until their unlock clicks, and those whose unlock has not started.
    private bool[] _sealed;
    private readonly List<int> _pending = new List<int>(8);

    // The stage shows the theme of the chapter being played (or the last one) whatever the phase.
    public void TickStage(RunManager run)
    {
        if (run.Chapter == null || run.Chapter == _chapter) return;
        _chapter = run.Chapter;
        _stage.sprite = _art.Stage(_chapter.Theme);
        _stageBelow.sprite = _stage.sprite;
        _carpet.sprite = _art.Carpet(_chapter.Theme);
    }

    // FxKind.Grow: the cells keep their lock until the next Tick in a prep or a fight (Feedback.Cells is cleared after the
    // dispatch, so they are copied out now).
    public void OnGrown(in FxEvent e, Feedback fb, Bag bag)
    {
        if (_sealed == null) _sealed = new bool[_locked.Length];
        for (int c = 0; c < e.CellCount; c++)
        {
            var cell = fb.Cells[e.CellStart + c];
            int i = cell.Y * bag.Cols + cell.X;
            if (i < 0 || i >= _sealed.Length || _sealed[i]) continue;
            _sealed[i] = true;
            _pending.Add(i);
        }
    }

    // A run left: no unlock carries over.
    public void StopFx()
    {
        _pending.Clear();
        _unlock.Stop();
        if (_sealed != null) System.Array.Clear(_sealed, 0, _sealed.Length);
    }

    public void Tick(RunManager run, BellyFrame fr)
    {
        if (fr.Version != _laidOut) Layout(fr);
        int hurt = run.HurtFlash > 0f ? 1 : 0;
        if (hurt != _hurt)
        {
            _hurt = hurt;
            _body.SetActive(hurt == 0);
            _bodyHurt.SetActive(hurt == 1);
            _flesh.SetActive(hurt == 0);
            _fleshHurt.SetActive(hurt == 1);
        }
        var c = _plain;
        c.a *= 0.5f + 0.5f * Mathf.Sin(run.Time * 1.6f);
        _breathe.color = c;

        var bag = run.Bag;
        if (_open == null) _open = new bool[_sockets.Length];
        for (int y = 0; y < bag.Rows; y++)
        {
            for (int x = 0; x < bag.Cols; x++)
            {
                int i = y * bag.Cols + x;
                bool open = bag.IsOpen(x, y) && !(_sealed != null && _sealed[i]);
                if (open == _open[i] && _sockets[i].activeSelf == open) continue;
                _open[i] = open;
                _sockets[i].SetActive(open);
                _locked[i].SetActive(!open);
            }
        }
        if (_pending.Count > 0 && (run.Phase == RunPhase.Prep || run.Phase == RunPhase.Fight)) PlayPending();
    }

    private void PlayPending()
    {
        for (int n = 0; n < _pending.Count; n++)
        {
            int i = _pending[n];
            _unlock.Play(_locked[i].GetComponent<SpriteRenderer>(), n, () => Unseal(i));
        }
        _pending.Clear();
    }

    // The unlock clicked: the cell opens now.
    private void Unseal(int i)
    {
        _sealed[i] = false;
        _open[i] = true;
        _sockets[i].SetActive(true);
        _locked[i].SetActive(false);
    }

    private void Layout(BellyFrame fr)
    {
        // an unlock under way ends where the cells move
        _unlock.Stop();
        _laidOut = fr.Version;
        float k = fr.ArtScale;
        var corner = transform.InverseTransformPoint(_sockets[0].transform.position);
        transform.localScale = new Vector3(k, k, 1f);
        transform.localPosition = LogicalFrame.ToWorld(fr.X0, fr.Top) - corner * k;
    }
}
