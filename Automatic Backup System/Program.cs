using System;
using System.IO;
using System.Threading.Tasks;
using Automatic_Backup_System.Services;

namespace Automatic_Backup_System
{
    class Program
    {
        static async Task Main(string[] args)
        {
            string sourcePath = @"C:\Logs";
            string backupPath = @"E:\Backups";

            FolderScannerService folderScanner = new FolderScannerService();
            FileScannerService fileScanner = new FileScannerService();

            BackupWorkerService copyWorker =
                new BackupWorkerService(sourcePath, backupPath);

            Console.WriteLine("Automatic Backup System Started...");
            Console.WriteLine($"Watching: {sourcePath}");
            Console.WriteLine($"Backing up to: {backupPath}");
            Console.WriteLine("-----------------------------------");

            try
            {
                Console.WriteLine($"Backup cycle started at {DateTime.Now}");

                int rootDirectoryId = folderScanner.CreateFolder(sourcePath);

                ScanDirectoryRecursive(
                    sourcePath,
                    rootDirectoryId,
                    folderScanner,
                    fileScanner
                );

                copyWorker.ProcessPendingFiles();

                Console.WriteLine($"Backup cycle completed at {DateTime.Now}");
            }
            catch (Exception ex)
            {
                Console.WriteLine("ERROR: " + ex.Message);
            }

            Console.WriteLine("Backup completed. Program will now exit.");
        }

        private static void ScanDirectoryRecursive(
            string currentPath,
            int parentDirectoryId,
            FolderScannerService folderScanner,
            FileScannerService fileScanner
        )
        {
            foreach (string file in Directory.GetFiles(currentPath))
            {
                fileScanner.CreateFile(file, parentDirectoryId);
            }

            foreach (string directory in Directory.GetDirectories(currentPath))
            {
                int directoryId = folderScanner.CreateFolder(directory, parentDirectoryId);
                ScanDirectoryRecursive(directory, directoryId, folderScanner, fileScanner);
            }
        }
    }
}
