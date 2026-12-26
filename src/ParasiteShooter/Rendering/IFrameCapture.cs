using System;

namespace ParasiteShooter.Rendering;

/// <summary>Outcome of <see cref="IFrameCapture.TryStartRecording"/>.</summary>
public enum RecordingStart
{
    /// <summary>ffmpeg is running and waiting for frames.</summary>
    Started,

    /// <summary>ffmpeg is not installed or not on the PATH.</summary>
    FfmpegNotFound,

    /// <summary>Any other problem, such as a folder that cannot be written.</summary>
    Failed,
}

/// <summary>Screenshots and videos of the virtual screen. Only desktop has it (it needs files and ffmpeg).</summary>
public interface IFrameCapture : IDisposable
{
    /// <summary>True while a video is being recorded.</summary>
    bool IsRecording { get; }

    /// <summary>Length of the video recorded so far.</summary>
    TimeSpan Elapsed { get; }

    /// <summary>Saves the last finished frame as an image.</summary>
    /// <param name="renderer">Renderer that holds the frame.</param>
    /// <returns>False if the file could not be written.</returns>
    bool SaveScreenshot(Renderer renderer);

    /// <summary>Starts a video.</summary>
    /// <returns>Whether recording started and, if not, why.</returns>
    RecordingStart TryStartRecording();

    /// <summary>Adds the last finished frame to the video.</summary>
    /// <param name="renderer">Renderer that holds the frame.</param>
    /// <returns>False if the recording broke; it is then already stopped.</returns>
    bool WriteFrame(Renderer renderer);

    /// <summary>Finishes the video.</summary>
    /// <returns>True if the file was finished without errors.</returns>
    bool StopRecording();
}
