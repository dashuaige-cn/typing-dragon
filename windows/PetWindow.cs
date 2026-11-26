using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace TypingDragon
{
    internal sealed class PetWindow : Form
    {
        internal const float DisplayScale = 0.5f;
        internal const int DisplayWidth = (int)(DragonArt.Width * DisplayScale);
        internal const int DisplayHeight = (int)(DragonArt.Height * DisplayScale);

        private const int Layered = 0x00080000;
        private const int ToolWindow = 0x00000080;
        private const int NoActivate = 0x08000000;

        private readonly Stopwatch clock = new Stopwatch();
        private readonly Pose pose = new Pose();
        private readonly LayerSurface surface = new LayerSurface(DisplayWidth, DisplayHeight);
        private readonly Timer timer = new Timer { Interval = 33 };
        private readonly ContextMenuStrip menu = new ContextMenuStrip();
        private readonly NotifyIcon tray = new NotifyIcon();
        private readonly Action<bool> keyDown;
        private readonly Action mouseDown;
        private Point dragOffset;
        private bool dragging;

        public PetWindow()
        {
            Text = "奶龙桌宠";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Size = new Size(DisplayWidth, DisplayHeight);
            surface.Graphics.ScaleTransform(DisplayScale, DisplayScale);
            DockToCorner();

            keyDown = right => pose.Key(right, clock.Elapsed.TotalSeconds);
            mouseDown = pose.Click;
            menu.Items.Add("回到右下角", null, (sender, args) => DockToCorner());
            menu.Items.Add("退出桌宠", null, (sender, args) => Close());
            tray.Text = Text;
            tray.Icon = SystemIcons.Application;
            tray.ContextMenuStrip = menu;
            timer.Tick += (sender, args) => Render();
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams style = base.CreateParams;
                style.ExStyle |= Layered | ToolWindow | NoActivate;
                return style;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            RawInput.Register(Handle);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            clock.Start();
            Render();
            timer.Start();
            tray.Visible = true;
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == RawInput.Message)
                RawInput.Read(m.LParam, keyDown, mouseDown, mouseDown);
            base.WndProc(ref m);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                dragOffset = e.Location;
                dragging = true;
                Capture = true;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragging)
            {
                Point cursor = Cursor.Position;
                Rectangle area = Screen.FromPoint(cursor).WorkingArea;
                Location = new Point(
                    Math.Max(area.Left, Math.Min(area.Right - Width, cursor.X - dragOffset.X)),
                    Math.Max(area.Top, Math.Min(area.Bottom - Height, cursor.Y - dragOffset.Y)));
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left)
                Capture = false;
            if (e.Button == MouseButtons.Right)
                menu.Show(Cursor.Position);
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture)
                dragging = false;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Dispose();
                tray.Dispose();
                menu.Dispose();
                surface.Dispose();
            }
            base.Dispose(disposing);
        }

        private void DockToCorner()
        {
            Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
            Location = new Point(Math.Max(area.Left, area.Right - Width - 12),
                Math.Max(area.Top, area.Bottom - Height - 8));
        }

        private void Render()
        {
            pose.Advance(clock.Elapsed.TotalSeconds);
            timer.Interval = pose.Expression == PetExpression.Laugh ? 15 : 33;
            surface.Graphics.Clear(Color.Transparent);
            DragonArt.Draw(surface.Graphics, pose);
            surface.Present(Handle);
        }
    }
}
