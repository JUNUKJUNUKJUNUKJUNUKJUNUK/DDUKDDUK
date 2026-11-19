using System;

namespace TteokBangatgan.Phone.Games
{
    /// <summary>
    /// TempleOS CSprite 바이너리 스트림(Gr.HH / GrSpritePlot.HC)의 직접 해석·플로팅(Sprite3)·보간(SpriteInterpolate).
    /// 원본 DolDoc 바이너리 청크를 수정 없이 그대로 렌더링하고 보간한다.
    /// </summary>
    public static class TempleSprite
    {
        public const byte SPT_END = 0;
        public const byte SPT_COLOR = 1;
        public const byte SPT_DITHER_COLOR = 2;
        public const byte SPT_THICK = 3;
        public const byte SPT_PLANAR_SYMMETRY = 4;
        public const byte SPT_TRANSFORM_ON = 5;
        public const byte SPT_TRANSFORM_OFF = 6;
        public const byte SPT_SHIFT = 7;
        public const byte SPT_PT = 8;
        public const byte SPT_POLYPT = 9;
        public const byte SPT_LINE = 10;
        public const byte SPT_POLYLINE = 11;
        public const byte SPT_RECT = 12;
        public const byte SPT_ROTATED_RECT = 13;
        public const byte SPT_CIRCLE = 14;
        public const byte SPT_ELLIPSE = 15;
        public const byte SPT_POLYGON = 16;
        public const byte SPT_BSPLINE2 = 17;
        public const byte SPT_BSPLINE2_CLOSED = 18;
        public const byte SPT_BSPLINE3 = 19;
        public const byte SPT_BSPLINE3_CLOSED = 20;
        public const byte SPT_FLOOD_FILL = 21;
        public const byte SPT_FLOOD_FILL_NOT = 22;
        public const byte SPT_BITMAP = 23;
        public const byte SPT_ARROW = 26;
        public const byte SPG_TYPE_MASK = 0x7F;

        const double GrScale = 4294967296.0; // 1L << 32 (KernelA.HH GR_SCALE)

        /// <summary>
        /// TempleOS GrSpritePlot.HC Sprite3(dc, x, y, 0, elems) 재현.
        /// </summary>
        public static void Plot(TempleCanvas dc, int x, int y, byte[] elems)
        {
            if (elems == null || elems.Length == 0) return;

            byte oldColor = dc.Color;
            int oldThick = dc.Thick;

            int p = 0;
            while (p < elems.Length)
            {
                byte type = (byte)(elems[p++] & SPG_TYPE_MASK);
                if (type == SPT_END) break;

                switch (type)
                {
                    case SPT_COLOR:
                        dc.Color = elems[p++];
                        break;

                    case SPT_DITHER_COLOR:
                        dc.Color = elems[p];
                        p += 2;
                        break;

                    case SPT_THICK:
                        dc.Thick = ReadI32(elems, ref p);
                        break;

                    case SPT_TRANSFORM_ON:
                    case SPT_TRANSFORM_OFF:
                        break;

                    case SPT_SHIFT:
                        x += ReadI32(elems, ref p);
                        y += ReadI32(elems, ref p);
                        break;

                    case SPT_PT:
                    {
                        int x1 = ReadI32(elems, ref p);
                        int y1 = ReadI32(elems, ref p);
                        dc.PlotThick(x1 + x, y1 + y);
                        break;
                    }

                    case SPT_LINE:
                    case SPT_ARROW:
                    {
                        int x1 = ReadI32(elems, ref p);
                        int y1 = ReadI32(elems, ref p);
                        int x2 = ReadI32(elems, ref p);
                        int y2 = ReadI32(elems, ref p);
                        dc.Line(x1 + x, y1 + y, x2 + x, y2 + y, useThick: true);
                        break;
                    }

                    case SPT_RECT:
                    {
                        int x1 = ReadI32(elems, ref p);
                        int y1 = ReadI32(elems, ref p);
                        int x2 = ReadI32(elems, ref p);
                        int y2 = ReadI32(elems, ref p);
                        dc.Rect(x1 + x, y1 + y, x2 - x1, y2 - y1);
                        break;
                    }

                    case SPT_CIRCLE:
                    {
                        int x1 = ReadI32(elems, ref p);
                        int y1 = ReadI32(elems, ref p);
                        int r = ReadI32(elems, ref p);
                        dc.Circle(x1 + x, y1 + y, r);
                        break;
                    }

                    case SPT_FLOOD_FILL:
                    {
                        int x1 = ReadI32(elems, ref p);
                        int y1 = ReadI32(elems, ref p);
                        dc.FloodFill(x1 + x, y1 + y, notColor: false);
                        break;
                    }

                    case SPT_FLOOD_FILL_NOT:
                    {
                        int x1 = ReadI32(elems, ref p);
                        int y1 = ReadI32(elems, ref p);
                        dc.FloodFill(x1 + x, y1 + y, notColor: true);
                        break;
                    }

                    case SPT_BITMAP:
                    {
                        int x1 = ReadI32(elems, ref p);
                        int y1 = ReadI32(elems, ref p);
                        int w = ReadI32(elems, ref p);
                        int h = ReadI32(elems, ref p);
                        int stride = (w + 7) & ~7;
                        dc.BlotRawBitmap(x1 + x, y1 + y, w, h, stride, elems, p);
                        p += stride * h;
                        break;
                    }

                    case SPT_POLYLINE:
                    {
                        int n = ReadI32(elems, ref p);
                        if (n > 0)
                        {
                            int x1 = ReadI32(elems, ref p);
                            int y1 = ReadI32(elems, ref p);
                            for (int i = 1; i < n; i++)
                            {
                                int x2 = ReadI32(elems, ref p);
                                int y2 = ReadI32(elems, ref p);
                                dc.Line(x1 + x, y1 + y, x2 + x, y2 + y, useThick: true);
                                x1 = x2;
                                y1 = y2;
                            }
                        }
                        break;
                    }

                    default:
                        // 미지원 요소 발견 시 안전 종료
                        p = elems.Length;
                        break;
                }
            }

            dc.Color = oldColor;
            dc.Thick = oldThick;
        }

        /// <summary>
        /// TempleOS GrSpritePlot.HC SpriteInterpolate(t, elems0, elems1) 원본 고정소수점 보간 재현.
        /// dst 버퍼를 재사용해 GC 할당을 피한다.
        /// </summary>
        public static void Interpolate(double t, byte[] elems0, byte[] elems1, byte[] dst)
        {
            long t1 = (long)(GrScale * t);
            long t0 = (1L << 32) - t1;

            byte[] baseSrc = t < 0.5 ? elems0 : elems1;
            Buffer.BlockCopy(baseSrc, 0, dst, 0, baseSrc.Length);

            int p = 0;
            while (p < elems0.Length)
            {
                byte type = (byte)(elems0[p] & SPG_TYPE_MASK);
                if (type == SPT_END) break;
                p++;

                switch (type)
                {
                    case SPT_COLOR:
                        p += 1;
                        break;
                    case SPT_DITHER_COLOR:
                        p += 2;
                        break;
                    case SPT_THICK:
                        p += 4;
                        break;
                    case SPT_TRANSFORM_ON:
                    case SPT_TRANSFORM_OFF:
                        break;

                    case SPT_PT:
                    case SPT_FLOOD_FILL:
                    case SPT_FLOOD_FILL_NOT:
                    case SPT_SHIFT:
                        LerpI32(elems0, elems1, dst, ref p, t0, t1);
                        LerpI32(elems0, elems1, dst, ref p, t0, t1);
                        break;

                    case SPT_RECT:
                    case SPT_LINE:
                    case SPT_ARROW:
                    case SPT_PLANAR_SYMMETRY:
                        LerpI32(elems0, elems1, dst, ref p, t0, t1);
                        LerpI32(elems0, elems1, dst, ref p, t0, t1);
                        LerpI32(elems0, elems1, dst, ref p, t0, t1);
                        LerpI32(elems0, elems1, dst, ref p, t0, t1);
                        break;

                    case SPT_CIRCLE:
                        LerpI32(elems0, elems1, dst, ref p, t0, t1);
                        LerpI32(elems0, elems1, dst, ref p, t0, t1);
                        LerpI32(elems0, elems1, dst, ref p, t0, t1);
                        break;

                    case SPT_BITMAP:
                    {
                        LerpI32(elems0, elems1, dst, ref p, t0, t1);
                        LerpI32(elems0, elems1, dst, ref p, t0, t1);
                        int w = ReadI32(elems0, ref p);
                        int h = ReadI32(elems0, ref p);
                        int stride = (w + 7) & ~7;
                        p += stride * h;
                        break;
                    }

                    case SPT_POLYLINE:
                    {
                        int n = ReadI32(elems0, ref p);
                        for (int i = 0; i < n; i++)
                        {
                            LerpI32(elems0, elems1, dst, ref p, t0, t1);
                            LerpI32(elems0, elems1, dst, ref p, t0, t1);
                        }
                        break;
                    }

                    default:
                        return;
                }
            }
        }

        static void LerpI32(byte[] a, byte[] b, byte[] dst, ref int p, long t0, long t1)
        {
            int v0 = BitConverter.ToInt32(a, p);
            int v1 = BitConverter.ToInt32(b, p);
            int vr = (int)((v0 * t0 + v1 * t1) >> 32);
            dst[p] = (byte)(vr & 0xFF);
            dst[p + 1] = (byte)((vr >> 8) & 0xFF);
            dst[p + 2] = (byte)((vr >> 16) & 0xFF);
            dst[p + 3] = (byte)((vr >> 24) & 0xFF);
            p += 4;
        }

        static int ReadI32(byte[] buf, ref int p)
        {
            int v = BitConverter.ToInt32(buf, p);
            p += 4;
            return v;
        }
    }
}
