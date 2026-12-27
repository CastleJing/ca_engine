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
using System.Globalization;
using System.Linq;
using OpenRA.Graphics;
using OpenRA.Mods.Common.Lint;
using OpenRA.Mods.Common.Orders;
using OpenRA.Mods.Common.Traits;
using OpenRA.Mods.Common.Traits.Render;
using OpenRA.Network;
using OpenRA.Primitives;
using OpenRA.Widgets;

namespace OpenRA.Mods.Common.Widgets
{
	public class ProductionIcon
	{
		public ActorInfo Actor;
		public string Name;
		public HotkeyReference Hotkey;
		public Sprite Sprite;
		public PaletteReference Palette;
		public PaletteReference IconClockPalette;
		public PaletteReference IconDarkenPalette;
		public float2 Pos;
		public List<ProductionItem> Queued;
		public ProductionQueue ProductionQueue;
	}

	public class ProductionPaletteWidget : Widget
	{
		const int QueueButtonWidth = 42;
		const int QueueButtonHeight = 36;
		const int QueueButtonSpacing = 4;
		const int QueuePanelMargin = 8;

		enum QueueButtonType { AddFive, SubtractOne, PauseResume, CancelAll, SetRallyPoint, Close }

		static readonly QueueButtonType[] QueueButtons =
		[
			QueueButtonType.AddFive,
			QueueButtonType.SubtractOne,
			QueueButtonType.PauseResume,
			QueueButtonType.CancelAll,
			QueueButtonType.SetRallyPoint,
			QueueButtonType.Close
		];

		public enum ReadyTextStyleOptions { Solid, AlternatingColor, Blinking }
		public readonly ReadyTextStyleOptions ReadyTextStyle = ReadyTextStyleOptions.AlternatingColor;
		public readonly Color TextColor = Color.White;
		public readonly Color ReadyTextAltColor = Color.Gold;
		public readonly int Columns = 3;
		public readonly int2 IconSize = new(64, 48);
		public readonly int2 IconMargin = int2.Zero;
		public readonly int2 IconSpriteOffset = int2.Zero;

		public readonly float2 QueuedOffset = new(4, 2);
		public readonly TextAlign QueuedTextAlign = TextAlign.Left;

		public readonly string ClickSound = ChromeMetrics.Get<string>("ClickSound");
		public readonly string ClickDisabledSound = ChromeMetrics.Get<string>("ClickDisabledSound");
		public readonly string TooltipContainer;
		public readonly string TooltipTemplate = "PRODUCTION_TOOLTIP";

		// Note: LinterHotkeyNames assumes that these are disabled by default
		public readonly string HotkeyPrefix = null;
		public readonly int HotkeyCount = 0;
		public readonly HotkeyReference SelectProductionBuildingHotkey = new();

		public readonly string ClockAnimation = "clock";
		public readonly string ClockSequence = "idle";
		public readonly string ClockPalette = "chrome";

		public readonly string NotBuildableAnimation = "clock";
		public readonly string NotBuildableSequence = "idle";
		public readonly string NotBuildablePalette = "chrome";

		public readonly string OverlayFont = "TinyBold";
		public readonly string SymbolsFont = "Symbols";

		public readonly bool DrawTime = true;

		
		public string ReadyText = "";

		
		public string HoldText = "";

		public readonly string InfiniteSymbol = "\u221E";

		public int DisplayedIconCount { get; private set; }
		public int TotalIconCount { get; private set; }
		public event Action<int, int> OnIconCountChanged = (a, b) => { };

		public ProductionIcon TooltipIcon { get; private set; }
		public Func<ProductionIcon> GetTooltipIcon;
		public readonly World World;
		readonly ModData modData;
		readonly OrderManager orderManager;

		public int MinimumRows = 4;
		public int MaximumRows = int.MaxValue;

		public int IconRowOffset = 0;
		public int MaxIconRowOffset = int.MaxValue;

		readonly Lazy<TooltipContainerWidget> tooltipContainer;
		ProductionQueue currentQueue;
		HotkeyReference[] hotkeys;
		ProductionIcon selectedIcon;
		QueueButtonType? pressedQueueButton;
		SpriteFont boldFont;

		public ProductionQueue CurrentQueue
		{
			get => currentQueue;
			set
			{
				currentQueue = value;
				selectedIcon = null;
				if (currentQueue != null)
					UpdateCachedProductionIconOverlays();

				RefreshIcons();
			}
		}

		public override Rectangle EventBounds
		{
			get
			{
				if (selectedIcon == null)
					return eventBounds;

				var panelRect = GetQueuePanelRect();
				return eventBounds.IsEmpty ? panelRect : Rectangle.Union(eventBounds, panelRect);
			}
		}

		Dictionary<Rectangle, ProductionIcon> icons = new();
		Animation cantBuild;
		Animation clock;
		Rectangle eventBounds = Rectangle.Empty;

		[Desc("Image collection with `up` and `down` arrows, shown on the palette's edges while it can scroll.")]
		public readonly string ScrollIndicatorImages = "scrollpanel-decorations";

		public readonly int2 ScrollIndicatorSize = new(34, 18);

		public readonly Color ScrollIndicatorBackground = Color.FromArgb(200, 0, 0, 0);

		readonly WorldRenderer worldRenderer;

		SpriteFont overlayFont, symbolFont;
		float2 iconOffset, holdOffset, readyOffset, timeOffset, infiniteOffset;

		// ReadyText/HoldText above are yaml translation keys: keep them intact and re-derive
		// the displayed text (and the offsets measured from it) whenever the language changes.
		CachedTransform<string, string> holdTextCache, readyTextCache;
		string translatedHoldText = "", translatedReadyText = "";

		Player cachedQueueOwner;
		IProductionIconOverlay[] pios;

		[CustomLintableHotkeyNames]
		public static IEnumerable<string> LinterHotkeyNames(MiniYamlNode widgetNode, Action<string> emitError)
		{
			var prefix = "";
			var prefixNode = widgetNode.Value.NodeWithKeyOrDefault("HotkeyPrefix");
			if (prefixNode != null)
				prefix = prefixNode.Value.Value;

			var count = 0;
			var countNode = widgetNode.Value.NodeWithKeyOrDefault("HotkeyCount");
			if (countNode != null)
				count = FieldLoader.GetValue<int>("HotkeyCount", countNode.Value.Value);

			if (count == 0)
				return Array.Empty<string>();

			if (string.IsNullOrEmpty(prefix))
				emitError($"{widgetNode.Location} must define HotkeyPrefix if HotkeyCount > 0.");

			return Exts.MakeArray(count, i => prefix + (i + 1).ToStringInvariant("D2"));
		}

		[ObjectCreator.UseCtor]
		public ProductionPaletteWidget(ModData modData, OrderManager orderManager, World world, WorldRenderer worldRenderer)
		{
			this.modData = modData;
			this.orderManager = orderManager;
			World = world;
			this.worldRenderer = worldRenderer;
			GetTooltipIcon = () => TooltipIcon;
			tooltipContainer = Exts.Lazy(() =>
				Ui.Root.Get<TooltipContainerWidget>(TooltipContainer));
		}

		public override void Initialize(WidgetArgs args)
		{
			base.Initialize(args);

			clock = new Animation(World, ClockAnimation);
			cantBuild = new Animation(World, NotBuildableAnimation);
			cantBuild.PlayFetchIndex(NotBuildableSequence, () => 0);
			hotkeys = Exts.MakeArray(HotkeyCount,
				i => modData.Hotkeys[HotkeyPrefix + (i + 1).ToStringInvariant("D2")]);

			overlayFont = Game.Renderer.Fonts[OverlayFont];
			Game.Renderer.Fonts.TryGetValue(SymbolsFont, out symbolFont);
			Game.Renderer.Fonts.TryGetValue("Bold", out boldFont);

			iconOffset = 0.5f * IconSize.ToFloat2() + IconSpriteOffset;
			holdTextCache = new CachedTransform<string, string>(key => Game.Translate(key));
			readyTextCache = new CachedTransform<string, string>(key => Game.Translate(key));
			UpdateTranslatedText();

			if (ChromeMetrics.TryGet("InfiniteOffset", out infiniteOffset))
				infiniteOffset += QueuedOffset;
			else
				infiniteOffset = QueuedOffset;
		}

		void UpdateTranslatedText()
		{
			var hold = holdTextCache.Update(HoldText);
			if (hold != translatedHoldText)
			{
				translatedHoldText = hold;
				holdOffset = iconOffset - overlayFont.Measure(translatedHoldText) / 2;
			}

			var ready = readyTextCache.Update(ReadyText);
			if (ready != translatedReadyText)
			{
				translatedReadyText = ready;
				readyOffset = iconOffset - overlayFont.Measure(translatedReadyText) / 2;
			}
		}

		public void ScrollDown()
		{
			if (CanScrollDown)
				IconRowOffset++;
		}

		public bool CanScrollDown
		{
			get
			{
				var totalRows = (TotalIconCount + Columns - 1) / Columns;

				return IconRowOffset < totalRows - MaxIconRowOffset;
			}
		}

		public void ScrollUp()
		{
			if (CanScrollUp)
				IconRowOffset--;
		}

		public bool CanScrollUp => IconRowOffset > 0;

		public void ScrollToTop()
		{
			IconRowOffset = 0;
		}

		public IEnumerable<ActorInfo> AllBuildables
		{
			get
			{
				if (CurrentQueue == null)
					return Enumerable.Empty<ActorInfo>();

				return CurrentQueue.AllItems().OrderBy(a => a.TraitInfo<BuildableInfo>().BuildPaletteOrder);
			}
		}

		public override void Tick()
		{
			TotalIconCount = AllBuildables.Count();

			if (CurrentQueue != null && !CurrentQueue.Actor.IsInWorld)
				CurrentQueue = null;

			if (CurrentQueue != null)
			{
				if (CurrentQueue.Actor.Owner != cachedQueueOwner)
					UpdateCachedProductionIconOverlays();

				RefreshIcons();
			}
		}

		public override void MouseEntered()
		{
			if (TooltipContainer != null)
				tooltipContainer.Value.SetTooltip(TooltipTemplate,
					new WidgetArgs() { { "player", World.LocalPlayer }, { "getTooltipIcon", GetTooltipIcon }, { "world", World } });
		}

		public override void MouseExited()
		{
			if (TooltipContainer != null)
				tooltipContainer.Value.RemoveTooltip();
		}

		public override bool GamepadBlocksInput => true;

		public override void GetGamepadTargets(List<Rectangle> targets)
		{
			targets.AddRange(icons.Keys);
			if (selectedIcon != null)
				for (var i = 0; i < QueueButtons.Length; i++)
					targets.Add(GetQueueButtonRect(i));
		}

		public override int ScrollListRowSize => IconSize.Y + IconMargin.Y;

		public override bool ScrollListRows(int rows)
		{
			var scrolled = false;
			for (; rows > 0 && CanScrollDown; rows--)
			{
				ScrollDown();
				scrolled = true;
			}

			for (; rows < 0 && CanScrollUp; rows++)
			{
				ScrollUp();
				scrolled = true;
			}

			if (scrolled)
			{
				// Update the icon positions now, so gamepad navigation sees the new rows straight away
				RefreshIcons();
				Ui.ResetTooltips();
				Game.Sound.PlayNotification(World.Map.Rules, World.LocalPlayer, "Sounds", ClickSound, null);
			}

			return scrolled;
		}

		public override bool ShouldGamepadScrollList(int2 position, int2 direction)
		{
			if (direction.Y == 0 || (direction.Y > 0 ? !CanScrollDown : !CanScrollUp))
				return false;

			// Only scroll from the first / last visible row: otherwise step to the next row as usual
			var current = icons.Keys.FirstOrDefault(r => r.Contains(position));
			return current != Rectangle.Empty && !icons.Keys.Any(r => direction.Y > 0 ? r.Top > current.Top : r.Top < current.Top);
		}

		public override bool HandleMouseInput(MouseInput mi)
		{
			if (selectedIcon != null && GetQueuePanelRect().Contains(mi.Location))
			{
				if (mi.Event == MouseInputEvent.Down)
				{
					for (var i = 0; i < QueueButtons.Length; i++)
					{
						if (!GetQueueButtonRect(i).Contains(mi.Location))
							continue;

						pressedQueueButton = QueueButtons[i];
						HandleQueueButtonClick(QueueButtons[i]);
						break;
					}
				}
				else if (mi.Event == MouseInputEvent.Up)
					pressedQueueButton = null;

				return true;
			}

			if (mi.Event == MouseInputEvent.Up)
				pressedQueueButton = null;

			var icon = icons.Where(i => i.Key.Contains(mi.Location))
				.Select(i => i.Value).FirstOrDefault();

			if (mi.Event == MouseInputEvent.Move)
				TooltipIcon = icon;

			if (mi.Event == MouseInputEvent.Scroll)
			{
				if (mi.Delta.Y < 0 && CanScrollDown)
				{
					ScrollDown();
					Ui.ResetTooltips();
					Game.Sound.PlayNotification(World.Map.Rules, World.LocalPlayer, "Sounds", ClickSound, null);
				}
				else if (mi.Delta.Y > 0 && CanScrollUp)
				{
					ScrollUp();
					Ui.ResetTooltips();
					Game.Sound.PlayNotification(World.Map.Rules, World.LocalPlayer, "Sounds", ClickSound, null);
				}
			}

			if (icon == null)
				return false;

			// Eat mouse-up events
			if (mi.Event != MouseInputEvent.Down)
				return true;

			if (selectedIcon != null && selectedIcon.Name != icon.Name && World.OrderGenerator is PlaceBuildingOrderGenerator)
				World.CancelInputMode();

			selectedIcon = icon;
			return HandleEvent(icon, mi.Button, mi.Modifiers);
		}

		Rectangle GetQueuePanelRect()
		{
			var anchorX = RenderBounds.X;
			var anchorY = RenderBounds.Y;

			// RA-style sidebars: the palette sits inside SIDEBAR_PRODUCTION. CA's
			// SIDEBAR_PRODUCTION has no explicit bounds, so walk up to the sidebar background.
			var ancestor = Parent;
			while (ancestor != null)
			{
				var pb = ancestor.RenderBounds;
				if (pb.Width > 0 && pb.Width < Game.Renderer.Resolution.Width / 2)
				{
					anchorX = pb.X;
					break;
				}

				ancestor = ancestor.Parent;
			}

			var panelHeight = QueueButtons.Length * QueueButtonHeight + (QueueButtons.Length - 1) * QueueButtonSpacing;
			var panelX = anchorX - QueueButtonWidth - QueuePanelMargin;
			var panelY = anchorY + 4;

			if (panelX < 0)
				panelX = 0;

			var screenHeight = Game.Renderer.Resolution.Height;
			if (panelY + panelHeight > screenHeight - 4)
				panelY = Math.Max(0, screenHeight - panelHeight - 4);

			return new Rectangle(panelX, panelY, QueueButtonWidth, panelHeight);
		}

		Rectangle GetQueueButtonRect(int index)
		{
			var panel = GetQueuePanelRect();
			return new Rectangle(panel.X, panel.Y + index * (QueueButtonHeight + QueueButtonSpacing), panel.Width, QueueButtonHeight);
		}

		static bool IsValidActor(Actor a) => a != null && !a.Disposed && a.IsInWorld && !a.IsDead;

		Actor GetRallyProducer()
		{
			var selectedBuilding = World.Selection.Actors.FirstOrDefault(a => IsValidActor(a) && a.Owner == World.LocalPlayer && a.TraitOrDefault<RallyPoint>() != null);
			if (selectedBuilding != null)
				return selectedBuilding;

			if (CurrentQueue == null)
				return null;

			var producer = CurrentQueue.MostLikelyProducer();
			return producer.Trait != null && IsValidActor(producer.Actor) ? producer.Actor : null;
		}

		void HandleQueueButtonClick(QueueButtonType type)
		{
			if (selectedIcon == null || CurrentQueue == null)
				return;

			var queuedItems = CurrentQueue.AllQueued().Where(a => a.Item == selectedIcon.Name).ToList();
			var firstItem = queuedItems.FirstOrDefault();

			switch (type)
			{
				case QueueButtonType.AddFive:
				{
					var buildable = CurrentQueue.BuildableItems().FirstOrDefault(a => a.Name == selectedIcon.Name);
					if (buildable != null)
					{
						if (CurrentQueue.Info.PayUpFront &&
							currentQueue.GetProductionCost(buildable) > CurrentQueue.Actor.Owner.PlayerActor.Trait<PlayerResources>().GetCashAndResources())
						{
							Game.Sound.PlayNotification(World.Map.Rules, World.LocalPlayer, "Sounds", ClickDisabledSound, null);
							return;
						}

						var canQueue = CurrentQueue.CanQueue(buildable, out var notification, out var textNotification);
						if (!CurrentQueue.AllQueued().Any())
						{
							Game.Sound.PlayNotification(World.Map.Rules, World.LocalPlayer, "Speech", notification, World.LocalPlayer.Faction.InternalName);
							TextNotificationsManager.AddTransientLine(World.LocalPlayer, textNotification);
						}

						if (canQueue)
						{
							Game.Sound.PlayNotification(World.Map.Rules, World.LocalPlayer, "Sounds", ClickSound, null);
							World.IssueOrder(Order.StartProduction(CurrentQueue.Actor, selectedIcon.Name, 5, true));
						}
						else
							Game.Sound.PlayNotification(World.Map.Rules, World.LocalPlayer, "Sounds", ClickDisabledSound, null);
					}
					else
						Game.Sound.PlayNotification(World.Map.Rules, World.LocalPlayer, "Sounds", ClickDisabledSound, null);

					break;
				}

				case QueueButtonType.SubtractOne:
				{
					if (queuedItems.Count > 0)
					{
						Game.Sound.PlayNotification(World.Map.Rules, World.LocalPlayer, "Sounds", ClickSound, null);
						Game.Sound.PlayNotification(World.Map.Rules, World.LocalPlayer, "Speech", CurrentQueue.Info.CancelledAudio, World.LocalPlayer.Faction.InternalName);
						TextNotificationsManager.AddTransientLine(World.LocalPlayer, CurrentQueue.Info.CancelledTextNotification);
						World.IssueOrder(Order.CancelProduction(CurrentQueue.Actor, selectedIcon.Name, 1));
					}
					else
						Game.Sound.PlayNotification(World.Map.Rules, World.LocalPlayer, "Sounds", ClickDisabledSound, null);

					break;
				}

				case QueueButtonType.PauseResume:
				{
					if (firstItem != null && !firstItem.Done && !CurrentQueue.Info.DisallowPaused)
					{
						if (firstItem.Paused)
						{
							Game.Sound.PlayNotification(World.Map.Rules, World.LocalPlayer, "Sounds", ClickSound, null);
							Game.Sound.PlayNotification(World.Map.Rules, World.LocalPlayer, "Speech", CurrentQueue.Info.QueuedAudio, World.LocalPlayer.Faction.InternalName);
							TextNotificationsManager.AddTransientLine(World.LocalPlayer, CurrentQueue.Info.QueuedTextNotification);
							World.IssueOrder(Order.PauseProduction(CurrentQueue.Actor, selectedIcon.Name, false));
						}
						else
						{
							Game.Sound.PlayNotification(World.Map.Rules, World.LocalPlayer, "Sounds", ClickSound, null);
							Game.Sound.PlayNotification(World.Map.Rules, World.LocalPlayer, "Speech", CurrentQueue.Info.OnHoldAudio, World.LocalPlayer.Faction.InternalName);
							TextNotificationsManager.AddTransientLine(World.LocalPlayer, CurrentQueue.Info.OnHoldTextNotification);
							World.IssueOrder(Order.PauseProduction(CurrentQueue.Actor, selectedIcon.Name, true));
						}
					}
					else
						Game.Sound.PlayNotification(World.Map.Rules, World.LocalPlayer, "Sounds", ClickDisabledSound, null);

					break;
				}

				case QueueButtonType.CancelAll:
				{
					if (queuedItems.Count > 0)
					{
						Game.Sound.PlayNotification(World.Map.Rules, World.LocalPlayer, "Sounds", ClickSound, null);
						Game.Sound.PlayNotification(World.Map.Rules, World.LocalPlayer, "Speech", CurrentQueue.Info.CancelledAudio, World.LocalPlayer.Faction.InternalName);
						TextNotificationsManager.AddTransientLine(World.LocalPlayer, CurrentQueue.Info.CancelledTextNotification);
						World.IssueOrder(Order.CancelProduction(CurrentQueue.Actor, selectedIcon.Name, queuedItems.Count));
					}
					else
						Game.Sound.PlayNotification(World.Map.Rules, World.LocalPlayer, "Sounds", ClickDisabledSound, null);

					break;
				}

				case QueueButtonType.SetRallyPoint:
				{
					var rallyProducer = GetRallyProducer();
					var rp = IsValidActor(rallyProducer) ? rallyProducer.TraitOrDefault<RallyPoint>() : null;
					if (rp != null)
					{
						Game.Sound.PlayNotification(World.Map.Rules, null, "Sounds", ClickSound, null);
						if (World.OrderGenerator is SetRallyPointOrderGenerator)
							World.CancelInputMode();
						else
							World.OrderGenerator = new SetRallyPointOrderGenerator(rallyProducer, rp);
					}
					else
						Game.Sound.PlayNotification(World.Map.Rules, null, "Sounds", ClickDisabledSound, null);

					break;
				}

				case QueueButtonType.Close:
				{
					Game.Sound.PlayNotification(World.Map.Rules, World.LocalPlayer, "Sounds", ClickSound, null);
					if (World.OrderGenerator is PlaceBuildingOrderGenerator || World.OrderGenerator is SetRallyPointOrderGenerator)
						World.CancelInputMode();
					else
						selectedIcon = null;

					break;
				}
			}
		}

		protected bool PickUpCompletedBuildingIcon(ProductionItem item)
		{
			if (item == null)
				return false;

			var actor = World.Map.Rules.Actors[item.Item];

			if (item.Done && actor.HasTraitInfo<BuildingInfo>())
			{
				World.OrderGenerator = new PlaceBuildingOrderGenerator(CurrentQueue, item.Item, worldRenderer);

				// Gamepad players have to move the cursor from the sidebar to the map, so start it in the middle of the screen
				GamepadNavigation.RequestCursorWarp(new int2(Game.Renderer.Resolution.Width / 2, Game.Renderer.Resolution.Height / 2));
				return true;
			}

			return false;
		}

		public void PickUpCompletedBuilding()
		{
			PickUpCompletedBuildingIcon(CurrentQueue?.CurrentItem());
		}

		bool HandleLeftClick(ProductionItem item, ProductionIcon icon, int handleCount, Modifiers modifiers)
		{
			if (PickUpCompletedBuildingIcon(item))
			{
				Game.Sound.PlayNotification(World.Map.Rules, World.LocalPlayer, "Sounds", ClickSound, null);
				return true;
			}

			if (item != null && item.Paused)
			{
				// Resume a paused item
				Game.Sound.PlayNotification(World.Map.Rules, World.LocalPlayer, "Sounds", ClickSound, null);
				Game.Sound.PlayNotification(World.Map.Rules, World.LocalPlayer, "Speech", CurrentQueue.Info.QueuedAudio, World.LocalPlayer.Faction.InternalName);
				TextNotificationsManager.AddTransientLine(World.LocalPlayer, CurrentQueue.Info.QueuedTextNotification);

				World.IssueOrder(Order.PauseProduction(CurrentQueue.Actor, icon.Name, false));
				return true;
			}

			var buildable = CurrentQueue.BuildableItems().FirstOrDefault(a => a.Name == icon.Name);

			if (buildable != null)
			{
				if (CurrentQueue.Info.PayUpFront &&
					currentQueue.GetProductionCost(buildable) > CurrentQueue.Actor.Owner.PlayerActor.Trait<PlayerResources>().GetCashAndResources())
					return false;
				Game.Sound.PlayNotification(World.Map.Rules, World.LocalPlayer, "Sounds", ClickSound, null);

				// Queue a new item
				var canQueue = CurrentQueue.CanQueue(buildable, out var notification, out var textNotification);

				if (!CurrentQueue.AllQueued().Any())
				{
					Game.Sound.PlayNotification(World.Map.Rules, World.LocalPlayer, "Speech", notification, World.LocalPlayer.Faction.InternalName);
					TextNotificationsManager.AddTransientLine(World.LocalPlayer, textNotification);
				}

				if (canQueue)
				{
					var queued = !modifiers.HasModifier(Modifiers.Ctrl);
					World.IssueOrder(Order.StartProduction(CurrentQueue.Actor, icon.Name, handleCount, queued));
					return true;
				}
			}

			return false;
		}

		bool HandleRightClick(ProductionItem item, ProductionIcon icon, int handleCount)
		{
			if (item == null)
				return false;

			Game.Sound.PlayNotification(World.Map.Rules, World.LocalPlayer, "Sounds", ClickSound, null);

			if (CurrentQueue.Info.DisallowPaused || item.Paused || item.Done || item.TotalCost == item.RemainingCost || !item.Started)
			{
				// Instantly cancel items that haven't started, have finished, or if the queue doesn't support pausing
				Game.Sound.PlayNotification(World.Map.Rules, World.LocalPlayer, "Speech", CurrentQueue.Info.CancelledAudio, World.LocalPlayer.Faction.InternalName);
				TextNotificationsManager.AddTransientLine(World.LocalPlayer, CurrentQueue.Info.CancelledTextNotification);

				World.IssueOrder(Order.CancelProduction(CurrentQueue.Actor, icon.Name, handleCount));
			}
			else
			{
				// Pause an existing item
				Game.Sound.PlayNotification(World.Map.Rules, World.LocalPlayer, "Speech", CurrentQueue.Info.OnHoldAudio, World.LocalPlayer.Faction.InternalName);
				TextNotificationsManager.AddTransientLine(World.LocalPlayer, CurrentQueue.Info.OnHoldTextNotification);

				World.IssueOrder(Order.PauseProduction(CurrentQueue.Actor, icon.Name, true));
			}

			return true;
		}

		bool HandleMiddleClick(ProductionItem item, ProductionIcon icon, int handleCount)
		{
			if (item == null)
				return false;

			// Directly cancel, skipping "on-hold"
			Game.Sound.PlayNotification(World.Map.Rules, World.LocalPlayer, "Sounds", ClickSound, null);
			Game.Sound.PlayNotification(World.Map.Rules, World.LocalPlayer, "Speech", CurrentQueue.Info.CancelledAudio, World.LocalPlayer.Faction.InternalName);
			TextNotificationsManager.AddTransientLine(World.LocalPlayer, CurrentQueue.Info.CancelledTextNotification);

			World.IssueOrder(Order.CancelProduction(CurrentQueue.Actor, icon.Name, handleCount));

			return true;
		}

		bool HandleEvent(ProductionIcon icon, MouseButton btn, Modifiers modifiers)
		{
			var startCount = modifiers.HasModifier(Modifiers.Shift) ? 5 : 1;

			// PERF: avoid an unnecessary enumeration by casting back to its known type
			var cancelCount = modifiers.HasModifier(Modifiers.Ctrl) ? ((List<ProductionItem>)CurrentQueue.AllQueued()).Count : startCount;
			var item = icon.Queued.FirstOrDefault();
			var handled = btn == MouseButton.Left ? HandleLeftClick(item, icon, startCount, modifiers)
				: btn == MouseButton.Right ? HandleRightClick(item, icon, cancelCount)
				: btn == MouseButton.Middle && HandleMiddleClick(item, icon, cancelCount);

			if (!handled)
				Game.Sound.PlayNotification(World.Map.Rules, World.LocalPlayer, "Sounds", ClickDisabledSound, null);

			return true;
		}

		public override bool HandleKeyPress(KeyInput e)
		{
			if (e.Event == KeyInputEvent.Up || CurrentQueue == null)
				return false;

			if (SelectProductionBuildingHotkey.IsActivatedBy(e))
				return SelectProductionBuilding();

			var batchModifiers = e.Modifiers.HasModifier(Modifiers.Shift) ? Modifiers.Shift : Modifiers.None;

			// HACK: enable production if the shift key is pressed
			e.Modifiers &= ~Modifiers.Shift;
			var toBuild = icons.Values.FirstOrDefault(i => i.Hotkey != null && i.Hotkey.IsActivatedBy(e));
			return toBuild != null && HandleEvent(toBuild, MouseButton.Left, batchModifiers);
		}

		bool SelectProductionBuilding()
		{
			var viewport = worldRenderer.Viewport;
			var selection = World.Selection;

			if (CurrentQueue == null)
				return true;

			var facility = CurrentQueue.MostLikelyProducer().Actor;

			if (facility == null || facility.OccupiesSpace == null)
				return true;

			if (selection.Actors.Count == 1 && selection.Contains(facility))
				viewport.Center(selection.Actors);
			else
				selection.Combine(World, new[] { facility }, false, true);

			Game.Sound.PlayNotification(World.Map.Rules, null, "Sounds", ClickSound, null);
			return true;
		}

		void UpdateCachedProductionIconOverlays()
		{
			cachedQueueOwner = CurrentQueue.Actor.Owner;
			pios = cachedQueueOwner.PlayerActor.TraitsImplementing<IProductionIconOverlay>().ToArray();
		}

		public void RefreshIcons()
		{
			icons = new Dictionary<Rectangle, ProductionIcon>();
			var producer = CurrentQueue != null ? CurrentQueue.MostLikelyProducer() : default;
			if (CurrentQueue == null || producer.Trait == null)
			{
				if (DisplayedIconCount != 0)
				{
					OnIconCountChanged(DisplayedIconCount, 0);
					DisplayedIconCount = 0;
				}

				return;
			}

			var oldIconCount = DisplayedIconCount;
			DisplayedIconCount = 0;

			var rb = RenderBounds;
			var faction = producer.Trait.Faction;

			foreach (var item in AllBuildables.Skip(IconRowOffset * Columns).Take(MaxIconRowOffset * Columns))
			{
				var x = DisplayedIconCount % Columns;
				var y = DisplayedIconCount / Columns;
				var rect = new Rectangle(rb.X + x * (IconSize.X + IconMargin.X), rb.Y + y * (IconSize.Y + IconMargin.Y), IconSize.X, IconSize.Y);

				var rsi = item.TraitInfo<RenderSpritesInfo>();
				var icon = new Animation(World, rsi.GetImage(item, faction));
				var bi = item.TraitInfo<BuildableInfo>();
				icon.Play(bi.Icon);

				var palette = bi.IconPaletteIsPlayerPalette ? bi.IconPalette + producer.Actor.Owner.InternalName : bi.IconPalette;

				var pi = new ProductionIcon()
				{
					Actor = item,
					Name = item.Name,
					Hotkey = DisplayedIconCount < HotkeyCount ? hotkeys[DisplayedIconCount] : null,
					Sprite = icon.Image,
					Palette = worldRenderer.Palette(palette),
					IconClockPalette = worldRenderer.Palette(ClockPalette),
					IconDarkenPalette = worldRenderer.Palette(NotBuildablePalette),
					Pos = new float2(rect.Location),
					Queued = currentQueue.AllQueued().Where(a => a.Item == item.Name).ToList(),
					ProductionQueue = currentQueue
				};

				icons.Add(rect, pi);
				DisplayedIconCount++;
			}

			eventBounds = icons.Keys.Union();

			if (oldIconCount != DisplayedIconCount)
				OnIconCountChanged(oldIconCount, DisplayedIconCount);
		}

		public override void Draw()
		{
			UpdateTranslatedText();
			timeOffset = iconOffset - overlayFont.Measure(WidgetUtils.FormatTime(0, World.Timestep)) / 2;

			if (CurrentQueue == null)
				return;

			var buildableItems = CurrentQueue.BuildableItems();

			// Icons
			Game.Renderer.EnableAntialiasingFilter();
			foreach (var icon in icons.Values)
			{
				WidgetUtils.DrawSpriteCentered(icon.Sprite, icon.Palette, icon.Pos + iconOffset);

				// Draw the ProductionIconOverlay's sprites
				foreach (var pio in pios.Where(p => p.IsOverlayActive(icon.Actor)))
					WidgetUtils.DrawSpriteCentered(pio.Sprite, worldRenderer.Palette(pio.Palette), icon.Pos + iconOffset + pio.Offset(IconSize));

				// Build progress
				if (icon.Queued.Count > 0)
				{
					var first = icon.Queued[0];
					clock.PlayFetchIndex(ClockSequence,
						() => (first.TotalTime - first.RemainingTime)
							* (clock.CurrentSequence.Length - 1) / first.TotalTime);
					clock.Tick();

					WidgetUtils.DrawSpriteCentered(clock.Image, icon.IconClockPalette, icon.Pos + iconOffset);
				}
				else if (!buildableItems.Any(a => a.Name == icon.Name))
					WidgetUtils.DrawSpriteCentered(cantBuild.Image, icon.IconDarkenPalette, icon.Pos + iconOffset);
			}

			Game.Renderer.DisableAntialiasingFilter();

			// Overlays
			foreach (var icon in icons.Values)
			{
				var total = icon.Queued.Count;
				if (total > 0)
				{
					var first = icon.Queued[0];
					var waiting = !CurrentQueue.IsProducing(first) && !first.Done;
					if (first.Done)
					{
						if (ReadyTextStyle == ReadyTextStyleOptions.Solid || orderManager.LocalFrameNumber * worldRenderer.World.Timestep / 360 % 2 == 0)
							overlayFont.DrawTextWithContrast(translatedReadyText, icon.Pos + readyOffset, TextColor, Color.Black, 1);
						else if (ReadyTextStyle == ReadyTextStyleOptions.AlternatingColor)
							overlayFont.DrawTextWithContrast(translatedReadyText, icon.Pos + readyOffset, ReadyTextAltColor, Color.Black, 1);
					}
					else if (first.Paused)
						overlayFont.DrawTextWithContrast(translatedHoldText,
							icon.Pos + holdOffset,
							TextColor, Color.Black, 1);
					else if (!waiting && DrawTime)
						overlayFont.DrawTextWithContrast(WidgetUtils.FormatTime(first.Queue.RemainingTimeActual(first), World.Timestep),
							icon.Pos + timeOffset,
							TextColor, Color.Black, 1);

					if (first.Infinite && symbolFont != null)
						symbolFont.DrawTextWithContrast(InfiniteSymbol,
							icon.Pos + infiniteOffset,
							TextColor, Color.Black, 1);
					else if (total > 1 || waiting)
					{
						var pos = QueuedOffset;
						if (QueuedTextAlign != TextAlign.Left)
						{
							var size = overlayFont.Measure(total.ToString(NumberFormatInfo.CurrentInfo));

							pos = QueuedTextAlign == TextAlign.Center ?
								new float2(QueuedOffset.X - size.X / 2, QueuedOffset.Y) :
								new float2(QueuedOffset.X - size.X, QueuedOffset.Y);
						}

						overlayFont.DrawTextWithContrast(total.ToString(NumberFormatInfo.CurrentInfo),
							icon.Pos + pos,
							TextColor, Color.Black, 1);
					}
				}
			}

			DrawQueuePanel();
			DrawScrollIndicators();
		}

		void DrawQueuePanel()
		{
			if (selectedIcon == null || CurrentQueue == null)
				return;

			var selectedEntry = icons.FirstOrDefault(kvp => kvp.Value.Name == selectedIcon.Name);
			if (selectedEntry.Value != null)
			{
				var rect = selectedEntry.Key;
				Game.Renderer.RgbaColorRenderer.DrawRect(
					new float3(rect.Left, rect.Top, 0),
					new float3(rect.Right, rect.Bottom, 0),
					2, Color.Gold);
			}

			var panelRect = GetQueuePanelRect();
			var bgRect = new Rectangle(panelRect.X - 3, panelRect.Y - 3, panelRect.Width + 6, panelRect.Height + 6);
			WidgetUtils.DrawPanel("dialog4", bgRect);

			var queuedItems = CurrentQueue.AllQueued().Where(a => a.Item == selectedIcon.Name).ToList();
			var firstItem = queuedItems.FirstOrDefault();
			var isPaused = firstItem != null && firstItem.Paused;
			var rallyProducer = GetRallyProducer();
			var hasRallyPoint = IsValidActor(rallyProducer) && rallyProducer.TraitOrDefault<RallyPoint>() != null;
			var isRallyActive = World.OrderGenerator is SetRallyPointOrderGenerator;

			var font = boldFont ?? overlayFont;
			var textColorNormal = Color.White;
			var textColorDisabled = Color.Gray;
			var textColorHighlight = Color.FromArgb(255, 220, 90);

			for (var i = 0; i < QueueButtons.Length; i++)
			{
				var btnRect = GetQueueButtonRect(i);
				var btnType = QueueButtons[i];
				var isPressed = pressedQueueButton == btnType;
				var disabled = false;
				var highlighted = false;

				switch (btnType)
				{
					case QueueButtonType.AddFive:
						break;
					case QueueButtonType.SubtractOne:
						disabled = queuedItems.Count == 0;
						break;
					case QueueButtonType.PauseResume:
						disabled = firstItem == null || firstItem.Done || CurrentQueue.Info.DisallowPaused;
						highlighted = isPaused;
						break;
					case QueueButtonType.CancelAll:
						disabled = queuedItems.Count == 0;
						break;
					case QueueButtonType.SetRallyPoint:
						disabled = !hasRallyPoint;
						highlighted = isRallyActive;
						break;
					case QueueButtonType.Close:
						break;
				}

				var depressed = isPressed || highlighted;
				ButtonWidget.DrawBackground("button", btnRect, disabled, depressed, false, highlighted);

				var textColor = disabled ? textColorDisabled : (highlighted ? textColorHighlight : textColorNormal);
				var cx = btnRect.X + btnRect.Width / 2f;
				var cy = btnRect.Y + btnRect.Height / 2f;

				switch (btnType)
				{
					case QueueButtonType.AddFive:
					{
						const string Text = "+5";
						var size = font.Measure(Text);
						font.DrawTextWithShadow(Text, new float2(cx - size.X / 2, cy - size.Y / 2), textColor, Color.Black, 1);
						break;
					}
					case QueueButtonType.SubtractOne:
					{
						const string Text = "-1";
						var size = font.Measure(Text);
						font.DrawTextWithShadow(Text, new float2(cx - size.X / 2, cy - size.Y / 2), textColor, Color.Black, 1);
						break;
					}
					case QueueButtonType.PauseResume:
					{
						var text = isPaused ? ">" : "||";
						var size = font.Measure(text);
						font.DrawTextWithShadow(text, new float2(cx - size.X / 2, cy - size.Y / 2), textColor, Color.Black, 1);
						break;
					}
					case QueueButtonType.CancelAll:
						DrawCircleWithSlash(cx, cy, 7.5f, 16, textColor);
						break;
					case QueueButtonType.SetRallyPoint:
						DrawFlagIcon(cx, cy, textColor);
						break;
					case QueueButtonType.Close:
					{
						const string Text = "X";
						var size = font.Measure(Text);
						font.DrawTextWithShadow(Text, new float2(cx - size.X / 2, cy - size.Y / 2), textColor, Color.Black, 1);
						break;
					}
				}
			}
		}

		static void DrawCircleWithSlash(float cx, float cy, float r, int segments, Color color)
		{
			var cr = Game.Renderer.RgbaColorRenderer;
			var step = (float)(2 * Math.PI / segments);
			for (var s = 0; s < segments; s++)
			{
				var a1 = s * step;
				var a2 = (s + 1) * step;
				var p1 = new float3(cx + r * (float)Math.Cos(a1), cy + r * (float)Math.Sin(a1), 0);
				var p2 = new float3(cx + r * (float)Math.Cos(a2), cy + r * (float)Math.Sin(a2), 0);
				cr.DrawLine(p1, p2, 2f, color);
			}

			var offset = r * 0.7071f;
			cr.DrawLine(new float3(cx - offset, cy - offset, 0), new float3(cx + offset, cy + offset, 0), 2f, color);
		}

		static void DrawFlagIcon(float cx, float cy, Color color)
		{
			var cr = Game.Renderer.RgbaColorRenderer;
			cr.DrawLine(new float3(cx - 4f, cy - 8f, 0), new float3(cx - 4f, cy + 8f, 0), 2f, color);
			cr.DrawLine(new float3(cx - 7f, cy + 8f, 0), new float3(cx - 1f, cy + 8f, 0), 2f, color);
			var pTop = new float3(cx - 3f, cy - 8f, 0);
			var pTip = new float3(cx + 6f, cy - 4f, 0);
			var pBottom = new float3(cx - 3f, cy, 0);
			cr.FillRect(pTop, pTip, pBottom, pBottom, color);
		}

		/// <summary>
		/// Shows that the palette scrolls: an arrow on its bottom (top) edge while more items are hidden below (above),
		/// e.g. when a phone screen only fits a few rows.
		/// </summary>
		void DrawScrollIndicators()
		{
			if (icons.Count == 0 || (!CanScrollUp && !CanScrollDown))
				return;

			// Bob the arrows gently so they catch the eye
			var bob = (float)Math.Round(1.5 * Math.Sin(Game.RunTime / 250.0));
			var centerX = eventBounds.X + eventBounds.Width / 2;
			if (CanScrollUp)
				DrawScrollIndicator("up", new int2(centerX, eventBounds.Top), -bob);

			if (CanScrollDown)
				DrawScrollIndicator("down", new int2(centerX, eventBounds.Bottom), bob);
		}

		void DrawScrollIndicator(string image, int2 edgeCenter, float bob)
		{
			var arrow = ChromeProvider.TryGetImage(ScrollIndicatorImages, image);
			if (arrow == null)
				return;

			var size = ScrollIndicatorSize;
			var background = new Rectangle(edgeCenter.X - size.X / 2, edgeCenter.Y - size.Y / 2, size.X, size.Y);
			WidgetUtils.FillRectWithColor(background, ScrollIndicatorBackground);
			WidgetUtils.DrawSprite(arrow, new float2(edgeCenter.X - arrow.Size.X / 2, edgeCenter.Y - arrow.Size.Y / 2 + bob));
		}

		public override string GetCursor(int2 pos)
		{
			var icon = icons.Where(i => i.Key.Contains(pos))
				.Select(i => i.Value).FirstOrDefault();

			return icon != null ? base.GetCursor(pos) : null;
		}
	}
}
