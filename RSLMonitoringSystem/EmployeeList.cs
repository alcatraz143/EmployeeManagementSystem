using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RSLMonitoringSystem
{
    public partial class EmployeeList : Form
    {
        public string SelectedEmployeeID { get; set; }

        DataTable dtEmployees = new DataTable();
        int _totalCount = 0;  // holds unfiltered total for lblRecordCount

        public EmployeeList()
        {
            InitializeComponent();
        }

        private void EmployeeList_Load(object sender, EventArgs e)
        {
            // ─── wire events ─────────────────────────────────────────────────────
            txtSearch.TextChanged += txtSearch_TextChanged;
            txtSearch.Enter += (s, ev) => txtSearch.BackColor = Color.LightYellow;
            txtSearch.Leave += (s, ev) => txtSearch.BackColor = Color.White;
            //btnClearFilters.Click += btnClearFilters_Click;
            //btnOpenRecord.Click += btnOpenRecord_Click;
            //btnClose.Click += (s, ev) => this.Close();
            cmbFilterDepartment.SelectedIndexChanged += ApplyFilters;
            cmbFilterStatus.SelectedIndexChanged += ApplyFilters;
            cmbFilterGender.SelectedIndexChanged += ApplyFilters;

            // ─── rounded panels ──────────────────────────────────────────────────
            MakeRoundedPanel(panelTotalEmployees, 20);
            MakeRoundedPanel(panelRegular, 20);
            MakeRoundedPanel(panelCasualJO, 20);
            MakeRoundedPanel(panelOnLeave, 20);

            changeColorStatus();
            LoadFilterComboBoxes();
            LoadAllEmployees();
        }

        // ─── LOAD FILTER COMBOBOXES ──────────────────────────────────────────────────
        private void LoadFilterComboBoxes()
        {
            // Department filter — pulled live from DB
            using (SqlConnection con = DB.Open())
            {
                SqlDataAdapter da = new SqlDataAdapter(
                    "SELECT DepartmentName FROM departmenttab ORDER BY DepartmentName", con);
                DataTable dt = new DataTable();
                da.Fill(dt);

                cmbFilterDepartment.Items.Clear();
                cmbFilterDepartment.Items.Add("(All Departments)");
                foreach (DataRow row in dt.Rows)
                    cmbFilterDepartment.Items.Add(row["DepartmentName"].ToString());
                cmbFilterDepartment.SelectedIndex = 0;
            }

            // Status filter — fixed list
            cmbFilterStatus.Items.AddRange(new object[] {"(All Status)", "Regular", "Casual", "Job Order", "Contract"});
            cmbFilterStatus.SelectedIndex = 0;

            // Gender filter
            cmbFilterGender.Items.AddRange(new object[] { "(All Gender)", "Male", "Female" });
            cmbFilterGender.SelectedIndex = 0;
        }



        private void LoadAllEmployees()
        {
            using (SqlConnection con = DB.Open())
            {
                //SqlDataAdapter da = new SqlDataAdapter(
                //    "SELECT EmployeeID, LastName, FirstName, MiddleName, Suffix, " +
                //    "Dob, Gender, Phone, Email, " +
                //    "Department, HeadOfDepartment, Role, Location, " +
                //    "EmploymentStatus, CivilStatus, DateHired, " +
                //    "GSIS_No, pagIBIG_No, PhilHealth_No, TIN, " +
                //    "EmergencyContactName, EmergencyContactPhone FROM employeetab", con);

                SqlDataAdapter da = new SqlDataAdapter(
                "SELECT EmployeeID, LastName, FirstName, MiddleName, " +
                "Department, Role, Gender, DateHired, EmploymentStatus " +
                "FROM employeetab", con);

                dtEmployees.Clear();
                da.Fill(dtEmployees);
                _totalCount = dtEmployees.Rows.Count;  // capture total before any filter is applied

                dataGridView1.DataSource = dtEmployees;

                // Rename headers
                dataGridView1.Columns["EmployeeID"].HeaderText = "ID";
                dataGridView1.Columns["LastName"].HeaderText = "Last Name";
                dataGridView1.Columns["FirstName"].HeaderText = "First Name";
                dataGridView1.Columns["MiddleName"].HeaderText = "M.I.";
                dataGridView1.Columns["DateHired"].HeaderText = "Date Hired";
                dataGridView1.Columns["EmploymentStatus"].HeaderText = "Status";

                // Format dates
                dataGridView1.Columns["DateHired"].DefaultCellStyle.Format = "MM/dd/yyyy";


                //if (dataGridView1.Columns.Contains("EmployeeID"))
                //    dataGridView1.Columns["EmployeeID"].HeaderText = "Employee ID";

                ////if (dataGridView1.Columns.Contains("EmployeeName"))
                ////    dataGridView1.Columns["EmployeeName"].HeaderText = "Employee Name";

                //if (dataGridView1.Columns.Contains("LastName"))
                //    dataGridView1.Columns["LastName"].HeaderText = "Last Name";

                //if (dataGridView1.Columns.Contains("FirstName"))
                //    dataGridView1.Columns["FirstName"].HeaderText = "First Name";

                //if (dataGridView1.Columns.Contains("MiddleName"))
                //    dataGridView1.Columns["MiddleName"].HeaderText = "Middle Name";

                //if (dataGridView1.Columns.Contains("Dob"))
                //{
                //    dataGridView1.Columns["Dob"].HeaderText = "Date of Birth";
                //    dataGridView1.Columns["Dob"].DefaultCellStyle.Format = "MM/dd/yyyy";
                //}

                //if (dataGridView1.Columns.Contains("HeadOfDepartment"))
                //    dataGridView1.Columns["HeadOfDepartment"].HeaderText = "Head of Department";

                //if (dataGridView1.Columns.Contains("Location"))
                //    dataGridView1.Columns["Location"].HeaderText = "Location of Work";

                //if (dataGridView1.Columns.Contains("EmploymentStatus"))
                //    dataGridView1.Columns["EmploymentStatus"].HeaderText = "Employment Status";

                //if (dataGridView1.Columns.Contains("CivilStatus"))
                //    dataGridView1.Columns["CivilStatus"].HeaderText = "Civil Status";

                //if (dataGridView1.Columns.Contains("DateHired"))
                //{
                //    dataGridView1.Columns["DateHired"].HeaderText = "Date Hired";
                //    dataGridView1.Columns["DateHired"].DefaultCellStyle.Format = "MM/dd/yyyy";
                //}

                //if (dataGridView1.Columns.Contains("GSIS_No"))
                //    dataGridView1.Columns["GSIS_No"].HeaderText = "GSIS Number";

                //if (dataGridView1.Columns.Contains("pagIBIG_No"))
                //    dataGridView1.Columns["pagIBIG_No"].HeaderText = "Pag-IBIG Number";

                //if (dataGridView1.Columns.Contains("PhilHealth_No"))
                //    dataGridView1.Columns["PhilHealth_No"].HeaderText = "PhilHealth Number";

                //if (dataGridView1.Columns.Contains("EmergencyContactName"))
                //    dataGridView1.Columns["EmergencyContactName"].HeaderText = "Emergency Contact Name";

                //if (dataGridView1.Columns.Contains("EmergencyContactPhone"))
                //    dataGridView1.Columns["EmergencyContactPhone"].HeaderText = "Emergency Contact Phone";

                dataGridView1.ColumnHeadersDefaultCellStyle.BackColor = Color.Red;
                dataGridView1.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
                dataGridView1.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft Sans Serif", 9f, FontStyle.Bold);
                dataGridView1.EnableHeadersVisualStyles = false;  // required or the style won't apply
                dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                dataGridView1.ReadOnly = true;
                dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

                dataGridView1.CurrentCell = null;
                dataGridView1.AllowUserToAddRows = false;
                dataGridView1.ClearSelection();
                
            }

            // Fill summary cards
            FillCards();
            UpdateRecordCount();

        }

        // ─── SUMMARY CARDS ───────────────────────────────────────────────────────────
        private void FillCards()
        {
            int total = GetCount("SELECT COUNT(*) FROM employeetab");
            int regular = GetCount("SELECT COUNT(*) FROM employeetab WHERE EmploymentStatus = 'Regular'");
            int casualJO = GetCount("SELECT COUNT(*) FROM employeetab WHERE EmploymentStatus IN ('Casual','Job Order','Contract')");
            int onLeave = GetCount(
                "SELECT COUNT(*) FROM leavetab " +
                "WHERE Status = 'Approved' " +
                "AND CAST(GETDATE() AS DATE) BETWEEN DateFrom AND DateTo");

            FillCard(panelTotalEmployees, "Total Employees", total);
            FillCard(panelRegular, "Regular", regular);
            FillCard(panelCasualJO, "Casual / Job Order", casualJO);
            FillCard(panelOnLeave, "On Leave Today", onLeave);
        }

        private void FillCard(Panel panel, string title, int count)
        {
            panel.Controls.Clear();

            Label lblTitle = new Label();
            lblTitle.Text = title;
            lblTitle.Font = new Font("Microsoft Sans Serif", 9f);
            lblTitle.ForeColor = Color.White;
            lblTitle.Location = new Point(10, 8);
            lblTitle.AutoSize = true;

            Label lblCount = new Label();
            lblCount.Text = count.ToString();
            lblCount.Font = new Font("Microsoft Sans Serif", 26f, FontStyle.Bold);
            lblCount.ForeColor = Color.White;
            lblCount.Location = new Point(10, 26);
            lblCount.AutoSize = true;

            panel.Controls.Add(lblTitle);
            panel.Controls.Add(lblCount);
        }

        // ─── APPLY FILTERS ───────────────────────────────────────────────────────────
        private void ApplyFilters(object sender, EventArgs e)
        {
            string search = txtSearch.Text.Trim().Replace("'", "''");
            string dept = cmbFilterDepartment.SelectedIndex <= 0 ? "" : cmbFilterDepartment.SelectedItem.ToString().Replace("'", "''");
            string status = cmbFilterStatus.SelectedIndex <= 0 ? "" : cmbFilterStatus.SelectedItem.ToString();

            List<string> filters = new List<string>();

            if (!string.IsNullOrEmpty(search))
                filters.Add(string.Format(
                    "(LastName LIKE '%{0}%' OR FirstName LIKE '%{0}%' OR MiddleName LIKE '%{0}%')", search));

            if (!string.IsNullOrEmpty(dept))
                filters.Add(string.Format("Department = '{0}'", dept));

            if (!string.IsNullOrEmpty(status))
                filters.Add(string.Format("EmploymentStatus = '{0}'", status));

            string gender = cmbFilterGender.SelectedIndex <= 0 ? "" : cmbFilterGender.SelectedItem.ToString();
            if (!string.IsNullOrEmpty(gender))
                filters.Add(string.Format("Gender = '{0}'", gender));

            dtEmployees.DefaultView.RowFilter = string.Join(" AND ", filters);
            dataGridView1.DataSource = dtEmployees.DefaultView;

            UpdateRecordCount();
        }

        private void txtSearch_TextChanged(object sender, EventArgs e)
        {
            
            //DataView dv = dtEmployees.DefaultView;
            //string searchText = txtSearch.Text;

            //dv.RowFilter = string.Format("LastName LIKE '%{0}%'", txtSearch.Text);
            //dv.RowFilter = string.Format("LastName LIKE '%{0}%' OR FirstName LIKE '%{0}%' OR MiddleName LIKE '%{0}%'", searchText);

            //dataGridView1.DataSource = dv;

            ApplyFilters(sender, e);
        }

        // ─── RECORD COUNT LABEL ──────────────────────────────────────────────────────
        private void UpdateRecordCount()
        {
            int showing = dataGridView1.RowCount;
            lblRecordCount.Text = string.Format("Showing {0} of {1} employees", showing, _totalCount);
        }

        private void btnClearFilters_Click(object sender, EventArgs e)
        {
            txtSearch.Text = string.Empty;
            cmbFilterDepartment.SelectedIndex = 0;
            cmbFilterStatus.SelectedIndex = 0;
            cmbFilterGender.SelectedIndex = 0;
        }

        private void btnOpenRecord_Click(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count == 0)
            {
                MessageBox.Show("Please select an employee first.", "No Selection",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            SelectedEmployeeID = dataGridView1.SelectedRows[0].Cells["EmployeeID"].Value.ToString();
            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        // ─── DOUBLE CLICK ROW ────────────────────────────────────────────────────────
        private void dataGridView1_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                SelectedEmployeeID = dataGridView1.Rows[e.RowIndex].Cells["EmployeeID"].Value.ToString();   //get ID

                this.DialogResult = DialogResult.OK;    //tell parent I have an answer

                this.Close();

            }
        }

        // ─── HELPERS ─────────────────────────────────────────────────────────────────
        private void MakeRoundedPanel(Panel panel, int radius)
        {
            System.Drawing.Drawing2D.GraphicsPath path = new System.Drawing.Drawing2D.GraphicsPath();
            path.AddArc(0, 0, radius, radius, 180, 90);
            path.AddArc(panel.Width - radius, 0, radius, radius, 270, 90);
            path.AddArc(panel.Width - radius, panel.Height - radius, radius, radius, 0, 90);
            path.AddArc(0, panel.Height - radius, radius, radius, 90, 90);
            path.CloseAllFigures();
            panel.Region = new Region(path);
        }

        private int GetCount(string sql)
        {
            try
            {
                using (SqlConnection con = DB.Open())
                {
                    SqlCommand cmd = new SqlCommand(sql, con);
                    return (int)cmd.ExecuteScalar();
                }
            }
            catch { return 0; }
        }

        private void EmployeeList_Shown(object sender, EventArgs e)
        {
            dataGridView1.CurrentCell = null;
            dataGridView1.ClearSelection();
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void changeColorStatus()
        {
            dataGridView1.DataBindingComplete += (s, ev) =>
            {
                foreach (DataGridViewRow row in dataGridView1.Rows)
                {
                    if (!dataGridView1.Columns.Contains("EmploymentStatus")) return;
                    if (row.Cells["EmploymentStatus"].Value == null) continue;

                    string status = row.Cells["EmploymentStatus"].Value.ToString();

                    switch (status)
                    {
                        case "Regular":
                            row.Cells["EmploymentStatus"].Style.BackColor = Color.FromArgb(209, 231, 221); // light green
                            row.Cells["EmploymentStatus"].Style.ForeColor = Color.FromArgb(20, 83, 45);    // dark green
                            break;
                        case "Casual":
                            row.Cells["EmploymentStatus"].Style.BackColor = Color.FromArgb(255, 243, 205); // light yellow
                            row.Cells["EmploymentStatus"].Style.ForeColor = Color.FromArgb(133, 77, 14);   // dark orange
                            break;
                        case "Job Order":
                            row.Cells["EmploymentStatus"].Style.BackColor = Color.FromArgb(225, 225, 225); // light grey
                            row.Cells["EmploymentStatus"].Style.ForeColor = Color.FromArgb(80, 80, 80);    // dark grey
                            break;
                        case "Contract":
                            row.Cells["EmploymentStatus"].Style.BackColor = Color.FromArgb(207, 244, 252); // light blue
                            row.Cells["EmploymentStatus"].Style.ForeColor = Color.FromArgb(12, 84, 96);    // dark teal
                            break;
                    }
                }
            };
        }

    }
}
