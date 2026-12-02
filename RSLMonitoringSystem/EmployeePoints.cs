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
    public partial class EmployeePoints : Form
    {
        private int _selectedEmployeeID = -1;
        private bool _isLoading = false;

        public EmployeePoints()
        {
            InitializeComponent();
        }

        private void EmployeePoints_Load(object sender, EventArgs e)
        {
            txtReason.TextChanged += Utils.AutoCapitalize;

            trkPoints.Value = 0;

            trkPoints.Scroll += trkPoints_Scroll;
            btnSave.Click += btnSave_Click;
            btnResetSlider.Click += btnResetSlider_Click;
            btnResetAll.Click += btnResetAll_Click;
            //cmbEmployee.SelectedIndexChanged += cmbEmployee_SelectedIndexChanged;
            cmbFilterDepartment.SelectedIndexChanged += ApplyLeaderboardFilter;
            cmbFilterQuarter.SelectedIndexChanged += ApplyLeaderboardFilter;

            MakeRoundedPanel(panelTotalEmployees, 20);
            MakeRoundedPanel(panelTotalPoints, 20);
            MakeRoundedPanel(panelTopScorer, 20);
            MakeRoundedPanel(panelActivePeriod, 20);

            MakeRoundedButton(btnClearHistory, 20);
            //MakeRoundedButton(btnSave, 20);
            //MakeRoundedButton(btnResetSlider, 20);
            //MakeRoundedButton(btnResetAll, 20);

            UpdateSliderDisplay();
            LoadEmployees();
            LoadPeriods();
            LoadLeaderboardFilters();
            LoadSummaryCards();
            LoadLeaderboard();
        }

        // ─── LOAD EMPLOYEES INTO COMBOBOX ────────────────────────────────────────
        private void LoadEmployees()
        {
            _isLoading = true;
            using (SqlConnection con = DB.Open())
            {
                SqlDataAdapter da = new SqlDataAdapter(
                    "SELECT EmployeeID, LastName + ', ' + FirstName AS FullName " +
                    "FROM employeetab ORDER BY LastName", con);

                DataTable dt = new DataTable();
                da.Fill(dt);

                DataRow blank = dt.NewRow();
                blank["EmployeeID"] = DBNull.Value;
                blank["FullName"] = "(Select Employee)";
                dt.Rows.InsertAt(blank, 0);

                cmbEmployee.DataSource = dt;
                cmbEmployee.DisplayMember = "FullName";
                cmbEmployee.ValueMember = "EmployeeID";
                cmbEmployee.SelectedIndex = 0;
            }
            _isLoading = false;
        }

        // ─── LOAD PERIODS INTO COMBOBOX ──────────────────────────────────────────
        private void LoadPeriods()
        {
            cmbPeriod.Items.Clear();

            string[] quarters = { "Q1", "Q2", "Q3", "Q4" };
            int currentYear = DateTime.Now.Year;

            foreach (string q in quarters)
                cmbPeriod.Items.Add(q + " " + currentYear);

            // auto-select current quarter
            int currentQuarter = (DateTime.Now.Month - 1) / 3;
            cmbPeriod.SelectedIndex = currentQuarter;
        }

        // ─── LOAD LEADERBOARD FILTERS ────────────────────────────────────────────
        private void LoadLeaderboardFilters()
        {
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

            cmbFilterQuarter.Items.Clear();
            cmbFilterQuarter.Items.Add("(All Periods)");
            string[] quarters = { "Q1", "Q2", "Q3", "Q4" };
            foreach (string q in quarters)
                cmbFilterQuarter.Items.Add(q + " " + DateTime.Now.Year);
            cmbFilterQuarter.SelectedIndex = 0;
        }

        // ─── SUMMARY CARDS ───────────────────────────────────────────────────────
        private void LoadSummaryCards()
        {
            int totalEmp = GetCount("SELECT COUNT(*) FROM employeetab");

            int totalPts = GetCount("SELECT ISNULL(SUM(TotalPoints), 0) FROM pointstab");

            string topScorer = "(None)";
            try
            {
                using (SqlConnection con = DB.Open())
                {
                    SqlCommand cmd = new SqlCommand(
                        "SELECT TOP 1 e.LastName + ', ' + LEFT(e.FirstName, 1) + '.' " +
                        "FROM pointstab p " +
                        "JOIN employeetab e ON p.EmployeeID = e.EmployeeID " +
                        "ORDER BY p.TotalPoints DESC", con);
                    object result = cmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                        topScorer = result.ToString();
                }
            }
            catch { }

            string activePeriod = cmbPeriod.SelectedItem?.ToString() ?? "-";

            FillCard(panelTotalEmployees, "Total Employees", totalEmp.ToString());
            FillCard(panelTotalPoints, "Total Points", totalPts.ToString());
            FillCard(panelTopScorer, "Top Scorer", topScorer);
            FillCard(panelActivePeriod, "Active Period", activePeriod);
        }

        private void FillCard(Panel panel, string title, string value)
        {
            panel.Controls.Clear();

            Label lblTitle = new Label();
            lblTitle.Text = title;
            lblTitle.Font = new Font("Microsoft Sans Serif", 9f);
            lblTitle.ForeColor = Color.FromArgb(80, 80, 80);
            lblTitle.Location = new Point(10, 8);
            lblTitle.AutoSize = true;

            Label lblValue = new Label();
            lblValue.Text = value;
            lblValue.Font = new Font("Microsoft Sans Serif", 18f, FontStyle.Bold);
            lblValue.ForeColor = Color.Red;
            lblValue.Location = new Point(10, 26);
            lblValue.AutoSize = true;

            panel.Controls.Add(lblTitle);
            panel.Controls.Add(lblValue);
        }

        // ─── TRACKBAR SCROLL ─────────────────────────────────────────────────────
        private void trkPoints_Scroll(object sender, EventArgs e)
        {
            UpdateSliderDisplay();
        }

        private void UpdateSliderDisplay()
        {
            int val = trkPoints.Value;

            if (val > 0)
            {
                lblPointsDisplay.Text = "+" + val;
                lblPointsDisplay.ForeColor = Color.FromArgb(20, 83, 45);
                lblPointsAction.Text = "points will be added";
            }
            else if (val < 0)
            {
                lblPointsDisplay.Text = val.ToString();
                lblPointsDisplay.ForeColor = Color.FromArgb(162, 45, 45);
                lblPointsAction.Text = "points will be deducted";
            }
            else
            {
                lblPointsDisplay.Text = "0";
                lblPointsDisplay.ForeColor = Color.Gray;
                lblPointsAction.Text = "move slider to add or deduct";
            }
        }

        // ─── RESET SLIDER ────────────────────────────────────────────────────────
        private void btnResetSlider_Click(object sender, EventArgs e)
        {
            trkPoints.Value = 0;
            UpdateSliderDisplay();

            txtReason.Text = string.Empty;      // clear the reason box
            cmbEmployee.SelectedIndex = 0;      // back to "(Select Employee)"
            _selectedEmployeeID = -1;           // forget the selected employee
            dgLeaderboard.ClearSelection();     // unselect the row in the grid
        }

        // ─── SAVE POINTS ─────────────────────────────────────────────────────────
        private void btnSave_Click(object sender, EventArgs e)
        {
            if (cmbEmployee.SelectedValue == null || cmbEmployee.SelectedValue == DBNull.Value)
            {
                MessageBox.Show(this, "Please select an employee.", "Validation",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (trkPoints.Value == 0)
            {
                MessageBox.Show(this, "Please move the slider to add or deduct points.", "Validation",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtReason.Text))
            {
                MessageBox.Show(this, "Please enter a reason.", "Validation",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int empID = Convert.ToInt32(cmbEmployee.SelectedValue);
            int points = trkPoints.Value;
            string period = cmbPeriod.SelectedItem.ToString();
            string reason = txtReason.Text.Trim();

            try
            {
                using (SqlConnection con = DB.Open())
                {
                    // insert into history log
                    SqlCommand cmdHistory = new SqlCommand(
                        "INSERT INTO pointhistorytab (EmployeeID, Points, Reason, Period) " +
                        "VALUES (@empID, @points, @reason, @period)", con);
                    cmdHistory.Parameters.AddWithValue("@empID", empID);
                    cmdHistory.Parameters.AddWithValue("@points", points);
                    cmdHistory.Parameters.AddWithValue("@reason", reason);
                    cmdHistory.Parameters.AddWithValue("@period", period);
                    cmdHistory.ExecuteNonQuery();

                    // check if employee already has a record for this period
                    SqlCommand cmdCheck = new SqlCommand(
                        "SELECT COUNT(*) FROM pointstab WHERE EmployeeID = @empID AND Period = @period", con);
                    cmdCheck.Parameters.AddWithValue("@empID", empID);
                    cmdCheck.Parameters.AddWithValue("@period", period);
                    int exists = (int)cmdCheck.ExecuteScalar();

                    if (exists > 0)
                    {
                        // update existing total
                        SqlCommand cmdUpdate = new SqlCommand(
                            "UPDATE pointstab SET TotalPoints = TotalPoints + @points " +
                            "WHERE EmployeeID = @empID AND Period = @period", con);
                        cmdUpdate.Parameters.AddWithValue("@points", points);
                        cmdUpdate.Parameters.AddWithValue("@empID", empID);
                        cmdUpdate.Parameters.AddWithValue("@period", period);
                        cmdUpdate.ExecuteNonQuery();
                    }
                    else
                    {
                        // insert new record for this period
                        SqlCommand cmdInsert = new SqlCommand(
                            "INSERT INTO pointstab (EmployeeID, Period, TotalPoints) " +
                            "VALUES (@empID, @period, @points)", con);
                        cmdInsert.Parameters.AddWithValue("@empID", empID);
                        cmdInsert.Parameters.AddWithValue("@period", period);
                        cmdInsert.Parameters.AddWithValue("@points", points);
                        cmdInsert.ExecuteNonQuery();
                    }

                    // update rank and status after saving
                    UpdateRankAndStatus(con, empID, period);
                }

                MessageBox.Show(this, "Points saved successfully!", "Success",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);

                trkPoints.Value = 0;
                UpdateSliderDisplay();
                txtReason.Text = string.Empty;

                LoadSummaryCards();
                LoadHistory(empID);
                LoadLeaderboard();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Database Error: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ─── UPDATE RANK AND STATUS ──────────────────────────────────────────────
        private void UpdateRankAndStatus(SqlConnection con, int empID, string period)
        {
            SqlCommand cmdGet = new SqlCommand(
                "SELECT TotalPoints FROM pointstab WHERE EmployeeID = @empID AND Period = @period", con);
            cmdGet.Parameters.AddWithValue("@empID", empID);
            cmdGet.Parameters.AddWithValue("@period", period);
            object result = cmdGet.ExecuteScalar();

            if (result == null || result == DBNull.Value) return;

            int total = Convert.ToInt32(result);
            string rank, status;

            if (total >= 80) { rank = "Gold"; status = "Outstanding"; }
            else if (total >= 50) { rank = "Silver"; status = "Satisfactory"; }
            else if (total >= 20) { rank = "Bronze"; status = "Needs Improvement"; }
            else { rank = "Stone"; status = "Poor"; }

            SqlCommand cmdRank = new SqlCommand(
                "UPDATE pointstab SET Rank = @rank, Status = @status " +
                "WHERE EmployeeID = @empID AND Period = @period", con);
            cmdRank.Parameters.AddWithValue("@rank", rank);
            cmdRank.Parameters.AddWithValue("@status", status);
            cmdRank.Parameters.AddWithValue("@empID", empID);
            cmdRank.Parameters.AddWithValue("@period", period);
            cmdRank.ExecuteNonQuery();
        }

        // ------ LOAD POINT HISTORY ----------------------------------------------
        private void cmbEmployee_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_isLoading) return;
            if (cmbEmployee.SelectedValue == null || cmbEmployee.SelectedValue == DBNull.Value)
            {
                flpHistory.Controls.Clear();
                flpHistory.Controls.Add(lblHistoryTitle);
                lblHistoryTitle.Text = "Point History";
                return;
            }

            _selectedEmployeeID = Convert.ToInt32(cmbEmployee.SelectedValue);
            LoadHistory(_selectedEmployeeID);
        }

        private void LoadHistory(int empID)
        {
            flpHistory.Controls.Clear();
            flpHistory.Controls.Add(lblHistoryTitle);

            string empName = cmbEmployee.Text;
            lblHistoryTitle.Text = "Point History — " + empName;

            DataTable dt = new DataTable();

            try
            {
                using (SqlConnection con = DB.Open())
                {
                    SqlCommand cmd = new SqlCommand(
                        "SELECT Points, Reason, DateRecorded " +
                        "FROM pointhistorytab " +
                        "WHERE EmployeeID = @empID " +
                        "ORDER BY DateRecorded DESC", con);
                    cmd.Parameters.AddWithValue("@empID", empID);

                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    da.Fill(dt);
                }
            }
            catch { return; }

            int totalPoints = 0;

            foreach (DataRow row in dt.Rows)
            {
                int pts = Convert.ToInt32(row["Points"]);
                string reason = row["Reason"].ToString();
                string date = Convert.ToDateTime(row["DateRecorded"]).ToString("MMM dd, yyyy");

                totalPoints += pts;

                Panel rowPanel = new Panel();
                rowPanel.Width = flpHistory.Width - 20;
                rowPanel.Height = 30;
                rowPanel.Padding = new Padding(0);

                // date label — left
                Label lblDate = new Label();
                lblDate.Text = date;
                lblDate.Font = new Font("Microsoft Sans Serif", 8f);
                lblDate.ForeColor = Color.Gray;
                lblDate.Location = new Point(4, 8);
                lblDate.AutoSize = true;

                // reason label — center
                Label lblReason = new Label();
                lblReason.Text = reason;
                lblReason.Font = new Font("Microsoft Sans Serif", 8.25f);
                lblReason.ForeColor = Color.FromArgb(50, 50, 50);
                lblReason.Location = new Point(100, 8);
                lblReason.AutoSize = true;

                // points label — right
                Label lblPts = new Label();
                lblPts.Text = pts > 0 ? "+" + pts : pts.ToString();
                lblPts.Font = new Font("Microsoft Sans Serif", 8.25f, FontStyle.Bold);
                lblPts.ForeColor = pts > 0 ? Color.FromArgb(20, 83, 45) : Color.FromArgb(162, 45, 45);
                lblPts.Location = new Point(rowPanel.Width - 45, 8);
                lblPts.AutoSize = true;

                rowPanel.Controls.Add(lblDate);
                rowPanel.Controls.Add(lblReason);
                rowPanel.Controls.Add(lblPts);

                // bottom border line
                rowPanel.Paint += (s, pe) =>
                {
                    pe.Graphics.DrawLine(Pens.LightGray, 0, rowPanel.Height - 1,
                        rowPanel.Width, rowPanel.Height - 1);
                };

                flpHistory.Controls.Add(rowPanel);
            }

            // total points footer
            Panel totalPanel = new Panel();
            totalPanel.Width = flpHistory.Width - 20;
            totalPanel.Height = 30;

            Label lblTotalLabel = new Label();
            lblTotalLabel.Text = "Total points";
            lblTotalLabel.Font = new Font("Microsoft Sans Serif", 8.25f);
            lblTotalLabel.ForeColor = Color.Gray;
            lblTotalLabel.Location = new Point(totalPanel.Width - 120, 8);
            lblTotalLabel.AutoSize = true;

            Label lblTotalValue = new Label();
            lblTotalValue.Text = totalPoints.ToString();
            lblTotalValue.Font = new Font("Microsoft Sans Serif", 10f, FontStyle.Bold);
            lblTotalValue.ForeColor = Color.Red;
            lblTotalValue.Location = new Point(totalPanel.Width - 40, 5);
            lblTotalValue.AutoSize = true;

            totalPanel.Controls.Add(lblTotalLabel);
            totalPanel.Controls.Add(lblTotalValue);
            flpHistory.Controls.Add(totalPanel);
        }

        // ─── LOAD LEADERBOARD ────────────────────────────────────────────────────
        private void LoadLeaderboard()
        {
            ApplyLeaderboardFilter(null, null);
        }

        private void ApplyLeaderboardFilter(object sender, EventArgs e)
        {
            string dept = cmbFilterDepartment.SelectedIndex <= 0 ? "" :
                cmbFilterDepartment.SelectedItem.ToString().Replace("'", "''");
            string quarter = cmbFilterQuarter.SelectedIndex <= 0 ? "" :
                cmbFilterQuarter.SelectedItem.ToString();

            string sql =
            "SELECT ROW_NUMBER() OVER (ORDER BY SUM(p.TotalPoints) DESC) AS [#], " +
            "e.EmployeeID, " +
            "e.LastName + ', ' + e.FirstName AS Employee, " +
            "e.Department, SUM(p.TotalPoints) AS Points, " +
            "CASE WHEN SUM(p.TotalPoints) >= 80 THEN 'Gold' " +
            "WHEN SUM(p.TotalPoints) >= 50 THEN 'Silver' " +
            "WHEN SUM(p.TotalPoints) >= 20 THEN 'Bronze' " +
            "ELSE 'Stone' END AS [Rank], " +
            "CASE WHEN SUM(p.TotalPoints) >= 80 THEN 'Outstanding' " +
            "WHEN SUM(p.TotalPoints) >= 50 THEN 'Satisfactory' " +
            "WHEN SUM(p.TotalPoints) >= 20 THEN 'Needs Improvement' " +
            "ELSE 'Poor' END AS Status " +
            "FROM pointstab p " +
            "JOIN employeetab e ON p.EmployeeID = e.EmployeeID " +
            "WHERE 1=1 ";
            //"SELECT ROW_NUMBER() OVER (ORDER BY p.TotalPoints DESC) AS [#], " +
            //"e.LastName + ', ' + e.FirstName AS Employee, " +
            //"e.Department, p.TotalPoints AS Points, " +
            //"ISNULL(p.Rank, '-') AS [Rank], " +
            //"ISNULL(p.Status, '-') AS Status, " +
            //"p.EmployeeID, " +
            //"p.Period " +
            //"FROM pointstab p " +
            //"JOIN employeetab e ON p.EmployeeID = e.EmployeeID " +
            //"WHERE 1=1 ";

            if (!string.IsNullOrEmpty(dept))
                sql += string.Format("AND e.Department = '{0}' ", dept);

            if (!string.IsNullOrEmpty(quarter))
                sql += string.Format("AND p.Period = '{0}' ", quarter);

            //sql += "ORDER BY p.TotalPoints DESC";
            sql += "GROUP BY e.EmployeeID, e.LastName, e.FirstName, e.Department ";
            sql += "ORDER BY SUM(p.TotalPoints) DESC";

            try
            {
                using (SqlConnection con = DB.Open())
                {
                    SqlDataAdapter da = new SqlDataAdapter(sql, con);
                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    dgLeaderboard.DataSource = dt;

                    if (dgLeaderboard.Columns.Contains("Period"))
                        dgLeaderboard.Columns["Period"].Visible = false;

                    if (dgLeaderboard.Columns.Contains("EmployeeID"))      
                        dgLeaderboard.Columns["EmployeeID"].Visible = false;

                    dgLeaderboard.Columns["Points"].DefaultCellStyle.Font =
                        new Font("Microsoft Sans Serif", 9f, FontStyle.Bold);

                    dgLeaderboard.ColumnHeadersDefaultCellStyle.BackColor = Color.Red;
                    dgLeaderboard.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
                    dgLeaderboard.ColumnHeadersDefaultCellStyle.Font =
                        new Font("Microsoft Sans Serif", 9f, FontStyle.Bold);
                    dgLeaderboard.EnableHeadersVisualStyles = false;
                    dgLeaderboard.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                    dgLeaderboard.ReadOnly = true;
                    dgLeaderboard.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
                    dgLeaderboard.AllowUserToAddRows = false;
                    dgLeaderboard.RowHeadersVisible = false;
                    dgLeaderboard.ClearSelection();

                    ColorRankColumn();

                    label11.Text = string.Format("Showing {0} of {1} Employees",
                        dt.Rows.Count, GetCount("SELECT COUNT(*) FROM employeetab"));
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Database Error: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ─── COLOR RANK COLUMN ───────────────────────────────────────────────────
        private void ColorRankColumn()
        {
            dgLeaderboard.DataBindingComplete += (s, ev) =>
            {
                foreach (DataGridViewRow row in dgLeaderboard.Rows)
                {
                    if (!dgLeaderboard.Columns.Contains("Rank")) return;
                    if (row.Cells["Rank"].Value == null) continue;

                    string rank = row.Cells["Rank"].Value.ToString();

                    switch (rank)
                    {
                        case "Gold":
                            row.Cells["Rank"].Style.BackColor = Color.FromArgb(250, 238, 218);
                            row.Cells["Rank"].Style.ForeColor = Color.FromArgb(99, 56, 6);
                            break;
                        case "Silver":
                            row.Cells["Rank"].Style.BackColor = Color.FromArgb(225, 225, 225);
                            row.Cells["Rank"].Style.ForeColor = Color.FromArgb(68, 68, 65);
                            break;
                        case "Bronze":
                            row.Cells["Rank"].Style.BackColor = Color.FromArgb(250, 236, 231);
                            row.Cells["Rank"].Style.ForeColor = Color.FromArgb(74, 27, 12);
                            break;
                        case "Stone":
                            row.Cells["Rank"].Style.BackColor = Color.FromArgb(241, 239, 232);
                            row.Cells["Rank"].Style.ForeColor = Color.FromArgb(95, 94, 90);
                            break;
                    }
                }
            };
        }

        // ─── RESET ALL POINTS ────────────────────────────────────────────────────
        private void btnResetAll_Click(object sender, EventArgs e)
        {
            DialogResult confirm = MessageBox.Show(this,
                "Are you sure you want to reset ALL employee points?\n\n" +
                "Point history will be kept. Only totals will be reset to 0.",
                "Confirm Reset", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (confirm == DialogResult.Yes)
            {
                try
                {
                    using (SqlConnection con = DB.Open())
                    {
                        SqlCommand cmd = new SqlCommand(
                            "UPDATE pointstab SET TotalPoints = 0, Rank = NULL, Status = NULL", con);
                        cmd.ExecuteNonQuery();
                    }

                    MessageBox.Show("All points have been reset.", "Done",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);

                    LoadSummaryCards();
                    LoadLeaderboard();

                    if (_selectedEmployeeID != -1)
                        LoadHistory(_selectedEmployeeID);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Database Error: " + ex.Message, "Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        // ─── HELPERS ─────────────────────────────────────────────────────────────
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
                    return Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
            catch { return 0; }
        }

        // --------- Make the buttons rounded ------------------------------------------
        private void MakeRoundedButton(Button btn, int radius)
        {
            System.Drawing.Drawing2D.GraphicsPath path = new System.Drawing.Drawing2D.GraphicsPath();
            path.AddArc(0, 0, radius, radius, 180, 90);
            path.AddArc(btn.Width - radius, 0, radius, radius, 270, 90);
            path.AddArc(btn.Width - radius, btn.Height - radius, radius, radius, 0, 90);
            path.AddArc(0, btn.Height - radius, radius, radius, 90, 90);
            path.CloseAllFigures();
            btn.Region = new Region(path);
        }

        private void btnClearHistory_Click(object sender, EventArgs e)
        {
            // trapping — no employee selected
            if (cmbEmployee.SelectedValue == null || cmbEmployee.SelectedValue == DBNull.Value)
            {
                MessageBox.Show(this, "Please select an employee first.", "No Selection",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string empName = cmbEmployee.Text;
            int empID = Convert.ToInt32(cmbEmployee.SelectedValue);

            DialogResult confirm = MessageBox.Show(
                "Are you sure you want to permanently delete the point history of:\n\n" +
                empName + "\n\nThis cannot be undone.",
                "Confirm Clear History", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (confirm == DialogResult.Yes)
            {
                try
                {
                    using (SqlConnection con = DB.Open())
                    {
                        // delete only the selected employee's history
                        SqlCommand cmd = new SqlCommand(
                            "DELETE FROM pointhistorytab WHERE EmployeeID = @empID", con);
                        cmd.Parameters.AddWithValue("@empID", empID);
                        cmd.ExecuteNonQuery();
                    }

                    MessageBox.Show("Point history for " + empName + " has been cleared.", "Done",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);

                    // refresh the history panel to show it's now empty
                    LoadHistory(empID);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Database Error: " + ex.Message, "Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }

            
        }

        private void dgLeaderboard_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            DataGridViewRow row = dgLeaderboard.Rows[e.RowIndex];
            if (row.Cells["EmployeeID"].Value == null) return;

            _selectedEmployeeID = Convert.ToInt32(row.Cells["EmployeeID"].Value);

            // Set employee in combobox (this also loads the point history)
            cmbEmployee.SelectedValue = _selectedEmployeeID;
        }
    }
}
