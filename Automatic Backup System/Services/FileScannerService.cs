using System;
using System.IO;
using Microsoft.Data.SqlClient;
using System.Data;

namespace Automatic_Backup_System.Services
{
    public class FileScannerService
    {
        //public void CreateFile(string filePath, int directoryId)
        //{
        //    FileInfo fileInfo = new FileInfo(filePath);

        //    using (SqlConnection connection = DbConnection.GetConnection())
        //    using (SqlCommand command = new SqlCommand(
        //        @"IF NOT EXISTS (
        //            SELECT 1 FROM FileBackup WHERE OriginalLocation = @OriginalLocation
        //          )
        //          BEGIN
        //              EXEC usp_BackupManager
        //                   @Target = 'FILE',
        //                   @Action = 'INSERT',
        //                   @FileName = @FileName,
        //                   @OriginalLocation = @OriginalLocation,
        //                   @OriginalName = @OriginalName,
        //                   @OriginalExtension = @OriginalExtension,
        //                   @Created = @Created,
        //                   @DirectoryId = @DirectoryId,
        //                   @CopyStatus = 0
        //          END",
        //        connection))
        //    {
        //        command.CommandType = CommandType.Text;

        //        command.Parameters.AddWithValue("@FileName", fileInfo.Name);
        //        command.Parameters.AddWithValue("@OriginalLocation", filePath);
        //        command.Parameters.AddWithValue("@OriginalName",
        //            Path.GetFileNameWithoutExtension(filePath));
        //        command.Parameters.AddWithValue("@OriginalExtension", fileInfo.Extension);
        //        command.Parameters.AddWithValue("@Created", fileInfo.CreationTimeUtc);
        //        command.Parameters.AddWithValue("@DirectoryId", directoryId);

        //        connection.Open();
        //        command.ExecuteNonQuery();
        //    }
        //}

        public void CreateFile(string filePath, int directoryId)
        {
            FileInfo fileInfo = new FileInfo(filePath);

            using (SqlConnection connection = DbConnection.GetConnection())
            using (SqlCommand command = new SqlCommand(
                @"IF NOT EXISTS (
            SELECT 1 FROM FileBackup WHERE OriginalLocation = @OriginalLocation
          )
          BEGIN
              EXEC usp_BackupManager
                   @Target = 'FILE',
                   @Action = 'INSERT',
                   @FileName = @FileName,
                   @OriginalLocation = @OriginalLocation,
                   @OriginalName = @OriginalName,
                   @OriginalExtension = @OriginalExtension,
                   @Created = @Created,
                   @Modified = @Modified,     
                   @LastAccess = @LastAccess,
                   @Size = @Size,
                   @CopyStatus = 0,
                   @DirectoryId = @DirectoryId
          END",
                connection))
            {
                command.CommandType = CommandType.Text;

                command.Parameters.AddWithValue("@FileName", fileInfo.Name);
                command.Parameters.AddWithValue("@OriginalLocation", filePath);
                command.Parameters.AddWithValue("@OriginalName",
                    Path.GetFileNameWithoutExtension(filePath));
                command.Parameters.AddWithValue("@OriginalExtension", fileInfo.Extension);

                command.Parameters.AddWithValue("@Created", fileInfo.CreationTimeUtc);
                command.Parameters.AddWithValue("@Modified", fileInfo.LastWriteTimeUtc); 
                command.Parameters.AddWithValue("@LastAccess", fileInfo.LastAccessTimeUtc);
                command.Parameters.AddWithValue("@Size", fileInfo.Length);

                command.Parameters.AddWithValue("@DirectoryId", directoryId);

                connection.Open();
                command.ExecuteNonQuery();
            }
        }

    }
}
