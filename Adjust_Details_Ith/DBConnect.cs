using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Windows.Forms;

namespace Adjust_Details_Ith
{
    internal class DBConnect
    {
        // ใช้ Path บน Network ตามที่คุณกำหนด
        private static readonly string dsnPath = @"\\192.168.2.3\mfood\Add_on\Program\mfood_csm.dsn";

        public static string strConn { get; private set; }
        public static string strConn_Hr { get; private set; } // เพิ่มเผื่อไว้สำหรับงาน HR

        public static bool LoadConfigFromDSN()
        {
            try
            {
                strConn = string.Empty;
                strConn_Hr = string.Empty;

                if (!File.Exists(dsnPath))
                {
                    MessageBox.Show($"ไม่พบไฟล์ตั้งค่าใน Network:\n{dsnPath}\n\nกรุณาตรวจสอบการเชื่อมต่อวง LAN",
                                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                }

                // อ่านไฟล์และทำ Dictionary แบบ Case-Insensitive (กันเหนียวเรื่องตัวพิมพ์เล็ก-ใหญ่)
                var dsnData = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

                foreach (var line in File.ReadAllLines(dsnPath))
                {
                    if (string.IsNullOrWhiteSpace(line) || !line.Contains("="))
                    {
                        continue;
                    }

                    var parts = line.Split(new[] { '=' }, 2);
                    if (parts.Length == 2)
                    {
                        string key = parts[0].Trim();
                        string value = parts[1].Trim();
                        if (!dsnData.ContainsKey(key))
                        {
                            dsnData.Add(key, value);
                        }
                    }
                }

                string server = dsnData.ContainsKey("SERVER") ? dsnData["SERVER"] : (dsnData.ContainsKey("ADDRESS") ? dsnData["ADDRESS"] : "");
                string db = dsnData.ContainsKey("DATABASE") ? dsnData["DATABASE"] : "";
                string user = dsnData.ContainsKey("UID") ? dsnData["UID"] : "";
                string pass = dsnData.ContainsKey("PWD") ? dsnData["PWD"] : "";

                if (string.IsNullOrWhiteSpace(server) ||
                    string.IsNullOrWhiteSpace(db) ||
                    string.IsNullOrWhiteSpace(user) ||
                    string.IsNullOrWhiteSpace(pass))
                {
                    MessageBox.Show("ข้อมูลในไฟล์ DSN ไม่ครบถ้วน กรุณาตรวจสอบค่า SERVER, DATABASE, UID และ PWD",
                                    "Configuration Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                }

                var builder = new SqlConnectionStringBuilder
                {
                    DataSource = server,
                    InitialCatalog = db,
                    UserID = user,
                    Password = pass,
                    ConnectTimeout = 20,
                    MaxPoolSize = 100,
                    TrustServerCertificate = true
                };

                strConn = builder.ConnectionString;

                // ถ้ามี DB HR อยู่ใน Server เดียวกัน แต่อยากแยก Connection (หรือแก้ตามจริง)
                var hrBuilder = new SqlConnectionStringBuilder(strConn)
                {
                    InitialCatalog = "HR_DATABASE"
                };
                strConn_Hr = hrBuilder.ConnectionString;

                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("เกิดข้อผิดพลาดในการอ่านไฟล์ DSN:\n" + ex.Message);
                return false;
            }
        }
    }
}
