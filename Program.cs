using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace FolderCopySimulator
{
    class Program
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("=== Folder Copy Simulator ===");
            Console.WriteLine();

            // Get source and destination paths
            string sourcePath = GetInputPath("Enter source folder path: ");
            string destinationPath = GetInputPath("Enter destination folder path: ");

            if (!Directory.Exists(sourcePath))
            {
                Console.WriteLine("Error: Source folder does not exist!");
                return;
            }

            // Create destination directory if it doesn't exist
            if (!Directory.Exists(destinationPath))
            {
                try
                {
                    Directory.CreateDirectory(destinationPath);
                    Console.WriteLine($"Created destination directory: {destinationPath}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error creating destination directory: {ex.Message}");
                    return;
                }
            }

            // Confirm overwrite if destination exists
            if (Directory.GetFiles(destinationPath).Length > 0 || Directory.GetDirectories(destinationPath).Length > 0)
            {
                Console.Write("Destination folder is not empty. Overwrite? (y/n): ");
                var response = Console.ReadLine()?.ToLower();
                if (response != "y" && response != "yes")
                {
                    Console.WriteLine("Operation cancelled.");
                    return;
                }
            }

            // Start the copy operation
            Console.WriteLine($"\nCopying from: {sourcePath}");
            Console.WriteLine($"Copying to: {destinationPath}");
            Console.WriteLine();

            try
            {
                var copyService = new FolderCopyService();
                await copyService.CopyFolderAsync(sourcePath, destinationPath);

                Console.WriteLine("\n✅ Copy operation completed successfully!");
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine("\n❌ Copy operation was cancelled.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n❌ Error during copy operation: {ex.Message}");
            }

            Console.WriteLine("\nPress any key to exit...");
            Console.ReadKey();
        }

        static string GetInputPath(string prompt)
        {
            string path;
            do
            {
                Console.Write(prompt);
                path = Console.ReadLine()?.Trim() ?? "";
            } while (string.IsNullOrWhiteSpace(path));

            return path;
        }
    }
}