using System;
using System.Collections.Generic;
using UnityEngine;

namespace TteokBangatgan.Phone.Games
{
    /// <summary>
    /// TempleOS CDC(Device Context)에 대응하는 16색 인덱스 픽셀 버퍼.
    /// 좌상단 (0, 0), 우하단 (Width-1, Height-1) 좌표계를 사용하며,
    /// 안티앨리어싱/블러 없는 순수 픽셀 드로잉(GrPlot, GrLine, GrCircle, GrFloodFill, GrBlot, GrPrint)을 수행한다.
    /// </summary>
    public sealed class TempleCanvas
    {
        public readonly int Width;
        public readonly int Height;
        public readonly byte[] Body;

        public byte Color = TemplePalette.BLACK;
        public int Thick = 1;

        readonly Color32[] _rgbaBuffer;
        readonly Stack<int> _floodStack = new Stack<int>(512);

        // GrMath.HC Circle 상수 (KernelA.HH: GR_SCALE1_BITS=24, GR_SCALE2_BITS=32)
        const int GrScale1Bits = 24;
        const int GrScale2Bits = 32;

        public TempleCanvas(int width, int height)
        {
            Width = width;
            Height = height;
            Body = new byte[width * height];
            _rgbaBuffer = new Color32[width * height];
            Fill(TemplePalette.TRANSPARENT);
        }

        public void Fill(byte color = TemplePalette.TRANSPARENT)
        {
            for (int i = 0; i < Body.Length; i++) Body[i] = color;
        }

        public byte Peek(int x, int y)
        {
            if ((uint)x >= (uint)Width || (uint)y >= (uint)Height) return TemplePalette.TRANSPARENT;
            return Body[y * Width + x];
        }

        public void Plot(int x, int y)
        {
            if ((uint)x >= (uint)Width || (uint)y >= (uint)Height) return;
            Body[y * Width + x] = Color;
        }

        /// <summary>
        /// TempleOS GrPlot3의 pen_brushes[thick] 규칙 재현 (Adam/Gr/GrInitB.HC).
        /// thick=1: 1x1 점, thick=2: (x-1,y-1)..(x,y) 2x2 블록, 그 이상: 원형 디스크 브러시.
        /// </summary>
        public void PlotThick(int x, int y)
        {
            if (Thick <= 1)
            {
                Plot(x, y);
                return;
            }
            int w = Thick >> 1;
            int k = Thick + 1;
            int rr = k * k;
            for (int py = 1; py < k; py++)
            {
                int dy = py * 2 - k;
                int dy2 = dy * dy;
                for (int px = 1; px < k; px++)
                {
                    int dx = px * 2 - k;
                    if (dy2 + dx * dx < rr)
                        Plot(x - w + (px - 1), y - w + (py - 1));
                }
            }
        }

        /// <summary>
        /// TempleOS GrMath.HC Line() 고정소수점(32-bit) 선분 알고리즘.
        /// </summary>
        public void Line(int x1, int y1, int x2, int y2, bool useThick = true)
        {
            long dx = x2 - x1;
            long dy = y2 - y1;
            long adx = Math.Abs(dx);
            long ady = Math.Abs(dy);

            if (adx >= ady)
            {
                if (adx > 0)
                {
                    long stepX = dx >= 0 ? (1L << 32) : -(1L << 32);
                    long stepY = (dy << 32) / adx;
                    long curX = (long)x1 << 32;
                    long curY = (long)y1 << 32;
                    for (long i = 0; i <= adx; i++)
                    {
                        int px = (int)(curX >> 32);
                        int py = (int)(curY >> 32);
                        if (useThick) PlotThick(px, py); else Plot(px, py);
                        curX += stepX;
                        curY += stepY;
                    }
                }
                else
                {
                    if (useThick) PlotThick(x1, y1); else Plot(x1, y1);
                }
            }
            else
            {
                long stepY = dy >= 0 ? (1L << 32) : -(1L << 32);
                long stepX = (dx << 32) / ady;
                long curX = (long)x1 << 32;
                long curY = (long)y1 << 32;
                for (long i = 0; i <= ady; i++)
                {
                    int px = (int)(curX >> 32);
                    int py = (int)(curY >> 32);
                    if (useThick) PlotThick(px, py); else Plot(px, py);
                    curX += stepX;
                    curY += stepY;
                }
            }
        }

        /// <summary>
        /// TempleOS GrMath.HC Circle() 원본 알고리즘 재현.
        /// </summary>
        public void Circle(int cx, int cy, int radius, int step = 1, double startRadians = 0.0, double lenRadians = 2.0 * Math.PI)
        {
            if (radius <= 0 || step == 0) return;
            long len = (long)Math.Ceiling(lenRadians * radius);
            double t = 1.0 / radius;
            long c = (long)((1L << GrScale1Bits) * Math.Cos(t));
            long s1, s2;
            if (step < 0)
            {
                step = -step;
                s2 = (long)((1L << GrScale1Bits) * Math.Sin(t));
                s1 = -s2;
            }
            else
            {
                s1 = (long)((1L << GrScale1Bits) * Math.Sin(t));
                s2 = -s1;
            }

            long x, y;
            if (startRadians != 0.0)
            {
                x = (long)(radius * Math.Cos(startRadians));
                y = (long)(-radius * Math.Sin(startRadians));
            }
            else
            {
                x = radius;
                y = 0;
            }
            x <<= GrScale2Bits;
            y <<= GrScale2Bits;

            for (long i = 0; i <= len; i += step)
            {
                Plot(cx + (int)(x >> GrScale2Bits), cy + (int)(y >> GrScale2Bits));
                for (int j = 0; j < step; j++)
                {
                    long x1 = (c * x + s1 * y) >> GrScale1Bits;
                    long y1 = (s2 * x + c * y) >> GrScale1Bits;
                    x = x1;
                    y = y1;
                }
            }
        }

        public void Rect(int x, int y, int w, int h)
        {
            int x0 = Math.Max(0, x);
            int y0 = Math.Max(0, y);
            int x1 = Math.Min(Width, x + w);
            int y1 = Math.Min(Height, y + h);
            for (int py = y0; py < y1; py++)
            {
                int row = py * Width;
                for (int px = x0; px < x1; px++)
                    Body[row + px] = Color;
            }
        }

        /// <summary>
        /// TempleOS GrFloodFill(dc, x, y, not_color=FALSE) — 4방향 연결 영역을 현재 dc.Color로 채운다.
        /// </summary>
        public void FloodFill(int startX, int startY, bool notColor = false)
        {
            if ((uint)startX >= (uint)Width || (uint)startY >= (uint)Height) return;
            byte fill = Color;
            byte target = Body[startY * Width + startX];
            if (!notColor && target == fill) return;
            if (notColor && target == fill) return;

            _floodStack.Clear();
            _floodStack.Push(startY * Width + startX);

            while (_floodStack.Count > 0)
            {
                int idx = _floodStack.Pop();
                byte cur = Body[idx];
                if (notColor ? cur == fill : cur != target) continue;

                Body[idx] = fill;
                int px = idx % Width;
                int py = idx / Width;

                if (px > 0) _floodStack.Push(idx - 1);
                if (px + 1 < Width) _floodStack.Push(idx + 1);
                if (py > 0) _floodStack.Push(idx - Width);
                if (py + 1 < Height) _floodStack.Push(idx + Width);
            }
        }

        public void Blot(int dstX, int dstY, TempleCanvas src)
        {
            for (int sy = 0; sy < src.Height; sy++)
            {
                int dy = dstY + sy;
                if ((uint)dy >= (uint)Height) continue;
                int sRow = sy * src.Width;
                int dRow = dy * Width;
                for (int sx = 0; sx < src.Width; sx++)
                {
                    byte px = src.Body[sRow + sx];
                    if (px == TemplePalette.TRANSPARENT) continue;
                    int dx = dstX + sx;
                    if ((uint)dx < (uint)Width)
                        Body[dRow + dx] = px;
                }
            }
        }

        public void BlotRawBitmap(int dstX, int dstY, int bmpWidth, int bmpHeight, int stride, byte[] data, int offset)
        {
            for (int sy = 0; sy < bmpHeight; sy++)
            {
                int dy = dstY + sy;
                if ((uint)dy >= (uint)Height) continue;
                int sRow = offset + sy * stride;
                int dRow = dy * Width;
                for (int sx = 0; sx < bmpWidth; sx++)
                {
                    byte px = data[sRow + sx];
                    if (px == TemplePalette.TRANSPARENT) continue;
                    int dx = dstX + sx;
                    if ((uint)dx < (uint)Width)
                        Body[dRow + dx] = px;
                }
            }
        }

        /// <summary>
        /// TempleOS GrPrint(dc, x, y, text) — FontStd.HC 원본 8x8 비트맵 폰트로 출력한다.
        /// </summary>
        public void Print(int x, int y, string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            int cx = x;
            int cy = y;
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if (ch == '\n')
                {
                    cx = x;
                    cy += TempleFont.Height;
                    continue;
                }
                int code = ch < 256 ? ch : '?';
                ulong glyph = TempleFont.Glyphs[code];
                for (int row = 0; row < 8; row++)
                {
                    byte bits = (byte)((glyph >> (row * 8)) & 0xFF);
                    if (bits == 0) continue;
                    int py = cy + row;
                    if ((uint)py >= (uint)Height) continue;
                    int rowOff = py * Width;
                    for (int col = 0; col < 8; col++)
                    {
                        if ((bits & (1 << col)) != 0)
                        {
                            int px = cx + col;
                            if ((uint)px < (uint)Width)
                                Body[rowOff + px] = Color;
                        }
                    }
                }
                cx += TempleFont.Width;
            }
        }

        public Texture2D CreateTexture()
        {
            var tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                anisoLevel = 0,
                hideFlags = HideFlags.HideAndDontSave
            };
            FlushToTexture(tex);
            return tex;
        }

        public void FlushToTexture(Texture2D texture)
        {
            for (int y = 0; y < Height; y++)
            {
                int srcRow = y * Width;
                int dstRow = (Height - 1 - y) * Width;
                for (int x = 0; x < Width; x++)
                    _rgbaBuffer[dstRow + x] = TemplePalette.Get(Body[srcRow + x]);
            }
            texture.SetPixels32(_rgbaBuffer);
            texture.Apply(false, false);
        }
    }
}
