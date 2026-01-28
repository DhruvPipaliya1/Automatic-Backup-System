using System;
using System.Data;
using System.IO;
using Microsoft.Data.SqlClient;

namespace Automatic_Backup_System.Services
{
    public class FolderScannerService
    {
        public int CreateFolder(string folderPath, int? parentDirectoryId = null)
        {
            DirectoryInfo directoryInfo = new DirectoryInfo(folderPath);

            SqlConnection connection = null;
            SqlCommand command = null;
            try
            {
                connection = DbConnection.GetConnection();
                command = new SqlCommand("usp_BackupManager", connection);
                connection.Open();
                command.CommandType = CommandType.StoredProcedure;

                command.Parameters.AddWithValue("@Target", "FOLDER");
                command.Parameters.AddWithValue("@Action", "INSERT");

                command.Parameters.AddWithValue("@DirectoryFullPath", folderPath);
                command.Parameters.AddWithValue("@DirectoryName", directoryInfo.Name);

                command.Parameters.AddWithValue("@FolderCreated", directoryInfo.CreationTime);
                command.Parameters.AddWithValue("@FolderModified", directoryInfo.LastWriteTime);
                command.Parameters.AddWithValue("@FolderLastAccess", directoryInfo.LastAccessTime);

                command.Parameters.AddWithValue("@WatchStatus", 1);
                command.Parameters.AddWithValue("@ParentDirectoryId", parentDirectoryId ?? (object)DBNull.Value);

                command.ExecuteNonQuery();
                return GetDirectoryIdByPath(folderPath);
            }
            catch(Exception ex)
            {
                Console.WriteLine("Error in Create Folder: " + ex.Message);
            }
            finally
            {
                if(command != null)
                {
                    command.Dispose();
                }
                else if(connection != null)
                {
                    connection.Close();
                    connection.Dispose();
                }
            }
            return -1;
        }

        //public void UpdateFolder(int directoryId, string folderPath)
        //{
        //    DirectoryInfo directoryInfo = new DirectoryInfo(folderPath);

        //    SqlConnection connection = null;
        //    SqlCommand command = null;

        //    try
        //    {
        //        connection = DbConnection.GetConnection();
        //        command = new SqlCommand("usp_BackupManager", connection);
        //        command.CommandType = CommandType.StoredProcedure;

        //        command.Parameters.AddWithValue("@Target", "FOLDER");
        //        command.Parameters.AddWithValue("@Action", "UPDATE");

        //        command.Parameters.AddWithValue("@DirectoryId", directoryId);
        //        command.Parameters.AddWithValue("@FolderModified", directoryInfo.LastWriteTime);
        //        command.Parameters.AddWithValue("@FolderLastAccess", directoryInfo.LastAccessTime);

        //        connection.Open();
        //        command.ExecuteNonQuery();
        //    }
        //    catch(Exception ex)
        //    {
        //        Console.WriteLine("Update Folder Error: " + ex.Message);
        //    }
        //    finally
        //    {
        //        if(command != null)
        //        {
        //            command.Dispose();
        //        }
        //        else if(connection != null)
        //        {
        //            connection.Close();
        //            connection.Dispose();
        //        }
        //    }
            
        //}

        private int GetDirectoryIdByPath(string folderPath)
        {
            SqlConnection connection = null;
            SqlCommand command = null;
            try
            {
                connection = DbConnection.GetConnection();
                command = new SqlCommand(
                "SELECT DirectoryId FROM FolderBackup WHERE DirectoryFullPath = @Path",
                connection);
                connection.Open();

                command.Parameters.AddWithValue("@Path", folderPath);

                return Convert.ToInt32(command.ExecuteScalar());
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error in Get Directory Id By Path: " + ex.Message);
            }
            finally
            {
                if(command != null)
                {
                    command.Dispose();
                }
                else if(connection != null)
                {
                    connection.Close();
                    connection.Dispose();
                }
            }
            return -1;
        }
    }
}