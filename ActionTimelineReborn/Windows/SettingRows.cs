using System.Collections.Generic;
using System.Numerics;
using System;
using ActionTimelineReborn.Configurations;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using RebornMaterial;

namespace ActionTimelineReborn.Windows;

internal static class SettingRows
{
    public delegate bool RowDraw<T, TState>(ConfigSetting<T> setting, TState state, string description, bool enabled, ref T value);

    private static float ActionSize => 22f * M3.Scale;

    public static M3SettingsEntry Entry(ConfigSetting setting, Action draw, Func<bool>? visible = null)
    {
        return new M3SettingsEntry(setting.SearchText, draw, visible);
    }

    public static M3SettingsEntry SwitchEntry(string key)
    {
        var setting = ConfigSchema.Get<bool>(key);
        return Entry(setting, () => Switch(setting));
    }

    public static M3SettingsEntry SliderEntry(string key)
    {
        var setting = ConfigSchema.Get<float>(key);
        return Entry(setting, () => Slider(setting));
    }

    public static M3SettingsEntry IntSliderEntry(string key)
    {
        var setting = ConfigSchema.Get<int>(key);
        return Entry(setting, () => Slider(setting));
    }

    public static bool Switch(ConfigSetting<bool> setting, bool available = true, string? description = null)
    {
        return Row(setting, 0, static (ConfigSetting<bool> s, int _, string text, bool on, ref bool value) =>
            M3Widgets.RowSwitch(s.RowLabel, ref value, text, on), available, description);
    }

    public static bool Slider(ConfigSetting<int> setting, bool available = true, string? description = null)
    {
        return Row(setting, 0, static (ConfigSetting<int> s, int _, string text, bool on, ref int value) =>
        {
            var range = s.Range!;
            var shown = (float)value;
            if (!M3Widgets.RowDragFloat(s.RowLabel, ref shown, (float)range.SliderMin, (float)range.SliderMax, range.Format, text, enabled: on, step: (float)range.Step))
            {
                return false;
            }

            value = (int)MathF.Round(shown);
            return true;
        }, available, description);
    }

    public static bool Slider(ConfigSetting<float> setting, bool available = true, string? description = null)
    {
        return Row(setting, 0, static (ConfigSetting<float> s, int _, string text, bool on, ref float value) =>
        {
            var range = s.Range!;
            var factor = range.DisplayFactor;
            var shown = value * factor;
            if (!M3Widgets.RowDragFloat(s.RowLabel, ref shown, (float)range.SliderMin * factor, (float)range.SliderMax * factor, range.Format, text,
                    enabled: on, step: (float)range.Step * factor))
            {
                return false;
            }

            value = shown / factor;
            return true;
        }, available, description);
    }

    public static bool Number(ConfigSetting<int> setting, int min, int max, string? unit = null, bool available = true)
    {
        return Row(setting, (Min: min, Max: max, Unit: unit), static (ConfigSetting<int> s, (int Min, int Max, string? Unit) limits, string text, bool on, ref int value) =>
            M3Widgets.RowNumber(s.RowLabel, ref value, (int)s.Range!.Step, limits.Min, limits.Max, limits.Unit, text, on), available);
    }

    public static bool Segmented<T>(ConfigSetting<T> setting, M3Segment[] segments, string? description = null) where T : struct, Enum
    {
        return Row(setting, segments, static (ConfigSetting<T> s, M3Segment[] choices, string text, bool on, ref T value) =>
        {
            var index = Convert.ToInt32(value);
            if (!M3Widgets.RowSegmented(s.RowLabel, ref index, choices, text, on))
            {
                return false;
            }

            value = (T)Enum.ToObject(typeof(T), index);
            return true;
        }, description: description);
    }

    public static bool Color(ConfigSetting<Vector4> setting)
    {
        return Row(setting, 0, static (ConfigSetting<Vector4> s, int _, string text, bool on, ref Vector4 value) =>
            M3Widgets.RowColor(s.RowLabel, ref value, null, text, alpha: s.Display?.AllowTransparency == true, enabled: on));
    }

    public static bool ColorChoices(ConfigSetting<Vector4> setting, M3ColorChoice[] choices)
    {
        return Row(setting, choices, static (ConfigSetting<Vector4> s, M3ColorChoice[] presets, string text, bool on, ref Vector4 value) =>
            M3Widgets.RowColorChoices(s.RowLabel, ref value, presets, text, enabled: on));
    }

    public static bool Text(ConfigSetting<string> setting, string hint, int maxLength, bool available = true)
    {
        return Row(setting, (Hint: hint, MaxLength: maxLength), static (ConfigSetting<string> s, (string Hint, int MaxLength) options, string text, bool on, ref string value) =>
            M3Widgets.RowText(s.RowLabel, ref value, options.Hint, text, options.MaxLength, on), available);
    }

    public static bool Row<T, TState>(ConfigSetting<T> setting, TState state, RowDraw<T, TState> draw, bool available = true, string? description = null)
    {
        var store = ConfigStore.Instance;
        var text = description ?? setting.Description;
        var enabled = available;
        var owner = store.OverrideOwner(setting);
        if (available && setting.Blocker(store.Config) is { } blocker)
        {
            text = setting.BlockedText(blocker, text);
            enabled = false;
        }
        else if (owner != null)
        {
            text = setting.OverrideText(owner, text).Text;
        }

        var current = setting.Get(store.Config);
        var value = current;
        var start = ImGui.GetCursorScreenPos();
        M3SettingRow.ReserveNext(ActionSize);
        bool changed;
        try
        {
            changed = draw(setting, state, text, enabled, ref value);
        }
        finally
        {
            M3SettingRow.ReserveNext(0f);
        }

        DrawAction(store, setting, owner, start);
        if (!changed || EqualityComparer<T>.Default.Equals(value, current))
        {
            return false;
        }

        if (ImGui.IsAnyItemActive())
        {
            store.Draft(setting, value);
        }
        else
        {
            store.Set(setting, value);
        }

        return true;
    }

    private static void DrawAction(ConfigStore store, ConfigSetting setting, string? owner, Vector2 start)
    {
        var row = M3SettingRow.ReservedRow;
        if ((owner == null && !store.IsStored(setting)) || row.AccessorySize <= 0f || row.Min.Y < start.Y - 0.5f)
        {
            return;
        }

        var end = ImGui.GetCursorScreenPos();
        ImGui.SetCursorScreenPos(row.AccessoryPosition);
        if (owner != null)
        {
            var tertiary = M3.Scheme.Tertiary;
            ImGui.GetWindowDrawList().AddRectFilled(row.Min, row.Max, M3.U32(tertiary, 0.12f), M3.ShapeMedium);
            _ = M3Widgets.IconButton(setting.OverrideId, FontAwesomeIcon.Plug, setting.OverrideText(owner, setting.Description).Tooltip, tint: tertiary,
                diameter: row.AccessorySize);
        }
        else if (M3Widgets.IconButton(setting.ResetId, FontAwesomeIcon.Undo, setting.ResetTooltip, tint: M3.Scheme.Primary, diameter: row.AccessorySize))
        {
            ResetWithUndo([setting], $"{setting.Label} reset to its default.");
        }

        ImGui.SetCursorScreenPos(end);
    }

    public static void ResetWithUndo(ConfigSetting[] settings, string message)
    {
        var store = ConfigStore.Instance;
        List<(ConfigSetting Setting, object? Value)> previous = [];
        foreach (var setting in settings)
        {
            if (store.IsStored(setting))
            {
                previous.Add((setting, setting.GetBoxed(store.Config)));
            }

            store.Reset(setting);
        }

        M3Snackbar.Show(message, "Undo", () =>
        {
            foreach (var (setting, value) in previous)
            {
                store.Set(setting, value);
            }
        });
    }
}
