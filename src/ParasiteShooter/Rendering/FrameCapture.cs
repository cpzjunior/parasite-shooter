using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;

namespace ParasiteShooter.Rendering;

/// <summary>
/// Chooses where screenshots and videos are saved. Pure file-name logic, kept apart from the
/// GPU code so it can be unit tested.
/// </summary>
public static class CaptureFiles
{
    /// <summary>Name of the folder created inside the user's Pictures and Videos folders.</summary>
    public const string FolderName = "Parasite Shooter";

    /// <summary>Where screenshots go: the user's Pictures folder plus <see cref="FolderName"/>.</summary>
    public static string ScreenshotFolder() => InUserFolder(Environment.SpecialFolder.MyPictures);

    /// <summary>Where videos go: the user's Videos folder plus <see cref="FolderName"/>.</summary>
    public static string VideoFolder() => InUserFolder(Environment.SpecialFolder.MyVideos);

    /// <summary>
    /// A special user folder plus <see cref="FolderName"/>. Falls back to the home folder on
    /// systems without that folder (some Linux setups return an empty path).
    /// </summary>
    private static string InUserFolder(Environment.SpecialFolder folder)
    {
        var root = Environment.GetFolderPath(folder);
        if (string.IsNullOrEmpty(root))
        {
            root = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        }

        return Path.Combine(root, FolderName);
    }

    /// <summary>
    /// Builds a path such as <c>screenshot-20261220-233500.png</c>. Two captures in the same
    /// second get a counter (<c>-2</c>, <c>-3</c>...) instead of overwriting each other.
    /// </summary>
    /// <param name="folder">Destination folder.</param>
    /// <param name="prefix">Start of the file name, e.g. "screenshot" or "video".</param>
    /// <param name="extension">Extension without the dot, e.g. "png".</param>
    /// <param name="now">Time stamp written into the name.</param>
    /// <param name="exists">Tells whether a path is already taken (normally <see cref="File.Exists"/>).</param>
    public static string NewFilePath(string folder, string prefix, string extension, DateTime now, Func<string, bool> exists)
    {
        var stamp = now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        var path = Path.Combine(folder, $"{prefix}-{stamp}.{extension}");

        for (var counter = 2; exists(path); counter++)
        {
            path = Path.Combine(folder, $"{prefix}-{stamp}-{counter}.{extension}");
        }

        return path;
    }
}

/// <summary>Saves the virtual screen (always 1280x720, without letterbox bars) as a PNG file.</summary>
public static class Screenshot
{
    /// <summary>
    /// Writes the last finished frame to a new PNG file. Call it after
    /// <see cref="Renderer.EndFrame"/>, when the frame is complete.
    /// </summary>
    /// <param name="renderer">Renderer that holds the frame.</param>
    /// <param name="folder">Destination folder; created if missing.</param>
    /// <returns>The saved path, or null if the file could not be written.</returns>
    public static string? Save(Renderer renderer, string folder)
    {
        try
        {
            Directory.CreateDirectory(folder);
            var path = CaptureFiles.NewFilePath(folder, "screenshot", "png", DateTime.Now, File.Exists);
            using var stream = File.Create(path);
            renderer.SaveFramePng(stream);
            return path;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // A full disk or a read-only folder must never crash the game: the shot is just lost.
            Trace.WriteLine($"Screenshot failed: {exception.Message}");
            return null;
        }
    }
}

/// <summary>
/// Records the virtual screen to an MP4 file by sending raw frames to an external
/// <c>ffmpeg</c> process, which encodes them to H.264.
/// </summary>
/// <remarks>
/// MonoGame has no video encoder, and writing one would dwarf the game. ffmpeg reads the frames
/// from its standard input (a pipe), so nothing touches the disk until it is compressed.
/// The video is silent: MonoGame does not expose the mixed audio output.
/// </remarks>
public sealed class VideoRecorder : IDisposable
{
    private readonly int _width;
    private readonly int _height;
    private readonly int _framesPerSecond;
    private readonly Color[] _frame;
    private Process? _ffmpeg;
    private Stream? _input;
    private long _framesWritten;

    // Written by the thread that reads ffmpeg's error output, read by the game thread.
    private volatile string? _lastError;

    /// <summary>Creates a recorder for frames of the given size; nothing starts yet.</summary>
    /// <param name="width">Frame width (must be even for H.264).</param>
    /// <param name="height">Frame height (must be even for H.264).</param>
    /// <param name="framesPerSecond">Frame rate written into the video.</param>
    public VideoRecorder(int width, int height, int framesPerSecond)
    {
        _width = width;
        _height = height;
        _framesPerSecond = framesPerSecond;

        // One reusable buffer (3.7 MB at 720p): allocating it every frame would feed the GC.
        _frame = new Color[width * height];
    }

    /// <summary>True between a successful <see cref="TryStart"/> and <see cref="Stop"/>.</summary>
    public bool IsRecording => _ffmpeg is not null;

    /// <summary>File being written by the current recording, or null when idle.</summary>
    public string? CurrentPath { get; private set; }

    /// <summary>Length of the video recorded so far.</summary>
    public TimeSpan Elapsed => TimeSpan.FromSeconds(_framesWritten / (double)_framesPerSecond);

    /// <summary>Starts ffmpeg, writing to a new file in <paramref name="folder"/>.</summary>
    /// <param name="folder">Destination folder; created if missing.</param>
    /// <returns>Whether recording started and, if not, why.</returns>
    public RecordingStart TryStart(string folder)
    {
        if (IsRecording)
        {
            return RecordingStart.Started;
        }

        try
        {
            Directory.CreateDirectory(folder);
            var path = CaptureFiles.NewFilePath(folder, "video", "mp4", DateTime.Now, File.Exists);

            var startInfo = new ProcessStartInfo("ffmpeg")
            {
                UseShellExecute = false,
                RedirectStandardInput = true,

                // Read, not ignored: when ffmpeg fails, its last error line explains why.
                RedirectStandardError = true,
                CreateNoWindow = true,
            };

            // Input: raw RGBA pixels at a fixed rate. MonoGame's Color is laid out R, G, B, A in memory.
            foreach (var argument in new[]
            {
                "-hide_banner", "-loglevel", "error", "-y",
                "-f", "rawvideo", "-pix_fmt", "rgba",
                "-s", $"{_width}x{_height}",
                "-r", _framesPerSecond.ToString(CultureInfo.InvariantCulture),
                "-i", "-",

                // Output: H.264 that any player and video site accepts. CRF 18 is visually lossless;
                // "veryfast" keeps the encoder ahead of the game on ordinary CPUs.
                "-c:v", "libx264", "-preset", "veryfast", "-crf", "18",
                "-pix_fmt", "yuv420p",
                "-movflags", "+faststart",
                path,
            })
            {
                startInfo.ArgumentList.Add(argument);
            }

            _lastError = null;
            _ffmpeg = Process.Start(startInfo);
            if (_ffmpeg is null)
            {
                return RecordingStart.Failed;
            }

            // An unread error pipe can fill up and freeze ffmpeg, so it is drained in the background.
            _ffmpeg.ErrorDataReceived += (_, e) =>
            {
                if (!string.IsNullOrWhiteSpace(e.Data))
                {
                    _lastError = e.Data;
                }
            };
            _ffmpeg.BeginErrorReadLine();

            _input = _ffmpeg.StandardInput.BaseStream;
            _framesWritten = 0;
            CurrentPath = path;
            return RecordingStart.Started;
        }
        catch (Win32Exception exception)
        {
            // Process.Start throws this when the executable cannot be found.
            Trace.WriteLine($"Video recording could not start: {exception.Message}");
            Stop();
            return RecordingStart.FfmpegNotFound;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Trace.WriteLine($"Video recording could not start: {exception.Message}");
            Stop();
            return RecordingStart.Failed;
        }
    }

    /// <summary>
    /// Sends the last finished frame to ffmpeg. Call it once per drawn frame, after
    /// <see cref="Renderer.EndFrame"/>.
    /// </summary>
    /// <param name="renderer">Renderer that holds the frame.</param>
    /// <returns>False if the recording broke (ffmpeg exited); it is then already stopped.</returns>
    public bool WriteFrame(Renderer renderer)
    {
        if (_input is null)
        {
            return false;
        }

        renderer.CopyFrame(_frame);

        try
        {
            // Blocks if ffmpeg falls behind: the game slows down, but no frame is dropped.
            _input.Write(MemoryMarshal.AsBytes(_frame.AsSpan()));
            _framesWritten++;
            return true;
        }
        catch (IOException exception)
        {
            // ffmpeg exited (crash, disk full): stop cleanly instead of failing every frame.
            Trace.WriteLine($"Video recording stopped: {exception.Message}");
            Stop();
            return false;
        }
    }

    /// <summary>Closes the pipe so ffmpeg finishes the file, then waits for it.</summary>
    /// <returns>True if ffmpeg finished the file without errors.</returns>
    public bool Stop()
    {
        if (_ffmpeg is null)
        {
            return false;
        }

        try
        {
            // Closing standard input is how ffmpeg learns the video ended and writes the MP4 index.
            _input?.Dispose();
        }
        catch (IOException)
        {
            // The process is already gone; there is nothing left to flush.
        }

        // A few seconds is plenty to finish a file; never hang the game forever on exit.
        var finished = _ffmpeg.WaitForExit(10_000);
        if (finished)
        {
            // The timed overload may return before the error output is fully read; this one waits for it.
            _ffmpeg.WaitForExit();
        }

        var succeeded = finished && _ffmpeg.ExitCode == 0;
        if (!succeeded)
        {
            Trace.WriteLine($"ffmpeg failed: {_lastError ?? "no exit within 10 s"}");
        }

        _ffmpeg.Dispose();
        _input = null;
        _ffmpeg = null;
        CurrentPath = null;
        return succeeded;
    }

    /// <summary>Stops a recording in progress, so closing the game still leaves a playable file.</summary>
    public void Dispose() => Stop();
}

/// <summary>Capture on desktop: PNG files and an external ffmpeg, in the user's own folders.</summary>
public sealed class DesktopCapture : IFrameCapture
{
    private readonly VideoRecorder _recorder;
    private readonly string _screenshotFolder = CaptureFiles.ScreenshotFolder();
    private readonly string _videoFolder = CaptureFiles.VideoFolder();

    /// <summary>Prepares the capture; no file is created yet.</summary>
    /// <param name="width">Frame width (must be even for H.264).</param>
    /// <param name="height">Frame height (must be even for H.264).</param>
    /// <param name="framesPerSecond">Frame rate of the videos.</param>
    public DesktopCapture(int width, int height, int framesPerSecond)
    {
        _recorder = new VideoRecorder(width, height, framesPerSecond);
    }

    /// <inheritdoc />
    public bool IsRecording => _recorder.IsRecording;

    /// <inheritdoc />
    public TimeSpan Elapsed => _recorder.Elapsed;

    /// <inheritdoc />
    public bool SaveScreenshot(Renderer renderer) => Screenshot.Save(renderer, _screenshotFolder) is not null;

    /// <inheritdoc />
    public RecordingStart TryStartRecording() => _recorder.TryStart(_videoFolder);

    /// <inheritdoc />
    public bool WriteFrame(Renderer renderer) => _recorder.WriteFrame(renderer);

    /// <inheritdoc />
    public bool StopRecording() => _recorder.Stop();

    /// <inheritdoc />
    public void Dispose() => _recorder.Dispose();
}
