// DocDot - etiquettes de couleur + poids sur les dossiers Windows. Falkland, v5.
// Aucune fenetre, aucun service : le programme se lance au clic, travaille, puis se ferme.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

public static class Pastille
{
    static readonly string Base = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CouleursDossiers");
    static readonly string Apercus = Path.Combine(Base, "apercus");
    static readonly string Registre = Path.Combine(Base, "dossiers.txt");
    static readonly string Journal = Path.Combine(Base, "journal.txt");
    static readonly int[] Tailles = { 16, 20, 24, 32, 40, 48, 64, 96, 128, 256 };
    static readonly Dictionary<string, string> Teintes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
        { "Rouge", "FF4D4F" }, { "Orange", "FF7A1A" }, { "Jaune", "FFF04A" }, { "Vert", "2FBF5B" },
        { "Bleu", "2F8CFF" }, { "Violet", "9B5CFF" }, { "Gris", "7E8796" } };
    static readonly Regex Notre = new Regex(@"CouleursDossiers\\(?:icones\\(?:Pastille|Perso)|apercus\\[0-9a-f]+)_([A-Za-z0-9]+?)(?:_v?\d+)?\.ico", RegexOptions.IgnoreCase);

    // Usage : couleur NOM|RRGGBB dossier / choisir dossier / retirer dossier / actualiser dossier / maj [racine]
    [STAThread]
    public static int Main(string[] a)
    {
        try {
            Directory.CreateDirectory(Apercus);
            string action = a.Length > 0 ? a[0].ToLowerInvariant() : "";
            if (action == "couleur" && a.Length == 3) Marquer(a[2], a[1]);
            else if (action == "choisir" && a.Length == 2) Choisir(a[1]);
            else if (action == "retirer" && a.Length == 2) Retirer(a[1]);
            else if (action == "actualiser" && a.Length == 2) { string c = CouleurDe(a[1]); if (c != null) Marquer(a[1], c); }
            else if (action == "maj") MettreAJour(a.Length > 1 ? a[1] : null);
            else return 2;
            return 0;
        } catch (Exception e) { Noter("ERREUR " + string.Join(" ", a) + " : " + e.Message); return 1; }
    }

    static void Noter(string t)
    {
        try {
            if (File.Exists(Journal) && new FileInfo(Journal).Length > 200000) File.Delete(Journal);
            File.AppendAllText(Journal, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + t + "\r\n", Encoding.UTF8);
        } catch { }
    }

    // ---------- Actions ----------

    // Taille totale d'un dossier (recursive, metadonnees seulement = rapide). Plafonnee dans le temps.
    static long TailleDossier(string d)
    {
        long total = 0; long debut = DateTime.UtcNow.Ticks;
        try {
            var pile = new Stack<string>(); pile.Push(d);
            while (pile.Count > 0) {
                string cur = pile.Pop();
                try {
                    foreach (string f in Directory.EnumerateFiles(cur)) {
                        try { total += new FileInfo(f).Length; } catch { }
                    }
                } catch { }
                try {
                    foreach (string sub in Directory.EnumerateDirectories(cur)) {
                        try { if ((File.GetAttributes(sub) & FileAttributes.ReparsePoint) == 0) pile.Push(sub); } catch { }
                    }
                } catch { }
                if ((DateTime.UtcNow.Ticks - debut) / 10000 > 4000) break;   // 4 s max
            }
        } catch { }
        return total;
    }

    // "12 Ko", "340 Mo", "1,2 Go"
    static string FormatTaille(long o)
    {
        string[] u = { "o", "Ko", "Mo", "Go", "To" };
        double v = o; int i = 0;
        while (v >= 1024 && i < u.Length - 1) { v /= 1024; i++; }
        string n = (i == 0) ? v.ToString("0") : (v < 10 ? v.ToString("0.0") : v.ToString("0"));
        return n.Replace(".", ",") + " " + u[i];
    }

    static void Marquer(string dossier, string couleur)
    {
        string d = Verifier(dossier);
        string hex;
        if (!Teintes.TryGetValue(couleur, out hex)) hex = couleur;
        if (!Regex.IsMatch(hex, "^[0-9A-Fa-f]{6}$")) throw new ArgumentException("Couleur inconnue : " + couleur);
        Color teinte = Color.FromArgb(255, Convert.ToInt32(hex.Substring(0, 2), 16), Convert.ToInt32(hex.Substring(2, 2), 16), Convert.ToInt32(hex.Substring(4, 2), 16));

        string taille = FormatTaille(TailleDossier(d));   // poids du dossier (instantane, pas en direct)
        string cle = Cle(d);
        string ico = Path.Combine(Apercus, cle + "_" + couleur + "_" + (DateTime.UtcNow.Ticks / 10000) + ".ico");
        var images = new List<byte[]>();
        using (Bitmap grande = FondDossier(d, 256, true)) {                     // dossier + apercu du contenu si dispo
            foreach (int t in Tailles) {
                Bitmap fond = t < 48 ? FondDossier(d, t, false) : null;         // petites tailles : dossier simple
                using (Bitmap b = Composer(fond ?? grande, t, teinte, taille))
                using (var m = new MemoryStream()) { b.Save(m, ImageFormat.Png); images.Add(m.ToArray()); }
                if (fond != null) fond.Dispose();
            }
        }
        EcrireIco(ico, images);
        EcrireIcone(d, ico);
        Nettoyer(cle, ico);
        try { File.AppendAllText(Registre, d + "\r\n", Encoding.UTF8); } catch { }
        Rafraichir(d);
        Noter("OK " + couleur + " " + d);
    }

    static void Retirer(string dossier)
    {
        string d = Verifier(dossier);
        if (CouleurDe(d) == null) return;
        EcrireIcone(d, null);
        Nettoyer(Cle(d), null);
        Rafraichir(d);
        Noter("OK retirer " + d);
    }

    static void Choisir(string dossier)
    {
        string d = Verifier(dossier), memo = Path.Combine(Base, "palette.txt");
        Application.EnableVisualStyles();
        using (var f = new Form { TopMost = true, ShowInTaskbar = false })
        using (var c = new ColorDialog { FullOpen = true }) {
            try {
                if (File.Exists(memo)) c.CustomColors = Array.ConvertAll(File.ReadAllText(memo).Split(','), int.Parse);
            } catch { }
            if (c.ShowDialog(f) != DialogResult.OK) return;
            try { File.WriteAllText(memo, string.Join(",", Array.ConvertAll(c.CustomColors, x => x.ToString()))); } catch { }
            Marquer(d, c.Color.R.ToString("X2") + c.Color.G.ToString("X2") + c.Color.B.ToString("X2"));
        }
    }

    // Repasse tous les dossiers deja marques au design actuel.
    static void MettreAJour(string racine)
    {
        var vus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (File.Exists(Registre)) foreach (string l in File.ReadAllLines(Registre)) if (l.Trim() != "") vus.Add(l.Trim());
        if (racine != null) Parcourir(racine, 6, vus);
        foreach (string d in vus) {
            try { string c = Directory.Exists(d) ? CouleurDe(d) : null; if (c != null) Marquer(d, c); }
            catch (Exception e) { Noter("ERREUR maj " + d + " : " + e.Message); }
        }
    }

    static void Parcourir(string d, int reste, HashSet<string> vus)
    {
        try {
            if (File.Exists(Path.Combine(d, "desktop.ini")) && CouleurDe(d) != null) vus.Add(d);
            if (reste == 0) return;
            foreach (string s in Directory.GetDirectories(d))
                if ((File.GetAttributes(s) & FileAttributes.ReparsePoint) == 0) Parcourir(s, reste - 1, vus);
        } catch { }
    }

    static string Verifier(string d)
    {
        d = Path.GetFullPath(d.Trim('"'));
        if (!Directory.Exists(d)) throw new DirectoryNotFoundException("Dossier introuvable : " + d);
        if (Path.GetPathRoot(d) == d) throw new ArgumentException("Un lecteur entier ne peut pas etre marque.");
        return d.TrimEnd(Path.DirectorySeparatorChar);
    }

    static string Cle(string d)
    {
        using (var h = MD5.Create()) return BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(d.ToLowerInvariant()))).Replace("-", "").Substring(0, 16).ToLowerInvariant();
    }

    static void Nettoyer(string cle, string garder)
    {
        foreach (string f in Directory.GetFiles(Apercus, cle + "_*.ico"))
            if (!string.Equals(f, garder, StringComparison.OrdinalIgnoreCase)) try { File.Delete(f); } catch { }
    }

    // ---------- desktop.ini ----------

    static List<string> Lire(string ini)
    {
        var r = new List<string>();
        if (File.Exists(ini)) using (var s = new StreamReader(ini, Encoding.Default, true)) { string l; while ((l = s.ReadLine()) != null) r.Add(l); }
        return r;
    }

    static string CouleurDe(string d)
    {
        foreach (string l in Lire(Path.Combine(d, "desktop.ini"))) { Match m = Notre.Match(l); if (m.Success) return m.Groups[1].Value; }
        return null;
    }

    // Seules les lignes d'icone changent : les autres reglages du dossier sont gardes.
    // On ecrit le desktop.ini a la main (methode classique, stable) et on NE touche PAS a
    // SHGetSetFolderCustomSettings : c'est cet appel (FORCEWRITE) qui forcait l'Explorateur
    // a recharger et FERMAIT la fenetre ouverte pendant un rafraichissement.
    static void EcrireIcone(string d, string ico)
    {
        string ini = Path.Combine(d, "desktop.ini");
        List<string> l = Lire(ini);
        l.RemoveAll(x => Regex.IsMatch(x, @"^\s*(IconResource|IconFile|IconIndex)\s*=", RegexOptions.IgnoreCase));
        if (ico != null) {
            int i = l.FindIndex(x => x.Trim().Equals("[.ShellClassInfo]", StringComparison.OrdinalIgnoreCase));
            if (i < 0) { l.Insert(0, "[.ShellClassInfo]"); i = 0; }
            l.Insert(i + 1, "IconResource=" + ico + ",0");
        }
        bool utile = l.Exists(x => x.Trim() != "" && !x.Trim().Equals("[.ShellClassInfo]", StringComparison.OrdinalIgnoreCase));
        var info = new DirectoryInfo(d);
        if (File.Exists(ini)) File.SetAttributes(ini, FileAttributes.Normal);
        if (utile) {
            info.Attributes |= FileAttributes.ReadOnly;
            File.WriteAllLines(ini, l.ToArray(), Encoding.Unicode);
            File.SetAttributes(ini, FileAttributes.Hidden | FileAttributes.System);
        } else {
            if (File.Exists(ini)) File.Delete(ini);
            info.Attributes &= ~FileAttributes.ReadOnly;
        }
    }

    // ---------- Affichage ----------

    // Notification ciblee sur LE dossier seul (SHCNE_UPDATEITEM), asynchrone : rafraichit son icone
    // sans notification globale ni sur le dossier parent -> la fenetre ne se ferme plus.
    static void Rafraichir(string d)
    {
        try { Natif.SHChangeNotify(0x00002000, 0x0005, d, IntPtr.Zero); } catch { }
    }

    // ---------- Image ----------

    static Bitmap FondDossier(string d, int t, bool vignette)
    {
        string test = Environment.GetEnvironmentVariable("PASTILLE_TEST_IMAGE");
        if (test != null) return new Bitmap(test);
        return Natif.Base(d, t, vignette);
    }

    // Pose la pastille de couleur et la bulle du poids sur l'image de base (dossier + apercu).
    internal static Bitmap Composer(Bitmap src, int t, Color teinte, string taille)
    {
        var img = new Bitmap(t, t, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(img)) {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float k = (float)t / Math.Max(src.Width, src.Height);
            float w = src.Width * k, h = src.Height * k;
            using (var at = new ImageAttributes()) {
                at.SetWrapMode(WrapMode.TileFlipXY);
                g.DrawImage(src, new Rectangle((int)Math.Round((t - w) / 2), (int)Math.Round((t - h) / 2), (int)Math.Round(w), (int)Math.Round(h)), 0, 0, src.Width, src.Height, GraphicsUnit.Pixel, at);
            }
        }
        RectangleF z = Contour(img);
        // Pastille : decollee du bord droit (centre a 0.80, rayon 0.10 -> s'arrete a 0.90 de large).
        float r = z.Width * (t <= 24 ? 0.17f : t <= 48 ? 0.135f : 0.10f);
        float cx = z.Left + z.Width * (t <= 24 ? 0.74f : 0.80f);
        float cy = z.Top + z.Height * (t <= 24 ? 0.70f : t <= 48 ? 0.74f : 0.79f);
        using (Graphics g = Graphics.FromImage(img)) {
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            // petit halo sombre pour detacher la pastille d'une image claire
            if (t >= 48) using (var ombre = new SolidBrush(Color.FromArgb(55, 0, 0, 0)))
                g.FillEllipse(ombre, cx - r * 1.12f, cy - r * 1.12f + r * 0.08f, 2 * r * 1.12f, 2 * r * 1.12f);
            using (var b = new SolidBrush(Color.FromArgb((int)(teinte.R * .72), (int)(teinte.G * .72), (int)(teinte.B * .72))))
                g.FillEllipse(b, cx - r, cy - r, 2 * r, 2 * r);
            Color clair = Color.FromArgb(Clamp((int)(teinte.R * .84 + 40)), Clamp((int)(teinte.G * .84 + 40)), Clamp((int)(teinte.B * .84 + 40)));
            float ri = r * .9f;
            using (var b = new LinearGradientBrush(new PointF(0, cy - r - 1), new PointF(0, cy + r + 1), clair, teinte))
                g.FillEllipse(b, cx - ri, cy - ri, 2 * ri, 2 * ri);

            // Poids du dossier : gros, lisible, sur une plaque sombre arrondie (des 64 px).
            if (!string.IsNullOrEmpty(taille) && t >= 64) {
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                float fs = z.Width * 0.135f;
                using (var f = new Font("Segoe UI", fs, FontStyle.Bold, GraphicsUnit.Pixel)) {
                    SizeF ts = g.MeasureString(taille, f);
                    float padX = fs * 0.55f, padY = fs * 0.28f;
                    float pw = ts.Width + padX * 2, ph = ts.Height + padY * 2;
                    // Bulle calee a gauche, sur la meme hauteur que la pastille, avec un vrai ecart a droite.
                    float px = z.Left + z.Width * 0.08f;
                    float py = cy - ph / 2f;
                    float maxRight = (cx - r) - z.Width * 0.07f;   // ecart franc avant la pastille (pas colle)
                    if (px + pw > maxRight) px = Math.Max(z.Left + z.Width * 0.03f, maxRight - pw);
                    using (var plaque = new SolidBrush(Color.FromArgb(160, 12, 14, 18)))
                    using (var gp = Arrondi(px, py, pw, ph, ph / 2f))
                        g.FillPath(plaque, gp);
                    using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    using (var blanc = new SolidBrush(Color.FromArgb(245, 255, 255, 255)))
                        g.DrawString(taille, f, blanc, new RectangleF(px, py, pw, ph), sf);
                }
            }
        }
        return img;
    }

    static int Clamp(int v) { return v < 0 ? 0 : v > 255 ? 255 : v; }

    static GraphicsPath Arrondi(float x, float y, float w, float h, float r)
    {
        var gp = new GraphicsPath();
        if (r * 2 > h) r = h / 2; if (r * 2 > w) r = w / 2;
        gp.AddArc(x, y, 2 * r, 2 * r, 180, 90);
        gp.AddArc(x + w - 2 * r, y, 2 * r, 2 * r, 270, 90);
        gp.AddArc(x + w - 2 * r, y + h - 2 * r, 2 * r, 2 * r, 0, 90);
        gp.AddArc(x, y + h - 2 * r, 2 * r, 2 * r, 90, 90);
        gp.CloseFigure();
        return gp;
    }

    // Zone reellement occupee (pixels non transparents) dans l'image.
    static RectangleF Contour(Bitmap b)
    {
        int x0 = b.Width, y0 = b.Height, x1 = -1, y1 = -1;
        for (int y = 0; y < b.Height; y++) for (int x = 0; x < b.Width; x++)
            if (b.GetPixel(x, y).A > 128) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
        return x1 < 0 ? new RectangleF(0, 0, b.Width, b.Height) : new RectangleF(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
    }

    static void EcrireIco(string chemin, List<byte[]> images)
    {
        using (var w = new BinaryWriter(File.Create(chemin))) {
            w.Write((ushort)0); w.Write((ushort)1); w.Write((ushort)images.Count);
            int off = 6 + 16 * images.Count;
            for (int i = 0; i < images.Count; i++) {
                byte c = (byte)(Tailles[i] % 256);
                w.Write(c); w.Write(c); w.Write((byte)0); w.Write((byte)0); w.Write((ushort)1); w.Write((ushort)32);
                w.Write(images[i].Length); w.Write(off); off += images[i].Length;
            }
            foreach (byte[] x in images) w.Write(x);
        }
    }
}

static class Natif
{
    // Extensions de fichiers dont on sait tirer une miniature d'apercu.
    static readonly string[] ExtsImage = {
        ".png", ".jpg", ".jpeg", ".jpe", ".jfif", ".webp", ".bmp", ".gif", ".tif", ".tiff",
        ".heic", ".heif", ".avif", ".psd", ".ai", ".pdf", ".svg", ".ico",
        ".mp4", ".mov", ".m4v", ".mkv", ".webm", ".avi",
        ".cr2", ".cr3", ".nef", ".arw", ".dng", ".raf", ".orf" };

    [StructLayout(LayoutKind.Sequential)] struct TAILLE { public int cx, cy; }
    [StructLayout(LayoutKind.Sequential)] struct BMINFO {
        public int biSize, biWidth, biHeight; public short biPlanes, biBitCount;
        public int biCompression, biSizeImage, biXPels, biYPels, biClrUsed, biClrImportant, c0;
    }
    [StructLayout(LayoutKind.Sequential)] struct BITMAP { public int bmType, bmWidth, bmHeight, bmWidthBytes; public short bmPlanes, bmBitsPixel; public IntPtr bmBits; }
    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItemImageFactory { [PreserveSig] int GetImage(TAILLE t, int options, out IntPtr hbm); }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    static extern void SHCreateItemFromParsingName(string chemin, IntPtr ctx, [In] ref Guid id, [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory o);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] internal static extern void SHChangeNotify(int e, uint f, string a, IntPtr b);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);
    [DllImport("gdi32.dll", EntryPoint = "GetObjectW")] static extern int GetObject(IntPtr h, int n, out BITMAP b);
    [DllImport("gdi32.dll")] static extern int GetDIBits(IntPtr dc, IntPtr h, uint debut, uint n, byte[] bits, ref BMINFO i, uint usage);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int PrivateExtractIcons(string f, int idx, int cx, int cy, IntPtr[] h, int[] ids, int n, uint flags);
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);

    // Image de base d'un dossier : dossier jaune standard, + apercu du contenu incruste si demande.
    // L'apercu vient d'un VRAI fichier image a l'interieur du dossier : fiable et independant de
    // l'icone perso du dossier (contrairement a la miniature du dossier, qui disparait des qu'une
    // icone perso est posee -> c'etait la cause du "j'ai plus l'image" au rafraichissement).
    internal static Bitmap Base(string d, int t, bool vignette)
    {
        Bitmap folder = IconeDossier(t);
        if (!vignette) return folder;
        Bitmap contenu = null;
        try { contenu = ApercuContenu(d, t); } catch { contenu = null; }
        if (contenu == null) return folder;
        try {
            var img = new Bitmap(t, t, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(img)) {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.DrawImage(folder, 0, 0, t, t);
                RectangleF z = Bornes(folder);
                // panneau avant du dossier (sous la languette)
                float ix = z.Left + z.Width * 0.12f;
                float iw = z.Width * 0.76f;
                float iy = z.Top + z.Height * 0.33f;
                float ih = z.Height * 0.57f;
                float rr = Math.Max(2f, iw * 0.06f);
                RectangleF cnt = Bornes(contenu);        // zone non transparente du contenu (retire le letterbox)
                // cover : on prend le plus grand sous-rectangle de 'cnt' au ratio de l'incrustation
                float aspect = iw / ih, srcW, srcH;
                if (cnt.Width / cnt.Height > aspect) { srcH = cnt.Height; srcW = srcH * aspect; }
                else { srcW = cnt.Width; srcH = srcW / aspect; }
                float srcX = cnt.Left + (cnt.Width - srcW) / 2f;
                float srcY = cnt.Top + (cnt.Height - srcH) / 2f;
                using (var clip = Arrondi2(ix, iy, iw, ih, rr)) {
                    g.SetClip(clip);
                    using (var at = new ImageAttributes()) {
                        at.SetWrapMode(WrapMode.TileFlipXY);
                        Rectangle dst = new Rectangle((int)Math.Round(ix), (int)Math.Round(iy), (int)Math.Round(iw), (int)Math.Round(ih));
                        g.DrawImage(contenu, dst, (int)Math.Round(srcX), (int)Math.Round(srcY), (int)Math.Round(srcW), (int)Math.Round(srcH), GraphicsUnit.Pixel, at);
                    }
                    g.ResetClip();
                }
                if (t >= 48) using (var pen = new Pen(Color.FromArgb(70, 0, 0, 0), Math.Max(1f, iw * 0.02f)))
                using (var edge = Arrondi2(ix, iy, iw, ih, rr)) g.DrawPath(pen, edge);
            }
            return img;
        } finally { folder.Dispose(); contenu.Dispose(); }
    }

    static GraphicsPath Arrondi2(float x, float y, float w, float h, float r)
    {
        var gp = new GraphicsPath();
        if (r * 2 > h) r = h / 2; if (r * 2 > w) r = w / 2;
        gp.AddArc(x, y, 2 * r, 2 * r, 180, 90);
        gp.AddArc(x + w - 2 * r, y, 2 * r, 2 * r, 270, 90);
        gp.AddArc(x + w - 2 * r, y + h - 2 * r, 2 * r, 2 * r, 0, 90);
        gp.AddArc(x, y + h - 2 * r, 2 * r, 2 * r, 90, 90);
        gp.CloseFigure();
        return gp;
    }

    // Zone non transparente d'un bitmap.
    static RectangleF Bornes(Bitmap b)
    {
        int x0 = b.Width, y0 = b.Height, x1 = -1, y1 = -1;
        for (int y = 0; y < b.Height; y++) for (int x = 0; x < b.Width; x++)
            if (b.GetPixel(x, y).A > 20) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
        return x1 < 0 ? new RectangleF(0, 0, b.Width, b.Height) : new RectangleF(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
    }

    // Trouve un fichier image representatif dans le dossier (jusqu'a 2 niveaux), le plus gros gagne.
    static string FichierApercu(string d)
    {
        string best = ImageLaPlusGrosse(d, 600);
        if (best != null) return best;
        try {
            int budget = 400;
            foreach (string sub in Directory.EnumerateDirectories(d)) {
                try { if ((File.GetAttributes(sub) & FileAttributes.ReparsePoint) != 0) continue; } catch { continue; }
                string b = ImageLaPlusGrosse(sub, budget);
                if (b != null) return b;
                budget -= 80; if (budget <= 0) break;
            }
        } catch { }
        return null;
    }

    static string ImageLaPlusGrosse(string dir, int budget)
    {
        string best = null; long bestLen = -1;
        try {
            foreach (string f in Directory.EnumerateFiles(dir)) {
                if (--budget <= 0) break;
                string e = Path.GetExtension(f).ToLowerInvariant();
                if (Array.IndexOf(ExtsImage, e) < 0) continue;
                long len; try { len = new FileInfo(f).Length; } catch { continue; }
                if (len > bestLen) { bestLen = len; best = f; }
            }
        } catch { }
        return best;
    }

    static Bitmap ApercuContenu(string d, int t)
    {
        string f = FichierApercu(d);
        if (f == null) return null;
        try { return Miniature(f, Math.Max(t, 256)); } catch { return null; }
    }

    // Miniature d'un FICHIER (fiable : existe tant que le fichier a un fournisseur de vignette).
    static Bitmap Miniature(string fichier, int t)
    {
        Guid id = new Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b");
        IShellItemImageFactory f;
        SHCreateItemFromParsingName(fichier, IntPtr.Zero, ref id, out f);
        IntPtr h = IntPtr.Zero;
        try {
            TAILLE s; s.cx = t; s.cy = t;
            int hr = f.GetImage(s, 0x8 | 0x1, out h);   // THUMBNAILONLY | BIGGERSIZEOK
            if (hr != 0 || h == IntPtr.Zero) Marshal.ThrowExceptionForHR(hr != 0 ? hr : -2147467259);
            return Copier(h);
        } finally { if (h != IntPtr.Zero) DeleteObject(h); if (f != null) Marshal.ReleaseComObject(f); }
    }

    static Bitmap IconeDossier(int t)
    {
        string dll = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "imageres.dll");
        var h = new IntPtr[1]; var ids = new int[1];
        int n = PrivateExtractIcons(dll, 3, t, t, h, ids, 1, 0);   // index 3 = dossier ferme standard
        if (n < 1 || h[0] == IntPtr.Zero) throw new InvalidOperationException("Icone de dossier introuvable");
        try { using (var ic = Icon.FromHandle(h[0])) return new Bitmap(ic.ToBitmap()); }
        finally { DestroyIcon(h[0]); }
    }

    // Copie un HBITMAP 32 bits en Bitmap. Si la couche alpha n'est pas remplie (tout a zero),
    // on la force a opaque : l'image est alors une photo pleine (evite un resultat invisible),
    // et le letterbox eventuel est retire plus haut par le recadrage "cover" sur les bornes.
    static Bitmap Copier(IntPtr h)
    {
        BITMAP b; GetObject(h, Marshal.SizeOf(typeof(BITMAP)), out b);
        int w = b.bmWidth, ht = Math.Abs(b.bmHeight);
        var i = new BMINFO { biSize = 40, biWidth = w, biHeight = -ht, biPlanes = 1, biBitCount = 32 };
        var bits = new byte[w * ht * 4];
        IntPtr dc = GetDC(IntPtr.Zero);
        try { if (GetDIBits(dc, h, 0, (uint)ht, bits, ref i, 0) == 0) throw new InvalidOperationException("Vignette illisible"); }
        finally { ReleaseDC(IntPtr.Zero, dc); }
        int maxA = 0;
        for (int p = 3; p < bits.Length; p += 4) { if (bits[p] > maxA) maxA = bits[p]; if (maxA == 255) break; }
        if (maxA < 8) for (int p = 3; p < bits.Length; p += 4) bits[p] = 255;   // alpha non rempli -> opaque
        var img = new Bitmap(w, ht, PixelFormat.Format32bppPArgb);
        BitmapData v = img.LockBits(new Rectangle(0, 0, w, ht), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
        for (int y = 0; y < ht; y++) Marshal.Copy(bits, y * w * 4, new IntPtr(v.Scan0.ToInt64() + (long)y * v.Stride), w * 4);
        img.UnlockBits(v);
        return img;
    }
}
