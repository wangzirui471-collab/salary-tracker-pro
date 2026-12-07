using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;

namespace SalaryTrackerDesktop
{
    public static class AppIconHelper
    {
        public static Bitmap CreateLogoBitmap(int size)
        {
            Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(Color.Transparent);

                float pad = size * 0.04f;
                float boxSize = size - pad * 2f;
                float corner = size * 0.24f;

                using (GraphicsPath bgPath = CreateRoundedRect(pad, pad, boxSize, boxSize, corner))
                using (LinearGradientBrush bgBrush = new LinearGradientBrush(
                    new PointF(pad, pad),
                    new PointF(pad + boxSize, pad + boxSize),
                    Color.FromArgb(255, 15, 23, 42),
                    Color.FromArgb(255, 30, 27, 75)))
                {
                    g.FillPath(bgBrush, bgPath);
                    using (Pen rimPen = new Pen(Color.FromArgb(140, 56, 189, 248), Math.Max(1f, size * 0.025f)))
                    {
                        g.DrawPath(rimPen, bgPath);
                    }
                }

                float cx = size / 2f;
                float cy = size / 2f;
                float outerR = size * 0.34f;
                float strokeW = Math.Max(1.6f, size * 0.085f);

                using (Pen trackPen = new Pen(Color.FromArgb(70, 255, 255, 255), strokeW))
                {
                    g.DrawEllipse(trackPen, cx - outerR, cy - outerR, outerR * 2f, outerR * 2f);
                }

                using (LinearGradientBrush goldBrush = new LinearGradientBrush(
                    new PointF(cx - outerR, cy - outerR),
                    new PointF(cx + outerR, cy + outerR),
                    Color.FromArgb(255, 251, 191, 36),
                    Color.FromArgb(255, 245, 158, 11)))
                using (Pen goldPen = new Pen(goldBrush, strokeW))
                {
                    goldPen.StartCap = LineCap.Round;
                    goldPen.EndCap = LineCap.Round;
                    g.DrawArc(goldPen, cx - outerR, cy - outerR, outerR * 2f, outerR * 2f, -110f, 225f);
                }

                using (LinearGradientBrush skyBrush = new LinearGradientBrush(
                    new PointF(cx - outerR, cy + outerR),
                    new PointF(cx + outerR, cy - outerR),
                    Color.FromArgb(255, 56, 189, 248),
                    Color.FromArgb(255, 129, 140, 248)))
                using (Pen skyPen = new Pen(skyBrush, strokeW))
                {
                    skyPen.StartCap = LineCap.Round;
                    skyPen.EndCap = LineCap.Round;
                    g.DrawArc(skyPen, cx - outerR, cy - outerR, outerR * 2f, outerR * 2f, 128f, 95f);
                }

                // 小时钟指针装饰
                using (Pen handPen = new Pen(Color.FromArgb(220, 253, 224, 71), Math.Max(1.2f, size * 0.042f)))
                {
                    handPen.StartCap = LineCap.Round;
                    handPen.EndCap = LineCap.Round;
                    float hAngle = (float)(-65.0 * Math.PI / 180.0);
                    g.DrawLine(handPen, cx, cy, cx + (float)Math.Cos(hAngle) * (outerR * 0.62f), cy + (float)Math.Sin(hAngle) * (outerR * 0.62f));
                }

                // 中心醒目的人民币符号
                float fontSize = Math.Max(7f, size * 0.36f);
                using (Font font = new Font("Microsoft YaHei", fontSize, FontStyle.Bold, GraphicsUnit.Pixel))
                using (StringFormat sf = new StringFormat())
                using (SolidBrush textBrush = new SolidBrush(Color.FromArgb(255, 255, 255, 255)))
                using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(140, 15, 23, 42)))
                {
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    RectangleF textRect = new RectangleF(0f, size * 0.03f, size, size);
                    RectangleF shadowRect = new RectangleF(size * 0.02f, size * 0.05f, size, size);
                    g.DrawString("¥", font, shadowBrush, shadowRect, sf);
                    g.DrawString("¥", font, textBrush, textRect, sf);
                }
            }
            return bmp;
        }

        public static byte[] BuildIcoBytes()
        {
            int[] sizes = new int[] { 16, 32, 48, 64, 128 };
            List<byte[]> pngFrames = new List<byte[]>();
            foreach (int sz in sizes)
            {
                using (Bitmap bmp = CreateLogoBitmap(sz))
                using (MemoryStream pngMs = new MemoryStream())
                {
                    bmp.Save(pngMs, ImageFormat.Png);
                    pngFrames.Add(pngMs.ToArray());
                }
            }

            using (MemoryStream ms = new MemoryStream())
            using (BinaryWriter bw = new BinaryWriter(ms))
            {
                bw.Write((short)0);
                bw.Write((short)1);
                bw.Write((short)sizes.Length);

                int offset = 6 + 16 * sizes.Length;
                for (int i = 0; i < sizes.Length; i++)
                {
                    int sz = sizes[i];
                    byte[] frame = pngFrames[i];
                    bw.Write((byte)(sz >= 256 ? 0 : sz));
                    bw.Write((byte)(sz >= 256 ? 0 : sz));
                    bw.Write((byte)0);
                    bw.Write((byte)0);
                    bw.Write((short)1);
                    bw.Write((short)32);
                    bw.Write(frame.Length);
                    bw.Write(offset);
                    offset += frame.Length;
                }

                for (int i = 0; i < pngFrames.Count; i++)
                {
                    bw.Write(pngFrames[i]);
                }
                bw.Flush();
                return ms.ToArray();
            }
        }

        public static Icon CreateManagedAppIcon(int targetSize)
        {
            byte[] icoBytes = BuildIcoBytes();
            using (MemoryStream ms = new MemoryStream(icoBytes))
            {
                return new Icon(ms, targetSize, targetSize);
            }
        }

        public static void SaveIcoFile(string path)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            File.WriteAllBytes(path, BuildIcoBytes());
        }

        public static GraphicsPath CreateRoundedRect(float x, float y, float width, float height, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = Math.Min(radius * 2f, Math.Min(width, height));
            if (d <= 0.1f)
            {
                path.AddRectangle(new RectangleF(x, y, width, height));
                return path;
            }
            path.AddArc(x, y, d, d, 180f, 90f);
            path.AddArc(x + width - d, y, d, d, 270f, 90f);
            path.AddArc(x + width - d, y + height - d, d, d, 0f, 90f);
            path.AddArc(x, y + height - d, d, d, 90f, 90f);
            path.CloseFigure();
            return path;
        }
    }
}
