using System.Collections.Generic;
using UnityEngine;

// The slime's jelly board the belly's grid sits in (the Mimic's wooden chest until 2026-12-15, demo: R.drawMimic):
// a 9-sliced board sized round the grid in the prefab (BellyFrame.BoardRim on every side), one open slot or closed
// slot per cell. The board flushes red while the slime's hurt flash lasts. It is drawn for ItemView.BakedCell cells and
// scaled as a whole to BellyFrame's board grid, its first slot on the grid's top-left corner. At FIGHT it shrinks away
// about its middle as the items fly out (BellyView), and grows back when the fight ends.
// Cells the belly grows (FxKind.Grow) stay closed while the reward cards are up and unlock with CellUnlockFx once
// the belly is in play again.
public class ChestView : MonoBehaviour
{
    [SerializeField] private SpriteRenderer _board;
    // Both indexed y * cols + x.
    [SerializeField] private GameObject[] _sockets;
    [SerializeField] private GameObject[] _locked;
    // The board's tint, and while the slime is hurt (run.HurtFlash over _hurtTime).
    [SerializeField] private Color _plain;
    [SerializeField] private Color _hurt;
    [SerializeField] private float _hurtTime;
    [SerializeField] private CellUnlockFx _unlock;

    private bool[] _open;
    private float _shownHurt = -1f;
    private int _laidOut;
    private float _shownSize = -1f;
    // Where Layout put it (its scale and corner), and the board's middle, local to its parent.
    private float _k;
    private Vector3 _at, _middle;
    // Grown cells still shown locked until their unlock clicks, and those whose unlock has not started.
    private bool[] _sealed;
    private readonly List<int> _pending = new List<int>(8);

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

    // size: how much of it shows (1 in prep, 0 in a fight; BellyView).
    public void Tick(RunManager run, BellyFrame fr, float size)
    {
        if (fr.Version != _laidOut) Layout(fr, run.Bag.Cols, run.Bag.Rows);
        if (size != _shownSize) Resize(size);
        if (size <= 0f) return;
        float hurt = _hurtTime > 0f ? Mathf.Clamp01(run.HurtFlash / _hurtTime) : 0f;
        if (hurt != _shownHurt)
        {
            _shownHurt = hurt;
            _board.color = Color.Lerp(_plain, _hurt, hurt);
        }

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

    private void Layout(BellyFrame fr, int cols, int rows)
    {
        // an unlock under way ends where the cells move
        _unlock.Stop();
        _laidOut = fr.Version;
        _k = fr.ArtScale;
        var corner = transform.InverseTransformPoint(_sockets[0].transform.position);
        _at = LogicalFrame.ToWorld(fr.X0, fr.Top) - corner * _k;
        _middle = LogicalFrame.ToWorld(fr.X0 + fr.Cell * cols / 2f, fr.Top + fr.Cell * rows / 2f);
        _shownSize = -1f;
    }

    // Shrunk to `size` about the board's middle (0: off).
    private void Resize(float size)
    {
        _shownSize = size;
        bool on = size > 0f;
        if (gameObject.activeSelf != on) gameObject.SetActive(on);
        if (!on) return;
        transform.localScale = new Vector3(_k * size, _k * size, 1f);
        transform.localPosition = _middle + (_at - _middle) * size;
    }
}
