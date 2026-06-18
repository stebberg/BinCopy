namespace BinCopy
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        private NotifyIcon _notifyIcon = null!;
        private ContextMenuStrip _contextMenu = null!;
        private ToolStripMenuItem _encodeMenuItem = null!;
        private ToolStripMenuItem _exitMenuItem = null!;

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
            _contextMenu = new ContextMenuStrip(components);
            _encodeMenuItem = new ToolStripMenuItem();
            _exitMenuItem = new ToolStripMenuItem();
            _notifyIcon = new NotifyIcon(components);
            _contextMenu.SuspendLayout();
            SuspendLayout();
            // 
            // _contextMenu
            // 
            _contextMenu.Items.AddRange(new ToolStripItem[] { _encodeMenuItem, _exitMenuItem });
            _contextMenu.Name = "_contextMenu";
            _contextMenu.Size = new Size(197, 32);
            // 
            // _encodeMenuItem
            // 
            _encodeMenuItem.Name = "_encodeMenuItem";
            _encodeMenuItem.Size = new Size(196, 22);
            _encodeMenuItem.Text = "Encode Clipboard Now";
            _encodeMenuItem.Click += EncodeMenuItem_Click;
            // 
            // _exitMenuItem
            // 
            _exitMenuItem.Name = "_exitMenuItem";
            _exitMenuItem.Size = new Size(32, 19);
            _exitMenuItem.Text = "Exit";
            _exitMenuItem.Click += ExitMenuItem_Click;
            // 
            // _notifyIcon
            // 
            _notifyIcon.ContextMenuStrip = _contextMenu;
            _notifyIcon.Icon = SystemIcons.Application;
            _notifyIcon.Text = "BinCopy - Clipboard Transfer";
            _notifyIcon.Visible = true;
            _notifyIcon.MouseClick += NotifyIcon_MouseClick;
            // 
            // Form1
            // 
            ClientSize = new Size(888, 553);
            FormBorderStyle = FormBorderStyle.FixedToolWindow;
            Name = "Form1";
            Opacity = 0D;
            ShowInTaskbar = false;
            WindowState = FormWindowState.Minimized;
            _contextMenu.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion
    }
}
