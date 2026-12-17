using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;

namespace Windows_Programming_project
{
    public static class ImageHelper
    {
        public static Image LoadImageFillFrame(string path, string fallbackText, int targetWidth, int targetHeight)
        {
            if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
            {
                try
                {
                    using (Image source = Image.FromFile(path))
                    {
                        float sourceRatio = (float)source.Width / source.Height;
                        float targetRatio = (float)targetWidth / targetHeight;

                        int cropW, cropH, cropX, cropY;
                        if (sourceRatio > targetRatio)
                        {
                            cropH = source.Height;
                            cropW = (int)(source.Height * targetRatio);
                            cropX = (source.Width - cropW) / 2;
                            cropY = 0;
                        }
                        else
                        {
                            cropW = source.Width;
                            cropH = (int)(source.Width / targetRatio);
                            cropX = 0;
                            cropY = (source.Height - cropH) / 2;
                        }

                        Bitmap result = new Bitmap(targetWidth, targetHeight);
                        using (Graphics g = Graphics.FromImage(result))
                        {
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            g.SmoothingMode = SmoothingMode.HighQuality;
                            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                            g.DrawImage(source,
                                new Rectangle(0, 0, targetWidth, targetHeight),
                                new Rectangle(cropX, cropY, cropW, cropH),
                                GraphicsUnit.Pixel);
                        }
                        return result;
                    }
                }
                catch { }
            }
            return CreatePlaceholderBitmap(targetWidth, targetHeight, fallbackText);
        }

        public static Image LoadImageKeepAspect(string path, string fallbackText, int width, int height)
        {
            if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
            {
                try
                {
                    using (Image source = Image.FromFile(path))
                        return new Bitmap(source);
                }
                catch { }
            }
            return CreatePlaceholderBitmap(width, height, fallbackText);
        }

        public static Bitmap CreatePlaceholderBitmap(int width, int height, string text)
        {
            Bitmap bmp = new Bitmap(width, height);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.FromArgb(40, 35, 30));
                using (Pen borderPen = new Pen(AppTheme.GoldMain, 2))
                    g.DrawRectangle(borderPen, 1, 1, width - 3, height - 3);

                float fontSize = width <= 55 ? 7F : (width <= 150 ? 10F : 12.5F);
                using (Font font = new Font("Segoe UI", fontSize, FontStyle.Bold))
                using (Brush textBrush = new SolidBrush(AppTheme.GoldMain))
                using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    g.DrawString(text, font, textBrush, new RectangleF(2, 2, width - 4, height - 4), sf);
                }
            }
            return bmp;
        }
    }
}