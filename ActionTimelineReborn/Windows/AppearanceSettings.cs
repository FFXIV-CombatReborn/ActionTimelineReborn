using System.Numerics;
using ActionTimelineReborn.Configurations;
using Dalamud.Interface;
using ECommons.DalamudServices;
using RebornMaterial;

namespace ActionTimelineReborn.Windows;

internal static class AppearanceSettings
{
    private static readonly ConfigSetting[] Sizes =
    [
        ConfigSchema.Get<float>(nameof(Settings.UiTextScale)),
        ConfigSchema.Get<float>(nameof(Settings.UiElementScale)),
        ConfigSchema.Get<float>(nameof(Settings.UiPaddingScale)),
        ConfigSchema.Get<float>(nameof(Settings.UiMotionScale)),
    ];

    public static M3SettingsPage CreatePage(string pageId, string accentName, Vector4 defaultAccent, params M3SettingsGroup[] others)
    {
        var accent = ConfigSchema.Get<Vector4>(nameof(Settings.UiAccentColor));
        var presets = M3Appearance.AccentPresets(accentName, defaultAccent);
        var motion = ConfigSchema.Get<float>(nameof(Settings.UiMotionScale));
        return new M3SettingsPage(pageId, M3Appearance.PageLabel, M3Appearance.PageIcon, M3Appearance.PageDescription,
            [new M3SettingsGroup("theme", "Theme", FontAwesomeIcon.Palette, "Applies to every Action Timeline Reborn window.",
                SettingRows.Entry(accent, () => SettingRows.ColorChoices(accent, presets)),
                SettingRows.SliderEntry(nameof(Settings.UiTextScale)),
                SettingRows.SliderEntry(nameof(Settings.UiTextContrast)),
                SettingRows.SliderEntry(nameof(Settings.UiElementScale)),
                SettingRows.SliderEntry(nameof(Settings.UiPaddingScale)),
                SettingRows.Entry(motion, () => DrawAnimationLength(motion)),
                SettingRows.SwitchEntry(nameof(Settings.UiCompactLayout)),
                SettingRows.SwitchEntry(nameof(Settings.UiInlineDescriptions)),
                SettingRows.SwitchEntry(nameof(Settings.UiIconSidebar)),
                new M3SettingsEntry("Reset sizes", DrawResetSizes)), .. others]);
    }

    private static void DrawAnimationLength(ConfigSetting<float> motion)
    {
        var reduced = Svc.PluginInterface.UiBuilder.ShouldUseReducedMotion;
        SettingRows.Slider(motion, !reduced, reduced ? "Dalamud's Reduced Motion setting is active, so animations are currently off." : null);
    }

    private static void DrawResetSizes()
    {
        var config = ConfigStore.Instance.Config;
        var isDefault = config is { UiTextScale: 1f, UiElementScale: 1f, UiPaddingScale: 1f, UiMotionScale: 1f };
        if (M3Widgets.Button("##appearance_reset_sizes", "Reset sizes", M3ButtonStyle.Text, FontAwesomeIcon.Undo, enabled: !isDefault))
        {
            SettingRows.ResetWithUndo(Sizes, "Sizes reset to their defaults.");
        }
    }
}
