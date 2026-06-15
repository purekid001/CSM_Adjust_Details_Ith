using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Adjust_Details_Ith
{
    internal static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // --- เรียกโหลด DSN ตรงนี้ ---
            bool isConfigLoaded = DBConnect.LoadConfigFromDSN();

            // ตรวจสอบว่าโหลดสำเร็จไหมก่อนเปิด Form
            if (!isConfigLoaded || string.IsNullOrWhiteSpace(DBConnect.strConn))
            {
                MessageBox.Show("ไม่สามารถโหลดค่าเชื่อมต่อฐานข้อมูลได้ โปรแกรมจะปิดตัวลง",
                                "Configuration Error", MessageBoxButtons.OK, MessageBoxIcon.Stop);
                return;
            }

            Application.Run(new FormMain());
        }
    }
}
