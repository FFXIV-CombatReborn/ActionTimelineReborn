using Newtonsoft.Json.Linq;
using RebornMaterial;

namespace ActionTimelineReborn.Configurations;

internal static class LegacyConfig
{
    private const int AccentVersion = 7;

    public static JObject Convert(JObject root)
    {
        if (root["Version"] is { Type: JTokenType.Integer } version && version.Value<long>() < AccentVersion
            && root[nameof(Settings.UiAccentColor)] is JObject accent
            && ConfigColor.Format(ConfigColor.Read(accent)) == ConfigColor.Format(M3.DefaultSeed))
        {
            root.Remove(nameof(Settings.UiAccentColor));
        }

        return root;
    }
}
