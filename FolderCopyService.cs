using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace FolderCopySimulator
{
    public class FolderCopyService
    {
        private long _totalFiles;
        private long _copiedFiles;
        private long _totalBytes;
        private long _copiedBytes;
        private readonly CancellationTokenSource _cancellationTokenSource;

        public FolderCopyService()
        {
            _cancellationTokenSource = new CancellationTokenSource();
        }

        public async Task CopyFolderAsync(string sourcePath, string destinationPath)
        {
            Console.CancelKeyPress += (sender, e) =>
            {
                e.Cancel = true;
                _cancellationTokenSource.Cancel();
                Console.WriteLine("\nCancellation requested...");
            };

            // First, scan to get total files and size
            Console.WriteLine("Scanning folder...");
            var scanResult = ScanFolder(sourcePath);
            _totalFiles = scanResult.FileCount;
            _totalBytes = scanResult.TotalSize;

            Console.WriteLine($"Found {_totalFiles} files ({FormatFileSize(_totalBytes)})");
            Console.WriteLine();

            // Start the copy operation
            await CopyFolderRecursiveAsync(sourcePath, destinationPath, _cancellationTokenSource.Token);
        }

        private (long FileCount, long TotalSize) ScanFolder(string path)
        {
            long fileCount = 0;
            long totalSize = 0;

            try
            {
                // Count files in current directory
                var files = Directory.GetFiles(path);
                fileCount += files.Length;

                // Calculate total size without using FileInfo in a using statement
                foreach (var file in files)
                {
                    var fileInfo = new FileInfo(file);
                    totalSize += fileInfo.Length;
                }

                // Recursively count files in subdirectories
                foreach (var directory in Directory.GetDirectories(path))
                {
                    var result = ScanFolder(directory);
                    fileCount += result.FileCount;
                    totalSize += result.TotalSize;
                }
            }
            catch (UnauthorizedAccessException)
            {
                Console.WriteLine($"Warning: Access denied to scan: {path}");
            }

            return (fileCount, totalSize);
        }

        private async Task CopyFolderRecursiveAsync(string sourcePath, string destinationPath, CancellationToken cancellationToken)
        {
            // Create destination directory
            Directory.CreateDirectory(destinationPath);

            // Copy all files
            var files = Directory.GetFiles(sourcePath);
            foreach (var file in files)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await CopyFileWithProgressAsync(file, Path.Combine(destinationPath, Path.GetFileName(file)), cancellationToken);
            }

            // Copy all subdirectories
            var directories = Directory.GetDirectories(sourcePath);
            foreach (var directory in directories)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var dirName = Path.GetFileName(directory);
                await CopyFolderRecursiveAsync(
                    directory,
                    Path.Combine(destinationPath, dirName),
                    cancellationToken
                );
            }
        }

        private async Task CopyFileWithProgressAsync(string sourceFile, string destFile, CancellationToken cancellationToken)
        {
            var fileInfo = new FileInfo(sourceFile);
            var fileSize = fileInfo.Length;

            FileStream sourceStream = null;
            FileStream destStream = null;

            try
            {
                sourceStream = new FileStream(sourceFile, FileMode.Open, FileAccess.Read);
                destStream = new FileStream(destFile, FileMode.Create, FileAccess.Write);

                var buffer = new byte[81920]; // 80KB buffer
                int bytesRead;
                long totalBytesRead = 0;

                while ((bytesRead = await sourceStream.ReadAsync(buffer, 0, buffer.Length, cancellationToken)) > 0)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    await destStream.WriteAsync(buffer, 0, bytesRead, cancellationToken);
                    totalBytesRead += bytesRead;

                    // Update progress
                    Interlocked.Add(ref _copiedBytes, bytesRead);
                    UpdateProgressDisplay(sourceFile, totalBytesRead, fileSize);
                }

                // File completed
                Interlocked.Increment(ref _copiedFiles);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\nError copying {sourceFile}: {ex.Message}");
                throw;
            }
            finally
            {
                // Manual disposal for C# 7.3 compatibility
                if (sourceStream != null)
                {
                    sourceStream.Dispose();
                }
                if (destStream != null)
                {
                    destStream.Dispose();
                }
            }
        }

        private void UpdateProgressDisplay(string currentFile, long currentFileBytes, long currentFileSize)
        {
            var copiedFiles = _copiedFiles;
            var copiedBytes = _copiedBytes;

            var progressPercentage = _totalBytes > 0 ? (double)copiedBytes / _totalBytes * 100 : 0;
            var fileProgressPercentage = currentFileSize > 0 ? (double)currentFileBytes / currentFileSize * 100 : 0;

            // Clear current line and update progress
            Console.Write("\r" + new string(' ', Console.WindowWidth - 1) + "\r");

            var progressBar = GenerateProgressBar(progressPercentage, 20);
            Console.Write($"[{progressBar}] {progressPercentage:F1}% ");
            Console.Write($"({copiedFiles}/{_totalFiles} files) ");
            Console.Write($"{FormatFileSize(copiedBytes)}/{FormatFileSize(_totalBytes)}");

            // Show current file on second line
            Console.Write($"\nCurrent: {Path.GetFileName(currentFile)} [{fileProgressPercentage:F1}%]");

            // Move cursor up one line for the next update
            if (Console.CursorTop > 0)
            {
                Console.SetCursorPosition(0, Console.CursorTop - 1);
            }
        }

        private string GenerateProgressBar(double percentage, int width)
        {
            var progress = (int)(percentage / 100 * width);
            progress = Math.Min(progress, width); // Ensure we don't exceed width
            var bar = new string('█', progress) + new string('░', width - progress);
            return bar;
        }

        private string FormatFileSize(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB" };
            int order = 0;
            double len = bytes;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len /= 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }
    }
}