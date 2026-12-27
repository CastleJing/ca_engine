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
using System.IO;
using System.Linq;
using OpenRA.Primitives;
using OpenRA.Widgets;

namespace OpenRA.Mods.Common.Widgets
{
	public enum TextFieldType { General, Filename, Integer }
	public class TextFieldWidget : InputWidget
	{
		string text = "";
		public string Text
		{
			get => text;

			set
			{
				text = RemoveInvalidCharacters(value ?? "");
				CursorPosition = CursorPosition.Clamp(0, text.Length);
				ClearSelection();
			}
		}

		public int MaxLength = 0;
		public int VisualHeight = 1;
		public int LeftMargin = 5;
		public int RightMargin = 5;
		public string Background = "textfield";

		TextFieldType type = TextFieldType.General;
		public TextFieldType Type
		{
			get => type;

			set
			{
				type = value;

				// Revalidate text
				text = RemoveInvalidCharacters(text);
				CursorPosition = CursorPosition.Clamp(0, text.Length);
			}
		}

		public Func<KeyInput, bool> OnEnterKey = _ => false;
		public Func<KeyInput, bool> OnTabKey = _ => false;
		public Func<KeyInput, bool> OnEscKey = _ => false;
		public Func<bool> OnAltKey = () => false;
		public Action OnLoseFocus = () => { };
		public Action OnTextEdited = () => { };
		public int CursorPosition { get; set; }

		// Input method (IME) composition state: the pre-edit string reported by the platform
		// while the player is composing characters (e.g. pinyin). It is rendered on top of
		// the committed text and never written into <see cref="Text"/>.
		string composingText = "";
		int composingStart;
		int composingLength;
		bool textInputActive;

		// Android only: a text field that is focused programmatically (for example when opening the
		// skirmish lobby or map chooser) must not pop the soft keyboard until the player taps it.
		bool textInputRequested;

		public Func<bool> IsValid = () => true;
		public string Font = ChromeMetrics.Get<string>("TextfieldFont");
		public Color TextColor = ChromeMetrics.Get<Color>("TextfieldColor");
		public Color TextColorDisabled = ChromeMetrics.Get<Color>("TextfieldColorDisabled");
		public Color TextColorInvalid = ChromeMetrics.Get<Color>("TextfieldColorInvalid");
		public Color TextColorHighlight = ChromeMetrics.Get<Color>("TextfieldColorHighlight");

		protected int selectionStartIndex = -1;
		protected int selectionEndIndex = -1;
		protected bool mouseSelectionActive = false;

		public TextFieldWidget() { }

		protected TextFieldWidget(TextFieldWidget widget)
			: base(widget)
		{
			Text = widget.Text;
			MaxLength = widget.MaxLength;
			LeftMargin = widget.LeftMargin;
			RightMargin = widget.RightMargin;
			Type = widget.Type;
			Font = widget.Font;
			TextColor = widget.TextColor;
			TextColorDisabled = widget.TextColorDisabled;
			TextColorInvalid = widget.TextColorInvalid;
			TextColorHighlight = widget.TextColorHighlight;
			VisualHeight = widget.VisualHeight;
		}

		public override bool TakeKeyboardFocus()
		{
			var took = base.TakeKeyboardFocus();
			if (took && !Platform.IsAndroid)
			{
				// Activate the input method immediately instead of waiting for the next tick,
				// so that the first characters typed after focusing are not treated as plain text.
				UpdateTextInputState();
			}

			return took;
		}

		public override bool YieldKeyboardFocus()
		{
			OnLoseFocus();
			textInputRequested = false;
			DeactivateTextInput();
			return base.YieldKeyboardFocus();
		}

		// Release the input method when the widget is torn down, so that text input
		// cannot stay enabled after the owning dialog is closed.
		public override void Removed()
		{
			textInputRequested = false;
			DeactivateTextInput();
			base.Removed();
		}

		void UpdateTextInputState()
		{
			if (Game.Renderer == null)
				return;

			// Text input is opt-in: only the focused text field may activate the platform input
			// method, so that an active IME never intercepts gameplay hotkeys.
			if (HasKeyboardFocus && IsVisible() && !IsDisabled() && (!Platform.IsAndroid || textInputRequested))
			{
				if (!textInputActive)
				{
					textInputActive = true;
					Game.Renderer.SetTextInputEnabled(true);
				}

				// Keep the IME candidate window anchored to the caret.
				UpdateTextInputRect();
			}
			else
			{
				textInputRequested = false;
				if (textInputActive)
				{
					textInputActive = false;
					Game.Renderer.SetTextInputEnabled(false);
					ClearComposition();
				}
			}
		}

		void DeactivateTextInput()
		{
			if (!textInputActive)
				return;

			textInputActive = false;
			Game.Renderer?.SetTextInputEnabled(false);
			ClearComposition();
		}

		void ClearComposition()
		{
			composingText = "";
			composingStart = 0;
			composingLength = 0;
		}

		/// <summary>Text as displayed while a composition is in progress (committed text + pre-edit).</summary>
		string GetComposedText()
		{
			var apparentText = GetApparentText();
			if (composingText.Length == 0)
				return apparentText;

			var displayComposition = MasksText ? new string('*', composingText.Length) : composingText;
			var insertIndex = Math.Clamp(CursorPosition, 0, apparentText.Length);

			return apparentText[..insertIndex] + displayComposition + apparentText[insertIndex..];
		}

		void UpdateTextInputRect()
		{
			var window = Game.Renderer;
			if (window == null || !HasKeyboardFocus)
				return;

			var font = Game.Renderer.Fonts[Font];
			var displayText = GetComposedText();
			var textSize = font.Measure(displayText);
			var caretIndex = Math.Clamp(CursorPosition + composingText.Length, 0, displayText.Length);
			var caretX = font.Measure(displayText[..caretIndex]).X;

			var verticalMargin = (Bounds.Height - textSize.Y) / 2 - VisualHeight;
			var x = RenderOrigin.X + LeftMargin + caretX;
			if (textSize.X > Bounds.Width - LeftMargin - RightMargin && HasKeyboardFocus)
				x += Bounds.Width - LeftMargin - RightMargin - textSize.X;

			window.SetTextInputRect(new int2(x, RenderOrigin.Y + verticalMargin), new Size(2, Math.Max(1, textSize.Y)));
		}

		protected void ResetBlinkCycle()
		{
			blinkCycle = 10;
			showCursor = true;
		}

		public override bool HandleMouseInput(MouseInput mi)
		{
			if (IsDisabled())
				return false;

			if (mouseSelectionActive)
			{
				if (mi.Event == MouseInputEvent.Up)
				{
					mouseSelectionActive = false;
					return true;
				}
				else if (mi.Event != MouseInputEvent.Move)
					return false;
			}
			else if (mi.Event != MouseInputEvent.Down)
				return false;

			// Attempt to take keyboard focus
			if (!RenderBounds.Contains(mi.Location) || !TakeKeyboardFocus())
				return false;

			if (Platform.IsAndroid)
			{
				// The soft keyboard is only allowed to open in response to a direct tap on the field.
				textInputRequested = true;
				UpdateTextInputState();
			}

			mouseSelectionActive = true;

			ResetBlinkCycle();

			var cachedCursorPos = CursorPosition;
			CursorPosition = ClosestCursorPosition(mi.Location.X);

			if (mi.Modifiers.HasModifier(Modifiers.Shift) || (mi.Event == MouseInputEvent.Move && mouseSelectionActive))
				HandleSelectionUpdate(cachedCursorPos, CursorPosition);
			else
				ClearSelection();

			return true;
		}

		protected virtual string GetApparentText() { return text; }

		/// <summary>Whether the displayed text hides the real contents (password style).</summary>
		protected virtual bool MasksText => false;

		int ClosestCursorPosition(int x)
		{
			var apparentText = GetApparentText();
			var font = Game.Renderer.Fonts[Font];
			var textSize = font.Measure(apparentText);

			var start = RenderOrigin.X + LeftMargin;
			if (textSize.X > Bounds.Width - LeftMargin - RightMargin && HasKeyboardFocus)
				start += Bounds.Width - LeftMargin - RightMargin - textSize.X;

			var minIndex = -1;
			var minValue = int.MaxValue;
			for (var i = 0; i <= apparentText.Length; i++)
			{
				var dist = Math.Abs(start + font.Measure(apparentText[..i]).X - x);
				if (dist > minValue)
					break;
				minValue = dist;
				minIndex = i;
			}

			return minIndex;
		}

		int GetPrevWhitespaceIndex()
		{
			return Text[..CursorPosition].TrimEnd().LastIndexOf(' ') + 1;
		}

		int GetNextWhitespaceIndex()
		{
			var substr = Text[CursorPosition..];
			var substrTrimmed = substr.TrimStart();
			var trimmedSpaces = substr.Length - substrTrimmed.Length;
			var nextWhitespace = substrTrimmed.IndexOf(' ');
			if (nextWhitespace == -1)
				return Text.Length;

			return CursorPosition + trimmedSpaces + nextWhitespace;
		}

		string RemoveInvalidCharacters(string input)
		{
			switch (Type)
			{
				case TextFieldType.Filename:
				{
					var invalidIndex = -1;
					var invalidChars = Path.GetInvalidFileNameChars();
					while ((invalidIndex = input.IndexOfAny(invalidChars)) != -1)
						input = input.Remove(invalidIndex, 1);

					return input;
				}

				case TextFieldType.Integer:
					return new string(input.Where(c => char.IsDigit(c)).ToArray());

				default:
					return input;
			}
		}

		public override bool HandleKeyPress(KeyInput e)
		{
			if (IsDisabled() || e.Event == KeyInputEvent.Up)
				return false;

			// Only take input if we are focused
			if (!HasKeyboardFocus)
				return false;

			// While the input method is composing, keys such as Enter/Escape and the arrow keys
			// belong to the IME (confirming or navigating candidates), not to the widget.
			if (composingText.Length > 0)
			{
				switch (e.Key)
				{
					case Keycode.RETURN:
					case Keycode.KP_ENTER:
					case Keycode.ESCAPE:
					case Keycode.LEFT:
					case Keycode.RIGHT:
					case Keycode.UP:
					case Keycode.DOWN:
					case Keycode.HOME:
					case Keycode.END:
					case Keycode.BACKSPACE:
					case Keycode.DELETE:
						return true;
				}
			}

			var isOSX = Platform.CurrentPlatform == PlatformType.OSX;

			switch (e.Key)
			{
				case Keycode.RETURN:
				case Keycode.KP_ENTER:
					if (OnEnterKey(e))
						return true;
					break;

				case Keycode.TAB:
					if (OnTabKey(e))
						return true;
					break;

				case Keycode.ESCAPE:
					ClearSelection();
					if (OnEscKey(e))
						return true;
					break;

				case Keycode.LALT:
					if (OnAltKey())
						return true;
					break;

				case Keycode.LEFT:
					ResetBlinkCycle();
					if (CursorPosition > 0)
					{
						var cachedCurrentCursorPos = CursorPosition;

						if ((!isOSX && e.Modifiers.HasModifier(Modifiers.Ctrl)) || (isOSX && e.Modifiers.HasModifier(Modifiers.Alt)))
							CursorPosition = GetPrevWhitespaceIndex();
						else if (isOSX && e.Modifiers.HasModifier(Modifiers.Meta))
							CursorPosition = 0;
						else
							CursorPosition--;

						if (e.Modifiers.HasModifier(Modifiers.Shift))
							HandleSelectionUpdate(cachedCurrentCursorPos, CursorPosition);
						else
							ClearSelection();
					}

					break;

				case Keycode.RIGHT:
					ResetBlinkCycle();
					if (CursorPosition <= Text.Length - 1)
					{
						var cachedCurrentCursorPos = CursorPosition;

						if ((!isOSX && e.Modifiers.HasModifier(Modifiers.Ctrl)) || (isOSX && e.Modifiers.HasModifier(Modifiers.Alt)))
							CursorPosition = GetNextWhitespaceIndex();
						else if (isOSX && e.Modifiers.HasModifier(Modifiers.Meta))
							CursorPosition = Text.Length;
						else
							CursorPosition++;

						if (e.Modifiers.HasModifier(Modifiers.Shift))
							HandleSelectionUpdate(cachedCurrentCursorPos, CursorPosition);
						else
							ClearSelection();
					}

					break;

				case Keycode.HOME:
					ResetBlinkCycle();
					if (e.Modifiers.HasModifier(Modifiers.Shift))
						HandleSelectionUpdate(CursorPosition, 0);
					else
						ClearSelection();

					CursorPosition = 0;
					break;

				case Keycode.END:
					ResetBlinkCycle();

					if (e.Modifiers.HasModifier(Modifiers.Shift))
						HandleSelectionUpdate(CursorPosition, Text.Length);
					else
						ClearSelection();

					CursorPosition = Text.Length;
					break;

				case Keycode.D:
					if (e.Modifiers.HasModifier(Modifiers.Ctrl) && CursorPosition < Text.Length)
					{
						// Write directly to the Text backing field to avoid unnecessary validation
						text = text.Remove(CursorPosition, 1);
						CursorPosition = CursorPosition.Clamp(0, text.Length);

						OnTextEdited();
					}

					break;

				case Keycode.K:
					// ctrl+k is equivalent to cmd+delete on osx (but also works on osx)
					ResetBlinkCycle();
					if (e.Modifiers.HasModifier(Modifiers.Ctrl) && CursorPosition < Text.Length)
					{
						// Write directly to the Text backing field to avoid unnecessary validation
						text = text.Remove(CursorPosition);
						CursorPosition = CursorPosition.Clamp(0, text.Length);

						OnTextEdited();
					}

					break;

				case Keycode.U:
					// ctrl+u is equivalent to cmd+backspace on osx
					ResetBlinkCycle();
					if (!isOSX && e.Modifiers.HasModifier(Modifiers.Ctrl) && CursorPosition > 0)
					{
						// Write directly to the Text backing field to avoid unnecessary validation
						text = text[CursorPosition..];
						CursorPosition = 0;
						ClearSelection();
						OnTextEdited();
					}

					break;

				case Keycode.X:
					ResetBlinkCycle();
					if (((!isOSX && e.Modifiers.HasModifier(Modifiers.Ctrl)) || (isOSX && e.Modifiers.HasModifier(Modifiers.Meta))) &&
						!string.IsNullOrEmpty(Text) && selectionStartIndex != -1)
					{
						var lowestIndex = selectionStartIndex < selectionEndIndex ? selectionStartIndex : selectionEndIndex;
						var highestIndex = selectionStartIndex < selectionEndIndex ? selectionEndIndex : selectionStartIndex;
						Game.Renderer.SetClipboardText(Text[lowestIndex..highestIndex]);

						RemoveSelectedText();
					}

					break;
				case Keycode.C:
					ResetBlinkCycle();
					if (((!isOSX && e.Modifiers.HasModifier(Modifiers.Ctrl)) || (isOSX && e.Modifiers.HasModifier(Modifiers.Meta)))
						&& !string.IsNullOrEmpty(Text) && selectionStartIndex != -1)
					{
						var lowestIndex = selectionStartIndex < selectionEndIndex ? selectionStartIndex : selectionEndIndex;
						var highestIndex = selectionStartIndex < selectionEndIndex ? selectionEndIndex : selectionStartIndex;
						Game.Renderer.SetClipboardText(Text[lowestIndex..highestIndex]);
					}

					break;

				case Keycode.DELETE:
					// cmd+delete is equivalent to ctrl+k on non-osx
					ResetBlinkCycle();
					if (selectionStartIndex != -1)
						RemoveSelectedText();
					else if (CursorPosition < Text.Length)
					{
						// Write directly to the Text backing field to avoid unnecessary validation
						if ((!isOSX && e.Modifiers.HasModifier(Modifiers.Ctrl)) || (isOSX && e.Modifiers.HasModifier(Modifiers.Alt)))
							text = text[..CursorPosition] + text[GetNextWhitespaceIndex()..];
						else if (isOSX && e.Modifiers.HasModifier(Modifiers.Meta))
							text = text.Remove(CursorPosition);
						else
							text = text.Remove(CursorPosition, 1);

						CursorPosition = CursorPosition.Clamp(0, text.Length);
						OnTextEdited();
					}

					break;

				case Keycode.BACKSPACE:
					// cmd+backspace is equivalent to ctrl+u on non-osx
					ResetBlinkCycle();
					if (selectionStartIndex != -1)
						RemoveSelectedText();
					else if (CursorPosition > 0)
					{
						// Write directly to the Text backing field to avoid unnecessary validation
						if ((!isOSX && e.Modifiers.HasModifier(Modifiers.Ctrl)) || (isOSX && e.Modifiers.HasModifier(Modifiers.Alt)))
						{
							var prevWhitespace = GetPrevWhitespaceIndex();
							text = text[..prevWhitespace] + text[CursorPosition..];
							CursorPosition = prevWhitespace;
						}
						else if (isOSX && e.Modifiers.HasModifier(Modifiers.Meta))
						{
							text = text[CursorPosition..];
							CursorPosition = 0;
						}
						else
						{
							CursorPosition--;
							text = text.Remove(CursorPosition, 1);
						}

						OnTextEdited();
					}

					break;

				case Keycode.V:
					ResetBlinkCycle();

					if (selectionStartIndex != -1)
						RemoveSelectedText();

					if ((!isOSX && e.Modifiers.HasModifier(Modifiers.Ctrl)) || (isOSX && e.Modifiers.HasModifier(Modifiers.Meta)))
					{
						var clipboardText = Game.Renderer.GetClipboardText();

						// Take only the first line of the clipboard contents
						var nl = clipboardText.IndexOf('\n');
						if (nl > 0)
							clipboardText = clipboardText[..nl];

						clipboardText = clipboardText.Trim();
						if (clipboardText.Length > 0)
							HandleTextInput(clipboardText);
					}

					break;
				case Keycode.A:
					// Ctrl+A as Select-All, or Cmd+A on OSX
					if ((!isOSX && e.Modifiers.HasModifier(Modifiers.Ctrl)) || (isOSX && e.Modifiers.HasModifier(Modifiers.Meta)))
					{
						ClearSelection();
						HandleSelectionUpdate(0, Text.Length);
					}

					break;
				default:
					break;
			}

			return true;
		}

		public override bool HandleTextEditing(string text, int start, int length)
		{
			if (!HasKeyboardFocus || IsDisabled())
				return false;

			composingText = text ?? "";
			composingStart = start;
			composingLength = length;

			if (composingText.Length == 0)
			{
				// Composition finished or was cancelled by the input method.
				composingStart = 0;
				composingLength = 0;
			}
			else
			{
				// The pre-edit string is drawn separately, so an existing selection would be misleading.
				selectionStartIndex = -1;
				selectionEndIndex = -1;
			}

			UpdateTextInputRect();
			return true;
		}

		public override bool HandleTextInput(string input)
		{
			if (!HasKeyboardFocus || IsDisabled())
				return false;

			// The platform clears the composition before sending the committed text.
			ClearComposition();

			// Validate input
			input = RemoveInvalidCharacters(input);
			if (input.Length == 0)
				return true;

			if (selectionStartIndex != -1)
				RemoveSelectedText();

			if (MaxLength > 0 && Text.Length >= MaxLength)
				return true;

			var pasteLength = input.Length;

			// Truncate the pasted string if the total length (current + paste) is greater than the maximum.
			if (MaxLength > 0 && MaxLength > Text.Length)
				pasteLength = Math.Min(input.Length, MaxLength - Text.Length);

			// Write directly to the Text backing field to avoid repeating the invalid character validation
			text = text.Insert(CursorPosition, input[..pasteLength]);
			CursorPosition += pasteLength;
			ClearSelection();
			OnTextEdited();

			return true;
		}

		void HandleSelectionUpdate(int prevCursorPos, int newCursorPos)
		{
			// If selection index is -1, there's no selection already open so create one
			if (selectionStartIndex == -1)
				selectionStartIndex = prevCursorPos;

			selectionEndIndex = newCursorPos;

			if (selectionStartIndex == selectionEndIndex)
				ClearSelection();
		}

		void ClearSelection()
		{
			selectionStartIndex = -1;
			selectionEndIndex = -1;
		}

		void RemoveSelectedText()
		{
			if (selectionStartIndex != -1)
			{
				var lowestIndex = selectionStartIndex < selectionEndIndex ? selectionStartIndex : selectionEndIndex;
				var highestIndex = selectionStartIndex < selectionEndIndex ? selectionEndIndex : selectionStartIndex;

				// Write directly to the Text backing field to avoid unnecessary validation
				text = text.Remove(lowestIndex, highestIndex - lowestIndex);

				ClearSelection();

				CursorPosition = lowestIndex;
				OnTextEdited();
			}
		}

		protected int blinkCycle = 10;
		protected bool showCursor = true;

		bool wasDisabled;
		public override void Tick()
		{
			base.Tick();

			UpdateTextInputState();

			// Remove the blinking cursor when disabled
			var isDisabled = IsDisabled();
			if (isDisabled != wasDisabled)
			{
				wasDisabled = isDisabled;
				if (isDisabled && Ui.KeyboardFocusWidget == this)
					YieldKeyboardFocus();
			}

			if (--blinkCycle <= 0)
			{
				blinkCycle = 20;
				showCursor ^= true;
			}
		}

		public override void Draw()
		{
			var apparentText = GetComposedText();
			var font = Game.Renderer.Fonts[Font];
			var pos = RenderOrigin;

			var textSize = font.Measure(apparentText);
			var caretIndex = Math.Clamp(CursorPosition + composingText.Length, 0, apparentText.Length);
			var cursorPosition = font.Measure(apparentText[..caretIndex]);

			var disabled = IsDisabled();
			var hover = Ui.MouseOverWidget == this || Children.Any(c => c == Ui.MouseOverWidget);
			var state = WidgetUtils.GetStatefulImageName(Background, disabled, false, hover, HasKeyboardFocus);

			WidgetUtils.DrawPanel(state,
				new Rectangle(pos.X, pos.Y, Bounds.Width, Bounds.Height));

			// Inset text by the margin and center vertically
			var verticalMargin = (Bounds.Height - textSize.Y) / 2 - VisualHeight;
			var textPos = pos + new int2(LeftMargin, verticalMargin);

			// Right align when editing and scissor when the text overflows
			var isTextOverflowing = textSize.X > Bounds.Width - LeftMargin - RightMargin;
			if (isTextOverflowing)
			{
				if (HasKeyboardFocus)
					textPos += new int2(Bounds.Width - LeftMargin - RightMargin - textSize.X, 0);

				Game.Renderer.EnableScissor(new Rectangle(pos.X + LeftMargin, pos.Y,
					Bounds.Width - LeftMargin - RightMargin, Bounds.Bottom));
			}

			// Draw the highlight around the selected area
			if (selectionStartIndex != -1)
			{
				var visualSelectionStartIndex = selectionStartIndex < selectionEndIndex ? selectionStartIndex : selectionEndIndex;
				var visualSelectionEndIndex = selectionStartIndex < selectionEndIndex ? selectionEndIndex : selectionStartIndex;
				var highlightStartX = font.Measure(apparentText[..visualSelectionStartIndex]).X;
				var highlightEndX = font.Measure(apparentText[..visualSelectionEndIndex]).X;

				WidgetUtils.FillRectWithColor(
					new Rectangle(textPos.X + highlightStartX, textPos.Y, highlightEndX - highlightStartX, Bounds.Height - verticalMargin * 2), TextColorHighlight);
			}

			var color =
				disabled ? TextColorDisabled
				: IsValid() ? TextColor
				: TextColorInvalid;

			if (composingText.Length > 0)
			{
				// Draw the pre-edit string as reverse video of the committed text: the background
				// takes the normal text colour and the glyphs its inverse, so the composition stands
				// out clearly instead of reusing the selection highlight colour.
				var composingIndex = Math.Clamp(CursorPosition, 0, apparentText.Length);
				var composingDisplayLength = Math.Min(composingText.Length, apparentText.Length - composingIndex);
				var beforeText = apparentText[..composingIndex];
				var composingDisplay = apparentText.Substring(composingIndex, composingDisplayLength);
				var afterText = apparentText[(composingIndex + composingDisplayLength)..];

				font.DrawText(beforeText, textPos, color);
				var composingPos = textPos + new int2(font.Measure(beforeText).X, 0);
				var composingSize = font.Measure(composingDisplay);

				WidgetUtils.FillRectWithColor(
					new Rectangle(composingPos.X, composingPos.Y, composingSize.X, Bounds.Height - verticalMargin * 2), color);
				font.DrawText(composingDisplay, composingPos, InvertColor(color));

				font.DrawText(afterText, composingPos + new int2(composingSize.X, 0), color);
			}
			else
				font.DrawText(apparentText, textPos, color);

			if (showCursor && HasKeyboardFocus)
				font.DrawText("|", new float2(textPos.X + cursorPosition.X - 2, textPos.Y), TextColor);

			if (isTextOverflowing)
				Game.Renderer.DisableScissor();
		}

		/// <summary>Colour rendered on a <paramref name="color"/> background: channels inverted, alpha kept.</summary>
		static Color InvertColor(Color color)
		{
			return Color.FromArgb(color.A, 255 - color.R, 255 - color.G, 255 - color.B);
		}

		public override Widget Clone() { return new TextFieldWidget(this); }
	}
}
