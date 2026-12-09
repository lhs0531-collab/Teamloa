// 마지막왕국 스프라이트 파일(.atz) 읽기. 1편·2편·포에버 모두 같은 형식이다.
// (1편 Client.exe 0x435C44 읽기 함수, 0x436060 팔레트 변환을 읽어 확인. 세 게임 .atz 1,066개 중 1,063개가 이 구조와 길이가 딱 맞는다)
//
//  헤더 0x40C바이트: "ATZ0"/"ATZ1" (4) · 프레임 수 int (4) · 모름 (4) · 팔레트 256 × [R, G, B, 모름]
//  프레임마다: 폭 int, 높이 int, 기준점 X int, 기준점 Y int, 모름 int (클라이언트가 쓰는 자리) → 픽셀
//    ATZ0: 1바이트 팔레트 번호 × 폭 × 높이. 팔레트 색이 (0, 0, 0)이면 투명.
//    ATZ1: 2바이트 RGB555 × 폭 × 높이. 0이면 투명.
//    포에버 m182·n026·O018은 같은 내용이 파일 안에 두 번 들어 있다 (앞 절반 = 뒤 절반). 앞 절반만 읽는다.
//  기준점: 프레임 왼쪽 위가 (기준점 X, 기준점 Y)만큼 떨어진 곳에 그려진다 (캐릭터라면 발 밑 칸이 (0, 0)).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace LKSpriteViewer
{
    class AtzFrame
    {
        public int W, H, OX, OY;
        public int Offset;      // 파일 안 픽셀 시작 위치
        public Bitmap Image;    // 처음 그릴 때 만든다
    }

    class AtzFile
    {
        public string Path, Magic;
        public bool Wide;              // 2바이트 픽셀
        public bool Doubled;           // 같은 내용이 두 번 들어 있는 파일 (앞 절반만 씀)
        public int Length;             // 쓰는 길이 (Doubled면 절반)
        public readonly int[] Pal = new int[256];   // ARGB, 0 = 투명
        public readonly List<AtzFrame> Frames = new List<AtzFrame>();
        public Rectangle Bounds;       // 모든 프레임을 기준점에 맞춰 겹친 범위 (기준점 = (0, 0))
        byte[] data;

        // 파일 앞 8바이트로 형식과 프레임 수만 본다. .atz가 아니면 null
        public static string Peek(string path, out int count)
        {
            count = 0;
            try
            {
                using (var f = File.OpenRead(path))
                {
                    var b = new byte[8];
                    if (f.Read(b, 0, 8) != 8) return null;
                    if (b[0] != 'A' || b[1] != 'T' || b[2] != 'Z' || (b[3] != '0' && b[3] != '1')) return null;
                    count = BitConverter.ToInt32(b, 4);
                    return "ATZ" + (char)b[3];
                }
            }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        public static AtzFile Load(string path)
        {
            var a = new AtzFile();
            a.Path = path;
            a.data = File.ReadAllBytes(path);
            var d = a.data;
            if (d.Length < 0x40C || d[0] != 'A' || d[1] != 'T' || d[2] != 'Z' || (d[3] != '0' && d[3] != '1'))
                throw new InvalidDataException(System.IO.Path.GetFileName(path) + ": ATZ0/ATZ1 스프라이트 파일이 아닙니다");
            a.Magic = "ATZ" + (char)d[3];
            int n = BitConverter.ToInt32(d, 4);
            if (n < 0 || n > 100000) throw new InvalidDataException(System.IO.Path.GetFileName(path) + ": 프레임 수가 이상합니다 (" + n + ")");

            for (int i = 0; i < 256; i++)
            {
                int r = d[12 + i * 4], g = d[13 + i * 4], b = d[14 + i * 4];
                a.Pal[i] = (r | g | b) == 0 ? 0 : unchecked((int)0xFF000000) | (r << 16) | (g << 8) | b;
            }

            bool wide = a.Magic == "ATZ1";
            a.Length = d.Length;
            if (!Walk(a, n, wide ? 2 : 1))
            {
                if (IsDoubled(d)) { a.Length = d.Length / 2; a.Doubled = true; }
                if (!a.Doubled || !Walk(a, n, wide ? 2 : 1))
                    throw new InvalidDataException(System.IO.Path.GetFileName(path) + ": 파일 길이가 프레임 정보와 맞지 않습니다");
            }
            a.Wide = wide;

            var bounds = Rectangle.Empty;
            foreach (var f in a.Frames)
            {
                var rc = new Rectangle(f.OX, f.OY, f.W, f.H);
                bounds = bounds.IsEmpty ? rc : Rectangle.Union(bounds, rc);
            }
            a.Bounds = bounds;
            return a;
        }

        static bool IsDoubled(byte[] d)
        {
            if (d.Length % 2 != 0) return false;
            int h = d.Length / 2;
            for (int i = 0; i < h; i++) if (d[i] != d[h + i]) return false;
            return true;
        }

        static bool Walk(AtzFile a, int n, int bpp)
        {
            a.Frames.Clear();
            var d = a.data;
            long p = 0x40C;
            for (int i = 0; i < n; i++)
            {
                if (p + 20 > a.Length) return false;
                var f = new AtzFrame();
                f.W = BitConverter.ToInt32(d, (int)p); f.H = BitConverter.ToInt32(d, (int)p + 4);
                f.OX = BitConverter.ToInt32(d, (int)p + 8); f.OY = BitConverter.ToInt32(d, (int)p + 12);
                if (f.W < 0 || f.H < 0 || f.W > 4096 || f.H > 4096) return false;
                f.Offset = (int)p + 20;
                p += 20 + (long)f.W * f.H * bpp;
                if (p > a.Length) return false;
                a.Frames.Add(f);
            }
            return p == a.Length;
        }

        public Bitmap Image(int i)
        {
            var f = Frames[i];
            if (f.Image != null) return f.Image;
            int w = Math.Max(1, f.W), h = Math.Max(1, f.H);
            var px = new int[w * h];
            for (int k = 0; k < f.W * f.H; k++)
            {
                if (Wide)
                {
                    int v = data[f.Offset + k * 2] | (data[f.Offset + k * 2 + 1] << 8);
                    px[k] = v == 0 ? 0 : Rgb555(v);
                }
                else px[k] = Pal[data[f.Offset + k]];
            }
            var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            var bd = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            for (int y = 0; y < h; y++) Marshal.Copy(px, y * w, bd.Scan0 + y * bd.Stride, w);
            bmp.UnlockBits(bd);
            f.Image = bmp;
            return bmp;
        }

        static int Rgb555(int v)
        {
            int r = (v >> 10) & 31, g = (v >> 5) & 31, b = v & 31;
            return unchecked((int)0xFF000000) | ((r << 3 | r >> 2) << 16) | ((g << 3 | g >> 2) << 8) | (b << 3 | b >> 2);
        }

        // 프레임들을 기준점에 맞춰 cols열로 늘어놓은 한 장 (칸 크기 = Bounds). 칸 사이 1픽셀
        public Bitmap Sheet(int cols, int from, int count, Color back)
        {
            count = Math.Min(count, Frames.Count - from);
            if (count <= 0) return new Bitmap(1, 1);
            cols = Math.Max(1, Math.Min(cols, count));
            int rows = (count + cols - 1) / cols;
            int cw = Math.Max(1, Bounds.Width), ch = Math.Max(1, Bounds.Height);
            var bmp = new Bitmap(cols * (cw + 1) + 1, rows * (ch + 1) + 1, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(back);
                for (int i = 0; i < count; i++)
                {
                    var f = Frames[from + i];
                    int x = 1 + (i % cols) * (cw + 1) + f.OX - Bounds.X, y = 1 + (i / cols) * (ch + 1) + f.OY - Bounds.Y;
                    if (f.W > 0 && f.H > 0) g.DrawImageUnscaled(Image(from + i), x, y);
                }
            }
            return bmp;
        }

        public void Dispose()
        {
            foreach (var f in Frames) if (f.Image != null) { f.Image.Dispose(); f.Image = null; }
        }
    }
}
