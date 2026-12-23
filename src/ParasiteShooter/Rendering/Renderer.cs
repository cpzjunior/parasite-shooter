using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace ParasiteShooter.Rendering;

/// <summary>Horizontal alignment of text relative to the given position.</summary>
public enum TextAlign
{
    /// <summary>The position is the left edge of the text.</summary>
    Left,

    /// <summary>The position is the center of the text.</summary>
    Center,

    /// <summary>The position is the right edge of the text.</summary>
    Right,
}

/// <summary>
/// Draws primitives and text on a fixed 1280x720 virtual screen, then scales it to the
/// window with letterboxing (black bars). Scenes never deal with the real window size.
/// </summary>
/// <remarks>
/// Each frame: <see cref="BeginFrame"/> → scenes draw → <see cref="EndFrame"/>.
/// Internally everything is drawn into a <see cref="RenderTarget2D"/> (an off-screen image)
/// that is finally stretched onto the window.
/// </remarks>
public sealed class Renderer : IDisposable
{
    private const int CircleTextureSize = 64;

    private readonly GraphicsDevice _device;
    private readonly SpriteBatch _batch;
    private readonly RenderTarget2D _target;
    private readonly Texture2D _pixel;
    private readonly Texture2D _circle;
    private Rectangle _destination;

    /// <summary>Creates the renderer and loads the fonts.</summary>
    /// <param name="device">MonoGame graphics device.</param>
    /// <param name="content">Content manager used to load the compiled fonts.</param>
    /// <param name="virtualWidth">Width of the virtual screen.</param>
    /// <param name="virtualHeight">Height of the virtual screen.</param>
    /// <param name="theme">Initial colors.</param>
    public Renderer(GraphicsDevice device, ContentManager content, int virtualWidth, int virtualHeight, Theme theme)
    {
        _device = device;
        Width = virtualWidth;
        Height = virtualHeight;
        Theme = theme;

        _batch = new SpriteBatch(device);
        _target = new RenderTarget2D(device, virtualWidth, virtualHeight);

        // A 1x1 white texture can be stretched and tinted into any rectangle.
        _pixel = new Texture2D(device, 1, 1);
        _pixel.SetData(new[] { Color.White });
        _circle = CreateCircleTexture(device, CircleTextureSize);

        TitleFont = content.Load<SpriteFont>("Fonts/Title");
        UiFont = content.Load<SpriteFont>("Fonts/Ui");

        UpdateDestination();
    }

    /// <summary>Virtual screen width.</summary>
    public int Width { get; }

    /// <summary>Virtual screen height.</summary>
    public int Height { get; }

    /// <summary>Center of the virtual screen.</summary>
    public Vector2 Center => new(Width / 2f, Height / 2f);

    /// <summary>Current colors; changed by the Options screen.</summary>
    public Theme Theme { get; set; }

    /// <summary>Big bold font for titles.</summary>
    public SpriteFont TitleFont { get; }

    /// <summary>Regular font for menus and labels.</summary>
    public SpriteFont UiFont { get; }

    /// <summary>Starts drawing a frame on the virtual screen.</summary>
    public void BeginFrame()
    {
        _device.SetRenderTarget(_target);
        _device.Clear(Theme.Background);
        _batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
    }

    /// <summary>Finishes the frame and copies the virtual screen to the window.</summary>
    public void EndFrame()
    {
        _batch.End();

        _device.SetRenderTarget(null);
        _device.Clear(Color.Black);
        UpdateDestination();

        _batch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.LinearClamp);
        _batch.Draw(_target, _destination, Color.White);
        _batch.End();
    }

    /// <summary>
    /// Copies the last finished frame of the virtual screen into <paramref name="destination"/>,
    /// one <see cref="Color"/> per pixel, top row first. Call it after <see cref="EndFrame"/>.
    /// </summary>
    /// <param name="destination">Buffer of exactly <see cref="Width"/> x <see cref="Height"/> pixels.</param>
    /// <remarks>
    /// Reading from the GPU makes the CPU wait for it to finish the frame, so this costs a few
    /// milliseconds. Fine for captures, too slow to call every frame without a reason.
    /// </remarks>
    public void CopyFrame(Color[] destination) => _target.GetData(destination);

    /// <summary>Saves the last finished frame of the virtual screen as PNG. Call it after <see cref="EndFrame"/>.</summary>
    /// <param name="stream">Where the PNG bytes are written.</param>
    public void SaveFramePng(Stream stream) => _target.SaveAsPng(stream, Width, Height);

    /// <summary>
    /// Draws a red dot in the top-left corner of the window to show that a video is being
    /// recorded. It goes straight to the window, after <see cref="EndFrame"/>, so it never
    /// appears in the recorded frames.
    /// </summary>
    /// <param name="visible">False on the "off" half of the blink.</param>
    public void DrawRecordingIndicator(bool visible)
    {
        if (!visible)
        {
            return;
        }

        // Scales with the window, like the game image, but never shrinks below a readable size.
        var radius = MathF.Max(6f, 10f * _destination.Height / Height);
        var center = new Vector2(_destination.X + radius * 2f, _destination.Y + radius * 2f);

        _batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
        FillCircle(center, radius, new Color(220, 40, 40));
        _batch.End();
    }

    /// <summary>
    /// Draws a short message at the bottom of the window, such as "Screenshot saved". Like the
    /// recording dot, it goes straight to the window after <see cref="EndFrame"/>, so captures
    /// never contain it.
    /// </summary>
    /// <param name="text">Message to show.</param>
    /// <param name="opacity">From 0 (invisible) to 1, used to fade the message out.</param>
    public void DrawToast(string text, float opacity)
    {
        // Same scale as the game image, so the message keeps its size relative to the game.
        var scale = _destination.Height / (float)Height;
        if (opacity <= 0f || text.Length == 0 || scale <= 0f)
        {
            return;
        }

        var textScale = scale;
        var textWidth = UiFont.MeasureString(text).X * textScale;
        var maxWidth = _destination.Width * 0.9f;
        if (textWidth > maxWidth)
        {
            // Long translations shrink instead of spilling out of small windows.
            textScale *= maxWidth / textWidth;
            textWidth = maxWidth;
        }

        var padding = 12f * scale;
        var boxWidth = textWidth + padding * 2f;
        var boxHeight = UiFont.LineSpacing * textScale + padding * 2f;
        var x = _destination.X + (_destination.Width - boxWidth) / 2f;
        var y = _destination.Bottom - boxHeight - 24f * scale;

        _batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
        FillRect(x, y, boxWidth, boxHeight, Theme.Panel * (0.9f * opacity));
        DrawText(UiFont, text, new Vector2(x + padding, y + padding), Theme.Text * opacity, TextAlign.Left, textScale);
        _batch.End();
    }

    /// <summary>Converts a window position (e.g. the mouse) to virtual-screen coordinates.</summary>
    /// <param name="screen">Position in window pixels.</param>
    public Vector2 ScreenToVirtual(Point screen)
    {
        if (_destination.Width == 0 || _destination.Height == 0)
        {
            return Vector2.Zero;
        }

        return new Vector2(
            (screen.X - _destination.X) * Width / (float)_destination.Width,
            (screen.Y - _destination.Y) * Height / (float)_destination.Height);
    }

    /// <summary>Fills a rectangle given by position and size.</summary>
    /// <param name="x">Left edge.</param>
    /// <param name="y">Top edge.</param>
    /// <param name="width">Width.</param>
    /// <param name="height">Height.</param>
    /// <param name="color">Fill color.</param>
    public void FillRect(float x, float y, float width, float height, Color color) =>
        _batch.Draw(_pixel, new Vector2(x, y), null, color, 0f, Vector2.Zero, new Vector2(width, height), SpriteEffects.None, 0f);

    /// <summary>Fills a rectangle.</summary>
    /// <param name="rectangle">Area to fill.</param>
    /// <param name="color">Fill color.</param>
    public void FillRect(Rectangle rectangle, Color color) =>
        _batch.Draw(_pixel, rectangle, color);

    /// <summary>Draws the outline of a rectangle.</summary>
    /// <param name="rectangle">Area to outline.</param>
    /// <param name="color">Line color.</param>
    /// <param name="thickness">Line thickness.</param>
    public void DrawRectOutline(Rectangle rectangle, Color color, int thickness = 2)
    {
        FillRect(rectangle.X, rectangle.Y, rectangle.Width, thickness, color);
        FillRect(rectangle.X, rectangle.Bottom - thickness, rectangle.Width, thickness, color);
        FillRect(rectangle.X, rectangle.Y, thickness, rectangle.Height, color);
        FillRect(rectangle.Right - thickness, rectangle.Y, thickness, rectangle.Height, color);
    }

    /// <summary>Fills a circle.</summary>
    /// <param name="center">Center of the circle.</param>
    /// <param name="radius">Radius.</param>
    /// <param name="color">Fill color.</param>
    public void FillCircle(Vector2 center, float radius, Color color)
    {
        var scale = radius * 2f / CircleTextureSize;
        var origin = new Vector2(CircleTextureSize / 2f);
        _batch.Draw(_circle, center, null, color, 0f, origin, scale, SpriteEffects.None, 0f);
    }

    /// <summary>Draws a straight line between two points.</summary>
    /// <param name="from">Start.</param>
    /// <param name="to">End.</param>
    /// <param name="thickness">Line thickness.</param>
    /// <param name="color">Line color.</param>
    public void DrawLine(Vector2 from, Vector2 to, float thickness, Color color)
    {
        // The white pixel is stretched to the length of the line and rotated around its left middle.
        var delta = to - from;
        _batch.Draw(
            _pixel,
            from,
            null,
            color,
            MathF.Atan2(delta.Y, delta.X),
            new Vector2(0f, 0.5f),
            new Vector2(delta.Length(), thickness),
            SpriteEffects.None,
            0f);
    }

    /// <summary>Draws part of a circle's outline, from the top clockwise. Used for progress rings.</summary>
    /// <param name="center">Center of the circle.</param>
    /// <param name="radius">Radius.</param>
    /// <param name="fraction">Part of the circle to draw, from 0 to 1.</param>
    /// <param name="thickness">Line thickness.</param>
    /// <param name="color">Line color.</param>
    public void DrawArc(Vector2 center, float radius, float fraction, float thickness, Color color)
    {
        // Short straight lines look round enough; bigger circles need more of them.
        var segments = Math.Max(16, (int)(radius * 0.6f));
        var visible = (int)MathF.Ceiling(segments * Math.Clamp(fraction, 0f, 1f));
        var previous = center - new Vector2(0f, radius);
        for (var i = 1; i <= visible; i++)
        {
            var angle = MathF.Tau * MathF.Min(fraction, i / (float)segments) - MathF.PI / 2f;
            var next = center + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius;
            DrawLine(previous, next, thickness, color);
            previous = next;
        }
    }

    /// <summary>
    /// Draws text split into lines no wider than <paramref name="maxWidth"/>, centered on
    /// <paramref name="centerX"/>. Translations have different lengths, so long texts
    /// (briefings, descriptions) must wrap instead of overflowing.
    /// </summary>
    /// <param name="font">Font to use.</param>
    /// <param name="text">Text to draw; words are separated by spaces.</param>
    /// <param name="centerX">Horizontal center of every line.</param>
    /// <param name="top">Top of the first line.</param>
    /// <param name="maxWidth">Widest a line may be.</param>
    /// <param name="color">Text color.</param>
    /// <param name="scale">Size multiplier.</param>
    /// <returns>Total height of the drawn block.</returns>
    public float DrawWrapped(SpriteFont font, string text, float centerX, float top, float maxWidth, Color color, float scale = 1f)
    {
        var lineHeight = font.LineSpacing * scale;
        var y = top;
        foreach (var line in WrapLines(font, text, maxWidth, scale))
        {
            DrawText(font, line, new Vector2(centerX, y), color, TextAlign.Center, scale);
            y += lineHeight;
        }

        return y - top;
    }

    /// <summary>Splits a text into lines that fit a width, breaking only between words.</summary>
    /// <param name="font">Font to measure with.</param>
    /// <param name="text">Text to split.</param>
    /// <param name="maxWidth">Widest a line may be.</param>
    /// <param name="scale">Size multiplier.</param>
    public static List<string> WrapLines(SpriteFont font, string text, float maxWidth, float scale = 1f)
    {
        var lines = new List<string>();
        var current = string.Empty;
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var candidate = current.Length == 0 ? word : current + " " + word;
            if (current.Length > 0 && font.MeasureString(candidate).X * scale > maxWidth)
            {
                lines.Add(current);
                current = word;
            }
            else
            {
                current = candidate;
            }
        }

        if (current.Length > 0)
        {
            lines.Add(current);
        }

        return lines;
    }

    /// <summary>Draws text with its top edge at <paramref name="position"/>.Y.</summary>
    /// <param name="font">Font to use.</param>
    /// <param name="text">Text to draw.</param>
    /// <param name="position">Anchor point (see <paramref name="align"/>).</param>
    /// <param name="color">Text color.</param>
    /// <param name="align">Which part of the text sits at the anchor.</param>
    /// <param name="scale">Size multiplier.</param>
    public void DrawText(SpriteFont font, string text, Vector2 position, Color color, TextAlign align = TextAlign.Left, float scale = 1f)
    {
        var width = font.MeasureString(text).X * scale;
        var x = align switch
        {
            TextAlign.Center => position.X - width / 2f,
            TextAlign.Right => position.X - width,
            _ => position.X,
        };

        // Whole pixels keep text crisp.
        var drawPosition = new Vector2(MathF.Round(x), MathF.Round(position.Y));
        _batch.DrawString(font, text, drawPosition, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
    }

    /// <summary>
    /// Draws one line of text, shrinking it when it is wider than the space available.
    /// The same sentence can be 30% longer in another language.
    /// </summary>
    /// <param name="font">Font to use.</param>
    /// <param name="text">Text to draw.</param>
    /// <param name="position">Anchor point.</param>
    /// <param name="maxWidth">Widest the text may be.</param>
    /// <param name="color">Text color.</param>
    /// <param name="align">Which part of the text sits at the anchor.</param>
    /// <param name="scale">Size multiplier when the text fits.</param>
    public void DrawFitted(SpriteFont font, string text, Vector2 position, float maxWidth, Color color, TextAlign align = TextAlign.Center, float scale = 1f)
    {
        var width = MeasureWidth(font, text, scale);
        DrawText(font, text, position, color, align, width > maxWidth ? scale * maxWidth / width : scale);
    }

    /// <summary>Draws text centered both horizontally and vertically on a point.</summary>
    /// <param name="font">Font to use.</param>
    /// <param name="text">Text to draw.</param>
    /// <param name="center">Center of the text.</param>
    /// <param name="color">Text color.</param>
    /// <param name="scale">Size multiplier.</param>
    public void DrawTextCentered(SpriteFont font, string text, Vector2 center, Color color, float scale = 1f)
    {
        var top = center.Y - font.LineSpacing * scale / 2f;
        DrawText(font, text, new Vector2(center.X, top), color, TextAlign.Center, scale);
    }

    /// <summary>Width of a text, in virtual pixels.</summary>
    /// <param name="font">Font to use.</param>
    /// <param name="text">Text to measure.</param>
    /// <param name="scale">Size multiplier.</param>
    public float MeasureWidth(SpriteFont font, string text, float scale = 1f) => font.MeasureString(text).X * scale;

    /// <summary>Releases the GPU resources.</summary>
    public void Dispose()
    {
        _circle.Dispose();
        _pixel.Dispose();
        _target.Dispose();
        _batch.Dispose();
    }

    /// <summary>Computes the largest area with the virtual aspect ratio that fits the window.</summary>
    private void UpdateDestination()
    {
        var parameters = _device.PresentationParameters;
        var backWidth = parameters.BackBufferWidth;
        var backHeight = parameters.BackBufferHeight;

        var scale = MathF.Min(backWidth / (float)Width, backHeight / (float)Height);
        if (scale <= 0f)
        {
            scale = 1f;
        }

        var width = (int)(Width * scale);
        var height = (int)(Height * scale);
        _destination = new Rectangle((backWidth - width) / 2, (backHeight - height) / 2, width, height);
    }

    /// <summary>Generates a white disc texture with a soft (antialiased) edge.</summary>
    private static Texture2D CreateCircleTexture(GraphicsDevice device, int size)
    {
        var data = new Color[size * size];
        var radius = size / 2f;

        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var dx = x + 0.5f - radius;
                var dy = y + 0.5f - radius;
                var distance = MathF.Sqrt(dx * dx + dy * dy);

                // Soft 1-pixel edge; premultiplied alpha, which is what SpriteBatch expects.
                var alpha = Math.Clamp(radius - distance, 0f, 1f);
                data[y * size + x] = Color.White * alpha;
            }
        }

        var texture = new Texture2D(device, size, size);
        texture.SetData(data);
        return texture;
    }
}
