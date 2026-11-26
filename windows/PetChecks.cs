using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace TypingDragon
{
    internal static class PetChecks
    {
        public static int Run(string previewPath)
        {
            try
            {
                RawInput.SelfTest();
                var idle = new Pose();
                Require(idle.Expression == PetExpression.Idle && idle.TypingSeconds == 0,
                    "The pet must start idle.");

                var typing = new Pose();
                typing.Key(false, 0.05);
                Require(typing.Expression == PetExpression.Laugh && typing.TypingSeconds == 0 &&
                    typing.Particles.Count == 1,
                    "The first key must start laughing and release a keycap.");
                typing.Advance(0.31);
                Require(typing.Expression == PetExpression.Laugh && typing.TypingSeconds > 0.25,
                    "Slow typing must hold the regular laugh and run its animation.");
                CheckGif();

                var fast = new Pose();
                for (int i = 0; i < 11; i++)
                {
                    double time = 0.05 + i * 0.07;
                    fast.Key(i % 2 == 0, time);
                    fast.Advance(time);
                    PetExpression expected = i < 10 ? PetExpression.Laugh : PetExpression.FastLaugh;
                    Require(fast.Expression == expected, "The eleventh stroke must trigger the fast laugh.");
                }
                Require(fast.TypingSeconds > 0.65, "The fast laugh must continue the burst's animation clock.");

                Pose[] poses = { idle, typing, fast };
                foreach (Pose pose in poses)
                    CheckArt(pose);
                if (previewPath != null)
                    SavePreview(previewPath, poses);

                typing.Advance(1.32);
                Require(typing.Expression == PetExpression.Idle && typing.TypingSeconds == 0,
                    "The regular laugh must return to idle after a short pause.");
                fast.Advance(1.60);
                Require(fast.Expression == PetExpression.FastLaugh,
                    "The fast laugh must stay visible after the typing burst.");
                fast.Key(true, 1.65);
                fast.Advance(2.1);
                Require(fast.Expression == PetExpression.Laugh,
                    "Continued slower typing must return to the regular laugh.");
                for (int i = 1; i <= 25; i++)
                    fast.Advance(2.1 + i * 0.035);
                Require(fast.Expression == PetExpression.Idle && fast.TypingSeconds == 0 &&
                    fast.Particles.Count == 0 && fast.LastKey == -1,
                    "The pet must return to idle and clear keycaps.");
                fast.Click();
                Require(fast.MousePress == 1, "The mouse must react to a click.");

                using (var overlay = new PetWindow())
                {
                    overlay.Show();
                    Application.DoEvents();
                    overlay.Close();
                }
                Console.WriteLine("Typing speeds, idle recovery, mouse, alpha rendering, and overlay startup passed.");
                return 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine(exception);
                return 1;
            }
        }

        private static void CheckGif()
        {
            var gif = new TypingGif();
            Bitmap first = gif.FrameAt(0);
            Require(first.GetPixel(0, 0).A == 0 && first.GetPixel(100, 100).A == 255 &&
                !ReferenceEquals(first, gif.FrameAt(0.021)) && ReferenceEquals(first, gif.FrameAt(1.221)),
                "The embedded GIF must play its frame timings, loop, and keep the backdrop transparent.");
        }

        private static void CheckArt(Pose pose)
        {
            using (var art = new Bitmap(PetWindow.DisplayWidth, PetWindow.DisplayHeight, PixelFormat.Format32bppPArgb))
            {
                using (Graphics graphics = Graphics.FromImage(art))
                {
                    graphics.ScaleTransform(PetWindow.DisplayScale, PetWindow.DisplayScale);
                    DragonArt.Draw(graphics, pose);
                }
                Require(art.GetPixel(0, 0).A == 0 && art.GetPixel(PetWindow.DisplayWidth / 2, 72).A >= 225,
                    pose.Expression + " must have a transparent background and a solid character.");
            }
        }

        private static void SavePreview(string path, Pose[] poses)
        {
            string[] labels = { "待机", "打字", "快速输入" };
            Color[] backgrounds = { Color.FromArgb(44, 53, 72), Color.FromArgb(48, 55, 76), Color.FromArgb(62, 54, 81) };
            using (var preview = new Bitmap(PetWindow.DisplayWidth * poses.Length, PetWindow.DisplayHeight + 34))
            {
                using (Graphics graphics = Graphics.FromImage(preview))
                using (var label = new SolidBrush(Color.FromArgb(239, 232, 247)))
                using (var font = new Font("Microsoft YaHei UI", 12))
                {
                    for (int i = 0; i < poses.Length; i++)
                    {
                        int x = i * PetWindow.DisplayWidth;
                        using (var background = new SolidBrush(backgrounds[i]))
                            graphics.FillRectangle(background, x, 0, PetWindow.DisplayWidth, preview.Height);
                        graphics.DrawString(labels[i], font, label, new PointF(x + 12, 11));
                        graphics.TranslateTransform(x, 29);
                        graphics.ScaleTransform(PetWindow.DisplayScale, PetWindow.DisplayScale);
                        DragonArt.Draw(graphics, poses[i]);
                        graphics.ResetTransform();
                    }
                }
                preview.Save(path, ImageFormat.Png);
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}
