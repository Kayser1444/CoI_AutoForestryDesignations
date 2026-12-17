// Auto Forestry Designations
// Copyright (c) 2026 Kayser
// Licensed under the MIT License.
//
// Unofficial mod for Captain of Industry. Captain of Industry, MaFi Games, and
// related trademarks, code, and assets belong to MaFi Games. This repository is
// intended to contain only original mod code/configuration; if MaFi Games material
// is included by mistake, I intend to correct it promptly upon discovery or notice.
// Auto Forestry Designations - Terrain Designation Panel
using System;
using System.Collections.Generic;
using CoI.AutoHelpers.Preferences;
using Mafi;
using Mafi.Localization;
using Mafi.Core.Syncers;
using Mafi.Unity.UiToolkit;
using Afd = AutoForestryDesignations.AutoForestryDesignation;
using Mafi.Core.Buildings.Towers;
using Mafi.Unity.UiToolkit.Component;
using Mafi.Unity.UiToolkit.Library;
using Mafi.Unity.UiToolkit.Library.FloatingPanel;
using Mafi.Unity.Ui.Library;
using Row = Mafi.Unity.UiToolkit.Library.Row;
using UnityEngine;
using ClickEvent = UnityEngine.UIElements.ClickEvent;

namespace AutoForestryDesignations
{
    /// <summary>
    /// Builds the "Forestry designations" inspector panel independently of any specific
    /// inspector type. Call <see cref="Build"/> and insert the returned panel wherever
    /// needed. Can be used by external mods via <see cref="AutoForestryDesignationsApi"/>.
    /// </summary>
    internal static class DesignationPanel
    {
        private static readonly Dictionary<object, PanelWithHeader> s_panels = new();
        private static bool ShiftHeld => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

        internal static void RefreshDisplays(object key)
        {
            if (s_panels.TryGetValue(key, out var panel))
                panel.Collapsed(AutoForestryDesignationsMod.ForestryDesignationsPanelCollapsed);
        }

        /// <summary>
        /// Builds the full "Forestry designations" panel and returns it. Insert the result
        /// at any position in any inspector's <c>Column</c>.
        /// </summary>
        /// <param name="getTower">
        /// Delegate that returns the currently active tower, called lazily inside button
        /// handlers and display refresh. May return null between inspector activations.
        /// </param>
        /// <param name="key">
        /// Opaque key (typically the inspector instance) used to route
        /// <see cref="RefreshDisplays"/> calls back to this panel.
        /// </param>
        internal static PanelWithHeader Build(Func<IAreaManagingTower?> getTower, object key)
        {
            // --- Create / Clear buttons ---
            var createBtn = new ButtonIconText(
                Button.Primary,
                "Assets/Unity/UserInterface/EntityIcons/Designation.png",
                AfdLocalization.CreateDesignationsBtn)
                .OnClick((Action)delegate
                {
                    try
                    {
                        var tower = getTower();
                        if (tower == null) return;
                        Afd.CreateDesignationsForTower(tower, ShiftHeld);
                    }
                    catch (Exception ex) { AutoForestryDesignation.s_log.Warning($"Create button exception: {ex}"); }
                }, allowKeyPresses: true);
            bool hovered = false;
            createBtn.OnMouseEnterLeave(() => hovered = true, () => hovered = false);
            createBtn.Observe(() => hovered && ShiftHeld).Do(replace =>
            {
                createBtn.ClassIff(Cls.btn_primary, !replace);
                createBtn.ClassIff(Cls.btn_general, replace);
                createBtn.ClassIff(Cls.danger, replace);
            });
            createBtn.Tooltip(AfdLocalization.CreateDesignationsBtnTip);
            createBtn.Icon.Size(Px.Auto, 24.px());

            var clearBtn = new ButtonIcon(
                Button.General,
                "Assets/Unity/UserInterface/General/Trash128.png",
                (Action)delegate
                {
                    try
                    {
                        var tower = getTower();
                        if (tower == null) return;
                        AutoForestryDesignation.ClearDesignationsForTower(tower);
                    }
                    catch (Exception ex) { AutoForestryDesignation.s_log.Warning($"Clear button exception: {ex}"); }
                })
                .Tooltip(AfdLocalization.ClearDesignationsBtnTip);

            createBtn.MarginTopBottom(1.pt());
            clearBtn.MarginTopBottom(1.pt()).AlignSelfEnd();

            var popup = new FloatingColumn(FloaterPositionPolicy.BELOW, keepOpenOnHover: false,
                openAfterDelay: false, closeOnClickOutside: true);
            var settings = new PanelWithHeader().Title(Mafi.Core.Tr.Settings_Title.AsFormatted).Width(460.px());
            popup.Add(settings);
            var settingsButton = new ButtonIcon(Button.General, Mafi.Unity.Assets.Unity.UserInterface.EntityIcons.Gears_png)
                .Tooltip(Mafi.Core.Tr.Menu__OpenSettings.AsFormatted).MarginTopBottom(1.pt());
            settingsButton.OnClick((Action)(() =>
            {
                if (popup.IsOpen) popup.Close();
                else if (getTower() != null) popup.Open(settingsButton);
            }));

            var contentRow = new Row().Gap(3.pt()).AlignItemsEnd();
            contentRow.Add(settingsButton);
            contentRow.Add(new UiComponent().FlexGrow(1f));
            contentRow.Add(createBtn);
            contentRow.Add(new UiComponent().FlexGrow(1f));
            contentRow.Add(clearBtn);

            var panel = new PanelWithHeader()
                .Title(AfdLocalization.ForestryDesignationsTitle,
                       new LocStrFormatted(string.Format(
                           AfdLocalization.ForestryDesignationsTitleTipFmt.TranslatedString,
                           AutoForestryDesignationsMod.ModVersion)));
            panel.Collapsed(AutoForestryDesignationsMod.ForestryDesignationsPanelCollapsed);
            panel.Observe(() => AutoForestryDesignationsMod.ForestryDesignationsPanelCollapsed).Do(b => panel.Collapsed(b));
            panel.Header.OnClick((ClickEvent evt) =>
                Afd.SetPreference(AfdSetting.ForestryDesignationsPanelCollapsed, panel.IsCollapsed));
            panel.BodyAdd(contentRow);

            foreach (var item in AfdSetting.All)
            {
                if (!item.Tower) continue;
                var row = new Row().MarginTop(1.pt()).AlignItemsCenter();
                void Set(object? value)
                {
                    if (getTower() is IAreaManagingTower tower) Afd.SetTowerValue(tower, item, value);
                }
                AfdModSettingsTab.AddSteps(row, item, () => Afd.TowerValue(getTower(), item), Set, getTower);
                PreferenceUi.AddReset(row, () => Afd.HasOverride(getTower(), item),
                    () => AfdModSettingsTab.ResetTip(AfdLocalization.InheritWorld, item.Current()), () => Set(null));
                (item == AfdSetting.TargetYield ? panel : settings).BodyAdd(row);
            }
            s_panels[key] = panel;
            return panel;
        }
    }
}
