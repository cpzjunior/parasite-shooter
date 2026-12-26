using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ParasiteShooter.Input;

/// <summary>
/// An analog stick for a thumb. It has no fixed place: its center is wherever the finger lands,
/// because nobody looks at their thumb while running from a macrophage. If the finger goes past the
/// edge, the center follows it, so turning back answers at once however far the finger went.
/// Apart from the devices, so it can be unit tested.
/// </summary>
public sealed class TouchStick
{
    /// <summary>How far from the center the finger may go before the center follows it.</summary>
    public const float Radius = 66f;

    /// <summary>A resting finger trembles; this close to the center it does not walk.</summary>
    public const float DeadZone = 16f;

    private readonly Func<Vector2, bool> _startsHere;
    private int? _finger;

    /// <summary>Creates the stick.</summary>
    /// <param name="startsHere">Tells if a finger that lands on a position takes the stick.</param>
    public TouchStick(Func<Vector2, bool> startsHere)
    {
        _startsHere = startsHere;
    }

    /// <summary>True while a finger holds the stick.</summary>
    public bool IsHeld => _finger is not null;

    /// <summary>Center of the stick, while it is held.</summary>
    public Vector2 Center { get; private set; }

    /// <summary>Position of the finger, while it is held.</summary>
    public Vector2 Finger { get; private set; }

    /// <summary>Reads the fingers of one frame.</summary>
    /// <param name="touches">Fingers currently on the screen.</param>
    /// <returns>Direction with a length from 0 to 1; screen Y grows downward.</returns>
    public Vector2 Read(IReadOnlyList<TouchPoint> touches)
    {
        var isDown = false;
        foreach (var touch in touches)
        {
            // A finger that starts again with the same number is another finger.
            if (touch.Id == _finger && !touch.Started)
            {
                Finger = touch.Position;
                isDown = true;
            }
        }

        if (!isDown)
        {
            _finger = null;
            foreach (var touch in touches)
            {
                if (touch.Started && _startsHere(touch.Position))
                {
                    _finger = touch.Id;
                    Center = Finger = touch.Position;
                    break;
                }
            }
        }

        if (_finger is null)
        {
            return Vector2.Zero;
        }

        var offset = Finger - Center;
        var length = offset.Length();
        if (length > Radius)
        {
            Center = Finger - offset * (Radius / length);
        }

        return length < DeadZone ? Vector2.Zero : offset / MathF.Max(length, Radius);
    }
}
