using System;
using System.IO;
using System.Threading.Tasks;
using Xabe.FFmpeg;
using Xabe.FFmpeg.Downloader;

namespace VideoRotator.Services
{
    public class VideoRotationService
    {
        #region Private Fields

        private bool _isFFmpegInitialized = false;

        #endregion Private Fields

        #region Public Methods

        public async Task<bool> InitializeAsync()
        {
            try
            {
                // Download FFmpeg to a specific directory
                string downloadPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ffmpeg");

                // Create directory if it doesn't exist
                Directory.CreateDirectory(downloadPath);

                // Download FFmpeg
                await FFmpegDownloader.GetLatestVersion(FFmpegVersion.Full, downloadPath);

                // Set the executables path for Xabe.FFmpeg
                FFmpeg.SetExecutablesPath(downloadPath);

                _isFFmpegInitialized = true;
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error initializing FFmpeg: {ex.Message}");
                return false;
            }
        }

        public async Task<string> RotateVideoAsync(string inputPath, int rotationAngle, IProgress<double>? progress = null)
        {
            if (!_isFFmpegInitialized)
                throw new InvalidOperationException("FFmpeg is not initialized. Call InitializeAsync first.");

            var outputPath = Path.Combine(
                Path.GetDirectoryName(inputPath)!,
                $"{Path.GetFileNameWithoutExtension(inputPath)}_rotated_{rotationAngle}.mp4"
            );

            var conversion = FFmpeg.Conversions.New()
                .AddParameter($"-i \"{inputPath}\"")
                .AddParameter(GetRotationFilter(rotationAngle))
                .AddParameter("-c:a copy") // Copy audio without re-encoding
                .AddParameter("-c:v libx264") // Use H.264 codec
                .AddParameter("-preset fast") // Fast encoding preset
                .AddParameter("-pix_fmt yuv420p") // Pixel format for compatibility
                .AddParameter($"\"{outputPath}\"");

            conversion.OnProgress += (sender, conversionProgress) =>
            {
                progress?.Report(conversionProgress.Duration.TotalSeconds / conversionProgress.TotalLength.TotalSeconds * 100);
            };

            await conversion.Start();

            return outputPath;
        }

        #endregion Public Methods

        #region Private Methods

        private static string GetRotationFilter(int rotationAngle)
        {
            return (rotationAngle % 360) switch
            {
                90 => "-vf transpose=1",
                180 => "-vf transpose=1,transpose=1",
                270 => "-vf transpose=2",
                _ => "-vf transpose=0" // No rotation
            };
        }

        #endregion Private Methods
    }
}
