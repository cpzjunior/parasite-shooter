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
/// Every screen of the game is built from one or more of these.
/// </summary>
public sealed class Menu
{
    private readonly List<MenuItem> _items = new();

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

        if (input.MenuUp)
        {
            MoveSelection(-1, audio);
        }
        else if (input.MenuDown)
        {
            MoveSelection(1, audio);
        }

        if (Selected.IsAdjustable && (input.MenuLeft || input.MenuRight))
        {
            Selected.Adjust(input.MenuLeft ? -1 : 1);
            audio.Play(SoundCue.MenuMove);
        }

        if (input.Confirm)
        {
            ActivateSelected(audio);
            return;
        }

        if (input.Back && OnBack is not null)
        {
            audio.Play(SoundCue.MenuBack);
            OnBack();
            return;
        }

        UpdateMouse(input, audio);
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

    /// <summary>Hover highlights, wheel adjusts, click activates (or adjusts, on value rows).</summary>
    private void UpdateMouse(InputState input, AudioService audio)
    {
        var hovered = HoveredIndex(input.MousePosition);
        if (hovered < 0)
        {
            return;
        }

        if (input.MouseMoved && hovered != SelectedIndex)
        {
            SelectedIndex = hovered;
            audio.Play(SoundCue.MenuMove);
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
