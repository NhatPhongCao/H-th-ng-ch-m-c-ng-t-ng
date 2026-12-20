namespace Camera;

partial class CameraForm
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
        components = new System.ComponentModel.Container();
        lblThongBao = new Label();
        lblThoiGian = new Label();
        lblNhanVien = new Label();
        lblCaLam = new Label();
        lblDoTuongDong = new Label();
        DongHo = new System.Windows.Forms.Timer(components);
        CameraPic = new PictureBox();
        ((System.ComponentModel.ISupportInitialize)CameraPic).BeginInit();
        SuspendLayout();
        // 
        // lblThongBao
        // 
        lblThongBao.AutoSize = true;
        lblThongBao.Location = new Point(91, 558);
        lblThongBao.MaximumSize = new Size(939, 44);
        lblThongBao.Name = "lblThongBao";
        lblThongBao.Size = new Size(81, 20);
        lblThongBao.TabIndex = 1;
        lblThongBao.Text = "Thông báo";
        // 
        // lblNhanVien
        // 
        lblNhanVien.AutoSize = true;
        lblNhanVien.Location = new Point(91, 610);
        lblNhanVien.MaximumSize = new Size(939, 0);
        lblNhanVien.Name = "lblNhanVien";
        lblNhanVien.Size = new Size(0, 20);
        lblNhanVien.TabIndex = 4;
        // 
        // lblCaLam
        // 
        lblCaLam.AutoSize = true;
        lblCaLam.Location = new Point(91, 638);
        lblCaLam.MaximumSize = new Size(939, 0);
        lblCaLam.Name = "lblCaLam";
        lblCaLam.Size = new Size(0, 20);
        lblCaLam.TabIndex = 5;
        // 
        // lblDoTuongDong
        // 
        lblDoTuongDong.AutoSize = true;
        lblDoTuongDong.Location = new Point(91, 666);
        lblDoTuongDong.MaximumSize = new Size(939, 0);
        lblDoTuongDong.Name = "lblDoTuongDong";
        lblDoTuongDong.Size = new Size(0, 20);
        lblDoTuongDong.TabIndex = 6;
        // 
        // lblThoiGian
        // 
        lblThoiGian.AutoSize = true;
        lblThoiGian.Location = new Point(91, 9);
        lblThoiGian.Name = "lblThoiGian";
        lblThoiGian.Size = new Size(50, 20);
        lblThoiGian.TabIndex = 2;
        lblThoiGian.Text = "label1";
        // 
        // CameraPic
        // 
        CameraPic.Location = new Point(91, 46);
        CameraPic.Name = "CameraPic";
        CameraPic.Size = new Size(939, 503);
        CameraPic.TabIndex = 3;
        CameraPic.TabStop = false;
        // 
        // CameraForm
        // 
        AutoScaleDimensions = new SizeF(8F, 20F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1147, 710);
        Controls.Add(CameraPic);
        Controls.Add(lblDoTuongDong);
        Controls.Add(lblCaLam);
        Controls.Add(lblNhanVien);
        Controls.Add(lblThoiGian);
        Controls.Add(lblThongBao);
        Name = "CameraForm";
        Text = "Camera chấm công";
        ((System.ComponentModel.ISupportInitialize)CameraPic).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblThongBao;
    private Label lblThoiGian;
    private Label lblNhanVien;
    private Label lblCaLam;
    private Label lblDoTuongDong;
    private System.Windows.Forms.Timer DongHo;
    private PictureBox CameraPic;
}
