using RebornMaterial;
using System.Numerics;

namespace ActionTimelineReborn.Configurations;

[ConfigNode("visibility")]
[ConfigNode("recording")]
[ConfigNode("chat")]
[ConfigNode("timelines")]
[ConfigNode("interface")]
public class Settings : IM3Settings
{
    public static readonly Vector4 DefaultAccentColor = M3ColorMath.FromRgb(0x6E4297);

    [Node("visibility")]
    [Setting("Only show in duties", "Hides every timeline while you're outside a duty.")]
    public bool ShowTimelineOnlyInDuty { get; set; }

    [Node("visibility")]
    [Setting("Only show in combat", "Hides every timeline while you're out of combat.")]
    public bool ShowTimelineOnlyInCombat { get; set; }

    [Node("visibility")]
    [Setting("Hide in cutscenes", "Hides every timeline while a cutscene is playing.")]
    public bool HideTimelineInCutscene { get; set; } = true;

    [Node("visibility")]
    [Setting("Hide during quest events", "Hides every timeline while you're talking to someone or in a quest event.")]
    public bool HideTimelineInQuestEvent { get; set; } = true;

    [Node("recording")]
    [Setting("Record actions", "Turn off to stop adding new actions to the timelines.")]
    public bool Record { get; set; } = true;

    [Node("recording")]
    [DependsOn(nameof(Record))]
    [Setting("Record target statuses", "Also show statuses you put on others, like damage over time, not only the ones on you.")]
    public bool RecordTargetStatus { get; set; } = true;

    [Node("recording")]
    public HashSet<ushort> HideStatusIds { get; set; } = [];

    [Node("chat")]
    [Setting("Print GCD clipping", "Prints the delay before each late GCD to your chat log.")]
    public bool PrintClipping { get; set; }

    [Node("chat")]
    [DependsOn(nameof(PrintClipping))]
    [SettingRange(1, 60000, 10)]
    [Setting("Shortest delay", "Shorter delays aren't printed.", Keywords = "clipping ms")]
    public int PrintClippingMin { get; set; } = 150;

    [Node("chat")]
    [DependsOn(nameof(PrintClipping))]
    [SettingRange(1, 60000, 10)]
    [Setting("Longest delay", "Longer delays aren't printed.", Keywords = "clipping ms")]
    public int PrintClippingMax { get; set; } = 2000;

    [Node("timelines")]
    public List<DrawingSettings> TimelineSettings { get; set; } = [];

    [Node("interface")]
    [Setting("Accent color", "The whole color scheme is built from this one color. Pick a preset, or the last swatch for your own color.", Keywords = "theme colour")]
    public Vector4 UiAccentColor { get; set; } = DefaultAccentColor;

    [Node("interface")]
    [SettingRange(M3Appearance.MinTextScale, M3Appearance.MaxTextScale, 0.05, Format = "%.2fx")]
    [Setting("Text size", "Scales the text, on top of Dalamud's own font size.", Keywords = "font scale")]
    public float UiTextScale { get; set; } = 1f;

    [Node("interface")]
    [SettingRange(M3.MinTextContrast, M3.MaxTextContrast, 0.05, Format = "%.0f%%", DisplayFactor = 100f)]
    [Setting("Text contrast", "Brightens text and descriptions against the background. 0% is the standard look.")]
    public float UiTextContrast { get; set; }

    [Node("interface")]
    [SettingRange(M3Appearance.MinElementScale, M3Appearance.MaxElementScale, 0.05, Format = "%.2fx")]
    [Setting("Control size", "Scales buttons, switches, fields and the other controls.")]
    public float UiElementScale { get; set; } = 1f;

    [Node("interface")]
    [SettingRange(M3Appearance.MinPaddingScale, M3Appearance.MaxPaddingScale, 0.05, Format = "%.2fx")]
    [Setting("Spacing", "Scales the space around and between things, without resizing them.", Keywords = "padding")]
    public float UiPaddingScale { get; set; } = 1f;

    [Node("interface")]
    [SettingRange(M3Appearance.MinMotionScale, M3Appearance.MaxMotionScale, 0.05, Format = "%.0f%%", DisplayFactor = 100f)]
    [Setting("Animation length", "How long animations take, such as folding a window or opening a card. 0% turns them off.", Keywords = "motion")]
    public float UiMotionScale { get; set; } = 1f;

    [Node("interface")]
    [Setting("Compact layout", "Tighter padding and shorter rows, so more fits on screen.")]
    public bool UiCompactLayout { get; set; }

    [Node("interface")]
    [Setting("Inline descriptions", "Show each setting's description under its name. Turn it off to show descriptions on hover instead.")]
    public bool UiInlineDescriptions { get; set; } = true;

    [Node("interface")]
    [Setting("Icons-only sidebar", "Turn the sidebar into a narrow strip of icons. Hover an icon to see its name.")]
    public bool UiIconSidebar { get; set; }

    [Node("interface")]
    public Dictionary<string, float> WindowOpacities
    {
        get;
        set => field = M3WindowAppearanceStore.NormalizeOpacities(value);
    } = [];

    [Node("interface")]
    public Dictionary<string, float> WindowBlurs
    {
        get;
        set => field = M3WindowAppearanceStore.NormalizeBlurs(value);
    } = [];

    bool IM3Settings.UiDescriptionTooltips => !UiInlineDescriptions;

    public static void Save()
    {
        ConfigStore.Instance?.MarkChanged();
    }
}
