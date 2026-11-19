using System;
using UnityEngine;

namespace TteokBangatgan.Phone.Games.BlackDiamond
{
    public sealed class BlackDiamondBitmap
    {
        public readonly int X, Y, Width, Height, Stride;
        readonly byte[] bytes;
        const int Header = 17;

        public BlackDiamondBitmap(int id)
        {
            var asset = Resources.Load<TextAsset>("TempleOS/BlackDiamond/Bi" + id);
            if (asset == null) throw new InvalidOperationException("Missing BlackDiamond original sprite " + id);
            bytes = asset.bytes;
            if (bytes.Length < Header + 1 || bytes[0] != TempleSprite.SPT_BITMAP)
                throw new InvalidOperationException("Unsupported BlackDiamond sprite stream " + id);
            X = BitConverter.ToInt32(bytes, 1);
            Y = BitConverter.ToInt32(bytes, 5);
            Width = BitConverter.ToInt32(bytes, 9);
            Height = BitConverter.ToInt32(bytes, 13);
            Stride = (Width + 7) & ~7;
            if (bytes.Length != Header + Stride * Height + 1 || bytes[bytes.Length - 1] != 0)
                throw new InvalidOperationException("Corrupt original sprite " + id);
        }

        public void Plot(TempleCanvas dc, int x, int y)
        {
            dc.BlotRawBitmap(x + X, y + Y, Width, Height, Stride, bytes, Header);
        }

        public int Collisions(TempleCanvas dc, int x, int y)
        {
            int count = 0;
            for (int row = 0; row < Height; row++)
            for (int col = 0; col < Width; col++)
            {
                if (bytes[Header + row * Stride + col] == TemplePalette.TRANSPARENT) continue;
                var background = dc.Peek(x + X + col, y + Y + row);
                if (background != TemplePalette.TRANSPARENT && background != TemplePalette.WHITE) count++;
            }
            return count;
        }

        public void PlotRotated(TempleCanvas dc, int x, int y, double radians, bool mirror)
        {
            // GrBlot3 transforms the source rectangle's three corners to I64,
            // then samples its parallelogram using 32.32 fixed-point DDA.
            // GrDC.HC Mat4x4MulXYZ uses arithmetic >>32 (floor for negatives),
            // not a floating-point cast that truncates toward zero.
            long cosine = (long)(Math.Cos(radians) * 4294967296.0);
            long sine = (long)(Math.Sin(radians) * 4294967296.0);
            long x1 = (X * cosine - Y * sine) >> 32;
            long y1 = (X * sine + Y * cosine) >> 32;
            long x2 = ((X + Width) * cosine - Y * sine) >> 32;
            long y2 = ((X + Width) * sine + Y * cosine) >> 32;
            long x3 = (X * cosine - (Y + Height) * sine) >> 32;
            long y3 = (X * sine + (Y + Height) * cosine) >> 32;
            x1 += x; x2 += x; x3 += x;
            y1 += y; y2 += y; y3 += y;
            if (mirror) { x1 = 48 - x1; x2 = 48 - x2; x3 = 48 - x3; }
            long dx1 = x2 - x1, dy1 = y2 - y1, dx2 = x3 - x1, dy2 = y3 - y1;
            long d1 = Math.Max(Math.Abs(dx1), Math.Abs(dy1));
            long d2 = Math.Max(Math.Abs(dx2), Math.Abs(dy2));
            if (d1 != Width || d2 != Height) { d1 *= 2; d2 *= 2; }
            if (d1 == 0 || d2 == 0) return;
            long sx = ((long)Width << 32) / d1, sy = ((long)Height << 32) / d2;
            long ax = (dx1 << 32) / d1, ay = (dy1 << 32) / d1;
            long bx = (dx2 << 32) / d2, by = (dy2 << 32) / d2;
            long xx = x1 << 32, yy = y1 << 32, sourceX = 0;
            int lastX = 0, lastY = 0;
            bool first = true;
            byte oldColor = dc.Color;
            for (long j = 0; j <= d1; j++, xx += ax, yy += ay, sourceX += sx)
            {
                long px = xx, py = yy, sourceY = 0;
                for (long i = 0; i <= d2; i++, px += bx, py += by, sourceY += sy)
                {
                    int targetX = (int)(px >> 32), targetY = (int)(py >> 32);
                    bool duplicate = !first && targetX == lastX && targetY == lastY;
                    first = false; lastX = targetX; lastY = targetY;
                    if (duplicate) continue;
                    int col = (int)(sourceX >> 32), row = (int)(sourceY >> 32);
                    if ((uint)col >= Width || (uint)row >= Height) continue;
                    byte color = bytes[Header + row * Stride + col];
                    if (color == TemplePalette.TRANSPARENT) continue;
                    dc.Color = color;
                    dc.Plot(targetX, targetY);
                }
            }
            dc.Color = oldColor;
        }
    }
}
