using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The Skill Tree tab (2026-12-15, the user's mockup skill_tree_one_line, in the slime UI skin; SkillTreeManager): one line
// of nodes going up from the bottom, each opened by the one under it, linked by rods coloured as the node they lead up
// to. The map pans up and down. A tap picks a node: its card under the map says what it gives, the skill's total before
// and after it, and what stands in the way; UNLOCK under the card pays for it. The pick then moves up to the next node and
// the map glides to keep it in sight.
public class SkillTreePage : MenuPage
{
    [SerializeField] private TMP_Text _count;
    [Header("Map")]
    [SerializeField] private ScrollRect _scroll;
    [SerializeField] private RectTransform _content;
    // One node and one rod, inactive in the prefab: the line is their copies (UiRows).
    [SerializeField] private SkillNodeView _node;
    [SerializeField] private Image _link;
    [SerializeField] private Color _linkLocked;
    [SerializeField] private Color _linkOpen;
    [SerializeField] private Color _linkDone;
    // Between two nodes' centres, and the room over the top node and under the first.
    [SerializeField] private float _rowH;
    [SerializeField] private float _top;
    [SerializeField] private float _bottom;
    // Where a node the map scrolls to sits: this share of the viewport from its top (the nodes to come show above it).
    [SerializeField] private float _focus;
    [SerializeField] private float _glideTime;
    [Header("Card")]
    [SerializeField] private SkillNodeView _cardNode;
    [SerializeField] private TMP_Text _name;
    [SerializeField] private TMP_Text _desc;
    [SerializeField] private TMP_Text _total;
    [SerializeField] private TMP_Text _status;
    [SerializeField] private Color _statusOk;
    [SerializeField] private Color _statusShort;
    [SerializeField] private Color _statusDone;
    [Header("Button")]
    [SerializeField] private Button _unlock;
    [SerializeField] private Image _unlockBg;
    [SerializeField] private TMP_Text _unlockLabel;
    // The coin and the price after the label.
    [SerializeField] private GameObject _priceIcon;
    [SerializeField] private TMP_Text _priceText;
    [SerializeField] private Color _priceOk;
    [SerializeField] private Color _priceShort;
    [SerializeField] private Sprite _unlockSprite;
    [SerializeField] private Sprite _offSprite;
    // A node just unlocked pops.
    [SerializeField] private float _popTime;

    private UiRows<SkillNodeView> _nodes;
    private UiRows<Image> _links;
    // The picked node, kept between visits (the next one when it was unlocked since).
    private int _pick = -1;

    private SkillTreeManager Tree => Ctx.Skills;

    // The UNLOCK button (the first-run guide's Skill Tree lesson points at it).
    public RectTransform UnlockButton => (RectTransform)_unlock.transform;

    // The next node is the picked one, so UNLOCK buys it (the guide's lesson asks before pointing at the button).
    public void PickNext()
    {
        var tree = Tree;
        if (tree.Next < 0 || _pick == tree.Next) return;
        _pick = tree.Next;
        Refresh();
    }

    protected override void OnInit()
    {
        _nodes = new UiRows<SkillNodeView>(_node);
        _links = new UiRows<Image>(_link);
        _unlock.onClick.AddListener(Unlock);
    }

    protected override void OnShown()
    {
        var tree = Tree;
        if (_pick < 0 || _pick >= tree.Count || tree.StateOf(_pick) == SkillTreeManager.State.Done)
            _pick = tree.Next >= 0 ? tree.Next : tree.Count - 1;
        Layout();
        DOTween.Kill(_content);
        _scroll.StopMovement();
        _content.anchoredPosition = new Vector2(_content.anchoredPosition.x, FocusOf(_pick));
    }

    // The map's height and every node and rod in its place (the line's length is the table's).
    private void Layout()
    {
        int n = Tree.Count;
        _content.sizeDelta = new Vector2(_content.sizeDelta.x, Height(n));
        for (int i = 0; i < n; i++) _nodes.Get(i).Rect.anchoredPosition = new Vector2(0f, -FromTop(i));
        _nodes.Trim(n);
        for (int i = 1; i < n; i++)
        {
            var rt = _links.Get(i - 1).rectTransform;
            rt.anchoredPosition = new Vector2(0f, -(FromTop(i) + FromTop(i - 1)) / 2f);
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, _rowH);
        }
        _links.Trim(Mathf.Max(0, n - 1));
    }

    private float Height(int nodes) => _top + Mathf.Max(0, nodes - 1) * _rowH + _bottom;

    // A node's centre, down from the map's top (the first node is at the bottom).
    private float FromTop(int node) => Height(Tree.Count) - _bottom - node * _rowH;

    // The scroll that puts the node at _focus of the viewport, as near as the ends allow.
    private float FocusOf(int node)
    {
        float view = _scroll.viewport.rect.height;
        float max = Mathf.Max(0f, _content.sizeDelta.y - view);
        return Mathf.Clamp(FromTop(node) - view * _focus, 0f, max);
    }

    public override void Refresh()
    {
        var tree = Tree;
        int n = tree.Count;
        if (_pick >= n) _pick = n - 1;
        for (int i = 0; i < n; i++)
        {
            int node = i;
            _nodes.Get(i).Set(Ctx, tree.Table.SkillOf(i), tree.StateOf(i), i == _pick, () => Pick(node));
        }
        for (int i = 1; i < n; i++)
        {
            var st = tree.StateOf(i);
            _links.Get(i - 1).color = st == SkillTreeManager.State.Done ? _linkDone : st == SkillTreeManager.State.Open ? _linkOpen : _linkLocked;
        }
        _count.text = UiFormat.Hi(tree.Unlocked.ToString()) + " / " + n + " unlocked";
        RefreshCard();
    }

    // The picked node: its card and the button.
    private void RefreshCard()
    {
        var tree = Tree;
        var table = tree.Table;
        var skill = table.SkillOf(_pick);
        var state = tree.StateOf(_pick);
        _cardNode.Set(Ctx, skill, state, false, null);
        _name.text = table.NodeName(_pick);
        int levels = _pick >= 0 && _pick < tree.Count ? table.Nodes[_pick].Levels : 0;
        _desc.text = skill != null ? SkillText.Describe(skill, levels) : "";
        if (skill == null) _total.text = "";
        else if (state == SkillTreeManager.State.Done)
            _total.text = skill.Total + ": " + UiFormat.Hi(SkillText.Value(skill, tree.LevelOf(skill)));
        else
            _total.text = skill.Total + ": " + SkillText.Value(skill, tree.LevelOf(skill, _pick)) + " > "
                + UiFormat.Hi(SkillText.Value(skill, tree.LevelOf(skill, _pick + 1)));

        int cost = tree.Cost(_pick);
        int coins = Ctx.Coins.Coins;
        switch (state)
        {
            case SkillTreeManager.State.Done:
                _status.text = "Unlocked";
                _status.color = _statusDone;
                break;
            case SkillTreeManager.State.Locked:
                _status.text = "Unlock " + table.NodeName(_pick - 1) + " first";
                _status.color = _statusShort;
                break;
            default:
                bool poor = coins < cost;
                _status.text = poor ? UiFormat.N(cost - coins) + " more coins needed" : "Ready to unlock";
                _status.color = poor ? _statusShort : _statusOk;
                break;
        }

        // UNLOCK (lime) for the next node; grey and shut for any other: LOCKED with its price, UNLOCKED without.
        bool open = state == SkillTreeManager.State.Open;
        _unlock.interactable = open;
        _unlockBg.sprite = open ? _unlockSprite : _offSprite;
        _unlockLabel.text = state == SkillTreeManager.State.Done ? "Unlocked" : open ? "Unlock" : "Locked";
        _priceIcon.SetActive(state != SkillTreeManager.State.Done);
        _priceText.gameObject.SetActive(state != SkillTreeManager.State.Done);
        _priceText.text = UiFormat.N(cost);
        _priceText.color = open && coins < cost ? _priceShort : _priceOk;
    }

    private void Pick(int node)
    {
        if (node == _pick) return;
        UiSfx.Play(UiSfx.Tap);
        _pick = node;
        Refresh();
    }

    private void Unlock()
    {
        var tree = Tree;
        if (tree.StateOf(_pick) != SkillTreeManager.State.Open) return;
        if (!tree.CanAfford(_pick))
        {
            UiSfx.Play(UiSfx.Denied);
            Ctx.Toast.Show("Not enough coins", true);
            return;
        }
        int node = _pick;
        if (!tree.TryUnlock(node)) return;
        UiSfx.Play(UiSfx.Upgrade);
        // The pick moves up the line (the manager's Changed has refreshed the page already).
        if (tree.Next >= 0) _pick = tree.Next;
        Refresh();
        if (isActiveAndEnabled) UiTween.Pop(_nodes.Get(node).transform, _popTime, 0f, 0.7f);
        GlideTo(_pick);
    }

    // The map glides to the node when it sits near an edge of the viewport.
    private void GlideTo(int node)
    {
        float view = _scroll.viewport.rect.height;
        float y = FromTop(node) - _content.anchoredPosition.y;
        if (y > view * 0.25f && y < view * 0.85f) return;
        _scroll.StopMovement();
        DOTween.Kill(_content);
        _content.DOAnchorPosY(FocusOf(node), _glideTime).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(gameObject);
    }
}
