using Godot;

/// <summary>
/// The main menu (stories 021, 022, 026): "Start" begins a new run by loading the game scene, "Upgrades" opens the shop,
/// "Einstellungen" shows the settings, "Beenden" closes the game.
/// Mouse and keyboard share one selection: hovering a button focuses it.
/// </summary>
public partial class MainMenu : Control
{
    /// <summary>Scene a new run starts in.</summary>
    [Export(PropertyHint.File, "*.tscn")]
    public string GameScenePath { get; set; } = "res://main.tscn";

    /// <summary>Scene of the credit shop.</summary>
    [Export(PropertyHint.File, "*.tscn")]
    public string ShopScenePath { get; set; } = "res://scenes/ui/shop.tscn";

    /// <inheritdoc/>
    public override void _Ready()
    {
        GameSettings.ApplyOnce();

        var start = GetNode<Button>("%StartButton");
        var upgrades = GetNode<Button>("%UpgradesButton");
        var settingsButton = GetNode<Button>("%SettingsButton");
        var quit = GetNode<Button>("%QuitButton");
        var settings = GetNode<SettingsPanel>("%Settings");
        var menu = GetNode<Control>("Margin");

        start.Pressed += StartRun;
        upgrades.Pressed += OpenShop;
        // The menu is hidden meanwhile, so the keyboard cannot reach the buttons behind the settings.
        settingsButton.Pressed += () =>
        {
            menu.Visible = false;
            settings.Open();
        };
        settings.Closed += () =>
        {
            menu.Visible = true;
            settingsButton.GrabFocus();
        };
        quit.Pressed += () => GetTree().Quit();
        HoverFocus.Follow(start);
        HoverFocus.Follow(upgrades);
        HoverFocus.Follow(settingsButton);
        HoverFocus.Follow(quit);

        start.GrabFocus();
    }

    /// <summary>Loads the game scene, so everything begins from its start values.</summary>
    public void StartRun() => Load(GameScenePath);

    /// <summary>Opens the credit shop.</summary>
    public void OpenShop() => Load(ShopScenePath);

    private void Load(string path)
    {
        Error error = GetTree().ChangeSceneToFile(path);
        if (error != Error.Ok)
        {
            GD.PushError($"MainMenu: '{path}' konnte nicht geladen werden ({error}).");
        }
    }
}
