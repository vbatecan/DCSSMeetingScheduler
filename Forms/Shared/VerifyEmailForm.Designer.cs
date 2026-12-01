namespace DCSSMeetingScheduler
{
    partial class VerifyEmailForm
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.Label lblSubtitle;
        private System.Windows.Forms.Label lblEmail;
        private System.Windows.Forms.TextBox txtEmail;
        private System.Windows.Forms.Label lblCode;
        private System.Windows.Forms.TextBox txtCode;
        private System.Windows.Forms.Label lblCodeHint;
        private System.Windows.Forms.Label lblStatusMessage;
        private System.Windows.Forms.Button btnVerify;
        private System.Windows.Forms.Button btnResend;
        private System.Windows.Forms.Button btnBack;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            lblTitle = new Label();
            lblSubtitle = new Label();
            lblEmail = new Label();
            txtEmail = new TextBox();
            lblCode = new Label();
            txtCode = new TextBox();
            lblCodeHint = new Label();
            lblStatusMessage = new Label();
            btnVerify = new Button();
            btnResend = new Button();
            btnBack = new Button();
            SuspendLayout();

            lblTitle.Font = new Font("Segoe UI", 15F, FontStyle.Bold);
            lblTitle.ForeColor = Color.FromArgb(30, 41, 59);
            lblTitle.Location = new Point(35, 22);
            lblTitle.Name = "lblTitle";
            lblTitle.Size = new Size(370, 32);
            lblTitle.TabIndex = 0;
            lblTitle.Text = "Verify Your Email";
            lblTitle.TextAlign = ContentAlignment.MiddleCenter;

            lblSubtitle.Font = new Font("Segoe UI", 9.5F);
            lblSubtitle.ForeColor = Color.FromArgb(100, 116, 139);
            lblSubtitle.Location = new Point(35, 56);
            lblSubtitle.Name = "lblSubtitle";
            lblSubtitle.Size = new Size(370, 22);
            lblSubtitle.TabIndex = 1;
            lblSubtitle.Text = "Enter the six-digit code sent to your UE email.";
            lblSubtitle.TextAlign = ContentAlignment.MiddleCenter;

            lblEmail.AutoSize = true;
            lblEmail.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
            lblEmail.ForeColor = Color.FromArgb(51, 65, 85);
            lblEmail.Location = new Point(35, 95);
            lblEmail.Name = "lblEmail";
            lblEmail.Size = new Size(105, 15);
            lblEmail.TabIndex = 2;
            lblEmail.Text = "UE Email Address";

            txtEmail.BorderStyle = BorderStyle.FixedSingle;
            txtEmail.Font = new Font("Segoe UI", 10F);
            txtEmail.Location = new Point(35, 115);
            txtEmail.MaxLength = 100;
            txtEmail.Name = "txtEmail";
            txtEmail.PlaceholderText = "name@ue.edu.ph";
            txtEmail.Size = new Size(370, 25);
            txtEmail.TabIndex = 3;

            lblCode.AutoSize = true;
            lblCode.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
            lblCode.ForeColor = Color.FromArgb(51, 65, 85);
            lblCode.Location = new Point(35, 152);
            lblCode.Name = "lblCode";
            lblCode.Size = new Size(106, 15);
            lblCode.TabIndex = 4;
            lblCode.Text = "Verification Code";

            txtCode.BorderStyle = BorderStyle.FixedSingle;
            txtCode.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            txtCode.Location = new Point(35, 172);
            txtCode.MaxLength = 6;
            txtCode.Name = "txtCode";
            txtCode.PlaceholderText = "6-digit code";
            txtCode.Size = new Size(370, 27);
            txtCode.TabIndex = 5;

            lblCodeHint.Font = new Font("Segoe UI", 8.5F);
            lblCodeHint.ForeColor = Color.FromArgb(100, 116, 139);
            lblCodeHint.Location = new Point(35, 204);
            lblCodeHint.Name = "lblCodeHint";
            lblCodeHint.Size = new Size(370, 34);
            lblCodeHint.TabIndex = 6;
            lblCodeHint.Text = "Codes expire after 10 minutes. You have up to five attempts per code. Wait one minute between resend requests.";

            lblStatusMessage.Font = new Font("Segoe UI", 9F);
            lblStatusMessage.ForeColor = Color.FromArgb(220, 38, 38);
            lblStatusMessage.Location = new Point(35, 242);
            lblStatusMessage.Name = "lblStatusMessage";
            lblStatusMessage.Size = new Size(370, 42);
            lblStatusMessage.TabIndex = 7;
            lblStatusMessage.TextAlign = ContentAlignment.MiddleLeft;

            btnVerify.BackColor = Color.FromArgb(0, 64, 0);
            btnVerify.Cursor = Cursors.Hand;
            btnVerify.FlatAppearance.BorderSize = 0;
            btnVerify.FlatStyle = FlatStyle.Flat;
            btnVerify.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            btnVerify.ForeColor = Color.White;
            btnVerify.Location = new Point(35, 294);
            btnVerify.Name = "btnVerify";
            btnVerify.Size = new Size(370, 40);
            btnVerify.TabIndex = 8;
            btnVerify.Text = "Verify Email";
            btnVerify.UseVisualStyleBackColor = false;
            btnVerify.Click += btnVerify_Click;

            btnResend.BackColor = Color.FromArgb(241, 245, 249);
            btnResend.Cursor = Cursors.Hand;
            btnResend.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            btnResend.FlatStyle = FlatStyle.Flat;
            btnResend.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            btnResend.ForeColor = Color.FromArgb(51, 65, 85);
            btnResend.Location = new Point(35, 344);
            btnResend.Name = "btnResend";
            btnResend.Size = new Size(180, 36);
            btnResend.TabIndex = 9;
            btnResend.Text = "Resend Code";
            btnResend.UseVisualStyleBackColor = false;
            btnResend.Click += btnResend_Click;

            btnBack.BackColor = Color.FromArgb(248, 250, 252);
            btnBack.Cursor = Cursors.Hand;
            btnBack.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            btnBack.FlatStyle = FlatStyle.Flat;
            btnBack.Font = new Font("Segoe UI", 9.5F);
            btnBack.ForeColor = Color.FromArgb(71, 85, 105);
            btnBack.Location = new Point(225, 344);
            btnBack.Name = "btnBack";
            btnBack.Size = new Size(180, 36);
            btnBack.TabIndex = 10;
            btnBack.Text = "Back to Login";
            btnBack.UseVisualStyleBackColor = false;
            btnBack.Click += btnBack_Click;

            AcceptButton = btnVerify;
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.White;
            CancelButton = btnBack;
            ClientSize = new Size(440, 405);
            Controls.Add(lblTitle);
            Controls.Add(lblSubtitle);
            Controls.Add(lblEmail);
            Controls.Add(txtEmail);
            Controls.Add(lblCode);
            Controls.Add(txtCode);
            Controls.Add(lblCodeHint);
            Controls.Add(lblStatusMessage);
            Controls.Add(btnVerify);
            Controls.Add(btnResend);
            Controls.Add(btnBack);
            Font = new Font("Segoe UI", 9F);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "VerifyEmailForm";
            StartPosition = FormStartPosition.CenterParent;
            Text = "DCSS Meeting Scheduler - Verify Email";
            ResumeLayout(false);
            PerformLayout();
        }
    }
}

