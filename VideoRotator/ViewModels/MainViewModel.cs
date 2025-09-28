using Avalonia.Controls;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using VideoRotator.Models;
using VideoRotator.Services;

namespace VideoRotator.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly VideoRotationService _videoRotationService;

    [ObservableProperty]
    private VideoFile? _selectedVideoFile;

    [ObservableProperty]
    private int _currentRotation = 0;

    [ObservableProperty]
    private bool _isProcessing = false;

    [ObservableProperty]
    private double _progress = 0;

    [ObservableProperty]
    private string _statusMessage = "Ready";

    public MainViewModel()
    {
        _videoRotationService = new VideoRotationService();
    }

    [RelayCommand]
    public async Task LoadFFmpegAsync()
    {
        StatusMessage = "Initializing FFmpeg...";
        IsProcessing = true;

        try
        {
            var success = await _videoRotationService.InitializeAsync();
            if (success)
            {
                StatusMessage = "FFmpeg initialized successfully!";
            }
            else
            {
                StatusMessage = "Failed to initialize FFmpeg. Please check your internet connection.";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error initializing FFmpeg: {ex.Message}";
        }
        finally
        {
            IsProcessing = false;
        }
    }

    [RelayCommand]
    public async Task SelectVideoFileAsync(object? parameter = null)
    {
        // Get the window from the parameter (passed from the view)
        var window = parameter as Window;
        if (window == null)
        {
            StatusMessage = "No window context available";
            return;
        }

        var filePickerOptions = new FilePickerOpenOptions
        {
            Title = "Select Video File",
            AllowMultiple = false,
            FileTypeFilter = new[] {
                new FilePickerFileType("Video Files")
                {
                    Patterns = new[] { "*.mp4", "*.avi", "*.mov", "*.mkv", "*.wmv", "*.flv", "*.webm" }
                },
                new FilePickerFileType("All Files")
                {
                    Patterns = new[] { "*" }
                }
            }
        };

        var result = await window.StorageProvider.OpenFilePickerAsync(filePickerOptions);

        if (result != null && result.Count > 0)
        {
            var file = result[0];
            var filePath = file.Path.LocalPath;

            SelectedVideoFile = new VideoFile
            {
                FilePath = filePath,
                FileName = file.Name,
                FileSize = (long)(await file.GetBasicPropertiesAsync()).Size,
                FileExtension = Path.GetExtension(filePath),
                IsProcessed = false
            };

            StatusMessage = $"Selected: {SelectedVideoFile.FileName}";
            CurrentRotation = 0;
        }
    }

    [RelayCommand]
    public void RotateClockwise()
    {
        CurrentRotation = (CurrentRotation + 90) % 360;
        StatusMessage = $"Rotation set to {CurrentRotation}°";
    }

    [RelayCommand]
    public void RotateCounterClockwise()
    {
        CurrentRotation = (CurrentRotation - 90 + 360) % 360;
        StatusMessage = $"Rotation set to {CurrentRotation}°";
    }

    [RelayCommand]
    public void ResetRotation()
    {
        CurrentRotation = 0;
        StatusMessage = "Rotation reset to 0°";
    }

    [RelayCommand]
    public async Task ProcessVideoAsync()
    {
        if (SelectedVideoFile == null)
        {
            StatusMessage = "Please select a video file first.";
            return;
        }

        if (CurrentRotation == 0)
        {
            StatusMessage = "No rotation selected. Use rotation buttons to set angle.";
            return;
        }

        IsProcessing = true;
        Progress = 0;
        StatusMessage = "Processing video...";

        try
        {
            var progress = new Progress<double>(value => Progress = value);
            var outputPath = await _videoRotationService.RotateVideoAsync(
                SelectedVideoFile.FilePath,
                CurrentRotation,
                progress
            );

            SelectedVideoFile.ProcessedFilePath = outputPath;
            SelectedVideoFile.IsProcessed = true;
            StatusMessage = "Video processed successfully!";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error processing video: {ex.Message}";
        }
        finally
        {
            IsProcessing = false;
        }
    }

    [RelayCommand]
    public void OpenOutputFolder()
    {
        if (SelectedVideoFile?.ProcessedFilePath != null)
        {
            var outputFolder = Path.GetDirectoryName(SelectedVideoFile.ProcessedFilePath);
            if (outputFolder != null)
            {
                try
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = outputFolder,
                        UseShellExecute = true
                    });
                }
                catch
                {
                    // Handle different OS-specific folder opening
                    if (OperatingSystem.IsWindows())
                    {
                        System.Diagnostics.Process.Start("explorer", outputFolder);
                    }
                    else if (OperatingSystem.IsLinux())
                    {
                        System.Diagnostics.Process.Start("xdg-open", outputFolder);
                    }
                    else if (OperatingSystem.IsMacOS())
                    {
                        System.Diagnostics.Process.Start("open", outputFolder);
                    }
                }
            }
        }
    }

    [RelayCommand]
    public void OpenProcessedVideo()
    {
        if (SelectedVideoFile?.ProcessedFilePath != null && File.Exists(SelectedVideoFile.ProcessedFilePath))
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = SelectedVideoFile.ProcessedFilePath,
                    UseShellExecute = true
                });
            }
            catch
            {
                // Handle different OS-specific file opening
                if (OperatingSystem.IsWindows())
                {
                    System.Diagnostics.Process.Start("explorer", SelectedVideoFile.ProcessedFilePath);
                }
                else if (OperatingSystem.IsLinux())
                {
                    System.Diagnostics.Process.Start("xdg-open", SelectedVideoFile.ProcessedFilePath);
                }
                else if (OperatingSystem.IsMacOS())
                {
                    System.Diagnostics.Process.Start("open", SelectedVideoFile.ProcessedFilePath);
                }
            }
        }
    }
}
