using System;
using System.Collections.Generic;
using System.Text;

namespace Automatic_Backup_System.Enums
{
    public class CopyStatus
    {
        public enum CopyStatuses
        {
            ToPreocess = 1,
            InProcess = 2,
            Error = 3,
            Completed = 5
        }
    }
}
