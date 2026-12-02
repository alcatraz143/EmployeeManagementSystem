using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;


namespace RSLMonitoringSystem
{
    public partial class Main : Form
    {
        private Label lblCountEmployees;
        private Label lblCountOnLeave;
        private Label lblCountDepartments;        
        private Label lblCountAnnouncements;

        private Size _globeNormalSize;          // the globe's normal size
        private Point _globeNormalLocation;     // and its normal place

        //private bool _loggingOut = false;

        public Main()
        {

            InitializeComponent();

            PhoneMonitor.StateChanged += ShowPhoneLink;    // update the label whenever the status changes
            ShowPhoneLink();
            PhoneMonitor.Start();                          // begin checking the saved phone

            // ------------------- Globe button: no background, grows on hover -------------------
            btnLocation.FlatAppearance.MouseOverBackColor = Color.Transparent;
            btnLocation.FlatAppearance.MouseDownBackColor = Color.Transparent;

            btnLocation.MouseEnter += (s, e) =>
            {
                _globeNormalSize = btnLocation.Size;            // remember the normal size and place
                _globeNormalLocation = btnLocation.Location;

                btnLocation.Size = new Size(_globeNormalSize.Width + 10, _globeNormalSize.Height + 10);        // 10px bigger
                btnLocation.Location = new Point(_globeNormalLocation.X - 5, _globeNormalLocation.Y - 5);      // grow from the center
            };

            btnLocation.MouseLeave += (s, e) =>
            {
                if (_globeNormalSize.IsEmpty) return;
                btnLocation.Size = _globeNormalSize;            // back to original
                btnLocation.Location = _globeNormalLocation;
            };


            pbAnnouncementMain.Controls.Add(lblTitleAnnouncement);
            pbAnnouncementMain.Controls.Add(lblAnnouncementContent);
            lblTitleAnnouncement.Location = new Point(548, 7);      // 580-32, 681-284
            lblAnnouncementContent.Location = new Point(559, 39);    // 591-32, 713-284
             
            panelDashboard.Visible = false;
            //panel1.Parent = pbGIF;
            //panel2.Parent = pbGIF;

            //panel1.BackColor = Color.Transparent;
            //panel2.BackColor = Color.Transparent;

            //panel1.Location = new Point(0,0);
            //panel2.Location = new Point(0,71);

            

            // ------------------------ Date and Time label ------------------------------
            Label lblDateBox = new Label();
            lblDateBox.Text = "📅  " + DateTime.Now.ToString("MMMM dd, yyyy    ⏰  hh:mm:ss tt");
            lblDateBox.Font = new Font("Microsoft Sans Serif", 11f);
            lblDateBox.ForeColor = Color.White;
            lblDateBox.BackColor = Color.Transparent;
            lblDateBox.AutoSize = true; 
            lblDateBox.Padding = new Padding(10, 6, 10, 6);
            //lblDateBox.Location = new Point(panel1.Width - 250, 15);
            lblDateBox.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen pen = new Pen(Color.FromArgb(200, 200, 200), 1.5f))
                {
                    Rectangle rect = new Rectangle(0, 0, lblDateBox.Width - 1, lblDateBox.Height - 1);
                    int r = 8;
                    GraphicsPath path = new GraphicsPath();
                    path.AddArc(rect.X, rect.Y, r, r, 180, 90);
                    path.AddArc(rect.Right - r, rect.Y, r, r, 270, 90);
                    path.AddArc(rect.Right - r, rect.Bottom - r, r, r, 0, 90);
                    path.AddArc(rect.X, rect.Bottom - r, r, r, 90, 90);
                    path.CloseAllFigures();
                    e.Graphics.DrawPath(pen, path);
                }
            };            
            panel1.Controls.Add(lblDateBox);

            // keep the date box and Phone Link label beside the Logout button, at any screen size or scale
            btnLogout.LocationChanged += (s, e) => PlaceHeaderLabels(lblDateBox);
            lblDateBox.SizeChanged += (s, e) => PlaceHeaderLabels(lblDateBox);
            lblPhoneLink.SizeChanged += (s, e) => PlaceHeaderLabels(lblDateBox);
            PlaceHeaderLabels(lblDateBox);



            StartClock(lblDateBox);
            //Timer clockTimer = new Timer();
            //clockTimer.Interval = 1000;  // every 1 second
            //clockTimer.Tick += (s, e) =>
            //{
            //    lblDateBox.Text = "📅  " + DateTime.Now.ToString("MMMM dd, yyyy    ⏰  hh:mm:ss tt");
            //};
            //clockTimer.Start();

            //------------ Button slightly gets bigger when cursor is hovered on X Button ----------------
            btnCloseDashboard.MouseEnter += (s, e) =>
            {
                btnCloseDashboard.Size = new Size(101, 86);  // 10px bigger on hover
            };

            btnCloseDashboard.MouseLeave += (s, e) =>
            {
                btnCloseDashboard.Size = new Size(91, 76);   // back to original
            };
            btnCloseDashboard.FlatAppearance.MouseOverBackColor = Color.Transparent; 
            btnCloseDashboard.FlatAppearance.MouseDownBackColor = Color.Transparent;

            // ------------------- Rounded corners --------------------------
            MakeRoundedPanel(panelTotalEmployees, 30);
            MakeRoundedPanel(panelOnLeave, 30);
            MakeRoundedPanel(panelTotalDepartments, 30);
            MakeRoundedPanel(panelCountAnnouncement, 30);

            //------------------- Fill cards with content ----------------------------

            lblCountEmployees = FillCard(panelTotalEmployees, "Total Employees", GetCount("SELECT COUNT(*) FROM employeetab"), () =>
            {
                EmployeeList emlist = new EmployeeList();
                emlist.StartPosition = FormStartPosition.CenterScreen;
                
                //emlist.ShowDialog();

                if (emlist.ShowDialog() == DialogResult.OK)
                {
                    string idToLoad = emlist.SelectedEmployeeID;    //get the ID if the user pick on the EmployeeList
                    Registration regForm = new Registration();      //create the Registration form 
                    regForm.Tag = idToLoad;                         //pass the ID to the "Pocket" (Tag)
                    regForm.StartPosition = FormStartPosition.CenterScreen;
                    regForm.ShowDialog();                           //show Registration form

                }

                RefreshDashboard();
            });

            // ------ Show how many On Leave Today ------------------------
            lblCountOnLeave = FillCard(panelOnLeave, "On Leave Today", GetCount("SELECT COUNT(*) FROM leavetab " +
            "WHERE Status = 'Approved' " +
            "AND CAST(GETDATE() AS DATE) BETWEEN DateFrom AND DateTo"), () =>
            {
                LeaveManagement leaveMan = new LeaveManagement();
                leaveMan.ShowDialog();
                RefreshDashboard();
            });

            lblCountDepartments = FillCard(panelTotalDepartments, "Total Departments", GetCount("SELECT COUNT(*) FROM departmenttab"), () =>
            {
                Department depForm = new Department();
                depForm.ShowDialog();
                RefreshDashboard();
            });

            lblCountAnnouncements = FillCard(panelCountAnnouncement, "Total Announcements", GetCount("SELECT COUNT(*) FROM announcementtab"), () =>
            {
                Announcement annForm = new Announcement();
                annForm.ShowDialog();
                RefreshDashboard();
                LoadAnnouncementsOnMain();
            });
            //lblCountAnnouncements = FillCard(panelCountAnnouncement, "Announcements", 0);
            LoadAnnouncementsOnMain();
        }

        // Puts the date box left of the Logout button, and the Phone Link label left of the date box
        private void PlaceHeaderLabels(Label dateBox)
        {
            dateBox.Location = new Point(btnLogout.Left - dateBox.Width - 15, 15);
            lblPhoneLink.Location = new Point(dateBox.Left - lblPhoneLink.Width - 15, lblPhoneLink.Top);
        }

        private void RefreshDashboard()
        {
            lblCountEmployees.Text = GetCount("SELECT COUNT(*) FROM employeetab").ToString();
            lblCountDepartments.Text = GetCount("SELECT COUNT(*) FROM departmenttab").ToString();
            //lblCountOnLeave.Text = "0";
            lblCountOnLeave.Text = GetCount("SELECT COUNT(*) FROM leavetab " +
                "WHERE Status = 'Approved' " +
                "AND CAST(GETDATE() AS DATE) BETWEEN DateFrom AND DateTo").ToString();
            lblCountAnnouncements.Text = GetCount("SELECT COUNT(*) FROM announcementtab").ToString();
        }

        // Updates the clock label every second, until the form closes
        private async void StartClock(Label clockLabel)
        {
            while (!IsDisposed)
            {
                clockLabel.Text = "📅  " + DateTime.Now.ToString("MMMM dd, yyyy    ⏰  hh:mm:ss tt");
                await Task.Delay(1000);
            }
        }

        // ─── LOAD ANNOUNCEMENTS ON MAIN ──────────────────────────────────────────
        private void LoadAnnouncementsOnMain()
        {
            using (SqlConnection con = DB.Open())
            {
                SqlDataAdapter da = new SqlDataAdapter(
                    "SELECT TOP 3 AnnouncementID, Title, Content, Photo " +
                    "FROM announcementtab " +
                    "ORDER BY IsPinned DESC, DatePosted DESC", con);

                DataTable dt = new DataTable();
                da.Fill(dt);

                // reset all to default first
                pbAnnouncementMain.Image = pbAnnouncementMain.InitialImage;
                pbAnnouncement1.Image = pbAnnouncement1.InitialImage;
                pbAnnouncement2.Image = pbAnnouncement2.InitialImage;
                lblTitleAnnouncement.Text = string.Empty;
                lblAnnouncementContent.Text = string.Empty;

                // row 0 — main display
                if (dt.Rows.Count >= 1)
                {
                    lblTitleAnnouncement.Text = dt.Rows[0]["Title"].ToString();
                    lblAnnouncementContent.Text = dt.Rows[0]["Content"].ToString();
                    //string content = dt.Rows[0]["Content"].ToString();
                    //lblAnnouncementContent.Text = TruncateToLines(content, 3);


                    if (dt.Rows[0]["Photo"] != DBNull.Value)
                    {
                        byte[] photoBytes = (byte[])dt.Rows[0]["Photo"];
                        using (MemoryStream ms = new MemoryStream(photoBytes))
                        {
                            pbAnnouncementMain.Image = Image.FromStream(ms);
                        }
                    }
                }

                // row 1 — pbAnnouncement1
                if (dt.Rows.Count >= 2 && dt.Rows[1]["Photo"] != DBNull.Value)
                {
                    byte[] photoBytes = (byte[])dt.Rows[1]["Photo"];
                    using (MemoryStream ms = new MemoryStream(photoBytes))
                    {
                        pbAnnouncement1.Image = Image.FromStream(ms);
                    }
                }

                // row 2 — pbAnnouncement2
                if (dt.Rows.Count >= 3 && dt.Rows[2]["Photo"] != DBNull.Value)
                {
                    byte[] photoBytes = (byte[])dt.Rows[2]["Photo"];
                    using (MemoryStream ms = new MemoryStream(photoBytes))
                    {
                        pbAnnouncement2.Image = Image.FromStream(ms);
                    }
                }
            }
        }

        private string TruncateToLines(string text, int maxLines)
        {
            string[] lines = text.Split('\n');

            if (lines.Length <= maxLines)
                return text;

            string result = string.Join("\n", lines, 0, maxLines);
            return result.TrimEnd() + "...";
        }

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

        private Label FillCard(Panel panel, string title, int count, Action onViewClick = null)
        {
            // Title label
            Label lblTitle = new Label();
            lblTitle.Text = title;
            lblTitle.Font = new Font("Microsoft Sans Serif", 10f, FontStyle.Regular);
            lblTitle.ForeColor = Color.White;
            lblTitle.Location = new Point(15, 10);
            lblTitle.AutoSize = true;

            // Count label
            Label lblCount = new Label();
            lblCount.Text = count.ToString();
            lblCount.Font = new Font("Microsoft Sans Serif", 28f, FontStyle.Bold);
            lblCount.ForeColor = Color.White;
            lblCount.Location = new Point(15, 32);
            lblCount.AutoSize = true;

            // View List button
            Button btnView = new Button();
            btnView.Text = "View List";
            btnView.Font = new Font("Microsoft Sans Serif", 8f);
            btnView.ForeColor = Color.White;
            btnView.BackColor = Color.FromArgb(60, 0, 0, 0);
            btnView.FlatStyle = FlatStyle.Flat;
            btnView.FlatAppearance.BorderColor = Color.FromArgb(100, 255, 255, 255);
            btnView.Size = new Size(80, 26);
            btnView.Location = new Point(15, 78);

            // Wire the click if an action was provided
            if (onViewClick != null)
                btnView.Click += (s, e) => onViewClick();

            panel.Controls.Add(lblTitle);
            panel.Controls.Add(lblCount);
            panel.Controls.Add(btnView);

            return lblCount;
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



        private void btnEmployee_Click(object sender, EventArgs e)
        {
            EmployeeList emlist = new EmployeeList();
            emlist.StartPosition = FormStartPosition.CenterScreen;

            if (OpenWindow(emlist) == DialogResult.OK)
            {
                string idToLoad = emlist.SelectedEmployeeID;    //get the ID if the user pick on the EmployeeList
                Registration regForm = new Registration();      //create the Registration form 
                regForm.Tag = idToLoad;                         //pass the ID to the "Pocket" (Tag)
                regForm.StartPosition = FormStartPosition.CenterScreen;     
                //regForm.ShowDialog();                           //show Registration form
                OpenWindow(regForm);
                RefreshDashboard();
            }
        }

        private void btnDepartment_Click(object sender, EventArgs e)
        {
            Department depForm = new Department();
            OpenWindow(depForm);
            //depForm.ShowDialog();
        }

        private void btnLogout_Click(object sender, EventArgs e)
        {
            DialogResult dialogResult = ShowMessage("Are you sure you want to logout?",
                "Confirm Logout", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (dialogResult == DialogResult.Yes)
            {
                this.DialogResult = DialogResult.OK;    // closes Main and tells the login form "user logged out
                this.Close();                           // makes sure Main closes
            }

        }

        private void btnRegistration_Click(object sender, EventArgs e)
        {
            Registration regForm = new Registration();
            regForm.StartPosition = FormStartPosition.CenterParent;
            OpenWindow(regForm);
            //regForm.ShowDialog();
            RefreshDashboard();
        }

        private void btnDashboard_Click(object sender, EventArgs e)
        {
            RefreshDashboard();
            panelDashboard.Visible = true;
            panelDashboard.BringToFront();
            //panel1.BringToFront();
            //panel2.BringToFront();
        }

        private void btnCloseDashboard_Click(object sender, EventArgs e)
        {
            panelDashboard.Visible = false;
        }

        private void btnLeaveManagement_Click(object sender, EventArgs e)
        {
            LeaveManagement leaveForm = new LeaveManagement();
            OpenWindow(leaveForm);
            //leaveForm.ShowDialog();
        }

        private void btnAnnouncement_Click(object sender, EventArgs e)
        {
            Announcement annform = new Announcement();
            OpenWindow(annform);
            //annform.ShowDialog();
            LoadAnnouncementsOnMain();
        }

        private void btnEmployeePoints_Click(object sender, EventArgs e)
        {
            EmployeePoints emppoints = new EmployeePoints();
            OpenWindow(emppoints);

            //EmployeePoints empPoints = new EmployeePoints();
            //empPoints.ShowDialog();
        }

        private void ShowPhoneLink()
        {
            switch (PhoneMonitor.State)
            {
                case PhoneState.Near:
                    lblPhoneLink.Text = "Phone Link: NEAR";
                    lblPhoneLink.ForeColor = Color.Green;
                    break;
                case PhoneState.Away:
                    lblPhoneLink.Text = "Phone Link: AWAY";
                    lblPhoneLink.ForeColor = Color.Red;
                    break;
                case PhoneState.NoReply:
                    lblPhoneLink.Text = "Phone Link: No reply...";
                    lblPhoneLink.ForeColor = Color.DarkOrange;
                    break;
                case PhoneState.Checking:
                    lblPhoneLink.Text = "Phone Link: Checking...";
                    lblPhoneLink.ForeColor = Color.Gray;
                    break;
                default:
                    lblPhoneLink.Text = "Phone Link: No Phone Selected";
                    lblPhoneLink.ForeColor = Color.Gray;
                    break;
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            PhoneMonitor.StateChanged -= ShowPhoneLink;
            PhoneMonitor.Stop();
            base.OnFormClosed(e);

            //if (!_loggingOut)
            //    Application.Exit();      // closing with the X ends the whole program
            //base.OnFormClosed(e);
        }


        private void pbGIF_Click(object sender, EventArgs e) { }
        private void label1_Click(object sender, EventArgs e) { }
        private void welcomeAdmin_Click(object sender, EventArgs e){}

        private void panel6_Paint(object sender, PaintEventArgs e){}

        private void button1_Click(object sender, EventArgs e)
        {
            OpenWindow(new Camera());
            //Camera cam = new Camera();
            //cam.ShowDialog();
        }

        private void button2_Click(object sender, EventArgs e)
        {
            OpenWindow(new PhoneTracker());
            //PhoneTracker tracker = new PhoneTracker();
            //tracker.ShowDialog();
        }

        private void btnLocation_Click(object sender, EventArgs e)
        {
            OpenWindow(new LocationMap());
            //LocationMap loc = new LocationMap();
            //loc.ShowDialog();
        }

        // Opens a window on top of Main. The animated background is frozen while the window is open,
        // so it cannot slow down the window or its message boxes.
        private DialogResult OpenWindow(Form window)
        {
            pbGIF.Enabled = false;          // freeze the GIF on its current picture
            try
            {
                return window.ShowDialog(this);
            }
            finally
            {
                pbGIF.Enabled = true;       // play it again when the window closes
            }
        }

        // Shows a message box over Main. The GIF is frozen while it is open, so the box appears right away.
        private DialogResult ShowMessage(string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon)
        {
            pbGIF.Enabled = false;          // freeze the GIF
            try
            {
                return MessageBox.Show(this, text, caption, buttons, icon);    // "this" keeps the box in front of Main
            }
            finally
            {
                pbGIF.Enabled = true;       // play it again
            }
        }

    }   
}
