using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace W2ColormapGen.UI
{
    /// <summary>
    /// Inherits from PictureBox; adds Interpolation Mode Setting and minimap functionality
    /// </summary>
    public class MinimapPictureBox : PictureBox
    {
        public InterpolationMode InterpolationMode { get; set; }

        public ScrollableControl ScrollableTarget { get; set; }

        private Point lastMouseLocation; // Used to track the last mouse position during dragging
        private bool isDragging;

        public MinimapPictureBox()
        {
            SizeMode = PictureBoxSizeMode.Zoom;
            DoubleBuffered = true;
        }

        protected override void OnPaint(PaintEventArgs paintEventArgs)
        {
            paintEventArgs.Graphics.InterpolationMode = InterpolationMode;
            base.OnPaint(paintEventArgs);

            if (ScrollableTarget == null || !TryGetImageRect(out RectangleF imageRect, out float scale))
                return;

            Graphics g = paintEventArgs.Graphics;

            int scrollX = ScrollableTarget.HorizontalScroll.Visible ? ScrollableTarget.HorizontalScroll.Value : 0;
            int scrollY = ScrollableTarget.VerticalScroll.Visible ? ScrollableTarget.VerticalScroll.Value : 0;

            float rectX = imageRect.X + scrollX * scale;
            float rectY = imageRect.Y + scrollY * scale;
            float rectW = ScrollableTarget.ClientSize.Width * scale;
            float rectH = ScrollableTarget.ClientSize.Height * scale;

            float maxW = Math.Max(0f, imageRect.Right - rectX);
            float maxH = Math.Max(0f, imageRect.Bottom - rectY);
            rectW = Math.Min(rectW, maxW);
            rectH = Math.Min(rectH, maxH);

            Rectangle visibleRect = Rectangle.Round(new RectangleF(rectX, rectY, rectW, rectH));
            if (visibleRect.Width > 0 && visibleRect.Height > 0)
            {
                g.DrawRectangle(Pens.White, visibleRect);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && ScrollableTarget != null && TryGetImageRect(out _, out _))
            {
                isDragging = true;
                Cursor = Cursors.SizeAll;
                ScrollTargetToPoint(e.Location);
            }

            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (isDragging && ScrollableTarget != null)
            {
                ScrollTargetToPoint(e.Location);
            }

            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                isDragging = false;

                Cursor = Cursors.Default;
            }

            base.OnMouseUp(e);
        }

        private bool TryGetImageRect(out RectangleF imageRect, out float scale)
        {
            imageRect = RectangleF.Empty;
            scale = 1f;

            if (Image == null || Image.Width <= 0 || Image.Height <= 0 || ClientSize.Width <= 0 || ClientSize.Height <= 0)
                return false;

            float scaleX = ClientSize.Width / (float)Image.Width;
            float scaleY = ClientSize.Height / (float)Image.Height;
            scale = Math.Min(scaleX, scaleY);

            float drawW = Image.Width * scale;
            float drawH = Image.Height * scale;
            float offsetX = (ClientSize.Width - drawW) / 2f;
            float offsetY = (ClientSize.Height - drawH) / 2f;

            imageRect = new RectangleF(offsetX, offsetY, drawW, drawH);
            return true;
        }

        private void ScrollTargetToPoint(Point minimapPoint)
        {
            if (!TryGetImageRect(out RectangleF imageRect, out float scale))
                return;

            float clampedX = Math.Clamp(minimapPoint.X, imageRect.Left, imageRect.Right);
            float clampedY = Math.Clamp(minimapPoint.Y, imageRect.Top, imageRect.Bottom);

            float canvasX = (clampedX - imageRect.X) / scale;
            float canvasY = (clampedY - imageRect.Y) / scale;

            int targetScrollX = (int)Math.Round(canvasX - ScrollableTarget.ClientSize.Width / 2f);
            int targetScrollY = (int)Math.Round(canvasY - ScrollableTarget.ClientSize.Height / 2f);

            int maxScrollX = Math.Max(0, ScrollableTarget.HorizontalScroll.Maximum - ScrollableTarget.HorizontalScroll.LargeChange + 1);
            int maxScrollY = Math.Max(0, ScrollableTarget.VerticalScroll.Maximum - ScrollableTarget.VerticalScroll.LargeChange + 1);

            ScrollableTarget.HorizontalScroll.Value = Math.Clamp(targetScrollX, 0, maxScrollX);
            ScrollableTarget.VerticalScroll.Value = Math.Clamp(targetScrollY, 0, maxScrollY);

            ScrollableTarget.PerformLayout();
            Invalidate();
        }
    }
}
