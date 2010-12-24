namespace AssimilationSoftware.TimeKeeper
{
    partial class Form1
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
            this.components = new System.ComponentModel.Container();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Form1));
            this.label1 = new System.Windows.Forms.Label();
            this.startTimeBox = new System.Windows.Forms.TextBox();
            this.label2 = new System.Windows.Forms.Label();
            this.endTimeBox = new System.Windows.Forms.TextBox();
            this.ticketBox = new System.Windows.Forms.ComboBox();
            this.label3 = new System.Windows.Forms.Label();
            this.clientBox = new System.Windows.Forms.ComboBox();
            this.label4 = new System.Windows.Forms.Label();
            this.noteBox = new System.Windows.Forms.TextBox();
            this.label5 = new System.Windows.Forms.Label();
            this.startNow = new System.Windows.Forms.Button();
            this.save = new System.Windows.Forms.Button();
            this.chargeable = new System.Windows.Forms.CheckBox();
            this.endNow = new System.Windows.Forms.CheckBox();
            this.timer1 = new System.Windows.Forms.Timer(this.components);
            this.SuspendLayout();
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(15, 9);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(83, 13);
            this.label1.TabIndex = 0;
            this.label1.Text = "Start Date/Time";
            // 
            // startTimeBox
            // 
            this.startTimeBox.Location = new System.Drawing.Point(15, 26);
            this.startTimeBox.Name = "startTimeBox";
            this.startTimeBox.Size = new System.Drawing.Size(130, 20);
            this.startTimeBox.TabIndex = 0;
            this.startTimeBox.TextChanged += new System.EventHandler(this.timeBox_TextChanged);
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Location = new System.Drawing.Point(151, 9);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(80, 13);
            this.label2.TabIndex = 2;
            this.label2.Text = "End Date/Time";
            // 
            // endTimeBox
            // 
            this.endTimeBox.Location = new System.Drawing.Point(151, 26);
            this.endTimeBox.Name = "endTimeBox";
            this.endTimeBox.Size = new System.Drawing.Size(130, 20);
            this.endTimeBox.TabIndex = 1;
            this.endTimeBox.TextChanged += new System.EventHandler(this.timeBox_TextChanged);
            this.endTimeBox.Enter += new System.EventHandler(this.endTimeBox_Enter);
            this.endTimeBox.KeyPress += new System.Windows.Forms.KeyPressEventHandler(this.endTimeBox_KeyPress);
            this.endTimeBox.Leave += new System.EventHandler(this.UpdateTimerStatus);
            // 
            // ticketBox
            // 
            this.ticketBox.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.Suggest;
            this.ticketBox.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems;
            this.ticketBox.FormattingEnabled = true;
            this.ticketBox.Location = new System.Drawing.Point(287, 26);
            this.ticketBox.Name = "ticketBox";
            this.ticketBox.Size = new System.Drawing.Size(90, 21);
            this.ticketBox.TabIndex = 2;
            this.ticketBox.TextChanged += new System.EventHandler(this.ticketBox_SelectedIndexChanged);
            // 
            // label3
            // 
            this.label3.AutoSize = true;
            this.label3.Location = new System.Drawing.Point(287, 9);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(66, 13);
            this.label3.TabIndex = 5;
            this.label3.Text = "Ticket/Task";
            // 
            // clientBox
            // 
            this.clientBox.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.Suggest;
            this.clientBox.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems;
            this.clientBox.FormattingEnabled = true;
            this.clientBox.Items.AddRange(new object[] {
            "Snowden",
            "BIC",
            "BMA",
            "VALE"});
            this.clientBox.Location = new System.Drawing.Point(383, 26);
            this.clientBox.Name = "clientBox";
            this.clientBox.Size = new System.Drawing.Size(90, 21);
            this.clientBox.TabIndex = 4;
            // 
            // label4
            // 
            this.label4.AutoSize = true;
            this.label4.Location = new System.Drawing.Point(383, 9);
            this.label4.Name = "label4";
            this.label4.Size = new System.Drawing.Size(33, 13);
            this.label4.TabIndex = 7;
            this.label4.Text = "Client";
            // 
            // noteBox
            // 
            this.noteBox.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
                        | System.Windows.Forms.AnchorStyles.Right)));
            this.noteBox.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.Suggest;
            this.noteBox.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.CustomSource;
            this.noteBox.Location = new System.Drawing.Point(479, 26);
            this.noteBox.Name = "noteBox";
            this.noteBox.Size = new System.Drawing.Size(240, 20);
            this.noteBox.TabIndex = 5;
            // 
            // label5
            // 
            this.label5.AutoSize = true;
            this.label5.Location = new System.Drawing.Point(479, 9);
            this.label5.Name = "label5";
            this.label5.Size = new System.Drawing.Size(30, 13);
            this.label5.TabIndex = 9;
            this.label5.Text = "Note";
            // 
            // startNow
            // 
            this.startNow.Location = new System.Drawing.Point(15, 53);
            this.startNow.Name = "startNow";
            this.startNow.Size = new System.Drawing.Size(75, 23);
            this.startNow.TabIndex = 7;
            this.startNow.Text = "Now";
            this.startNow.UseVisualStyleBackColor = true;
            this.startNow.Click += new System.EventHandler(this.startNow_Click);
            // 
            // save
            // 
            this.save.Location = new System.Drawing.Point(479, 53);
            this.save.Name = "save";
            this.save.Size = new System.Drawing.Size(75, 23);
            this.save.TabIndex = 6;
            this.save.Text = "Save";
            this.save.UseVisualStyleBackColor = true;
            this.save.Click += new System.EventHandler(this.save_Click);
            // 
            // chargeable
            // 
            this.chargeable.AutoSize = true;
            this.chargeable.Checked = true;
            this.chargeable.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chargeable.Location = new System.Drawing.Point(287, 56);
            this.chargeable.Name = "chargeable";
            this.chargeable.Size = new System.Drawing.Size(80, 17);
            this.chargeable.TabIndex = 3;
            this.chargeable.Text = "Chargeable";
            this.chargeable.UseVisualStyleBackColor = true;
            // 
            // endNow
            // 
            this.endNow.AutoSize = true;
            this.endNow.Checked = true;
            this.endNow.CheckState = System.Windows.Forms.CheckState.Checked;
            this.endNow.Location = new System.Drawing.Point(151, 56);
            this.endNow.Name = "endNow";
            this.endNow.Size = new System.Drawing.Size(48, 17);
            this.endNow.TabIndex = 8;
            this.endNow.Text = "Now";
            this.endNow.UseVisualStyleBackColor = true;
            this.endNow.CheckedChanged += new System.EventHandler(this.UpdateTimerStatus);
            // 
            // timer1
            // 
            this.timer1.Enabled = true;
            this.timer1.Interval = 1000;
            this.timer1.Tick += new System.EventHandler(this.timer1_Tick);
            // 
            // Form1
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(731, 96);
            this.Controls.Add(this.endNow);
            this.Controls.Add(this.chargeable);
            this.Controls.Add(this.save);
            this.Controls.Add(this.startNow);
            this.Controls.Add(this.label5);
            this.Controls.Add(this.noteBox);
            this.Controls.Add(this.label4);
            this.Controls.Add(this.clientBox);
            this.Controls.Add(this.label3);
            this.Controls.Add(this.ticketBox);
            this.Controls.Add(this.endTimeBox);
            this.Controls.Add(this.label2);
            this.Controls.Add(this.startTimeBox);
            this.Controls.Add(this.label1);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Name = "Form1";
            this.Text = "TimeKeeper";
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.TextBox startTimeBox;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.TextBox endTimeBox;
        private System.Windows.Forms.ComboBox ticketBox;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.ComboBox clientBox;
        private System.Windows.Forms.Label label4;
        private System.Windows.Forms.TextBox noteBox;
        private System.Windows.Forms.Label label5;
        private System.Windows.Forms.Button startNow;
        private System.Windows.Forms.Button save;
        private System.Windows.Forms.CheckBox chargeable;
        private System.Windows.Forms.CheckBox endNow;
        private System.Windows.Forms.Timer timer1;
    }
}

