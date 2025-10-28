namespace ShutdownTimer
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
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
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            EngageShutdownButton = new Button();
            CancelShutdown = new Button();
            Hour = new NumericUpDown();
            Minute = new NumericUpDown();
            Second = new NumericUpDown();
            label1 = new Label();
            label2 = new Label();
            Second1 = new Label();
            CalculateSecond = new Button();
            TotalSeconds1 = new Label();
            TotalSecondsLabel = new Label();
            ((System.ComponentModel.ISupportInitialize)Hour).BeginInit();
            ((System.ComponentModel.ISupportInitialize)Minute).BeginInit();
            ((System.ComponentModel.ISupportInitialize)Second).BeginInit();
            SuspendLayout();
            // 
            // EngageShutdownButton
            // 
            EngageShutdownButton.Location = new Point(48, 221);
            EngageShutdownButton.Name = "EngageShutdownButton";
            EngageShutdownButton.Size = new Size(368, 133);
            EngageShutdownButton.TabIndex = 0;
            EngageShutdownButton.Text = "Kapatma Zamanla";
            EngageShutdownButton.UseVisualStyleBackColor = true;
            EngageShutdownButton.Click += EngageShutdownButton_Click;
            // 
            // CancelShutdown
            // 
            CancelShutdown.Location = new Point(48, 369);
            CancelShutdown.Name = "CancelShutdown";
            CancelShutdown.Size = new Size(368, 133);
            CancelShutdown.TabIndex = 1;
            CancelShutdown.Text = "İptal Et";
            CancelShutdown.UseVisualStyleBackColor = true;
            CancelShutdown.Click += CancelShutdown_Click;
            // 
            // Hour
            // 
            Hour.Location = new Point(48, 43);
            Hour.Maximum = new decimal(new int[] { 240, 0, 0, 0 });
            Hour.Name = "Hour";
            Hour.Size = new Size(120, 23);
            Hour.TabIndex = 2;
            // 
            // Minute
            // 
            Minute.Location = new Point(48, 89);
            Minute.Maximum = new decimal(new int[] { 60, 0, 0, 0 });
            Minute.Name = "Minute";
            Minute.Size = new Size(120, 23);
            Minute.TabIndex = 3;
            // 
            // Second
            // 
            Second.Location = new Point(48, 135);
            Second.Maximum = new decimal(new int[] { 60, 0, 0, 0 });
            Second.Name = "Second";
            Second.Size = new Size(120, 23);
            Second.TabIndex = 4;
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new Point(48, 25);
            label1.Name = "label1";
            label1.Size = new Size(29, 15);
            label1.TabIndex = 5;
            label1.Text = "Saat";
            label1.Click += label1_Click;
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Location = new Point(48, 71);
            label2.Name = "label2";
            label2.Size = new Size(42, 15);
            label2.TabIndex = 6;
            label2.Text = "Dakika";
            // 
            // Second1
            // 
            Second1.AutoSize = true;
            Second1.Location = new Point(48, 117);
            Second1.Name = "Second1";
            Second1.Size = new Size(41, 15);
            Second1.TabIndex = 7;
            Second1.Text = "Saniye";
            // 
            // CalculateSecond
            // 
            CalculateSecond.Location = new Point(174, 25);
            CalculateSecond.Name = "CalculateSecond";
            CalculateSecond.Size = new Size(242, 133);
            CalculateSecond.TabIndex = 8;
            CalculateSecond.Text = "Dönüştür";
            CalculateSecond.UseVisualStyleBackColor = true;
            CalculateSecond.Click += CalculateSecond_Click;
            // 
            // TotalSeconds1
            // 
            TotalSeconds1.AutoSize = true;
            TotalSeconds1.Location = new Point(48, 177);
            TotalSeconds1.Name = "TotalSeconds1";
            TotalSeconds1.Size = new Size(172, 15);
            TotalSeconds1.TabIndex = 9;
            TotalSeconds1.Text = "Saniye Cinsinden Toplam Süre: ";
            TotalSeconds1.Click += label3_Click;
            // 
            // TotalSecondsLabel
            // 
            TotalSecondsLabel.AutoSize = true;
            TotalSecondsLabel.Location = new Point(226, 177);
            TotalSecondsLabel.Name = "TotalSecondsLabel";
            TotalSecondsLabel.Size = new Size(16, 15);
            TotalSecondsLabel.TabIndex = 10;
            TotalSecondsLabel.Text = " 0";
            TotalSecondsLabel.Click += TotalSeconds_Click;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(483, 537);
            Controls.Add(TotalSecondsLabel);
            Controls.Add(TotalSeconds1);
            Controls.Add(CalculateSecond);
            Controls.Add(Second1);
            Controls.Add(label2);
            Controls.Add(label1);
            Controls.Add(Second);
            Controls.Add(Minute);
            Controls.Add(Hour);
            Controls.Add(CancelShutdown);
            Controls.Add(EngageShutdownButton);
            Name = "Form1";
            Text = "Shutdown Timer";
            Load += Form1_Load;
            ((System.ComponentModel.ISupportInitialize)Hour).EndInit();
            ((System.ComponentModel.ISupportInitialize)Minute).EndInit();
            ((System.ComponentModel.ISupportInitialize)Second).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Button EngageShutdownButton;
        private Button CancelShutdown;
        private NumericUpDown Hour;
        private NumericUpDown Minute;
        private NumericUpDown Second;
        private Label label1;
        private Label label2;
        private Label Second1;
        private Button CalculateSecond;
        private Label TotalSeconds1;
        private Label TotalSecondsLabel;
    }
}
