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

using OpenRA.Graphics;
using OpenRA.Mods.Common.Traits;
using OpenRA.Primitives;
using OpenRA.Widgets;

namespace OpenRA.Mods.Common.Widgets.Logic
{
	sealed class GameInfoBriefingLogic : ChromeLogic
	{
		readonly ScrollPanelWidget mapDescriptionPanel;
		readonly LabelWidget mapDescription;
		readonly SpriteFont mapFont;
		readonly MissionDataInfo missionData;
		readonly CachedTransform<bool, string> briefingCache;

		[ObjectCreator.UseCtor]
		public GameInfoBriefingLogic(Widget widget, ModData modData, World world)
		{
			var previewWidget = widget.Get<MapPreviewWidget>("MAP_PREVIEW");
			previewWidget.Preview = () => modData.MapCache[world.Map.Uid];

			mapDescriptionPanel = widget.Get<ScrollPanelWidget>("MAP_DESCRIPTION_PANEL");
			mapDescription = widget.Get<LabelWidget>("MAP_DESCRIPTION");
			mapFont = Game.Renderer.Fonts[mapDescription.Font];

			missionData = world.Map.Rules.Actors[SystemActors.World].TraitInfoOrDefault<MissionDataInfo>();
			if (missionData != null)
			{
				briefingCache = new CachedTransform<bool, string>(_ => WidgetUtils.WrapText(
					Game.Translate(missionData.Briefing)?.Replace("\\n", "\n"), mapDescription.Bounds.Width, mapFont));

				UpdateBriefing();
				mapDescriptionPanel.ScrollToTop();
			}
		}

		/// <summary>Translate and wrap on demand, so the briefing follows UI language changes.</summary>
		public override void LanguageChanged()
		{
			if (missionData != null)
				UpdateBriefing();
		}

		void UpdateBriefing()
		{
			var text = briefingCache.Update(true);
			mapDescription.GetText = () => text;
			mapDescription.Bounds.Height = mapFont.Measure(text).Y;
			mapDescriptionPanel.Layout.AdjustChildren();
		}
	}
}
