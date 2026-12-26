using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ParasiteShooter.Audio;
using ParasiteShooter.Input;
using ParasiteShooter.Rendering;

namespace ParasiteShooter.UI;

/// <summary>
/// Vertical menu usable with keyboard, gamepad and mouse at the same time.
/// Adjustable rows: left/right keys, mouse wheel, or clicking the left/right half of the row.
/// With a finger, rows are too small to hit safely: a tap only selects, and large buttons at the
/// sides (see <see cref="TouchLayout"/>) move, change values, confirm and go back.
/// Every screen of the game is built from one or more of these.
/// </summary>
public sealed class Menu
{
    private readonly List<MenuItem> _items = new();
    private bool _showsButtons;

    /// <summary>Horizontal center of the menu.</summary>
    public float CenterX { get; init; } = 640f;

    /// <summary>Y of the first row.</summary>
    public float Top { get; init; } = 320f;

    /// <summary>Width of every row.</summary>
    public float Width { get; init; } = 560f;

    /// <summary>Distance between rows.</summary>
    public float RowHeight { get; init; } = 58f;

    /// <summary>Text size multiplier.</summary>
    public float TextScale { get; init; } = 1f;

    /// <summary>Called on Esc / B. Null means "back" does nothing on this menu.</summary>
    public Action? OnBack { get; init; }

    /// <summary>Index of the highlighted row.</summary>
    public int SelectedIndex { get; private set; }

    /// <summary>The highlighted row.</summary>
    public MenuItem Selected => _items[SelectedIndex];

    /// <summary>Adds a row; returns the menu so calls can be chained.</summary>
    /// <param name="item">Row to add.</param>
    public Menu Add(MenuItem item)
    {
        _items.Add(item);
        return this;
    }

    /// <summary>Highlights a row.</summary>
    /// <param name="index">Row index (clamped to the valid range).</param>
    public void Select(int index) => SelectedIndex = Math.Clamp(index, 0, Math.Max(0, _items.Count - 1));

    /// <summary>Reacts to input. Called once per frame by the owning scene.</summary>
    /// <param name="input">Current input snapshot.</param>
    /// <param name="audio">Plays the navigation sounds.</param>
    public void Update(InputState input, AudioService audio)
    {
        if (_items.Count == 0)
        {
            return;
        }

        _showsButtons = input.UsingTouch;
        var button = _showsButtons ? TouchLayout.PressedMenuButton(input.Touches, ButtonShift) : null;

        if (HasOneChoice && button != MenuButton.Confirm)
        {
            button = null;
        }

        if (button == MenuButton.Up || input.MenuUp)
        {
            MoveSelection(-1, audio);
        }
        else if (button == MenuButton.Down || input.MenuDown)
        {
            MoveSelection(1, audio);
        }

        var left = button == MenuButton.Left || input.MenuLeft;
        var right = button == MenuButton.Right || input.MenuRight;
        if (Selected.IsAdjustable && (left || right))
        {
            Selected.Adjust(left ? -1 : 1);
            audio.Play(SoundCue.MenuMove);
        }

        if (button == MenuButton.Confirm || input.Confirm)
        {
            ActivateSelected(audio);
            return;
        }

        if ((button == MenuButton.Back || input.Back) && OnBack is not null)
        {
            audio.Play(SoundCue.MenuBack);
            OnBack();
            return;
        }

        if (button is null)
        {
            UpdateMouse(input, audio);
        }
    }

    /// <summary>Draws every row; the selected one gets a highlight bar.</summary>
    /// <param name="renderer">Where to draw.</param>
    public void Draw(Renderer renderer)
    {
        var font = renderer.UiFont;
        var theme = renderer.Theme;

        for (var i = 0; i < _items.Count; i++)
        {
            var item = _items[i];
            var row = RowBounds(i);
            var selected = i == SelectedIndex;
            var color = !item.IsEnabled ? theme.TextDim : selected ? theme.Accent : theme.Text;
            var textY = row.Center.Y - font.LineSpacing * TextScale / 2f;

            if (selected)
            {
                renderer.FillRect(row, theme.Accent * 0.12f);
                renderer.FillRect(row.X, row.Y, 4, row.Height, theme.Accent);
            }

            var value = item.Value;
            if (value is null)
            {
                renderer.DrawText(font, item.Label(), new Vector2(row.Center.X, textY), color, TextAlign.Center, TextScale);
                continue;
            }

            renderer.DrawText(font, item.Label(), new Vector2(row.X + 24, textY), color, TextAlign.Left, TextScale);
            var shownValue = item.IsAdjustable ? $"<  {value}  >" : value;
            renderer.DrawText(font, shownValue, new Vector2(row.Right - 24, textY), color, TextAlign.Right, TextScale);
        }

        if (_showsButtons)
        {
            DrawButtons(renderer);
        }
    }

    /// <summary>The buttons sit beside the rows, so they go down with a menu at the bottom of the screen.</summary>
    private float ButtonShift => Top >= 480f ? TouchLayout.LowMenuShift : 0f;

    /// <summary>With a single row there is nothing to move to: only the confirm button is shown.</summary>
    private bool HasOneChoice => _items.Count == 1 && !Selected.IsAdjustable;

    /// <summary>Draws the buttons for fingers. The arrows that do nothing on this row are faint.</summary>
    private void DrawButtons(Renderer renderer)
    {
        var theme = renderer.Theme;
        var shift = new Vector2(0f, ButtonShift);

        renderer.FillCircle(TouchLayout.MenuConfirm + shift, TouchLayout.MenuConfirmRadius, theme.Accent);
        renderer.DrawTextCentered(renderer.UiFont, "OK", TouchLayout.MenuConfirm + shift, theme.Background, 1.2f);
        if (HasOneChoice)
        {
            return;
        }

        var pad = TouchLayout.MenuPad + shift;
        renderer.FillCircle(pad, TouchLayout.MenuPadRadius, theme.Panel);

        var sides = Selected.IsAdjustable ? theme.Text : theme.TextDim * 0.35f;
        DrawArrow(renderer, pad, new Vector2(0f, -1f), theme.Text);
        DrawArrow(renderer, pad, new Vector2(0f, 1f), theme.Text);
        DrawArrow(renderer, pad, new Vector2(-1f, 0f), sides);
        DrawArrow(renderer, pad, new Vector2(1f, 0f), sides);

        if (OnBack is not null)
        {
            renderer.FillCircle(TouchLayout.MenuBack + shift, TouchLayout.MenuBackRadius, theme.Panel);
            renderer.DrawTextCentered(renderer.UiFont, "X", TouchLayout.MenuBack + shift, theme.Text);
        }
    }

    /// <summary>Draws one arrow of the pad, as a stack of thin bars that get shorter towards the tip.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="pad">Center of the pad.</param>
    /// <param name="direction">Where the arrow points (one axis is 0, the other is 1 or -1).</param>
    /// <param name="color">Color.</param>
    private static void DrawArrow(Renderer renderer, Vector2 pad, Vector2 direction, Color color)
    {
        const int Length = 26;
        const float Start = 44f;
        for (var i = 0; i < Length; i++)
        {
            var center = pad + direction * (Start + i);
            var half = Length - i;
            if (direction.X == 0f)
            {
                renderer.FillRect(center.X - half, center.Y, half * 2f, 1f, color);
            }
            else
            {
                renderer.FillRect(center.X, center.Y - half, 1f, half * 2f, color);
            }
        }
    }

    /// <summary>Activates the highlighted row, unless it is disabled.</summary>
    private void ActivateSelected(AudioService audio)
    {
        if (!Selected.IsEnabled)
        {
            audio.Play(SoundCue.MenuBack);
            return;
        }

        audio.Play(SoundCue.MenuConfirm);
        Selected.Activate();
    }

    /// <summary>
    /// Hover highlights, wheel adjusts, click activates (or adjusts, on value rows). A finger
    /// selects first: only a second tap on the same row does what a click does.
    /// </summary>
    private void UpdateMouse(InputState input, AudioService audio)
    {
        var hovered = HoveredIndex(input.MousePosition);
        if (hovered < 0)
        {
            return;
        }

        if ((input.UsingTouch ? input.LeftClicked : input.MouseMoved) && hovered != SelectedIndex)
        {
            SelectedIndex = hovered;
            audio.Play(SoundCue.MenuMove);
            if (input.UsingTouch)
            {
                return;
            }
        }

        var item = _items[hovered];

        if (input.ScrollDelta != 0 && item.IsAdjustable)
        {
            item.Adjust(input.ScrollDelta > 0 ? 1 : -1);
            audio.Play(SoundCue.MenuMove);
        }

        if (!input.LeftClicked)
        {
            return;
        }

        SelectedIndex = hovered;
        if (item.IsAdjustable)
        {
            var direction = input.MousePosition.X < RowBounds(hovered).Center.X ? -1 : 1;
            item.Adjust(direction);
            audio.Play(SoundCue.MenuMove);
        }
        else
        {
            ActivateSelected(audio);
        }
    }

    /// <summary>Index of the row under the mouse, or -1.</summary>
    private int HoveredIndex(Vector2 mouse)
    {
        var point = new Point((int)mouse.X, (int)mouse.Y);
        for (var i = 0; i < _items.Count; i++)
        {
            if (RowBounds(i).Contains(point))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Screen area of a row.</summary>
    private Rectangle RowBounds(int index) => new(
        (int)(CenterX - Width / 2f),
        (int)(Top + index * RowHeight),
        (int)Width,
        (int)RowHeight - 8);

    /// <summary>Moves the highlight, wrapping around at both ends.</summary>
    private void MoveSelection(int direction, AudioService audio)
    {
        SelectedIndex = (SelectedIndex + direction + _items.Count) % _items.Count;
        audio.Play(SoundCue.MenuMove);
    }
}
