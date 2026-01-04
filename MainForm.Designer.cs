namespace 遗传算法解决单商旅问题
{
    partial class MainForm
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
            panelMap = new Panel();
            btnStart = new Button();
            btnExport = new Button();
            txtInfo = new RichTextBox();
            labelProgress = new Label();
            progressBar = new ProgressBar();
            btnRefresh = new Button();
            panelData = new Panel();
            SuspendLayout();
            // 
            // panelMap
            // 
            panelMap.BorderStyle = BorderStyle.FixedSingle;
            panelMap.Location = new Point(12, 12);
            panelMap.Name = "panelMap";
            panelMap.Size = new Size(800, 600);
            panelMap.TabIndex = 0;
            panelMap.Paint += PanelMap_Paint;
            // 
            // btnStart
            // 
            btnStart.Location = new Point(818, 12);
            btnStart.Name = "btnStart";
            btnStart.Size = new Size(94, 29);
            btnStart.TabIndex = 4;
            btnStart.Text = "开始计算";
            btnStart.UseVisualStyleBackColor = true;
            btnStart.Click += BtnStart_Click;
            // 
            // btnExport
            // 
            btnExport.Location = new Point(918, 12);
            btnExport.Name = "btnExport";
            btnExport.Size = new Size(94, 29);
            btnExport.TabIndex = 5;
            btnExport.Text = "导出结果";
            btnExport.UseVisualStyleBackColor = true;
            btnExport.Click += BtnExport_Click;
            // 
            // txtInfo
            // 
            txtInfo.Location = new Point(12, 618);
            txtInfo.Name = "txtInfo";
            txtInfo.ReadOnly = true;
            txtInfo.Size = new Size(1381, 300);
            txtInfo.TabIndex = 6;
            txtInfo.Text = "";
            // 
            // labelProgress
            // 
            labelProgress.AutoSize = true;
            labelProgress.Location = new Point(818, 44);
            labelProgress.Name = "labelProgress";
            labelProgress.Size = new Size(54, 20);
            labelProgress.TabIndex = 7;
            labelProgress.Text = "进度：";
            // 
            // progressBar
            // 
            progressBar.Location = new Point(818, 67);
            progressBar.Name = "progressBar";
            progressBar.Size = new Size(294, 29);
            progressBar.TabIndex = 8;
            // 
            // btnRefresh
            // 
            btnRefresh.Location = new Point(1018, 12);
            btnRefresh.Name = "btnRefresh";
            btnRefresh.Size = new Size(94, 29);
            btnRefresh.TabIndex = 9;
            btnRefresh.Text = "刷新视图";
            btnRefresh.UseVisualStyleBackColor = true;
            btnRefresh.Click += BtnRefresh_Click;
            // 
            // panelData
            // 
            panelData.Location = new Point(818, 203);
            panelData.Name = "panelData";
            panelData.Size = new Size(575, 409);
            panelData.TabIndex = 10;
            panelData.Paint += PanelData_Paint;
            panelData.Resize += PanelData_Resize;
            // 
            // MainForm
            // 
            AutoScaleDimensions = new SizeF(9F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1405, 930);
            Controls.Add(panelData);
            Controls.Add(btnRefresh);
            Controls.Add(progressBar);
            Controls.Add(labelProgress);
            Controls.Add(txtInfo);
            Controls.Add(btnExport);
            Controls.Add(btnStart);
            Controls.Add(panelMap);
            Name = "MainForm";
            Text = "MainForm";
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Panel panelMap;
        private Button btnStart;
        private Button btnExport;
        private RichTextBox txtInfo;
        private Label labelProgress;
        private ProgressBar progressBar;
        private Button btnRefresh;
        private Panel panelData;
    }
}