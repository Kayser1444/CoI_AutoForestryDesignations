// Auto Forestry Designations
// Copyright (c) 2026 Kayser
// Licensed under the MIT License.
//
// Unofficial mod for Captain of Industry. Captain of Industry, MaFi Games, and
// related trademarks, code, and assets belong to MaFi Games. This repository is
// intended to contain only original mod code/configuration; if MaFi Games material
// is included by mistake, I intend to correct it promptly upon discovery or notice.
using System;
using CoI.AutoHelpers.Preferences;
using Mafi.Core.Syncers;
using Afd = AutoForestryDesignations.AutoForestryDesignation;
using Text = AutoForestryDesignations.AfdLocalization;
using CoI.AutoHelpers.Settings;
using Mafi;
using Mafi.Localization;
using Mafi.Unity.Ui.Library;
using Mafi.Unity.UiToolkit;
using Mafi.Unity.UiToolkit.Component;
using Mafi.Unity.UiToolkit.Library;
using UnityEngine;
using Display = Mafi.Unity.Ui.Library.Display;
using Row = Mafi.Unity.UiToolkit.Library.Row;

namespace AutoForestryDesignations
{
    internal static class AfdModSettingsTab
    {
        private const string MOD_ID = "auto-forestry-designations";
        private const string MOD_ICON = "Assets/Unity/UserInterface/Toolbar/Forestry.svg";
        private const string DEFAULTS_ICON = "Assets/Unity/UserInterface/Toolbar/Copy.svg";
        private static readonly Px SETTINGS_SECTION_INDENT = 4.pt();

        private enum Page { Player, World, Defaults }

        internal static void Register()
        {
            Add(Page.Player, Text.PlayerPreferences, 100);
            Add(Page.World, Text.WorldSettings, 101);
            Add(Page.Defaults, Text.NewWorldDefaults, 102);

            void Add(Page page, LocStr title, int order) =>
                ModSettings.RegisterTab(new ModSettingsTab(MOD_ID, Text.SettingsModName.AsFormatted,
                    title.AsFormatted, order, () => Build(page), DEFAULTS_ICON, MOD_ICON, tabId: page.ToString()));
        }

        private static UiComponent Build(Page page)
        {
            var content = new Column(2.pt()).AlignItemsStretch().PaddingLeft(SETTINGS_SECTION_INDENT).PaddingRight(1.pt());
            if (page == Page.Player)
                content.Add(new Toggle(standalone: true).Label(Text.CloudSync.AsFormatted)
                    .Value(Afd.CloudEnabled).OnValueChanged(Afd.SetCloudEnabled)
                    .Tooltip(Text.CloudSyncTip.AsFormatted));
            bool Includes(AfdSetting item) => item.Player == (page == Page.Player);
            object Target(AfdSetting item) => page == Page.World ? item.Preferred : item.Factory;
            void Set(AfdSetting item, object value)
            {
                if (page == Page.World) Afd.ChangeWorldValue(item, value);
                else Afd.SetPreference(item, value);
            }
            foreach (var item in AfdSetting.All)
            {
                if (!Includes(item)) continue;
                object Get() => page == Page.Defaults ? item.Preferred : item.Current();
                var row = new Row(2.pt()).AlignItemsCenter().Tooltip(item.Tip.AsFormatted);
                if (item.Factory is bool)
                {
                    var toggle = new Toggle(standalone: true).Label(item.Label.AsFormatted)
                        .Value((bool)Get()).OnValueChanged(b => Set(item, b));
                    row.Observe(() => (bool)Get()).Do(b => toggle.Value(b));
                    row.Add(toggle);
                    row.Add(new UiComponent().FlexGrow(1f));
                }
                else AddSteps(row, item, Get, value => Set(item, value));
                PreferenceUi.AddReset(row, () => !Equals(Get(), Target(item)),
                    () => ResetTip(Text.ResetValue, Target(item)), () => Set(item, Target(item)));
                content.Add(row);
            }
            content.Add(PreferenceUi.ConfirmReset(Text.ResetPage.AsFormatted, Text.ConfirmReset.AsFormatted,
                Text.CancelReset.AsFormatted, () =>
                {
                    foreach (var item in AfdSetting.All)
                        if (Includes(item)) Set(item, Target(item));
                }));
            if (page == Page.World)
            {
                var status = new Label(LocStrFormatted.Empty);
                content.Add(new ButtonText(Button.Primary, Text.SaveDefaults.AsFormatted, () =>
                {
                    Afd.SaveNewWorldDefaults();
                    status.Value(Text.DefaultsSaved.AsFormatted);
                }));
                content.Add(status);
            }
            return content;
        }

        internal static LocStrFormatted ResetTip(LocStr label, object value) =>
            new LocStrFormatted(label.TranslatedString + "\n" + Format(value).Value);

        private static LocStrFormatted Format(object value) => value is bool flag
            ? (flag ? Text.BoolYes : Text.BoolNo).AsFormatted
            : new LocStrFormatted((int)value == 0 ? "\u221e" : value.ToString());

        internal static void AddSteps(Row row, AfdSetting item, Func<object> get, Action<object> set)
        {
            var display = new Display(Format(get())).MinDigits(item.Factory is int ? 4 : 3)
                .AlignSelfStretch().MarginTopBottom(2.px());
            void Step(int direction)
            {
                if (get() is int current)
                {
                    int step = ModifierStepSize();
                    set(direction < 0 ? Math.Max(0, current - step) :
                        current >= int.MaxValue - step ? int.MaxValue : current + step);
                }
                else set(direction > 0);
                display.SetValue(Format(get()));
            }
            if (item.Factory is int)
                row.Observe(() => (int)get()).Do(n => display.SetValue(Format(n)));
            else
                row.Observe(() => (bool)get()).Do(b => display.SetValue(Format(b)));
            row.Add(new Label(item.Label.AsFormatted).Tooltip(item.Tip.AsFormatted));
            row.Add(new UiComponent().FlexGrow(1f));
            row.Add(new ButtonIcon(Button.General, "Assets/Unity/UserInterface/General/Minus128.png")
                .Compact().IconSize(14.px()).OnClick(() => Step(-1), allowKeyPresses: true));
            row.Add(display);
            row.Add(new ButtonIcon(Button.General, "Assets/Unity/UserInterface/General/Plus128.png")
                .Compact().IconSize(14.px()).OnClick(() => Step(1), allowKeyPresses: true));
        }

        private static int ModifierStepSize()
        {
            if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) return 100;
            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) return 10;
            return 1;
        }

    }
}
