using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;

namespace Automatic_Backup_System.Services
{
    public class BackupWorkerService
    {
        private readonly string SourceRoot;
        private readonly string BackupRoot;

        private readonly Dictionary<string, int> _directoryCache = new(StringComparer.OrdinalIgnoreCase);

        public BackupWorkerService(string sourceRoot, string backupRoot)
        {
            SourceRoot = sourceRoot;
            BackupRoot = backupRoot;
        }

        public void ProcessPendingFiles()
        {
            if (!Directory.Exists(SourceRoot)) return;

            // 1️⃣ Scan physical files
            string[] filesOnDisk = Directory.GetFiles(SourceRoot, "*.*", SearchOption.AllDirectories);

            // 2️⃣ Load history to check for modifications
            var backupHistory = GetBackupHistory();
            List<string> changedFiles = new();

            foreach (var filePath in filesOnDisk)
            {
                DateTime currentModified = File.GetLastWriteTimeUtc(filePath);

                if (!backupHistory.TryGetValue(filePath.ToLower(), out DateTime lastBackupedTime) ||
                    currentModified > lastBackupedTime.AddSeconds(2))
                {
                    changedFiles.Add(filePath);
                }
            }

            if (changedFiles.Count == 0) return;

            int snapshotId = GetNextSnapshotId();
            string snapshotRoot = Path.Combine(BackupRoot, snapshotId.ToString());
            Directory.CreateDirectory(snapshotRoot);

            foreach (var filePath in changedFiles)
            {
                int actualDirectoryId = EnsureDirectoryInDb(Path.GetDirectoryName(filePath));

                BackupSingleFile(filePath, actualDirectoryId, snapshotRoot);
            }
        }

        private int EnsureDirectoryInDb(string directoryPath)
        {
            if (_directoryCache.TryGetValue(directoryPath, out int cachedId))
                return cachedId;

            using (SqlConnection connection = DbConnection.GetConnection())
            {
                connection.Open();

                using (SqlCommand selectCmd = new SqlCommand(
                    "SELECT DirectoryId FROM FolderBackup WHERE DirectoryFullPath = @Path", connection))
                {
                    selectCmd.Parameters.AddWithValue("@Path", directoryPath);
                    object result = selectCmd.ExecuteScalar();
                    if (result != null)
                    {
                        int id = Convert.ToInt32(result);
                        _directoryCache[directoryPath] = id;
                        return id;
                    }
                }

                using (SqlCommand insertCmd = new SqlCommand("usp_BackupManager", connection))
                {
                    insertCmd.CommandType = CommandType.StoredProcedure;
                    insertCmd.Parameters.AddWithValue("@Target", "FOLDER");
                    insertCmd.Parameters.AddWithValue("@Action", "INSERT");
                    insertCmd.Parameters.AddWithValue("@DirectoryFullPath", directoryPath);
                    insertCmd.Parameters.AddWithValue("@DirectoryName", Path.GetFileName(directoryPath));

                    // Add dates for the folder record
                    DirectoryInfo di = new DirectoryInfo(directoryPath);
                    insertCmd.Parameters.AddWithValue("@FolderCreated", di.CreationTimeUtc);
                    insertCmd.Parameters.AddWithValue("@FolderModified", di.LastWriteTimeUtc);
                    insertCmd.Parameters.AddWithValue("@FolderLastAccess", di.LastAccessTimeUtc);

                    // ExecuteScalar captures the SCOPE_IDENTITY() from the SP
                    object newId = insertCmd.ExecuteScalar();
                    int id = Convert.ToInt32(newId);
                    _directoryCache[directoryPath] = id;
                    return id;
                }
            }
        }

        private Dictionary<string, DateTime> GetBackupHistory()
        {
            var history = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
            using (SqlConnection connection = DbConnection.GetConnection())
            using (SqlCommand command = new SqlCommand(
                @"SELECT OriginalLocation, MAX(Modified) 
                  FROM FileBackup 
                  WHERE CopyStatus = 5 
                  GROUP BY OriginalLocation", connection))
            {
                connection.Open();
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        history[reader.GetString(0)] = reader.GetDateTime(1);
                    }
                }
            }
            return history;
        }

        private void BackupSingleFile(string sourceFilePath, int directoryId, string snapshotRoot)
        {
            try
            {
                FileInfo info = new FileInfo(sourceFilePath);
                string relativePath = Path.GetRelativePath(SourceRoot, sourceFilePath);
                string relativeDir = Path.GetDirectoryName(relativePath);

                int newFileId = GetNextFileId();
                string destDir = Path.Combine(snapshotRoot, relativeDir ?? "");
                Directory.CreateDirectory(destDir);

                string destPath = Path.Combine(destDir, newFileId + info.Extension);
                File.Copy(sourceFilePath, destPath, true);

                InsertFileRecord(sourceFilePath, directoryId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Backup failed for {sourceFilePath}: {ex.Message}");
            }
        }

        private void InsertFileRecord(string sourcePath, int directoryId)
        {
            FileInfo info = new FileInfo(sourcePath);
            using (SqlConnection connection = DbConnection.GetConnection())
            using (SqlCommand command = new SqlCommand("usp_BackupManager", connection))
            {
                command.CommandType = CommandType.StoredProcedure;
                command.Parameters.AddWithValue("@Target", "FILE");
                command.Parameters.AddWithValue("@Action", "INSERT");
                command.Parameters.AddWithValue("@FileName", info.Name);
                command.Parameters.AddWithValue("@OriginalLocation", sourcePath);
                command.Parameters.AddWithValue("@OriginalName", Path.GetFileNameWithoutExtension(sourcePath));
                command.Parameters.AddWithValue("@OriginalExtension", info.Extension);
                command.Parameters.AddWithValue("@Created", info.CreationTimeUtc);
                command.Parameters.AddWithValue("@Modified", info.LastWriteTimeUtc);
                command.Parameters.AddWithValue("@LastAccess", info.LastAccessTimeUtc);
                command.Parameters.AddWithValue("@Size", info.Length);
                command.Parameters.AddWithValue("@CopyStatus", 5);
                command.Parameters.AddWithValue("@RetryCount", 0);
                command.Parameters.AddWithValue("@DirectoryId", directoryId);

                connection.Open();
                command.ExecuteNonQuery();
            }
        }

        private int GetNextSnapshotId()
        {
            if (!Directory.Exists(BackupRoot)) Directory.CreateDirectory(BackupRoot);
            var dirs = Directory.GetDirectories(BackupRoot);
            if (dirs.Length == 0) return 1;
            return dirs.Select(d => int.TryParse(Path.GetFileName(d), out int id) ? id : 0).Max() + 1;
        }

        private int GetNextFileId()
        {
            using (SqlConnection connection = DbConnection.GetConnection())
            using (SqlCommand command = new SqlCommand("SELECT ISNULL(MAX(FileId),0) + 1 FROM FileBackup", connection))
            {
                connection.Open();
                return Convert.ToInt32(command.ExecuteScalar());
            }
        }
    }
}