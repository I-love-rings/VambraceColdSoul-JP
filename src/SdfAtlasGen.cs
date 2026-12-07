// SdfAtlasGen.cs — TTF から TextMeshPro（旧版 / Unity 5.6 系）用の SDF アトラスを作るツール
// WPF の GlyphTypeface でグリフ輪郭と正確な寸法を取り出し、高解像度で塗りつぶしてから
// ユークリッド距離変換（Felzenszwalb）で符号付き距離を求め、縮小してアトラスに詰めます。
//   SdfAtlasGen.exe <font.ttf> <charset.txt> <出力.bytes> [pointSize=48] [padding=5] [atlas=4096] [supersample=4]
// 出力 (.bytes) は gzip 圧縮した次の形式（すべてリトルエンディアン）:
//   "VSDF" int32 version(1)
//   string(UTF-8, 先頭に int32 長さ) フォント名
//   float x 14: PointSize LineHeight Ascender Descender CapHeight Underline UnderlineThickness
//               Strikethrough SuperscriptOffset SubscriptOffset TabWidth Padding AtlasWidth AtlasHeight
//   int32 glyphCount, glyphCount x { int32 id, float x y w h xOffset yOffset xAdvance }
//   byte[AtlasWidth*AtlasHeight] Alpha8（Unity の並び＝下の行から）
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

class SdfAtlasGen
{
    class G { public int id, w, h, x, y; public float xo, yo, adv; public byte[] sdf; }

    [STAThread]
    static int Main(string[] a)
    {
        if (a.Length < 3) { Console.WriteLine("usage: SdfAtlasGen font.ttf charset.txt out.bytes [pt] [pad] [atlas] [ss]"); return 1; }
        int pt = a.Length > 3 ? int.Parse(a[3]) : 48;
        int pad = a.Length > 4 ? int.Parse(a[4]) : 5;
        int atlas = a.Length > 5 ? int.Parse(a[5]) : 4096;
        int ss = a.Length > 6 ? int.Parse(a[6]) : 4;
        var tf = new GlyphTypeface(new Uri(Path.GetFullPath(a[0])));
        string chars = File.ReadAllText(a[1], Encoding.UTF8);
        float gradient = pad + 1; // TMP の _GradientScale と同じ（アトラス上で ±gradient px の範囲を 0..1 に収める）

        var glyphs = new List<G>();
        var seen = new HashSet<int>();
        int missing = 0;
        foreach (char ch in chars)
        {
            int code = ch;
            if (code < 0x20 || !seen.Add(code)) continue;
            ushort gi;
            if (!tf.CharacterToGlyphMap.TryGetValue(code, out gi)) { missing++; continue; }
            var g = new G { id = code, adv = (float)(tf.AdvanceWidths[gi] * pt) };
            Geometry geo = tf.GetGlyphOutline(gi, pt * ss, pt * ss);
            Rect b = geo.Bounds;
            if (geo.IsEmpty() || b.IsEmpty || b.Width <= 0 || b.Height <= 0)
            {
                glyphs.Add(g); // 空白文字: 幅 0、送り幅だけ
                continue;
            }
            int x0 = (int)Math.Floor(b.Left / ss), y0 = (int)Math.Floor(b.Top / ss);
            int x1 = (int)Math.Ceiling(b.Right / ss), y1 = (int)Math.Ceiling(b.Bottom / ss);
            g.w = x1 - x0; g.h = y1 - y0;
            g.xo = x0; g.yo = -y0; // yOffset = ベースラインからグリフ上端までの高さ（上向き正）
            int cw = g.w + pad * 2, chh = g.h + pad * 2;
            int W = cw * ss, H = chh * ss;
            // 高解像度で塗りつぶす
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                dc.PushTransform(new TranslateTransform(-(x0 - pad) * ss, -(y0 - pad) * ss));
                dc.DrawGeometry(Brushes.White, null, geo);
                dc.Pop();
            }
            var rtb = new RenderTargetBitmap(W, H, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(dv);
            var px = new byte[W * H * 4];
            rtb.CopyPixels(px, W * 4, 0);
            var inside = new bool[W * H];
            for (int i = 0; i < W * H; i++) inside[i] = px[i * 4 + 3] >= 128;
            float[] dIn = Edt(inside, W, H, false);  // 内側の画素から外側までの距離
            float[] dOut = Edt(inside, W, H, true);  // 外側の画素から内側までの距離
            g.sdf = new byte[cw * chh];
            for (int y = 0; y < chh; y++)
                for (int x = 0; x < cw; x++)
                {
                    double sum = 0;
                    for (int sy = 0; sy < ss; sy++)
                        for (int sx = 0; sx < ss; sx++)
                        {
                            int i = (y * ss + sy) * W + (x * ss + sx);
                            sum += inside[i] ? (Math.Sqrt(dIn[i]) - 0.5) : -(Math.Sqrt(dOut[i]) - 0.5);
                        }
                    double d = sum / (ss * ss) / ss; // アトラス画素単位
                    double v = 0.5 + d / (2 * gradient);
                    g.sdf[y * cw + x] = (byte)Math.Max(0, Math.Min(255, Math.Round(v * 255)));
                }
            glyphs.Add(g);
            if (glyphs.Count % 500 == 0) Console.WriteLine("  {0} glyphs...", glyphs.Count);
        }

        // 高さ順に棚詰め
        var order = new List<G>(glyphs);
        order.Sort((p, q) => q.h != p.h ? q.h.CompareTo(p.h) : q.w.CompareTo(p.w));
        var tex = new byte[atlas * atlas]; // 上の行から（後で反転）
        int cx = 0, cy = 0, rowH = 0;
        foreach (var g in order)
        {
            if (g.sdf == null) continue;
            int cw = g.w + pad * 2, chh = g.h + pad * 2;
            if (cx + cw > atlas) { cx = 0; cy += rowH; rowH = 0; }
            if (cy + chh > atlas) { Console.WriteLine("アトラスに入りきりません。pointSize を下げてください。"); return 2; }
            for (int y = 0; y < chh; y++) Buffer.BlockCopy(g.sdf, y * cw, tex, (cy + y) * atlas + cx, cw);
            g.x = cx + pad; g.y = cy + pad;
            cx += cw; rowH = Math.Max(rowH, chh);
        }
        Console.WriteLine("使用高さ {0}/{1} px, グリフ {2}, フォントに無い文字 {3}", cy + rowH, atlas, glyphs.Count, missing);

        string name = tf.FamilyNames.ContainsKey(System.Globalization.CultureInfo.GetCultureInfo("en-us"))
            ? tf.FamilyNames[System.Globalization.CultureInfo.GetCultureInfo("en-us")] : Path.GetFileNameWithoutExtension(a[0]);
        ushort spGi; float space = pt * 0.25f;
        if (tf.CharacterToGlyphMap.TryGetValue(' ', out spGi)) space = (float)(tf.AdvanceWidths[spGi] * pt);
        using (var fs = File.Create(a[2]))
        using (var gz = new GZipStream(fs, CompressionMode.Compress))
        using (var bw = new BinaryWriter(gz))
        {
            bw.Write(Encoding.ASCII.GetBytes("VSDF")); bw.Write(1);
            var nb = Encoding.UTF8.GetBytes(name); bw.Write(nb.Length); bw.Write(nb);
            float asc = (float)(tf.Baseline * pt), desc = -(float)((tf.Height - tf.Baseline) * pt);
            float[] face = { pt, (float)(tf.Height * pt), asc, desc, (float)(tf.CapsHeight * pt),
                (float)(tf.UnderlinePosition * pt), (float)(tf.UnderlineThickness * pt),
                (float)(tf.StrikethroughPosition * pt), asc * 0.5f, desc * 0.5f, space * 10, pad, atlas, atlas };
            foreach (var f in face) bw.Write(f);
            bw.Write(glyphs.Count);
            foreach (var g in glyphs) { bw.Write(g.id); bw.Write((float)g.x); bw.Write((float)g.y); bw.Write((float)g.w); bw.Write((float)g.h); bw.Write(g.xo); bw.Write(g.yo); bw.Write(g.adv); }
            for (int y = atlas - 1; y >= 0; y--) bw.Write(tex, y * atlas, atlas); // Unity は下の行から
        }
        // 確認用 PNG
        var png = BitmapSource.Create(atlas, atlas, 96, 96, PixelFormats.Gray8, null, tex, atlas);
        using (var fs = File.Create(Path.ChangeExtension(a[2], ".preview.png")))
        { var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(png)); enc.Save(fs); }
        Console.WriteLine("書き出し: " + a[2]);
        return 0;
    }

    // 2 値画像の二乗ユークリッド距離変換。target=true なら inside 画素までの距離、false なら外側画素までの距離
    static float[] Edt(bool[] inside, int W, int H, bool toInside)
    {
        const float INF = 1e20f;
        var f = new float[W * H];
        for (int i = 0; i < W * H; i++) f[i] = (inside[i] == toInside) ? 0 : INF;
        int n = Math.Max(W, H);
        var d = new float[n]; var z = new float[n + 1]; var v = new int[n]; var col = new float[n];
        for (int x = 0; x < W; x++)
        {
            for (int y = 0; y < H; y++) col[y] = f[y * W + x];
            Edt1(col, H, d, v, z);
            for (int y = 0; y < H; y++) f[y * W + x] = d[y];
        }
        for (int y = 0; y < H; y++)
        {
            Array.Copy(f, y * W, col, 0, W);
            Edt1(col, W, d, v, z);
            Array.Copy(d, 0, f, y * W, W);
        }
        return f;
    }

    static void Edt1(float[] f, int n, float[] d, int[] v, float[] z)
    {
        int k = 0; v[0] = 0; z[0] = float.NegativeInfinity; z[1] = float.PositiveInfinity;
        for (int q = 1; q < n; q++)
        {
            float s = ((f[q] + q * q) - (f[v[k]] + v[k] * v[k])) / (2 * q - 2 * v[k]);
            while (s <= z[k]) { k--; s = ((f[q] + q * q) - (f[v[k]] + v[k] * v[k])) / (2 * q - 2 * v[k]); }
            k++; v[k] = q; z[k] = s; z[k + 1] = float.PositiveInfinity;
        }
        k = 0;
        for (int q = 0; q < n; q++)
        {
            while (z[k + 1] < q) k++;
            d[q] = (q - v[k]) * (q - v[k]) + f[v[k]];
        }
    }
}
