using ActionTimelineReborn.Configurations;
using ActionTimelineReborn.Helpers;
using ActionTimelineReborn.Timeline;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using Dalamud.Utility;
using ECommons.DalamudServices;
using Lumina.Excel.Sheets;
using RebornMaterial;
using System.Numerics;

namespace ActionTimelineReborn.Windows
{
    public class SettingsWindow : M3ShellWindow
    {
        private static readonly Vector2 DefaultSize = new(720f, 560f);

        private static readonly WindowSizeConstraints DefaultSizeConstraints = new()
        {
            MinimumSize = new Vector2(460f, 360f),
            MaximumSize = new Vector2(5000f, 5000f),
        };

        private static readonly M3WindowAction[] _windowActions =
        [
            M3Support.DiscordAction,
            M3Support.KofiAction,
        ];

        private const string GeneralPage = "general";
        private const string StatusesPage = "statuses";
        private const string AppearancePage = "appearance";
        private const string HelpPage = "help";
        private const string TimelinePagePrefix = "timeline_";
        private const string PluginSection = "Plugin";
        private const string TimelineSection = "Timelines";

        private static readonly M3Segment[] _views =
        [
            new("Live", Tooltip: "Scrolls in real time."),
            new("Rotation", Tooltip: "Shows actions as a fixed rotation."),
            new("History", Tooltip: "Shows your last actions side by side, leaving out the time between them."),
        ];

        private static readonly M3SettingsPage _generalPage = BuildGeneralPage();
        private static readonly M3SettingsPage _appearancePage = AppearanceSettings.CreatePage(AppearancePage, "Purple", Settings.DefaultAccentColor);
        private static readonly M3SettingsPage[] _settingsPages = [_generalPage, _appearancePage];

        private static readonly DrawingSettings _defaults = new();

        private static Settings Settings => Plugin.Settings;

        private static bool _edited;

        private readonly List<M3SettingsSearchResult> _searchResults = [];
        private int _pagesSignature;
        private string? _pendingPage;
        private int _newStatusId;
        private bool _colorsExpanded;

        protected override M3WindowAction[] WindowActions => _windowActions;

        protected override string BrandPageId => GeneralPage;

        protected override bool SupportsSearch => true;

        protected override string SearchHint => "Search settings";

        public SettingsWindow() : base("ActionTimelineReborn###atr_settings", "atr", "Action Timeline Reborn", "ATR - Settings", DefaultSize, DefaultSizeConstraints)
        {
            RespectCloseHotkey = true;

            AllowPinning = true;
            AllowClickthrough = true;
            RefreshPages();
        }

        internal void Open(int? timeline = null)
        {
            if (timeline is int index)
            {
                RefreshPages();
                ShowPage(TimelinePagePrefix + index);
            }

            OpenAndRestore();
        }

        protected override void OnWindowAction(int index)
        {
            // Indices follow _windowActions.
            switch (index)
            {
                case 0:
                    M3Support.OpenDiscord();
                    break;

                case 1:
                    M3Support.OpenKofi();
                    break;
            }
        }

        #region Navigation
        protected override void BeforeDrawShell()
        {
            RefreshPages();
            if (_pendingPage != null)
            {
                ShowPage(_pendingPage);
                _pendingPage = null;
            }
        }

        protected override float NavigationFooterHeight(bool expanded)
        {
            return expanded ? M3Widgets.ButtonHeight : M3Widgets.IconButtonSize;
        }

        protected override void DrawNavigationFooter(float width, bool expanded)
        {
            bool add;
            if (expanded)
            {
                add = M3Widgets.Button("##atr_add_timeline", "Add timeline", M3ButtonStyle.Tonal, FontAwesomeIcon.Plus, tooltip: "Add another timeline window");
            }
            else
            {
                ImGui.SetCursorPosX(ImGui.GetCursorPosX() + MathF.Max(0f, (width - M3Widgets.IconButtonSize) * 0.5f));
                add = M3Widgets.IconButton("##atr_add_timeline", FontAwesomeIcon.Plus, "Add another timeline window");
            }

            if (add)
            {
                Settings.TimelineSettings.Add(new DrawingSettings()
                {
                    Name = (Settings.TimelineSettings.Count + 1).ToString(),
                });
                Settings.Save();
                _pendingPage = TimelinePagePrefix + (Settings.TimelineSettings.Count - 1);
            }
        }

        private void RefreshPages()
        {
            if (Settings.TimelineSettings.Count == 0)
            {
                Settings.TimelineSettings.Add(new DrawingSettings());
                Settings.Save();
            }

            HashCode hash = new();
            foreach (DrawingSettings setting in Settings.TimelineSettings)
            {
                hash.Add(setting.Name);
                hash.Add(setting.Enable);
            }

            int signature = hash.ToHashCode();
            if (signature == _pagesSignature)
            {
                return;
            }

            _pagesSignature = signature;
            List<M3Page> pages =
            [
                new(GeneralPage, _generalPage.Label, _generalPage.Icon, PluginSection, _generalPage.Description, _generalPage.Draw),
                new(StatusesPage, "Statuses", FontAwesomeIcon.Tags, PluginSection, "Choose which statuses show up on the timelines", DrawStatusesPage),
                new(AppearancePage, _appearancePage.Label, _appearancePage.Icon, PluginSection, _appearancePage.Description, DrawAppearancePage),
            ];

            for (int i = 0; i < Settings.TimelineSettings.Count; i++)
            {
                int index = i;
                DrawingSettings setting = Settings.TimelineSettings[i];
                (string title, string subtitle) = TimelineHeading(i);
                pages.Add(new M3Page(TimelinePagePrefix + i, title, setting.Enable ? FontAwesomeIcon.Stream : FontAwesomeIcon.EyeSlash,
                    TimelineSection, subtitle, () => DrawTimelinePage(index), separatorAfter: i == Settings.TimelineSettings.Count - 1));
            }

            pages.Add(new M3Page(HelpPage, "Help", FontAwesomeIcon.QuestionCircle, string.Empty, "Commands, tips and links", DrawHelpPage));
            SetPages(pages);
        }

        protected override void OnSearchChanged(string text)
        {
            M3SettingsSearch.Find(_settingsPages, text, _searchResults);
        }

        protected override void DrawSearchResults(string text)
        {
            if (M3SettingsSearch.Draw(_searchResults, text) is { } page)
            {
                ShowPage(page.Id);
            }
        }

        private static (string Title, string Subtitle) TimelineHeading(int index)
        {
            DrawingSettings setting = Settings.TimelineSettings[index];
            string subtitle = setting.Enable
                ? $"Timeline {index + 1} of {Settings.TimelineSettings.Count}"
                : "This timeline is turned off";
            return (TimelineName(setting, index), subtitle);
        }

        private static string TimelineName(DrawingSettings setting, int index)
        {
            return string.IsNullOrEmpty(setting.Name) ? $"Timeline {index + 1}" : setting.Name;
        }
        #endregion

        #region General
        private static M3SettingsPage BuildGeneralPage()
        {
            ConfigSetting<int> shortest = ConfigSchema.Get<int>(nameof(Settings.PrintClippingMin));
            ConfigSetting<int> longest = ConfigSchema.Get<int>(nameof(Settings.PrintClippingMax));
            return new M3SettingsPage(GeneralPage, "General", FontAwesomeIcon.Cog, "Settings shared by every timeline",
                new M3SettingsGroup("visibility", "Visibility", FontAwesomeIcon.Eye, null,
                    SettingRows.SwitchEntry(nameof(Settings.ShowTimelineOnlyInDuty)),
                    SettingRows.SwitchEntry(nameof(Settings.ShowTimelineOnlyInCombat)),
                    SettingRows.SwitchEntry(nameof(Settings.HideTimelineInCutscene)),
                    SettingRows.SwitchEntry(nameof(Settings.HideTimelineInQuestEvent))),
                new M3SettingsGroup("recording", "Recording", FontAwesomeIcon.Database, null,
                    SettingRows.SwitchEntry(nameof(Settings.Record)),
                    SettingRows.SwitchEntry(nameof(Settings.RecordTargetStatus)),
                    new M3SettingsEntry("Clear timeline data", DrawClearDataRow)),
                new M3SettingsGroup("chat", "Chat", FontAwesomeIcon.CommentDots, null,
                    SettingRows.SwitchEntry(nameof(Settings.PrintClipping)),
                    SettingRows.Entry(shortest, () => SettingRows.Number(shortest, 1, Math.Max(1, Settings.PrintClippingMax), "ms")),
                    SettingRows.Entry(longest, () => SettingRows.Number(longest, Math.Min(60000, Settings.PrintClippingMin), 60000, "ms"))));
        }

        private static void DrawClearDataRow()
        {
            if (M3Widgets.RowHoldButton("Clear timeline data###clear_data", "Clear",
                "Removes everything recorded so far and frees the memory it used.",
                icon: FontAwesomeIcon.TrashAlt, tooltip: "Hold to clear all timeline data"))
            {
                TimelineManager.Instance?.ClearAllData();
                M3Snackbar.Show("All timeline data cleared.");
            }
        }
        #endregion

        #region Statuses
        private static Vector2 StatusIconSize => new Vector2(24f, 32f) * M3.Scale;

        private void DrawStatusesPage()
        {
            using (M3Card.Begin("statuses_recorded", "Recorded statuses", FontAwesomeIcon.History,
                subtitle: "Statuses seen since the data was last cleared. Click one to stop or resume recording it."))
            {
                if (TimelineManager.ShowedStatusId.Count == 0)
                {
                    M3Text.Draw("Nothing yet. Statuses appear here once you gain or lose them.", M3TextStyle.Muted, wrap: true);
                }
                else
                {
                    ushort toggleId = 0;
                    M3Flow flow = new(M3.Space1);
                    foreach (ushort statusId in TimelineManager.ShowedStatusId)
                    {
                        bool hidden = Settings.HideStatusIds.Contains(statusId);
                        flow.Next(StatusIconSize.X);
                        if (StatusIcon($"##recorded_{statusId}", GetStatus(statusId)?.Icon ?? 0, hidden, out bool hovered))
                        {
                            toggleId = statusId;
                        }

                        if (hovered)
                        {
                            M3Tooltip.Show($"{StatusLabel(statusId)}\n{(hidden ? "Hidden. Click to record it again." : "Click to stop recording it.")}");
                        }
                    }

                    if (toggleId != 0)
                    {
                        ToggleHidden(toggleId);
                    }
                }
            }

            using (M3Card.Begin("statuses_hidden", "Hidden statuses", FontAwesomeIcon.EyeSlash, subtitle: "These are never recorded."))
            {
                if (Settings.HideStatusIds.Count == 0)
                {
                    M3Text.Draw("Nothing hidden.", M3TextStyle.Muted);
                }
                else
                {
                    ushort removeId = 0;
                    M3Flow flow = new(M3.Space1);
                    foreach (ushort statusId in Settings.HideStatusIds)
                    {
                        string label = StatusLabel(statusId);
                        flow.Next(M3Widgets.InputChipWidth(label));
                        M3Widgets.InputChip($"##hidden_{statusId}", label, out bool removed);
                        if (removed)
                        {
                            removeId = statusId;
                        }
                    }

                    if (removeId != 0)
                    {
                        ToggleHidden(removeId);
                    }
                }

                ImGui.Dummy(new Vector2(0f, M3.Space1));
                DrawHideByIdRow();
            }
        }

        private void DrawHideByIdRow()
        {
            ushort statusId = (ushort)Math.Clamp(_newStatusId, 0, ushort.MaxValue);
            Status? status = statusId == 0 ? null : GetStatus(statusId);
            bool alreadyHidden = Settings.HideStatusIds.Contains(statusId);

            string supporting = status == null ? "Enter the ID of a status to hide."
                : alreadyHidden ? $"{StatusLabel(statusId)} is already hidden."
                : StatusLabel(statusId);

            float fieldWidth = M3Widgets.NumberFieldWidth();
            float buttonWidth = M3Widgets.ButtonWidth(FontAwesomeIcon.EyeSlash, "Hide");
            M3RowInfo row = M3SettingRow.Begin("Hide by ID", supporting,
                new Vector2(fieldWidth + M3.Space2 + buttonWidth, M3Widgets.ButtonHeight));

            M3Widgets.NumberField("##hide_id", ref _newStatusId, fieldWidth, min: 0, max: ushort.MaxValue);
            ImGui.SameLine(0f, M3.Space2);
            if (M3Widgets.Button("##hide_add", "Hide", M3ButtonStyle.Tonal, FontAwesomeIcon.EyeSlash, enabled: status != null && !alreadyHidden))
            {
                Settings.HideStatusIds.Add(statusId);
                Settings.Save();
                _newStatusId = 0;
            }

            M3SettingRow.End(row);
        }

        private static void ToggleHidden(ushort statusId)
        {
            string label = StatusLabel(statusId);
            bool hide = !Settings.HideStatusIds.Contains(statusId);
            SetHidden(statusId, hide);
            M3Snackbar.Show(hide ? $"Stopped recording {label}." : $"Recording {label} again.", "Undo", () => SetHidden(statusId, !hide));
        }

        private static void SetHidden(ushort statusId, bool hidden)
        {
            _ = hidden ? Settings.HideStatusIds.Add(statusId) : Settings.HideStatusIds.Remove(statusId);
            Settings.Save();
        }

        private static bool StatusIcon(string id, uint iconId, bool dimmed, out bool hovered)
        {
            bool pressed = ImGui.InvisibleButton(id, StatusIconSize);
            hovered = ImGui.IsItemHovered();
            Vector2 min = ImGui.GetItemRectMin();
            Vector2 max = ImGui.GetItemRectMax();
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();

            IDalamudTextureWrap? texture = DrawHelper.GetTextureFromIconId(iconId);
            if (texture != null)
            {
                drawList.AddImage(texture.Handle, min, max, Vector2.Zero, Vector2.One, M3.U32(Vector4.One, dimmed ? M3.DisabledContent : 1f));
            }

            if (hovered)
            {
                drawList.AddRectFilled(min, max, M3.U32(M3.Scheme.OnSurface, M3.StateHover), M3.ShapeExtraSmall);
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            }

            M3Draw.FocusRing(min, max, M3.ShapeExtraSmall);
            return pressed;
        }

        private static Status? GetStatus(ushort statusId)
        {
            return Svc.Data.GetExcelSheet<Status>()?.GetRowOrDefault(statusId);
        }

        private static string StatusLabel(ushort statusId)
        {
            string? name = GetStatus(statusId)?.Name.ToString();
            return string.IsNullOrEmpty(name) ? $"#{statusId}" : $"{name} ({statusId})";
        }
        #endregion

        #region Appearance
        private void DrawAppearancePage()
        {
            _appearancePage.Draw();
            _ = M3Appearance.WindowCard(this);
        }
        #endregion

        #region Help
        private static void DrawHelpPage()
        {
            using (M3Card.Begin("help_commands", "Commands", FontAwesomeIcon.Terminal))
            {
                M3Widgets.RowCopy(Plugin.Command, Plugin.Command, "Opens the settings.", snackbar: $"Copied {Plugin.Command}");
                M3Widgets.RowCopy($"{Plugin.Command} cfg", $"{Plugin.Command} cfg", "Lists, reads and changes settings from chat.", snackbar: $"Copied {Plugin.Command} cfg");
            }

            using (M3Card.Begin("help_tips", "Tips", FontAwesomeIcon.Lightbulb))
            {
                M3Text.Draw("Unlock a timeline to move or resize it, then lock it again so clicks pass through to the game.", wrap: true);
                M3Text.Draw("Hover an unlocked timeline for buttons to lock it, open its settings or hide it. Right-clicking it opens its settings too.", wrap: true);
                M3Text.Draw("Hover an action on a timeline to see its cast, recast, lock and damage, or a status to see what changed.", wrap: true);
            }

            using (M3Card.Begin("help_links", "Links", FontAwesomeIcon.Link))
            {
                M3Flow flow = new();

                flow.Next(M3Widgets.ButtonWidth(FontAwesomeIcon.Code, "Source code"));
                if (M3Widgets.Button("##help_github", "Source code", M3ButtonStyle.Outlined, FontAwesomeIcon.Code))
                {
                    Util.OpenLink("https://github.com/FFXIV-CombatReborn/ActionTimelineReborn");
                }

                flow.Next(M3Widgets.ButtonWidth(FontAwesomeIcon.Comments, "Discord"));
                _ = M3Support.DiscordButton("##help_discord");

                flow.Next(M3Support.KofiButtonWidth);
                _ = M3Support.KofiButton("##help_kofi");
            }
        }
        #endregion

        #region Timeline
        private void DrawTimelinePage(int index)
        {
            if (index >= Settings.TimelineSettings.Count)
            {
                return;
            }

            DrawingSettings settings = Settings.TimelineSettings[index];
            using ImRaii.IdDisposable id = ImRaii.PushId(index);

            // Card heights are remembered by ID, so keep each timeline's cards apart.
            string key = $"timeline{index}";

            using (M3Card.Begin($"{key}_timeline", "Timeline", FontAwesomeIcon.Stream))
            {
                _edited |= M3Widgets.RowText("Name", ref settings.Name, "Timeline name", "What this timeline is called in this list.", 32);
                _edited |= M3Widgets.RowSwitch("Enabled", ref settings.Enable);

                int view = Math.Clamp((int)settings.View, 0, _views.Length - 1);
                if (M3Widgets.RowSegmented("View", ref view, _views, _views[view].Tooltip))
                {
                    settings.View = (TimelineView)view;
                    _edited = true;
                }
            }

            using (M3Card.Begin($"{key}_window", "Window", FontAwesomeIcon.WindowMaximize))
            {
                _edited |= M3Widgets.RowSwitch("Locked", ref settings.Locked, "Stops the window from moving or resizing, and lets clicks pass through it.");
                _edited |= M3Widgets.RowDragFloat("Scale", ref settings.Scale, 0.5f, 2f, "%.2fx", "Sizes everything on this timeline. Drag its edges to show more or less time.");
            }

            bool history = settings.View == TimelineView.History;
            using (M3Card.Begin($"{key}_show", "Show", FontAwesomeIcon.Eye))
            {
                _edited |= M3Widgets.RowSwitch("Off-GCD actions", ref settings.ShowOGCD, "Adds a lane for off-GCD actions under the GCDs.");
                _edited |= M3Widgets.RowSwitch("Auto attacks", ref settings.ShowAutoAttack,
                    history ? "Not shown in history view." : "Marks each auto attack with a dot under the actions.", enabled: !history);
                _edited |= M3Widgets.RowSwitch("Animation lock", ref settings.ShowAnimationLock,
                    history ? "Not shown in history view." : "Underlines each action for as long as it locks you out of others.", enabled: !history);
                _edited |= M3Widgets.RowSwitch("Damage type", ref settings.ShowDamageType, "Rings the icons of direct and critical hits.");
                _edited |= M3Widgets.RowSwitch("Status line", ref settings.ShowStatus,
                    "Adds a lane under the actions marking each time a status you applied is gained, lost or changes stacks.");
                using (M3SubGroup.Begin())
                {
                    _edited |= M3Widgets.RowDragFloat("Status icon size", ref settings.StatusIconScale, 0.5f, 1.5f, "%.2fx",
                        "Sizes the status icons, on top of the timeline's scale.", enabled: settings.ShowStatus);
                }
            }

            using (M3Card.Begin($"{key}_clipping", "GCD clipping", FontAwesomeIcon.Cut, subtitle: "Highlights the gap when a GCD starts late."))
            {
                if (settings.View != TimelineView.Live)
                {
                    M3Widgets.Banner("##clipping_view", history ? "Clipping isn't shown in history view." : "Clipping isn't shown in rotation view.",
                        M3Severity.Info, FontAwesomeIcon.InfoCircle);
                    ImGui.Dummy(new Vector2(0f, M3.Space2));
                }

                _edited |= M3Widgets.RowSwitch("Show GCD clipping", ref settings.ShowGCDClippingSetting);
                using (M3SubGroup.Begin())
                {
                    bool enabled = settings.ShowGCDClipping;

                    int threshold = (int)(settings.GCDClippingThreshold * 1000f);
                    if (M3Widgets.RowDragInt("Threshold (ms)", ref threshold, 1, 1000,
                        "Shorter gaps are ignored, to filter out latency. Try a few values to find what suits your connection.", enabled: enabled))
                    {
                        settings.GCDClippingThreshold = threshold / 1000f;
                        _edited = true;
                    }

                    _edited |= M3Widgets.RowDragInt("Longest gap (s)", ref settings.GCDClippingMaxTime, 3, 60, "Longer gaps aren't counted as clipping.",
                        enabled: enabled);
                }
            }

            int changed = ChangedColors(settings);
            using (M3ExpandableCard.Scope card = M3ExpandableCard.Begin($"{key}_colors", "Colors", ref _colorsExpanded, FontAwesomeIcon.PaintBrush,
                badge: changed > 0 ? $"{changed} changed" : null))
            {
                if (card.Expanded)
                {
                    DrawColors(settings, index, changed);
                }
            }

            using (M3Card.Begin($"{key}_remove", null, style: M3CardStyle.Outlined))
            {
                bool canRemove = Settings.TimelineSettings.Count > 1;
                if (M3Widgets.RowHoldButton("Remove timeline###remove_timeline", "Remove",
                    canRemove ? "Hold the button to remove this timeline." : "You need at least one timeline.",
                    icon: FontAwesomeIcon.TrashAlt, enabled: canRemove))
                {
                    RemoveTimeline(settings, index);
                }
            }

            if (_edited)
            {
                _edited = false;
                Settings.Save();
            }
        }

        private static void DrawColors(DrawingSettings settings, int index, int changed)
        {
            using ImRaii.IdDisposable id = ImRaii.PushId("colors");
            bool live = settings.View == TimelineView.Live;
            bool timed = settings.View != TimelineView.History;

            M3Text.Draw("Colors you haven't changed follow the accent color. Reset one to make it follow the accent color again.", M3TextStyle.Muted, wrap: true);

            M3Widgets.SectionLabel("Window");
            _edited |= M3Widgets.RowColor("Locked background", ref settings.LockedBackgroundColor, _defaults.LockedBackgroundColor);
            _edited |= M3Widgets.RowColor("Unlocked background", ref settings.UnlockedBackgroundColor, _defaults.UnlockedBackgroundColor);
            ColorRow(settings, TimelineColor.LaneBackground, "Lanes", "Behind each row of actions and statuses.");
            ColorRow(settings, TimelineColor.UpcomingShade, "Upcoming time", "Shades the lanes past now.", live);
            ColorRow(settings, TimelineColor.Hover, "Hover highlight", "Covers whatever the mouse is over.");

            M3Widgets.SectionLabel("GCDs");
            ColorRow(settings, TimelineColor.GcdBar, "GCD bar", "Spans each GCD's recast.", timed);
            ColorRow(settings, TimelineColor.CastingGcdBar, "Casting GCD bar", "A GCD you're still casting.", timed);
            ColorRow(settings, TimelineColor.CanceledGcdBar, "Canceled GCD bar", enabled: timed);
            ColorRow(settings, TimelineColor.CastProgress, "Cast progress", "Fills the bar for as long as the cast took.", timed);
            ColorRow(settings, TimelineColor.CanceledCast, "Canceled cast",
                timed ? "Fills and outlines the bar of a canceled cast." : "Outlines the icon of a canceled cast.");
            ColorRow(settings, TimelineColor.Clipping, "Clipping gap", "Highlights the gap before a late GCD.", settings.ShowGCDClipping);

            M3Widgets.SectionLabel("Actions");
            ColorRow(settings, TimelineColor.IconBorder, "Icon border", "Outlines action icons that don't have a damage type ring.");
            ColorRow(settings, TimelineColor.AnimationLock, "Animation lock line", enabled: settings.ShowAnimationLock && timed);
            ColorRow(settings, TimelineColor.AutoAttack, "Auto attack dot", enabled: settings.ShowAutoAttack && timed);

            M3Widgets.SectionLabel("Damage type");
            ColorRow(settings, TimelineColor.DirectHit, "Direct hit ring", enabled: settings.ShowDamageType);
            ColorRow(settings, TimelineColor.CriticalHit, "Critical hit ring", enabled: settings.ShowDamageType);
            ColorRow(settings, TimelineColor.CriticalDirectHit, "Critical direct hit ring", enabled: settings.ShowDamageType);

            M3Widgets.SectionLabel("Statuses");
            ColorRow(settings, TimelineColor.StatusGained, "Status gained", "Underlines a status that was gained or went up in stacks.", settings.ShowStatus);
            ColorRow(settings, TimelineColor.StatusLost, "Status lost", "Underlines a status that was lost or went down in stacks.", settings.ShowStatus);

            M3Widgets.SectionLabel("Time");
            ColorRow(settings, TimelineColor.AxisLines, "Time gridlines", "Marks each step back in time.", timed);
            ColorRow(settings, TimelineColor.NowLine, "Now line", enabled: live);

            M3Widgets.SectionLabel("Text");
            ColorRow(settings, TimelineColor.AxisText, "Time labels", "The seconds under the lanes.", timed);
            ColorRow(settings, TimelineColor.NowText, "Now label", enabled: live);
            ColorRow(settings, TimelineColor.ClippingText, "Clipping time", "How late each clipped GCD started.", settings.ShowGCDClipping);
            ColorRow(settings, TimelineColor.EmptyText, "Empty timeline message", "Shown until you use your first action.");

            ImGui.Dummy(new Vector2(0f, M3.Space1));
            M3Flow flow = new();

            flow.Next(M3Widgets.ButtonWidth(FontAwesomeIcon.Undo, "Reset colors"));
            if (M3Widgets.Button("##colors_reset", "Reset colors", M3ButtonStyle.Text, FontAwesomeIcon.Undo, enabled: changed > 0))
            {
                ResetColors(settings, index);
            }

            if (Settings.TimelineSettings.Count > 1)
            {
                flow.Next(M3Widgets.ButtonWidth(FontAwesomeIcon.Copy, "Copy to other timelines"));
                if (M3Widgets.Button("##colors_copy", "Copy to other timelines", M3ButtonStyle.Tonal, FontAwesomeIcon.Copy,
                    tooltip: "Gives every other timeline these colors."))
                {
                    CopyColors(settings, index);
                }
            }
        }

        // Only colors that differ from the theme are kept, so the rest keep following the accent color.
        private static void ColorRow(DrawingSettings settings, TimelineColor part, string label, string? supporting = null, bool enabled = true)
        {
            Vector4 theme = TimelineColors.Default(part);
            Vector4 color = settings.GetColor(part);
            if (!M3Widgets.RowColor(label, ref color, theme, supporting, enabled: enabled))
            {
                return;
            }

            _edited = true;
            if (color == theme)
            {
                settings.Colors.Remove(part);
            }
            else
            {
                settings.Colors[part] = color;
            }
        }

        private static int ChangedColors(DrawingSettings settings)
        {
            int changed = settings.Colors.Count;
            if (settings.LockedBackgroundColor != _defaults.LockedBackgroundColor)
            {
                changed++;
            }

            if (settings.UnlockedBackgroundColor != _defaults.UnlockedBackgroundColor)
            {
                changed++;
            }

            return changed;
        }

        private static void ResetColors(DrawingSettings settings, int index)
        {
            DrawingSettings before = new();
            before.CopyColorsFrom(settings);
            settings.CopyColorsFrom(_defaults);
            Settings.Save();

            M3Snackbar.Show($"Reset the colors of {TimelineName(settings, index)}.", "Undo", () =>
            {
                settings.CopyColorsFrom(before);
                Settings.Save();
            });
        }

        private static void CopyColors(DrawingSettings source, int index)
        {
            List<(DrawingSettings Target, DrawingSettings Before)> copied = [];
            foreach (DrawingSettings target in Settings.TimelineSettings)
            {
                if (target == source)
                {
                    continue;
                }

                DrawingSettings before = new();
                before.CopyColorsFrom(target);
                target.CopyColorsFrom(source);
                copied.Add((target, before));
            }

            Settings.Save();

            M3Snackbar.Show($"Copied the colors of {TimelineName(source, index)} to the other timelines.", "Undo", () =>
            {
                foreach ((DrawingSettings target, DrawingSettings before) in copied)
                {
                    target.CopyColorsFrom(before);
                }

                Settings.Save();
            });
        }

        private void RemoveTimeline(DrawingSettings settings, int index)
        {
            Settings.TimelineSettings.RemoveAt(index);
            Settings.Save();
            _pendingPage = TimelinePagePrefix + Math.Max(0, index - 1);

            M3Snackbar.Show($"Removed {TimelineName(settings, index)}.", "Undo", () =>
            {
                int restored = Math.Min(index, Settings.TimelineSettings.Count);
                Settings.TimelineSettings.Insert(restored, settings);
                Settings.Save();
                _pendingPage = TimelinePagePrefix + restored;
            });
        }
        #endregion
    }
}
