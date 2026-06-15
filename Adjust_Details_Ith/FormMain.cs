using MetroSet_UI.Forms;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace Adjust_Details_Ith
{
    public partial class FormMain : MetroSetForm
    {
        private DataSet ds_ith;

        public FormMain()
        {
            InitializeComponent();
            ResetActionButtons();
        }

        private void txtItemCode_TextChanged(object sender, EventArgs e)
        {
            dgv1.DataSource = null;
            lblSum.Text = "-";
            ResetActionButtons();
        }

        private void btnSearch_Click(object sender, EventArgs e)
        {
            selectData();
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            if (GetIthTable()?.Rows.Count > 0)
            {
                calData();
                btnUpdate.Enabled = true;
                btnUpdate.BackColor = Color.GreenYellow;
            }
        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            if (GetIthTable()?.Rows.Count > 0)
            {
                UpdateData();
            }
        }

        // --- 1. ฟังก์ชันค้นหาข้อมูล ---
        public void selectData()
        {
            if (string.IsNullOrWhiteSpace(txtItemCode.Text))
            {
                MessageBox.Show("กรุณากรอก Item Code !!!", "แจ้งเตือน", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                lblSum.Text = "-";
                ResetActionButtons();
                return;
            }

            try
            {
                ResetActionButtons();

                using (SqlConnection conn = new SqlConnection(DBConnect.strConn))
                {
                    string strSql = @"
                        SELECT iprod AS 'Product_ID', tdno AS 'ID', seqno AS 'Seqno',
                               ISNULL(iiss, 0) AS 'Iss', ISNULL(irct, 0) AS 'Rcv', ISNULL(iadj, 0) AS 'Adj',
                               ISNULL(prevbal, 0) AS 'Prev_Bal', ISNULL(ibal, 0) AS 'Bal',
                               ISNULL(pbaliim, 0) AS 'P_Baliim', ISNULL(ibaliim, 0) AS 'I_Baliim',
                               ISNULL(pbaliwi, 0) AS 'P_Paliwi', ISNULL(ibaliwi, 0) AS 'I_Baliwi'
                        FROM ith
                        WHERE iprod = @iprod
                        ORDER BY tdno, seqno";

                    using (SqlCommand cmd = new SqlCommand(strSql, conn))
                    {
                        cmd.Parameters.AddWithValue("@iprod", txtItemCode.Text.Trim());

                        using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                        {
                            ds_ith = new DataSet();
                            da.Fill(ds_ith, "ith");

                            DataTable table = GetIthTable();
                            dgv1.DataSource = table;
                            DisableGridSorting();

                            int rowCount = table?.Rows.Count ?? 0;
                            lblSum.Text = rowCount.ToString();

                            if (rowCount > 0)
                            {
                                btnEdit.Enabled = true;
                                btnEdit.BackColor = Color.GreenYellow;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading data: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // --- 2. ฟังก์ชันคำนวณยอดยกมา / คงเหลือ ---
        public void calData()
        {
            try
            {
                DataTable table = GetIthTable();
                if (table == null || table.Rows.Count == 0)
                {
                    return;
                }

                decimal ibal = 0m;
                decimal ibaliim = 0m;

                for (int i = 0; i < table.Rows.Count; i++)
                {
                    DataRow row = table.Rows[i];

                    decimal rcv = ToDecimal(row["Rcv"]);
                    decimal iss = ToDecimal(row["Iss"]);
                    decimal adj = ToDecimal(row["Adj"]);

                    row["Prev_Bal"] = ibal;
                    row["P_Baliim"] = ibaliim;
                    row["Bal"] = i == 0 ? rcv : ibal + rcv - iss;

                    decimal pBaliim = ToDecimal(row["P_Baliim"]);
                    decimal calculatedIBaliim = pBaliim + rcv - iss + adj;

                    row["I_Baliim"] = calculatedIBaliim;
                    row["P_Paliwi"] = pBaliim;
                    row["I_Baliwi"] = calculatedIBaliim;

                    ibal = ToDecimal(row["Bal"]);
                    ibaliim = calculatedIBaliim;
                }

                dgv1.Refresh();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error calculating data: " + ex.Message, "Error");
            }
        }

        // --- 3. ฟังก์ชันอัปเดตข้อมูล ---
        public void UpdateData()
        {
            DataTable table = GetIthTable();
            if (table == null || table.Rows.Count == 0)
            {
                return;
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(DBConnect.strConn))
                {
                    conn.Open();
                    using (SqlTransaction trans = conn.BeginTransaction())
                    {
                        try
                        {
                            string strSql = @"
                                UPDATE ith
                                SET pbaliim = @pbaliim,
                                    ibaliim = @ibaliim,
                                    pbaliwi = @pbaliwi,
                                    ibaliwi = @ibaliwi,
                                    prevbal = @prevbal,
                                    ibal = @ibal
                                WHERE iprod = @iprod
                                  AND tdno = @tdno
                                  AND seqno = @seqno";

                            using (SqlCommand cmd = new SqlCommand(strSql, conn, trans))
                            {
                                cmd.Parameters.Add("@pbaliim", SqlDbType.Decimal);
                                cmd.Parameters.Add("@ibaliim", SqlDbType.Decimal);
                                cmd.Parameters.Add("@pbaliwi", SqlDbType.Decimal);
                                cmd.Parameters.Add("@ibaliwi", SqlDbType.Decimal);
                                cmd.Parameters.Add("@prevbal", SqlDbType.Decimal);
                                cmd.Parameters.Add("@ibal", SqlDbType.Decimal);
                                cmd.Parameters.Add("@iprod", SqlDbType.VarChar);
                                cmd.Parameters.Add("@tdno", SqlDbType.VarChar);
                                cmd.Parameters.Add("@seqno", SqlDbType.BigInt);

                                foreach (DataRow row in table.Rows)
                                {
                                    cmd.Parameters["@pbaliim"].Value = ToDecimal(row["P_Baliim"]);
                                    cmd.Parameters["@ibaliim"].Value = ToDecimal(row["I_Baliim"]);
                                    cmd.Parameters["@pbaliwi"].Value = ToDecimal(row["P_Paliwi"]);
                                    cmd.Parameters["@ibaliwi"].Value = ToDecimal(row["I_Baliwi"]);
                                    cmd.Parameters["@prevbal"].Value = ToDecimal(row["Prev_Bal"]);
                                    cmd.Parameters["@ibal"].Value = ToDecimal(row["Bal"]);
                                    cmd.Parameters["@iprod"].Value = Convert.ToString(row["Product_ID"]) ?? string.Empty;
                                    cmd.Parameters["@tdno"].Value = Convert.ToString(row["ID"]) ?? string.Empty;
                                    cmd.Parameters["@seqno"].Value = ToInt64(row["Seqno"]);

                                    int affectedRows = cmd.ExecuteNonQuery();
                                    if (affectedRows != 1)
                                    {
                                        throw new InvalidOperationException(
                                            $"อัปเดตข้อมูลไม่สำเร็จสำหรับ Product_ID={cmd.Parameters["@iprod"].Value}, ID={cmd.Parameters["@tdno"].Value}, Seqno={cmd.Parameters["@seqno"].Value} (rows affected = {affectedRows})");
                                    }
                                }
                            }

                            trans.Commit();
                            btnUpdate.Enabled = false;
                            btnUpdate.BackColor = Color.White;
                            MessageBox.Show("Update เรียบร้อย", "สำเร็จ", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                        catch (Exception ex)
                        {
                            trans.Rollback();
                            throw new Exception("Transaction Failed: " + ex.Message);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("เกิดข้อผิดพลาดในการ Update: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private DataTable GetIthTable()
        {
            return ds_ith?.Tables["ith"];
        }

        private void DisableGridSorting()
        {
            foreach (DataGridViewColumn column in dgv1.Columns)
            {
                column.SortMode = DataGridViewColumnSortMode.NotSortable;
            }
        }

        private void ResetActionButtons()
        {
            btnEdit.Enabled = false;
            btnUpdate.Enabled = false;
            btnEdit.BackColor = Color.White;
            btnUpdate.BackColor = Color.White;
        }

        private static decimal ToDecimal(object value)
        {
            return value == null || value == DBNull.Value ? 0m : Convert.ToDecimal(value);
        }

        private static long ToInt64(object value)
        {
            return value == null || value == DBNull.Value ? 0L : Convert.ToInt64(value);
        }
    }
}
