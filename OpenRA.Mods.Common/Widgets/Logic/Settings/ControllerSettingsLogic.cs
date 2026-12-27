#region Copyright & License Information
/*
 * Copyright (c) The OpenRA Developers and Contributors
 * This file is part of OpenRA, which is free software. It is made
 * available to you under the terms of the GNU General Public License
 * as published by the Free Software Foundation, either version 3 of
 * the License, or (at your option) any later version. For more
 * information, see COPYING.
 */
#endregion

using System;
using System.Collections.Generic;
using OpenRA.Widgets;

namespace OpenRA.Mods.Common.Widgets.Logic
{
	/// <summary>Settings panel for choosing which controller button performs each gamepad action.</summary>
	public class ControllerSettingsLogic : ChromeLogic
	{
		const string ButtonA = "Chrome-Setting-Controller-Button-A";
		const string ButtonB = "Chrome-Setting-Controller-Button-B";
		const string ButtonX = "Chrome-Setting-Controller-Button-X";
		const string ButtonY = "Chrome-Setting-Controller-Button-Y";
		const string LeftShoulder = "Chrome-Setting-Controller-Button-LeftShoulder";
		const string RightShoulder = "Chrome-Setting-Controller-Button-RightShoulder";
		const string LeftTrigger = "Chrome-Setting-Controller-Button-LeftTrigger";
		const string RightTrigger = "Chrome-Setting-Controller-Button-RightTrigger";
		const string LeftStick = "Chrome-Setting-Controller-Button-LeftStick";
		const string RightStick = "Chrome-Setting-Controller-Button-RightStick";
		const string Start = "Chrome-Setting-Controller-Button-Start";
		const string Back = "Chrome-Setting-Controller-Button-Back";

		readonly GamepadSettings gamepadSettings;
		readonly Dictionary<GamepadButton, string> buttonNames;

		[ObjectCreator.UseCtor]
		public ControllerSettingsLogic(Action<string, string, Func<Widget, Func<bool>>, Func<Widget, Action>> registerPanel, string panelID, string label)
		{
			gamepadSettings = Game.Settings.Gamepad;
			buttonNames = new Dictionary<GamepadButton, string>
			{
				{ GamepadButton.A, Game.Translate(ButtonA) },
				{ GamepadButton.B, Game.Translate(ButtonB) },
				{ GamepadButton.X, Game.Translate(ButtonX) },
				{ GamepadButton.Y, Game.Translate(ButtonY) },
				{ GamepadButton.LeftShoulder, Game.Translate(LeftShoulder) },
				{ GamepadButton.RightShoulder, Game.Translate(RightShoulder) },
				{ GamepadButton.LeftTrigger, Game.Translate(LeftTrigger) },
				{ GamepadButton.RightTrigger, Game.Translate(RightTrigger) },
				{ GamepadButton.LeftStick, Game.Translate(LeftStick) },
				{ GamepadButton.RightStick, Game.Translate(RightStick) },
				{ GamepadButton.Start, Game.Translate(Start) },
				{ GamepadButton.Back, Game.Translate(Back) },
			};

			registerPanel(panelID, label, InitPanel, ResetPanel);
		}

		Func<bool> InitPanel(Widget panel)
		{
			foreach (var action in GamepadSettings.Actions)
			{
				var dropdown = panel.GetOrNull<DropDownButtonWidget>(action.ToUpperInvariant() + "_DROPDOWN");
				if (dropdown == null)
					continue;

				dropdown.OnMouseDown = _ => ShowButtonDropdown(dropdown, action);
				dropdown.GetText = () => buttonNames[gamepadSettings.GetButton(action)];
			}

			SettingsUtils.AdjustSettingsScrollPanelLayout(panel.Get<ScrollPanelWidget>("SETTINGS_SCROLLPANEL"));

			return () => false;
		}

		Action ResetPanel(Widget panel)
		{
			return gamepadSettings.ResetToDefaults;
		}

		void ShowButtonDropdown(DropDownButtonWidget dropdown, string action)
		{
			ScrollItemWidget SetupItem(GamepadButton button, ScrollItemWidget itemTemplate)
			{
				var item = ScrollItemWidget.Setup(itemTemplate,
					() => gamepadSettings.GetButton(action) == button,
					() => gamepadSettings.SetButton(action, button));

				var name = buttonNames[button];
				item.Get<LabelWidget>("LABEL").GetText = () => name;
				return item;
			}

			dropdown.ShowDropDown("LABEL_DROPDOWN_TEMPLATE", 500, buttonNames.Keys, SetupItem);
		}
	}
}
