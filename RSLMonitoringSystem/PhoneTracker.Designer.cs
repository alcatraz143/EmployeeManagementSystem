namespace RSLMonitoringSystem
{
    partial class PhoneTracker
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.panel1 = new System.Windows.Forms.Panel();
            this.label2 = new System.Windows.Forms.Label();
            this.lblPhoneStatus = new System.Windows.Forms.Label();
            this.lblDetails = new System.Windows.Forms.Label();
            this.picPhoneStatus = new System.Windows.Forms.PictureBox();
            this.chkSound = new System.Windows.Forms.CheckBox();
            this.cboPhones = new System.Windows.Forms.ComboBox();
            this.btnConnect = new System.Windows.Forms.Button();
            this.label1 = new System.Windows.Forms.Label();
            this.btnUnlink = new System.Windows.Forms.Button();
            this.panel1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.picPhoneStatus)).BeginInit();
            this.SuspendLayout();
            // 
            // panel1
            // 
            this.panel1.BackColor = System.Drawing.Color.Red;
            this.panel1.Controls.Add(this.label2);
            this.panel1.Dock = System.Windows.Forms.DockStyle.Top;
            this.panel1.Location = new System.Drawing.Point(0, 0);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(684, 56);
            this.panel1.TabIndex = 8;
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Font = new System.Drawing.Font("Microsoft Sans Serif", 20.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label2.ForeColor = System.Drawing.Color.Transparent;
            this.label2.Location = new System.Drawing.Point(239, 9);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(205, 31);
            this.label2.TabIndex = 0;
            this.label2.Text = "Phone Tracker";
            this.label2.TextAlign = System.Drawing.ContentAlignment.TopCenter;
            // 
            // lblPhoneStatus
            // 
            this.lblPhoneStatus.AutoSize = true;
            this.lblPhoneStatus.Font = new System.Drawing.Font("Microsoft Sans Serif", 24F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblPhoneStatus.Location = new System.Drawing.Point(208, 105);
            this.lblPhoneStatus.Name = "lblPhoneStatus";
            this.lblPhoneStatus.Size = new System.Drawing.Size(298, 37);
            this.lblPhoneStatus.TabIndex = 10;
            this.lblPhoneStatus.Text = "Phone: Not Linked";
            // 
            // lblDetails
            // 
            this.lblDetails.AutoSize = true;
            this.lblDetails.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblDetails.Location = new System.Drawing.Point(211, 142);
            this.lblDetails.MaximumSize = new System.Drawing.Size(450, 0);
            this.lblDetails.Name = "lblDetails";
            this.lblDetails.Size = new System.Drawing.Size(97, 20);
            this.lblDetails.TabIndex = 11;
            this.lblDetails.Text = "Last seen: --";
            // 
            // picPhoneStatus
            // 
            this.picPhoneStatus.Location = new System.Drawing.Point(52, 105);
            this.picPhoneStatus.Name = "picPhoneStatus";
            this.picPhoneStatus.Size = new System.Drawing.Size(150, 150);
            this.picPhoneStatus.TabIndex = 9;
            this.picPhoneStatus.TabStop = false;
            this.picPhoneStatus.Paint += new System.Windows.Forms.PaintEventHandler(this.picPhoneStatus_Paint);
            // 
            // chkSound
            // 
            this.chkSound.AutoSize = true;
            this.chkSound.Checked = true;
            this.chkSound.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkSound.Location = new System.Drawing.Point(215, 213);
            this.chkSound.Name = "chkSound";
            this.chkSound.Size = new System.Drawing.Size(142, 17);
            this.chkSound.TabIndex = 53;
            this.chkSound.Text = "sound alert when AWAY";
            this.chkSound.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.chkSound.UseVisualStyleBackColor = true;
            // 
            // cboPhones
            // 
            this.cboPhones.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboPhones.FormattingEnabled = true;
            this.cboPhones.Location = new System.Drawing.Point(52, 283);
            this.cboPhones.Name = "cboPhones";
            this.cboPhones.Size = new System.Drawing.Size(121, 21);
            this.cboPhones.TabIndex = 56;
            this.cboPhones.SelectedIndexChanged += new System.EventHandler(this.cboPhones_SelectedIndexChanged);
            // 
            // btnConnect
            // 
            this.btnConnect.Location = new System.Drawing.Point(179, 281);
            this.btnConnect.Name = "btnConnect";
            this.btnConnect.Size = new System.Drawing.Size(75, 23);
            this.btnConnect.TabIndex = 57;
            this.btnConnect.Text = "CONNECT";
            this.btnConnect.UseVisualStyleBackColor = true;
            this.btnConnect.Click += new System.EventHandler(this.btnConnect_Click);
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(49, 267);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(99, 13);
            this.label1.TabIndex = 58;
            this.label1.Text = "Select Your Phone:";
            // 
            // btnUnlink
            // 
            this.btnUnlink.BackColor = System.Drawing.Color.Firebrick;
            this.btnUnlink.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnUnlink.FlatAppearance.BorderSize = 0;
            this.btnUnlink.FlatStyle = System.Windows.Forms.FlatStyle.Popup;
            this.btnUnlink.Font = new System.Drawing.Font("Microsoft Sans Serif", 6F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnUnlink.ForeColor = System.Drawing.SystemColors.ButtonHighlight;
            this.btnUnlink.Location = new System.Drawing.Point(53, 304);
            this.btnUnlink.Name = "btnUnlink";
            this.btnUnlink.Size = new System.Drawing.Size(46, 16);
            this.btnUnlink.TabIndex = 59;
            this.btnUnlink.Text = "Unlink";
            this.btnUnlink.UseVisualStyleBackColor = false;
            this.btnUnlink.Click += new System.EventHandler(this.btnUnlink_Click);
            // 
            // PhoneTracker
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(684, 391);
            this.Controls.Add(this.btnUnlink);
            this.Controls.Add(this.label1);
            this.Controls.Add(this.btnConnect);
            this.Controls.Add(this.cboPhones);
            this.Controls.Add(this.chkSound);
            this.Controls.Add(this.lblDetails);
            this.Controls.Add(this.lblPhoneStatus);
            this.Controls.Add(this.picPhoneStatus);
            this.Controls.Add(this.panel1);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.Name = "PhoneTracker";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Phone Tracker";
            this.Load += new System.EventHandler(this.PhoneTracker_Load);
            this.panel1.ResumeLayout(false);
            this.panel1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.picPhoneStatus)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Panel panel1;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.PictureBox picPhoneStatus;
        private System.Windows.Forms.Label lblPhoneStatus;
        private System.Windows.Forms.Label lblDetails;
        private System.Windows.Forms.CheckBox chkSound;
        private System.Windows.Forms.ComboBox cboPhones;
        private System.Windows.Forms.Button btnConnect;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Button btnUnlink;
    }
}