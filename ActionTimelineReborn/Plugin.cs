using ActionTimelineReborn.Configurations;
using ActionTimelineReborn.Timeline;
using ActionTimelineReborn.Windows;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.Command;
using Dalamud.Interface;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using ECommons;
using ECommons.DalamudServices;
using ECommons.GameHelpers;
using RebornMaterial;

namespace ActionTimelineReborn;

public class Plugin : IDalamudPlugin
{
    public static string Name => "ActionTimelineReborn";

    internal static readonly string Version = typeof(Plugin).Assembly.GetName().Version?.ToString() ?? "0.0.0.0";

    internal const string Command = "/atr";
    private const string LogoResource = "ActionTimelineReborn.Resources.ATR_Icon.png";

    public static Settings Settings { get; private set; } = null!;

    private static WindowSystem _windowSystem = null!;
    private static SettingsWindow _settingsWindow = null!;
    private readonly ConfigHost _configHost;

    public Plugin(IDalamudPluginInterface pluginInterface)
    {
        ECommonsMain.Init(pluginInterface, this);

        Svc.PluginInterface.UiBuilder.Draw += Draw;
        Svc.PluginInterface.UiBuilder.OpenConfigUi += OpenConfigUi;

        TimelineManager.Initialize();

        ConfigStore store = ConfigStore.Load(pluginInterface.ConfigFile.FullName);
        Settings = store.Config;

        M3.ElementBaseline = M3Appearance.StandardElementBaseline;
        M3.Initialize(pluginInterface, Settings);

        M3Brand.Name = "Action Timeline Reborn";
        M3Brand.Version = Version;
        M3Brand.FallbackIcon = FontAwesomeIcon.Stream;
        M3Brand.LogoCornerFraction = 0.047f;
        M3Brand.SetLogoResource(typeof(Plugin).Assembly, LogoResource);

        CreateWindows();
        _configHost = new ConfigHost(pluginInterface, Svc.Framework, Svc.NotificationManager, store, _windowSystem);

        Svc.Commands.AddHandler(Command, new CommandInfo(OnCommand)
        {
            HelpMessage = "Opens the settings. Add cfg to list, read and change settings from chat.",
        });
    }

    private static void OnCommand(string command, string arguments)
    {
        string argument = arguments.Trim();
        if (!argument.Equals("cfg", StringComparison.OrdinalIgnoreCase) && !argument.StartsWith("cfg ", StringComparison.OrdinalIgnoreCase))
        {
            OpenConfigUi();
            return;
        }

        foreach (string line in ConfigCommand.Run(ConfigStore.Instance, argument[3..]))
        {
            Svc.Chat.Print(line);
        }
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    private static void CreateWindows()
    {
        _settingsWindow = new SettingsWindow();

        _windowSystem = new WindowSystem("ActionTimelineReborn_Windows");
        _windowSystem.AddWindow(_settingsWindow);
    }

    private void Draw()
    {
        if (Settings == null || !Player.Available)
        {
            return;
        }

        if (Svc.GameGui.GameUiHidden)
        {
            return;
        }

        M3Appearance.ApplyDensity();
        M3.BeginFrame();
        if (_windowSystem != null)
        {
            _configHost?.BeforeDraw();
            _windowSystem.Draw();
            _configHost?.AfterDraw();
        }

        if (!ShowTimeline())
        {
            return;
        }

        int index = 0;
        foreach (DrawingSettings setting in Settings.TimelineSettings)
        {
            TimelineWindow.Draw(setting, index++);
        }
    }

    private static bool ShowTimeline()
    {
        if (Settings.ShowTimelineOnlyInCombat && !Svc.Condition[ConditionFlag.InCombat])
        {
            return false;
        }

        if (Settings.ShowTimelineOnlyInDuty && !Svc.Condition[ConditionFlag.BoundByDuty])
        {
            return false;
        }

        if (Settings.HideTimelineInCutscene
            && (Svc.Condition[ConditionFlag.WatchingCutscene]
            || Svc.Condition[ConditionFlag.WatchingCutscene78]
            || Svc.Condition[ConditionFlag.OccupiedInCutSceneEvent]))
        {
            return false;
        }

        if (Settings.HideTimelineInQuestEvent
            && (Svc.Condition[ConditionFlag.OccupiedInQuestEvent]))
        {
            return false;
        }

        return true;
    }

    public static void OpenConfigUi()
    {
        _settingsWindow.Open();
    }

    public static void OpenTimelineSettings(int index)
    {
        _settingsWindow.Open(index);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!disposing)
        {
            return;
        }

        Svc.Commands.RemoveHandler(Command);
        _configHost.Dispose();

        TimelineManager.Instance?.Dispose();

        _windowSystem?.RemoveAllWindows();

        M3.Dispose();

        ECommonsMain.Dispose();

        Svc.PluginInterface.UiBuilder.Draw -= Draw;
        Svc.PluginInterface.UiBuilder.OpenConfigUi -= OpenConfigUi;
    }
}
