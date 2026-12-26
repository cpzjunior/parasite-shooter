using Microsoft.Xna.Framework;

namespace ParasiteShooter.Input;

/// <summary>A finger on the screen.</summary>
/// <param name="Id">Stays the same while the finger is down.</param>
/// <param name="Started">True only on the frame the finger goes down.</param>
/// <param name="Position">Position on the virtual screen (1280x720).</param>
public readonly record struct TouchPoint(int Id, bool Started, Vector2 Position);
