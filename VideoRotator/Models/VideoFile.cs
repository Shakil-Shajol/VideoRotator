namespace VideoRotator.Models
{
    public class VideoFile
    {
        #region Public Properties

        public string FilePath { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public long FileSize { get; set; }
        public string FileExtension { get; set; } = string.Empty;
        public bool IsProcessed { get; set; }
        public string ProcessedFilePath { get; set; } = string.Empty;

        #endregion Public Properties
    }
}
