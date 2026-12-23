using System;
using System.Collections.Generic;
using System.IO;
using ParasiteShooter.Rendering;
using Xunit;

namespace ParasiteShooter.Tests;

public class CaptureFilesTests
{
    private static readonly DateTime Moment = new(2026, 12, 20, 23, 35, 7);

    [Fact]
    public void File_name_has_prefix_time_stamp_and_extension()
    {
        var path = CaptureFiles.NewFilePath("captures", "screenshot", "png", Moment, _ => false);

        Assert.Equal(Path.Combine("captures", "screenshot-20261220-233507.png"), path);
    }

    [Fact]
    public void Captures_in_the_same_second_get_a_counter_instead_of_overwriting()
    {
        var taken = new HashSet<string>
        {
            Path.Combine("captures", "video-20261220-233507.mp4"),
            Path.Combine("captures", "video-20261220-233507-2.mp4"),
        };

        var path = CaptureFiles.NewFilePath("captures", "video", "mp4", Moment, taken.Contains);

        Assert.Equal(Path.Combine("captures", "video-20261220-233507-3.mp4"), path);
    }

    [Fact]
    public void Screenshot_and_video_folders_end_with_the_game_folder()
    {
        Assert.Equal(CaptureFiles.FolderName, Path.GetFileName(CaptureFiles.ScreenshotFolder()));
        Assert.Equal(CaptureFiles.FolderName, Path.GetFileName(CaptureFiles.VideoFolder()));
    }
}
