// What every menu page and overlay reads: the game, its data, the meta managers, the shared art and the
// two popups. Built once by UIManager.Start, after MimicGame.Awake has built the run.
public class UiContext
{
    public readonly MimicGameManager Game;
    public readonly UIManager UI;
    public readonly IconCatalog Icons;
    public readonly UiArt Art;
    public readonly MimicPalette Palette;
    public readonly UiDialogs Dialogs;
    public readonly MenuToast Toast;

    public UiContext(MimicGameManager game, UIManager ui, IconCatalog icons, UiArt art, MimicPalette palette, UiDialogs dialogs, MenuToast toast)
    {
        Game = game;
        UI = ui;
        Icons = icons;
        Art = art;
        Palette = palette;
        Dialogs = dialogs;
        Toast = toast;
    }

    public GameData Data => Game.Data;
    public RunManager Run => Game.Run;
    public MetaRules MetaRules => Game.Data.Rules.Meta;

    public SaveManager Save => UI.Save;
    public WalletManager Coins => UI.Coins;
    public AccountManager Account => UI.Account;
    public TalentManager Talents => UI.Talents;
    public ChapterManager Chapters => UI.Chapters;
    public ChestManager Chests => UI.Chests;
    public QuestManager Quests => UI.Quests;
    public CollectionManager Collection => UI.Collection;
    public EquipmentManager Equipment => UI.Equipment;
    public AfkManager Afk => UI.Afk;
    public DailyLoginManager DailyLogin => UI.DailyLogin;
    public TowerManager Tower => UI.Tower;
}
