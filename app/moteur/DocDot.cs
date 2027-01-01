// DocDot 6.5 : pastille de couleur, apercu du contenu et poids sur les dossiers Windows.
// Une application residente (le "guetteur") execute les clics sans rien recharger et tient les poids a jour.
// Contrainte : C# 5 (compilateur fourni avec Windows). Pas de $"", pas de ?. ni de nameof.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

public class Avis : Exception { public Avis(string m) : base(m) { } }

public static class DocDot
{
    static readonly string Donnees = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    public static readonly string Racine = Path.Combine(Donnees, "DocDot");
    static readonly string Apercus = Path.Combine(Racine, "apercus");
    internal static readonly string Liste = Path.Combine(Racine, "dossiers.txt");
    static readonly string AncienneListe = Path.Combine(Path.Combine(Donnees, "CouleursDossiers"), "dossiers.txt");
    static readonly string FichierStyle = Path.Combine(Racine, "style.txt");
    static readonly string Journal = Path.Combine(Racine, "journal.txt");
    static readonly bool Muet = Environment.GetEnvironmentVariable("DOCDOT_MUET") == "1";

    // Langue : francais si Windows est en francais, anglais sinon. DOCDOT_LANGUE=fr ou en force le choix (tests).
    static readonly string Langue = Environment.GetEnvironmentVariable("DOCDOT_LANGUE");
    internal static readonly bool Anglais = Langue == "en" || (Langue != "fr"
        && System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "fr");
    internal static string T(string fr, string en) { return Anglais ? en : fr; }

    static readonly Dictionary<string, string> Teintes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
        { "Rouge", "FF453A" }, { "Orange", "FF7A00" }, { "Jaune", "FFD60A" }, { "Vert", "30D158" },
        { "Bleu", "0A84FF" }, { "Violet", "AF52DE" }, { "Gris", "8E8E93" } };

    // Reconnait nos icones, et celles de l'ancienne version (CouleursDossiers).
    static readonly Regex Notre = new Regex(
        @"^\s*Icon(?:Resource|File)\s*=.*(?:[\\/]DocDot[\\/]apercus[\\/][0-9a-f]+|[\\/]CouleursDossiers[\\/](?:icones[\\/](?:Pastille|Perso)|apercus[\\/][0-9a-f]+))_([A-Za-z0-9]+?)(_plein|_pastille)?(?:_v?\d+)?\.ico",
        RegexOptions.IgnoreCase);
    static readonly Regex LigneIcone = new Regex(@"^\s*Icon(?:Resource|File|Index)\s*=", RegexOptions.IgnoreCase);
    const string Garde = "DocDotOrigine:";

    [STAThread]
    public static int Main(string[] a)
    {
        string action = a.Length > 0 ? a[0].ToLowerInvariant() : "";
        try {
            Directory.CreateDirectory(Apercus);
            if (action == "choisir" && a.Length == 2) {          // hors verrou : la palette peut rester ouverte
                string hex = Palette();
                if (hex == null) return 0;
                a = new string[] { "couleur", hex, a[1] }; action = "couleur";
            }
            if (action == "agent") { Agent.Tourner(); return 0; }
            using (var verrou = new Mutex(false, "DocDot6")) {
                bool pris = false;
                try { pris = verrou.WaitOne(60000); } catch (AbandonedMutexException) { pris = true; }
                try {
                    if (action == "couleur" && a.Length == 3) Marquer(Verifier(a[2]), a[1]);
                    else if (action == "actualiser" && a.Length == 2) Actualiser(Verifier(a[1]));
                    else if (action == "retirer" && a.Length == 2) Retirer(Verifier(a[1]));
                    else if (action == "tout") return ToutActualiser(Liste);
                    else if (action == "style" && a.Length == 2) Basculer(Verifier(a[1]));
                    else if (action == "migrer") return ToutActualiser(AncienneListe);
                    else if (action == "toutretirer") return ToutRetirer();
                    else if (action == "icones" && a.Length == 2) IconesMenu(a[1]);
                    else throw new Avis(T("Commande inconnue : ", "Unknown command: ") + string.Join(" ", a));
                } finally { if (pris) verrou.ReleaseMutex(); }
            }
            return 0;
        } catch (Exception e) {
            Noter("ERREUR " + string.Join(" | ", a) + " : " + e.GetType().Name + " " + e.Message);
            string m = e is Avis ? e.Message
                : e is UnauthorizedAccessException ? T("Windows refuse de modifier ce dossier (il est prot\u00e9g\u00e9).", "Windows won't let DocDot change this folder (it is protected).")
                : T("Cette action n'a pas abouti.", "This action didn't work.") + "\n\n" + e.Message + "\n\n" + T("D\u00e9tail dans ", "Details in ") + Journal;
            Dire(m);
            return 1;
        }
    }

    internal static void Dire(string m)
    {
        if (Muet) return;
        try { using (Form f = Devant()) MessageBox.Show(f, m, "DocDot", MessageBoxButtons.OK, MessageBoxIcon.Information); } catch { }
    }

    // Fenetre invisible mais au premier plan : sans elle, la palette s'ouvrait derriere l'Explorateur.
    static Form Devant()
    {
        var f = new Form { Text = "DocDot", TopMost = true, ShowInTaskbar = false, FormBorderStyle = FormBorderStyle.None,
                           StartPosition = FormStartPosition.CenterScreen, Size = new Size(1, 1), Opacity = 0 };
        f.Show(); f.Activate(); f.BringToFront();
        return f;
    }

    internal static void Noter(string t)
    {
        try {
            if (File.Exists(Journal) && new FileInfo(Journal).Length > 200000) File.Delete(Journal);
            File.AppendAllText(Journal, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + t + "\r\n", Encoding.UTF8);
        } catch { }
    }

    // ---------------------------------------------------------------- Actions

    static void Marquer(string d, string couleur) { Marquer(d, couleur, Plein(d)); }

    static void Marquer(string d, string couleur, bool plein)
    {
        Couleur(couleur);
        var poids = new Poids(d);
        // Gros dossier : on affiche la pastille tout de suite, le poids des qu'il est connu.
        if (!poids.Attendre(1500)) Mettre(d, couleur, null, true, plein);
        if (!poids.Attendre(180000)) { Noter("Poids non calcule (trop long) " + d); return; }
        Mettre(d, couleur, FormatPoids(poids.Total), true, plein);
        Inscrire(d);
    }

    // Passe ce dossier, et lui seul, de la pastille au dossier colore (et inversement).
    static void Basculer(string d) { Marquer(d, Marque(d), !Plein(d)); }

    // Couleur du dossier ; message clair s'il n'en a pas encore.
    internal static string Marque(string d)
    {
        string c = CouleurDe(d);
        if (c == null) throw new Avis(T("Ce dossier n'a pas encore de pastille.\nChoisis d'abord une couleur.", "This folder has no dot yet.\nPick a color first."));
        return c;
    }

    // Redessine l'icone. forcer = false : ne touche a rien si le poids, l'apercu, la couleur et le style sont les memes.
    internal static void Mettre(string d, string couleur, string poids, bool forcer) { Mettre(d, couleur, poids, forcer, Plein(d)); }

    internal static void Mettre(string d, string couleur, string poids, bool forcer, bool teinter)
    {
        var chrono = System.Diagnostics.Stopwatch.StartNew();
        Color teinte = Couleur(couleur);
        using (Contenu c = Contenu.Chercher(d)) {
            string signature = couleur + "|" + teinter + "|" + poids + "|" + (c == null ? "vide" : c.Source);
            string cle = Cle(d), sig = Path.Combine(Apercus, cle + ".sig");
            if (!forcer && File.Exists(sig) && File.ReadAllText(sig) == signature) return;
            string ico = Path.Combine(Apercus, cle + "_" + couleur + (teinter ? "_plein_" : "_pastille_") + DateTime.UtcNow.Ticks + ".ico");
            Ico.Ecrire(ico, Ico.Tailles, delegate(int t) { return Dessin.Dossier(t, teinte, teinter, c, poids); });
            EcrireIcone(d, ico);
            File.WriteAllText(sig, signature);
            // L'icone precedente reste dix minutes : une fenetre ouverte peut encore s'en servir.
            foreach (string f in Directory.GetFiles(Apercus, cle + "_*.ico"))
                if (f != ico && File.GetLastWriteTimeUtc(f) < DateTime.UtcNow.AddMinutes(-10)) try { File.Delete(f); } catch { }
        }
        Noter("OK " + couleur + " " + d + " (" + chrono.ElapsedMilliseconds + " ms)");
    }

    internal static void Actualiser(string d) { Marquer(d, Marque(d)); }

    internal static void Retirer(string d)
    {
        if (CouleurDe(d) == null) { Natif.Prevenir(d, -1); throw new Avis(T("Ce dossier n'a pas de pastille DocDot.", "This folder has no DocDot dot.")); }
        EcrireIcone(d, null);
        Desinscrire(d);
        try { File.Delete(Path.Combine(Apercus, Cle(d) + ".sig")); } catch { }
        Noter("OK retirer " + d);
    }

    // Code retour : nombre de dossiers en echec (0 = tout est bon).
    static int ToutActualiser(string liste)
    {
        int echecs = 0;
        foreach (string d in Inscrits(liste)) {
            try {
                if (!Directory.Exists(d)) { if (!Directory.Exists(Path.GetPathRoot(d))) echecs++; continue; }   // disque debranche
                string c = CouleurDe(d);
                if (c != null) Marquer(d, c);
            } catch (Exception e) { echecs++; Noter("ERREUR " + d + " : " + e.Message); }
        }
        return echecs;
    }

    static int ToutRetirer()
    {
        int echecs = 0;
        foreach (string d in Inscrits(Liste)) {
            try {
                if (!Directory.Exists(d)) { if (!Directory.Exists(Path.GetPathRoot(d))) echecs++; continue; }
                if (CouleurDe(d) != null) Retirer(d);
            } catch (Exception e) { echecs++; Noter("ERREUR " + d + " : " + e.Message); }
        }
        return echecs;
    }

    // Le style de chaque dossier est note dans le nom de son icone : il le suit s'il est renomme ou deplace.
    // Les icones des versions precedentes n'en disent rien : elles gardent l'ancien reglage commun (style.txt).
    internal static bool Plein(string d)
    {
        foreach (string l in Lire(Path.Combine(d, "desktop.ini"))) {
            Match m = Notre.Match(l);
            if (!m.Success) continue;
            if (m.Groups[2].Success) return m.Groups[2].Value.Equals("_plein", StringComparison.OrdinalIgnoreCase);
            try { return File.ReadAllText(FichierStyle).Trim() == "teinte"; } catch { return false; }
        }
        return false;
    }

    static string Palette()
    {
        string memo = Path.Combine(Racine, "palette.txt");
        Application.EnableVisualStyles();
        using (Form f = Devant())
        using (var c = new ColorDialog { FullOpen = true, AnyColor = true }) {
            try { if (File.Exists(memo)) c.CustomColors = Array.ConvertAll<string, int>(File.ReadAllText(memo).Split(','), int.Parse); } catch { }
            if (c.ShowDialog(f) != DialogResult.OK) return null;
            try { File.WriteAllText(memo, string.Join(",", Array.ConvertAll<int, string>(c.CustomColors, delegate(int x) { return x.ToString(); }))); } catch { }
            return c.Color.R.ToString("X2") + c.Color.G.ToString("X2") + c.Color.B.ToString("X2");
        }
    }

    static void IconesMenu(string cible)
    {
        Directory.CreateDirectory(cible);
        foreach (KeyValuePair<string, string> t in Teintes) {
            Color c = Couleur(t.Key);
            Ico.Ecrire(Path.Combine(cible, t.Key + ".ico"), new int[] { 16, 20, 24, 32, 48 }, delegate(int n) { return Dessin.Point(n, c); });
        }
    }

    // ---------------------------------------------------------------- Outils

    static Color Couleur(string nom)
    {
        string hex;
        if (!Teintes.TryGetValue(nom, out hex)) hex = nom;
        if (!Regex.IsMatch(hex, "^[0-9A-Fa-f]{6}$")) throw new Avis(T("Couleur inconnue : ", "Unknown color: ") + nom);
        return Color.FromArgb(255, Convert.ToInt32(hex.Substring(0, 2), 16), Convert.ToInt32(hex.Substring(2, 2), 16), Convert.ToInt32(hex.Substring(4, 2), 16));
    }

    internal static string Verifier(string d)
    {
        d = Path.GetFullPath(d.Trim('"'));
        if (!Directory.Exists(d)) throw new Avis(T("Dossier introuvable :\n", "Folder not found:\n") + d);
        if (Path.GetPathRoot(d) == d) throw new Avis(T("Un disque entier ne peut pas recevoir de pastille.", "A whole drive can't have a dot."));
        return d.TrimEnd(Path.DirectorySeparatorChar);
    }

    static string Cle(string d)
    {
        using (MD5 h = MD5.Create())
            return BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(d.ToLowerInvariant()))).Replace("-", "").Substring(0, 16).ToLowerInvariant();
    }

    // Toujours 3 chiffres au plus : "12 Ko", "216 Mo", "1,2 Go" (en anglais : "12 KB", "216 MB", "1.2 GB").
    internal static string FormatPoids(long octets)
    {
        string[] u = Anglais ? new string[] { "B", "KB", "MB", "GB", "TB" } : new string[] { "o", "Ko", "Mo", "Go", "To" };
        double v = octets; int i = 0;
        while (v >= 999.5 && i < u.Length - 1) { v /= 1024; i++; }
        string n = i > 0 && v < 9.95 ? v.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture).Replace('.', Anglais ? '.' : ',') : Math.Round(v).ToString("0");
        return n + " " + u[i];
    }

    internal static List<string> Inscrits(string liste)
    {
        var r = new List<string>();
        if (File.Exists(liste)) foreach (string l in File.ReadAllLines(liste)) {
            string d = l.Trim().TrimStart('\uFEFF');
            if (d != "" && !r.Exists(delegate(string x) { return string.Equals(x, d, StringComparison.OrdinalIgnoreCase); })) r.Add(d);
        }
        return r;
    }

    internal static void Inscrire(string d) { List<string> l = Inscrits(Liste); Oter(l, d); l.Add(d); File.WriteAllLines(Liste, l.ToArray(), Encoding.UTF8); }
    internal static void Desinscrire(string d) { List<string> l = Inscrits(Liste); Oter(l, d); File.WriteAllLines(Liste, l.ToArray(), Encoding.UTF8); }
    static void Oter(List<string> l, string d) { l.RemoveAll(delegate(string x) { return string.Equals(x, d, StringComparison.OrdinalIgnoreCase); }); }

    // ---------------------------------------------------------------- desktop.ini

    static List<string> Lire(string ini)
    {
        var r = new List<string>();
        if (File.Exists(ini)) using (var s = new StreamReader(ini, Encoding.Default, true)) { string l; while ((l = s.ReadLine()) != null) r.Add(l); }
        return r;
    }

    internal static string CouleurDe(string d)
    {
        foreach (string l in Lire(Path.Combine(d, "desktop.ini"))) { Match m = Notre.Match(l); if (m.Success) return m.Groups[1].Value; }
        return null;
    }

    static bool EstClasse(string l) { return l.Trim().Equals("[.ShellClassInfo]", StringComparison.OrdinalIgnoreCase); }

    // ico = null : on retire la pastille et on rend au dossier son icone d'origine s'il en avait une.
    static void EcrireIcone(string d, string ico)
    {
        string ini = Path.Combine(d, "desktop.ini");
        List<string> l = Lire(ini);
        bool deNous = l.Exists(delegate(string x) { return Notre.IsMatch(x); });
        List<string> origine = l.FindAll(delegate(string x) { return x.StartsWith(";" + Garde); });
        if (!deNous) foreach (string x in l.FindAll(delegate(string y) { return LigneIcone.IsMatch(y); })) origine.Add(";" + Garde + x);
        l.RemoveAll(delegate(string x) { return LigneIcone.IsMatch(x) || x.StartsWith(";" + Garde); });

        int i = l.FindIndex(EstClasse);
        if (i < 0 && (ico != null || origine.Count > 0)) { l.Insert(0, "[.ShellClassInfo]"); i = 0; }
        if (ico != null) { l.InsertRange(i + 1, origine); l.Insert(i + 1, "IconResource=" + ico + ",0"); }
        else if (origine.Count > 0) l.InsertRange(i + 1, origine.ConvertAll<string>(delegate(string x) { return x.Substring(Garde.Length + 1); }));

        int avant = Natif.IndexIcone(d);
        Poser(d, ini, l);
        // Meme appel que Proprietes > Personnaliser > Changer d'icone : c'est lui qui fait relire l'icone a l'Explorateur.
        if (ico != null || origine.Count == 0) { Natif.Icone(d, ico); if (ico == null) Poser(d, ini, Lire(ini)); }
        Natif.Prevenir(d, avant);
    }

    static void Poser(string d, string ini, List<string> l)
    {
        var info = new DirectoryInfo(d);
        if (File.Exists(ini)) { File.SetAttributes(ini, FileAttributes.Normal); File.Delete(ini); }
        if (l.Exists(delegate(string x) { return x.Trim() != "" && !EstClasse(x); })) {
            File.WriteAllLines(ini, l.ToArray(), Encoding.Unicode);
            File.SetAttributes(ini, FileAttributes.Hidden | FileAttributes.System);
            info.Attributes |= FileAttributes.ReadOnly;      // demande a Windows de lire desktop.ini ; ne verrouille rien
        } else info.Attributes &= ~FileAttributes.ReadOnly;
    }
}

// Application residente : execute les clics droits deposes dans "file", surveille les dossiers colores
// et redessine ceux dont le contenu change. Un seul fil dessine ; les poids se calculent a cote.
static class Agent
{
    static readonly string Demandes = Path.Combine(DocDot.Racine, "file");
    static readonly AutoResetEvent Reveil = new AutoResetEvent(false);
    static readonly object Cle = new object();
    static readonly Dictionary<string, DateTime[]> Sales = new Dictionary<string, DateTime[]>(StringComparer.OrdinalIgnoreCase);   // {premier, dernier changement}
    static readonly Dictionary<string, bool> EnCalcul = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
    static readonly Queue<string[]> Prets = new Queue<string[]>();                                                                // {dossier, poids}
    static readonly Queue<string[]> Renommes = new Queue<string[]>();
    static readonly Dictionary<string, FileSystemWatcher> Disques = new Dictionary<string, FileSystemWatcher>(StringComparer.OrdinalIgnoreCase);
    static string[] marques = new string[0];

    public static void Tourner()
    {
        FileStream seul;
        try { seul = new FileStream(Path.Combine(DocDot.Racine, "agent.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
        catch (IOException) { return; }                                    // deja lance
        using (seul) {
            Directory.CreateDirectory(Demandes);
            var arrivee = new FileSystemWatcher(Demandes);
            arrivee.Renamed += delegate { Reveil.Set(); }; arrivee.Created += delegate { Reveil.Set(); };
            arrivee.EnableRaisingEvents = true;
            DateTime vu = DateTime.MinValue, suivi = DateTime.MinValue; bool premier = true;
            DocDot.Noter("Guetteur lance");
            while (true) {
                try {
                    DateTime modif = File.Exists(DocDot.Liste) ? File.GetLastWriteTimeUtc(DocDot.Liste) : DateTime.MinValue;
                    if (modif != vu || (DateTime.UtcNow - suivi).TotalSeconds > 30) { vu = modif; suivi = DateTime.UtcNow; Suivre(); }   // disque rebranche
                    if (premier) { Suivre(); foreach (string d in marques) Salir(d); premier = false; }   // changements faits PC eteint
                    if (!Executer()) break;
                    Deplacer(); Calculer(); Dessiner();
                } catch (Exception e) { DocDot.Noter("ERREUR guetteur : " + e.Message); Thread.Sleep(2000); }
                Reveil.WaitOne(250);
            }
            foreach (FileSystemWatcher w in Disques.Values) w.Dispose();
            arrivee.Dispose();
        }
    }

    static void Verrouiller(Action a)
    {
        using (var m = new Mutex(false, "DocDot6")) {
            bool pris = false;
            try { pris = m.WaitOne(60000); } catch (AbandonedMutexException) { pris = true; }
            try { a(); } finally { if (pris) m.ReleaseMutex(); }
        }
    }

    // Les clics droits. false = on demande de quitter.
    static bool Executer()
    {
        string[] f = Directory.GetFiles(Demandes, "*.ask");
        Array.Sort(f, StringComparer.Ordinal);
        foreach (string demande in f) {
            string[] a;
            try { a = File.ReadAllLines(demande); File.Delete(demande); } catch (IOException) { continue; }
            if (a.Length == 0) continue;
            string action = a[0].ToLowerInvariant();
            if (action == "quitter") return false;
            try {
                Verrouiller(delegate {
                    if (action == "couleur" && a.Length == 3) { string d = DocDot.Verifier(a[2]); Colorer(d, a[1], DocDot.Plein(d)); }
                    else if (action == "actualiser" && a.Length == 2) { string d = DocDot.Verifier(a[1]); Colorer(d, DocDot.Marque(d), DocDot.Plein(d)); }
                    else if (action == "retirer" && a.Length == 2) DocDot.Retirer(DocDot.Verifier(a[1]));
                    else if (action == "style" && a.Length == 2) { string d = DocDot.Verifier(a[1]); Colorer(d, DocDot.Marque(d), !DocDot.Plein(d)); }
                });
            } catch (Exception e) {
                DocDot.Noter("ERREUR " + string.Join(" | ", a) + " : " + e.Message);
                DocDot.Dire(e is Avis ? e.Message : DocDot.T("Cette action n'a pas abouti.", "This action didn't work.") + "\n\n" + e.Message);
            }
        }
        return true;
    }

    // Clic sur une couleur : on dessine tout de suite, le poids d'un gros dossier suit.
    static void Colorer(string d, string couleur, bool plein)
    {
        var poids = new Poids(d);
        bool connu = poids.Attendre(300);
        DocDot.Mettre(d, couleur, connu ? DocDot.FormatPoids(poids.Total) : null, true, plein);
        DocDot.Inscrire(d);
        Suivre();
        if (!connu) Salir(d);
    }

    static void Salir(string d)
    {
        lock (Cle) {
            DateTime[] t;
            if (Sales.TryGetValue(d, out t)) t[1] = DateTime.UtcNow;
            else Sales[d] = new DateTime[] { DateTime.UtcNow, DateTime.UtcNow };
        }
    }

    // Attend 1,5 s de calme (ou 20 s de copie continue) puis mesure le dossier sur un autre fil.
    static void Calculer()
    {
        var aFaire = new List<string>();
        lock (Cle) {
            DateTime maintenant = DateTime.UtcNow;
            foreach (KeyValuePair<string, DateTime[]> s in Sales)
                if (!EnCalcul.ContainsKey(s.Key) && ((maintenant - s.Value[1]).TotalMilliseconds > 1500 || (maintenant - s.Value[0]).TotalSeconds > 20)) aFaire.Add(s.Key);
            foreach (string d in aFaire) { Sales.Remove(d); EnCalcul[d] = true; }
        }
        foreach (string dossier in aFaire) {
            string d = dossier;
            ThreadPool.QueueUserWorkItem(delegate {
                var p = new Poids(d);
                bool fini = Directory.Exists(d) && p.Attendre(180000);
                lock (Cle) { EnCalcul.Remove(d); if (fini) Prets.Enqueue(new string[] { d, DocDot.FormatPoids(p.Total) }); }
                Reveil.Set();
            });
        }
    }

    static void Dessiner()
    {
        while (true) {
            string[] p;
            lock (Cle) { if (Prets.Count == 0) return; p = Prets.Dequeue(); }
            try {
                Verrouiller(delegate { string c = Directory.Exists(p[0]) ? DocDot.CouleurDe(p[0]) : null; if (c != null) DocDot.Mettre(p[0], c, p[1], false); });
            } catch (Exception e) { DocDot.Noter("ERREUR maj " + p[0] + " : " + e.Message); }
        }
    }

    // Un dossier colore renomme ou deplace (sur le meme disque) reste suivi.
    static void Deplacer()
    {
        while (true) {
            string[] r;
            lock (Cle) { if (Renommes.Count == 0) return; r = Renommes.Dequeue(); }
            Verrouiller(delegate { DocDot.Desinscrire(r[0]); DocDot.Inscrire(r[1]); });
            Suivre(); Salir(r[1]);
        }
    }

    // Surveille a la racine de chaque disque : aucun dossier n'est tenu ouvert, tu peux tout renommer.
    static void Suivre()
    {
        marques = DocDot.Inscrits(DocDot.Liste).ToArray();
        string essai = Environment.GetEnvironmentVariable("DOCDOT_SUIVI");
        foreach (string r in new List<string>(Disques.Keys)) if (!Directory.Exists(r)) { Disques[r].Dispose(); Disques.Remove(r); }   // disque retire
        foreach (string d in marques) {
            string racine = essai ?? Path.GetPathRoot(d);
            if (string.IsNullOrEmpty(racine) || Disques.ContainsKey(racine) || !Directory.Exists(racine)) continue;
            try {
                var w = new FileSystemWatcher(racine);
                w.IncludeSubdirectories = true; w.InternalBufferSize = 65536;
                w.NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.Size | NotifyFilters.LastWrite;
                FileSystemEventHandler vu = delegate(object o, FileSystemEventArgs e) { try { Toucher(e.FullPath); } catch { } };
                w.Changed += vu; w.Created += vu; w.Deleted += vu;
                w.Renamed += delegate(object o, RenamedEventArgs e) { try { Toucher(e.OldFullPath); Toucher(e.FullPath); Suivi(e.OldFullPath, e.FullPath); } catch { } };
                w.Error += delegate { foreach (string x in marques) Salir(x); };      // trop d'evenements : on remesure tout
                w.EnableRaisingEvents = true;
                Disques[racine] = w;
            } catch (Exception e) { DocDot.Noter("Surveillance impossible " + racine + " : " + e.Message); }
        }
    }

    static bool Sous(string chemin, string dossier) { return chemin.StartsWith(dossier + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase); }

    static void Toucher(string chemin)
    {
        if (chemin.EndsWith("desktop.ini", StringComparison.OrdinalIgnoreCase) || Sous(chemin, DocDot.Racine)) return;
        foreach (string d in marques) if (Sous(chemin, d)) Salir(d);
    }

    static void Suivi(string avant, string apres)
    {
        foreach (string d in marques)
            if (d.Equals(avant, StringComparison.OrdinalIgnoreCase) || Sous(d, avant)) lock (Cle) Renommes.Enqueue(new string[] { d, apres + d.Substring(avant.Length) });
    }
}

// Poids du dossier, calcule en parallele du dessin.
class Poids
{
    long total; readonly Thread fil;
    public long Total { get { return Interlocked.Read(ref total); } }
    public Poids(string d) { fil = new Thread(delegate() { Compter(d); }); fil.IsBackground = true; fil.Start(); }
    public bool Attendre(int ms) { return fil.Join(ms); }

    void Compter(string racine)
    {
        var pile = new Stack<DirectoryInfo>(); pile.Push(new DirectoryInfo(racine));
        while (pile.Count > 0) {
            DirectoryInfo d = pile.Pop();
            try {
                foreach (FileSystemInfo e in d.EnumerateFileSystemInfos()) {
                    try {
                        var f = e as FileInfo;
                        if (f != null) { if (!f.Name.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)) Interlocked.Add(ref total, f.Length); }
                        else if ((e.Attributes & FileAttributes.ReparsePoint) == 0) pile.Push((DirectoryInfo)e);
                    } catch { }
                }
            } catch { }
        }
    }
}

// Ce qui depasse du dossier : une vraie image, sinon l'icone d'un fichier sur une feuille.
class Contenu : IDisposable
{
    public Bitmap Image; public bool EstIcone; public RectangleF Zone; public string Source = "";
    public bool Detoure, Clair;        // detoure : beaucoup de transparence (logo) ; clair : ombre de contour renforcee
    static string Empreinte(FileInfo x) { return x.FullName + "@" + x.LastWriteTimeUtc.Ticks; }
    public void Dispose() { if (Image != null) Image.Dispose(); }

    const string Visuels = "|.png|.jpg|.jpeg|.jfif|.webp|.bmp|.gif|.tif|.tiff|.heic|.avif|.psd|.psb|.ai|.pdf|.svg|.mp4|.mov|.m4v|.mkv|.webm|.avi|.cr2|.cr3|.nef|.arw|.dng|";
    const string Simples = "|.png|.jpg|.jpeg|.jfif|.bmp|.gif|.tif|.tiff|";

    static bool Dans(string liste, string f) { return liste.IndexOf("|" + Path.GetExtension(f).ToLowerInvariant() + "|", StringComparison.Ordinal) >= 0; }

    public static Contenu Chercher(string d)
    {
        List<FileInfo> f = Fichiers(d);
        if (f.Count == 0) {
            try {
                int n = 0;
                foreach (string s in Directory.EnumerateDirectories(d)) { f.AddRange(Fichiers(s)); if (f.Count > 0 || ++n >= 12) break; }
            } catch { }
        }
        int essais = 0;
        foreach (FileInfo x in f) {
            if (!Dans(Visuels, x.Name)) continue;
            if (++essais > 5) break;
            Bitmap b = null;
            // PNG et GIF lus directement : la transparence est gardee.
            if (Dans("|.png|.gif|", x.Name) && x.Length < 15000000) try { b = Lire(x.FullName); } catch { }
            if (b == null) try { b = Natif.Vignette(x.FullName, 512, true); } catch { }
            if (b == null && Dans(Simples, x.Name) && x.Length < 80000000) try { b = Lire(x.FullName); } catch { }
            if (b != null) return new Contenu { Image = b, Source = Empreinte(x) };
        }
        foreach (FileInfo x in f) { try { Bitmap b = Natif.Vignette(x.FullName, 256, false); if (b != null) return new Contenu { Image = b, EstIcone = true, Source = Empreinte(x) }; } catch { } break; }
        return f.Count > 0 ? new Contenu() : null;            // null = dossier vide, dessine ferme
    }

    // Fichiers visibles et presents sur le disque, du plus recent au plus ancien.
    static List<FileInfo> Fichiers(string d)
    {
        var r = new List<FileInfo>();
        try {
            foreach (FileInfo f in new DirectoryInfo(d).EnumerateFiles()) {
                // 0x400000 et Offline : fichier reste dans le cloud, on ne force pas son telechargement.
                if (((int)f.Attributes & 0x400000) != 0 || (f.Attributes & (FileAttributes.Hidden | FileAttributes.System | FileAttributes.Offline)) != 0) continue;
                string e = f.Extension.ToLowerInvariant();
                if (e == ".lnk" || e == ".url" || e == ".tmp") continue;
                r.Add(f); if (r.Count >= 3000) break;
            }
        } catch { }
        r.Sort(delegate(FileInfo a, FileInfo b) { return b.LastWriteTimeUtc.CompareTo(a.LastWriteTimeUtc); });
        return r;
    }

    static Bitmap Lire(string f)
    {
        using (var s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        using (System.Drawing.Image i = System.Drawing.Image.FromStream(s)) {
            float k = Math.Min(1f, 512f / Math.Max(i.Width, i.Height));
            var b = new Bitmap(Math.Max(1, (int)(i.Width * k)), Math.Max(1, (int)(i.Height * k)), PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(i, new Rectangle(0, 0, b.Width, b.Height)); }
            return b;
        }
    }
}

// Tout le dessin. Coordonnees en fraction de la taille de l'icone.
static class Dessin
{
    static Color Mix(Color a, Color b, float t) { return Color.FromArgb(255, (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t)); }
    static Color Alpha(int a, Color c) { return Color.FromArgb(a, c); }

    static Graphics Toile(Bitmap b)
    {
        Graphics g = Graphics.FromImage(b);
        g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.TextRenderingHint = TextRenderingHint.AntiAlias;
        return g;
    }

    static Bitmap Reduire(Bitmap grand, int t)
    {
        var r = new Bitmap(t, t, PixelFormat.Format32bppArgb);
        using (Graphics g = Toile(r)) using (var at = new ImageAttributes()) {
            at.SetWrapMode(WrapMode.TileFlipXY);
            g.DrawImage(grand, new Rectangle(0, 0, t, t), 0, 0, grand.Width, grand.Height, GraphicsUnit.Pixel, at);
        }
        return r;
    }

    public static Bitmap Point(int t, Color c)
    {
        using (var b = new Bitmap(t * 4, t * 4, PixelFormat.Format32bppArgb)) {
            using (Graphics g = Toile(b)) Pastille(g, t * 2f, t * 2f, t * 1.45f, c, false);
            return Reduire(b, t);
        }
    }

    static void Pastille(Graphics g, float x, float y, float r, Color c, bool ombre)
    {
        if (ombre) for (int i = 3; i >= 1; i--) using (var o = new SolidBrush(Color.FromArgb(20, 0, 0, 0))) {
            float q = r * (1 + i * .06f); g.FillEllipse(o, x - q, y - q + r * .09f, 2 * q, 2 * q);
        }
        using (var b = new SolidBrush(Mix(c, Color.Black, .24f))) g.FillEllipse(b, x - r, y - r, 2 * r, 2 * r);
        float n = r * .91f;
        using (var b = new LinearGradientBrush(new PointF(0, y - r - 1), new PointF(0, y + r + 1), Mix(c, Color.White, .22f), c)) g.FillEllipse(b, x - n, y - n, 2 * n, 2 * n);
    }

    static GraphicsPath Rond(float x, float y, float w, float h, float r)
    {
        var p = new GraphicsPath(); float q = 2 * r;
        p.AddArc(x, y, q, q, 180, 90); p.AddArc(x + w - q, y, q, q, 270, 90);
        p.AddArc(x + w - q, y + h - q, q, q, 0, 90); p.AddArc(x, y + h - q, q, q, 90, 90);
        p.CloseFigure(); return p;
    }

    // Panneau arriere avec son onglet.
    static GraphicsPath Arriere(float x, float y, float w, float h, float r, float s)
    {
        var p = new GraphicsPath(); float q = 2 * r, ong = .30f * s, pente = .085f * s, bas = .07f * s;
        p.AddArc(x, y, q, q, 180, 90);
        p.AddLine(x + r, y, x + ong, y);
        p.AddBezier(x + ong, y, x + ong + pente * .55f, y, x + ong + pente * .45f, y + bas, x + ong + pente, y + bas);
        p.AddArc(x + w - q, y + bas, q, q, 270, 90);
        p.AddArc(x + w - q, y + h - q, q, q, 0, 90); p.AddArc(x, y + h - q, q, q, 90, 90);
        p.CloseFigure(); return p;
    }

    public static Bitmap Dossier(int t, Color teinte, bool teinter, Contenu c, string poids)
    {
        int e = t <= 64 ? 8 : t <= 128 ? 4 : 2;                // dessin en grand puis reduction : bords nets
        using (var b = new Bitmap(t * e, t * e, PixelFormat.Format32bppArgb)) {
            using (Graphics g = Toile(b)) Tracer(g, t * e, t, teinte, teinter, c, poids);
            return Reduire(b, t);
        }
    }

    static void Tracer(Graphics g, float s, int t, Color teinte, bool teinter, Contenu c, string poids)
    {
        Color corps = teinter ? Mix(teinte, Color.White, .22f) : Color.FromArgb(255, 204, 68);      // teintes du dossier Windows 11
        Color fond = teinter ? Mix(teinte, Color.Black, .16f) : Color.FromArgb(236, 171, 28);
        Color haut = teinter ? Mix(corps, Color.White, .38f) : Color.FromArgb(255, 229, 153);
        float x = .035f * s, w = .93f * s, y = .125f * s, bas = .885f * s, r = .05f * s;
        bool ouvert = c != null;
        float front = (ouvert ? .575f : .275f) * s;

        if (t >= 32) for (int i = 4; i >= 1; i--)               // ombre portee douce
            using (GraphicsPath p = Rond(x - i * .004f * s, y + .09f * s, w + i * .008f * s, bas - y - .09f * s + i * .009f * s, r + i * .004f * s))
            using (var o = new SolidBrush(Color.FromArgb(13, 0, 0, 0))) g.FillPath(o, p);

        using (GraphicsPath p = Arriere(x, y, w, bas - y, r, s))
        using (var o = new LinearGradientBrush(new PointF(0, y - 1), new PointF(0, bas), teinter ? Mix(fond, Color.White, .08f) : Color.FromArgb(252, 189, 26), fond)) g.FillPath(o, p);

        if (ouvert) {
            // Fond clair a l'interieur, comme Windows : le contenu se pose dessus.
            using (GraphicsPath p = Rond(.068f * s, .222f * s, .864f * s, .5f * s, .03f * s))
            using (var o = new LinearGradientBrush(new PointF(.068f * s - 1, .222f * s - 1), new PointF(.932f * s + 1, front),
                teinter ? Mix(teinte, Color.White, .66f) : Color.FromArgb(253, 228, 163), teinter ? Mix(teinte, Color.White, .52f) : Color.FromArgb(243, 210, 133))) g.FillPath(o, p);
            Apercu(g, s, c, front);
        }

        using (GraphicsPath p = Rond(x, front, w, bas - front, r)) {
            if (ouvert) using (GraphicsPath q = Rond(x, front - .012f * s, w, .1f * s, r)) using (var o = new SolidBrush(Color.FromArgb(38, 0, 0, 0))) {
                Region clip = g.Clip; using (GraphicsPath a = Arriere(x, y, w, bas - y, r, s)) g.SetClip(a); g.FillPath(o, q); g.Clip = clip;
            }
            using (var o = new LinearGradientBrush(new PointF(x - 1, front - 1), new PointF(x + w + 1, bas + 1), haut, corps)) g.FillPath(o, p);
            using (var l = new Pen(Color.FromArgb(150, 255, 255, 255), Math.Max(1f, .006f * s))) {     // filet de lumiere en haut
                Region clip = g.Clip; g.SetClip(new RectangleF(0, front, s, r)); g.DrawPath(l, p); g.Clip = clip;
            }
        }

        bool petit = t < 48;
        float py = (petit ? .70f : .72f) * s, rp = (t <= 24 ? .19f : petit ? .15f : .083f) * s, px = (petit ? .755f : .835f) * s;
        if (!ouvert && !petit) py = .745f * s;
        if (!teinter) Pastille(g, px, py, rp, teinte, t >= 32);      // dossier teinte : la couleur suffit

        if (t >= 64 && !string.IsNullOrEmpty(poids)) Bulle(g, s, t, poids, py, teinter ? .915f * s : px - rp - .05f * s);
    }

    // Bulle sombre translucide, liseret clair, texte blanc.
    static void Bulle(Graphics g, float s, int t, string poids, float cy, float droiteMax)
    {
        float gauche = .085f * s, hauteur = (t < 96 ? .25f : .215f) * s, marge = (t < 96 ? .055f : .065f) * s;
        float corpsTexte = (t < 96 ? .175f : .138f) * s;
        using (var f = (StringFormat)StringFormat.GenericTypographic.Clone()) using (var texte = new GraphicsPath()) {
            texte.AddString(poids, Police(), (int)FontStyle.Regular, corpsTexte, new PointF(0, 0), f);
            RectangleF z = texte.GetBounds();
            float k = Math.Min(1f, (droiteMax - gauche - 2 * marge) / z.Width);
            float largeur = z.Width * k + 2 * marge, y = cy - hauteur / 2;
            if (t >= 96) using (GraphicsPath o = Rond(gauche, y + .012f * s, largeur, hauteur, hauteur / 2))
            using (var b = new SolidBrush(Color.FromArgb(30, 0, 0, 0))) g.FillPath(b, o);                  // ombre
            using (GraphicsPath p = Rond(gauche, y, largeur, hauteur, hauteur / 2)) {
                using (var b = new LinearGradientBrush(new PointF(0, y - 1), new PointF(0, y + hauteur + 1), Color.FromArgb(118, 28, 24, 20), Color.FromArgb(150, 18, 16, 14))) g.FillPath(b, p);
                using (var l = new Pen(Color.FromArgb(95, 255, 255, 255), Math.Max(1f, .005f * s))) g.DrawPath(l, p);
            }
            using (var m = new Matrix()) {
                // centre optique : sur la hauteur des chiffres
                m.Translate(gauche + marge, cy); m.Scale(k, k); m.Translate(-z.Left, -(z.Top + z.Height / 2)); texte.Transform(m);
            }
            using (var b = new SolidBrush(Color.White)) g.FillPath(b, texte);
        }
    }

    static PrivateFontCollection collection; static FontFamily police;

    // Inter est livree avec DocDot : meme rendu sur tous les PC, sans rien installer dans Windows.
    static FontFamily Police()
    {
        if (police != null) return police;
        string f = Environment.GetEnvironmentVariable("DOCDOT_POLICE") ?? Path.Combine(DocDot.Racine, "Inter-SemiBold.ttf");
        try { if (File.Exists(f)) { collection = new PrivateFontCollection(); collection.AddFontFile(f); if (collection.Families[0].IsStyleAvailable(FontStyle.Regular)) police = collection.Families[0]; } } catch { }
        if (police == null) foreach (string n in new string[] { "Segoe UI Semibold", "Segoe UI", "Open Sans" }) try { police = new FontFamily(n); break; } catch { }
        return police ?? (police = new FontFamily(GenericFontFamilies.SansSerif));
    }

    // Ce qui depasse du dossier, pose directement sur le fond interieur, sans feuille blanche ni noire.
    // Rien ne monte au-dessus de "haut" : le bord superieur du dossier reste toujours degage.
    // "front" : haut du panneau avant, donc fin de la partie visible.
    static void Apercu(Graphics g, float s, Contenu c, float front)
    {
        if (c.Image != null && c.Zone.IsEmpty) Analyser(c);      // calcule une seule fois pour les 10 tailles
        float haut = .25f * s;
        if (c.Image != null && (c.EstIcone || c.Detoure)) {      // pictogramme ou logo : jamais recadre
            // Une icone peut passer un peu derriere le rabat, un logo reste entier au-dessus.
            float bw = (c.EstIcone ? .56f : .80f) * s, bh = c.EstIcone ? .40f * s : front - .02f * s - haut;
            RectangleF z = c.Zone;
            float k = Math.Min(bw / z.Width, bh / z.Height);
            Rectangle d = Rectangle.Round(new RectangleF((s - z.Width * k) / 2, haut + (bh - z.Height * k) / 2, z.Width * k, z.Height * k));
            Contour(g, s, c, d);
            using (var at = new ImageAttributes()) {
                at.SetWrapMode(WrapMode.TileFlipXY);
                g.DrawImage(c.Image, d, z.X, z.Y, z.Width, z.Height, GraphicsUnit.Pixel, at);
            }
            return;
        }
        // Image pleine (photo, video, page) : elle a deja son fond, coins arrondis. Sinon une feuille vide.
        float x = .12f * s, w = .76f * s, h = .42f * s, r = .032f * s;
        for (int i = 3; i >= 1; i--) using (GraphicsPath o = Rond(x - i * .004f * s, haut - i * .002f * s, w + i * .008f * s, h, r + i * .004f * s))
        using (var b = new SolidBrush(Color.FromArgb(16, 0, 0, 0))) g.FillPath(b, o);
        using (GraphicsPath p = Rond(x, haut, w, h, r)) {
            using (var o = new LinearGradientBrush(new PointF(0, haut - 1), new PointF(0, haut + h), Color.White, Color.FromArgb(233, 235, 240))) g.FillPath(o, p);
            if (c.Image != null) {
                Region clip = g.Clip; g.SetClip(p);
                using (var at = new ImageAttributes()) {
                    at.SetWrapMode(WrapMode.TileFlipXY);
                    RectangleF z = c.Zone;
                    float vis = front - haut + .012f * s, rap = w / vis, sw = z.Width, sh = sw / rap;
                    if (sh > z.Height) { sh = z.Height; sw = sh * rap; }     // on remplit la partie visible, centree sur le sujet
                    g.DrawImage(c.Image, Rectangle.Round(new RectangleF(x, haut, w, vis)), z.X + (z.Width - sw) / 2, z.Y + (z.Height - sh) * .42f, sw, sh, GraphicsUnit.Pixel, at);
                }
                g.Clip = clip;
            }
            using (var l = new Pen(Color.FromArgb(45, 0, 0, 0), Math.Max(1f, .004f * s))) g.DrawPath(l, p);
        }
    }

    // Ombre qui suit la forme : un logo blanc reste lisible sur le dossier, sans rien derriere lui.
    static void Contour(Graphics g, float s, Contenu c, Rectangle d)
    {
        var m = new ColorMatrix(new float[][] { new float[5], new float[5], new float[5],
            new float[] { 0, 0, 0, c.Clair ? .15f : .022f, 0 }, new float[] { 0, 0, 0, 0, 1 } });
        using (var at = new ImageAttributes()) {
            at.SetColorMatrix(m); at.SetWrapMode(WrapMode.TileFlipXY);
            RectangleF z = c.Zone;
            foreach (float rayon in new float[] { .006f, .012f })
                for (int i = 0; i < 8; i++) {
                    Rectangle o = d;
                    o.Offset((int)Math.Round(Math.Cos(i * Math.PI / 4) * rayon * s), (int)Math.Round((Math.Sin(i * Math.PI / 4) * rayon + .006f) * s));
                    g.DrawImage(c.Image, o, z.X, z.Y, z.Width, z.Height, GraphicsUnit.Pixel, at);
                }
        }
    }

    // Cadre sans les marges transparentes, part de transparence a l'interieur et clarte moyenne.
    static void Analyser(Contenu c)
    {
        Bitmap b = c.Image; int w = b.Width, h = b.Height;
        int x0 = w, y0 = h, x1 = -1, y1 = -1; long pleins = 0; double clarte = 0;
        BitmapData v = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        var ligne = new byte[w * 4];
        for (int y = 0; y < h; y++) {
            Marshal.Copy(new IntPtr(v.Scan0.ToInt64() + (long)y * v.Stride), ligne, 0, ligne.Length);
            for (int x = 0; x < w; x++) {
                if (ligne[x * 4 + 3] <= 20) continue;
                if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y;
                pleins++; clarte += .0722 * ligne[x * 4] + .7152 * ligne[x * 4 + 1] + .2126 * ligne[x * 4 + 2];
            }
        }
        b.UnlockBits(v);
        c.Zone = x1 < 0 ? new RectangleF(0, 0, w, h) : new RectangleF(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
        double aire = c.Zone.Width * c.Zone.Height;
        c.Detoure = pleins > 0 && aire - pleins > aire * .15;
        c.Clair = pleins > 0 && clarte / pleins > 205;
    }
}

static class Ico
{
    public static readonly int[] Tailles = { 16, 20, 24, 32, 40, 48, 64, 96, 128, 256 };
    public delegate Bitmap Peindre(int t);

    public static void Ecrire(string chemin, int[] tailles, Peindre f)
    {
        var im = new List<byte[]>();
        foreach (int t in tailles) using (Bitmap b = f(t)) im.Add(t >= 256 ? Png(b) : Dib(b));
        string tmp = chemin + ".tmp";
        using (var w = new BinaryWriter(File.Create(tmp))) {
            w.Write((ushort)0); w.Write((ushort)1); w.Write((ushort)im.Count);
            int pos = 6 + 16 * im.Count;
            for (int i = 0; i < im.Count; i++) {
                byte n = (byte)(tailles[i] % 256);
                w.Write(n); w.Write(n); w.Write((ushort)0); w.Write((ushort)1); w.Write((ushort)32);
                w.Write(im[i].Length); w.Write(pos); pos += im[i].Length;
            }
            foreach (byte[] x in im) w.Write(x);
        }
        if (File.Exists(chemin)) File.Delete(chemin);
        File.Move(tmp, chemin);                                // jamais d'icone a moitie ecrite
    }

    static byte[] Png(Bitmap b) { using (var m = new MemoryStream()) { b.Save(m, ImageFormat.Png); return m.ToArray(); } }

    // Format classique (DIB 32 bits + masque) pour les tailles sous 256 px : lu partout dans Windows.
    static byte[] Dib(Bitmap b)
    {
        int t = b.Width, ligne = (t + 31) / 32 * 4;
        BitmapData v = b.LockBits(new Rectangle(0, 0, t, t), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        var px = new byte[t * t * 4];
        for (int y = 0; y < t; y++) Marshal.Copy(new IntPtr(v.Scan0.ToInt64() + (long)y * v.Stride), px, (t - 1 - y) * t * 4, t * 4);
        b.UnlockBits(v);
        var masque = new byte[ligne * t];
        for (int y = 0; y < t; y++) for (int x = 0; x < t; x++) if (px[(y * t + x) * 4 + 3] == 0) masque[y * ligne + x / 8] |= (byte)(0x80 >> (x % 8));
        using (var m = new MemoryStream()) using (var w = new BinaryWriter(m)) {
            w.Write(40); w.Write(t); w.Write(t * 2); w.Write((ushort)1); w.Write((ushort)32);
            w.Write(0); w.Write(px.Length + masque.Length); w.Write(0); w.Write(0); w.Write(0); w.Write(0);
            w.Write(px); w.Write(masque); w.Flush(); return m.ToArray();
        }
    }
}

// Appels Windows.
static class Natif
{
    [StructLayout(LayoutKind.Sequential)] struct COTE { public int cx, cy; }
    [StructLayout(LayoutKind.Sequential)] struct ENTETE { public int biSize, biWidth, biHeight; public short biPlanes, biBitCount; public int biCompression, biSizeImage, biXPels, biYPels, biClrUsed, biClrImportant, c0; }
    [StructLayout(LayoutKind.Sequential)] struct BITMAP { public int bmType, bmWidth, bmHeight, bmWidthBytes; public short bmPlanes, bmBitsPixel; public IntPtr bmBits; }
    [StructLayout(LayoutKind.Sequential)] struct REGLAGES {
        public uint dwSize, dwMask; public IntPtr pvid, pszWebViewTemplate; public uint cchWebViewTemplate; public IntPtr pszWebViewTemplateVersion, pszInfoTip;
        public uint cchInfoTip; public IntPtr pclsid; public uint dwFlags; public IntPtr pszIconFile; public uint cchIconFile; public int iIconIndex; public IntPtr pszLogo; public uint cchLogo;
    }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct INFOFICHIER {
        public IntPtr hIcon; public int iIcon; public uint dwAttributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string nom;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string type;
    }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SHGetFileInfo(string chemin, uint attributs, ref INFOFICHIER i, uint taille, uint drapeaux);
    [DllImport("shell32.dll", EntryPoint = "SHChangeNotify")] static extern void SHChangeNotify(int e, uint f, IntPtr a, IntPtr b);
    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItemImageFactory { [PreserveSig] int GetImage(COTE t, int options, out IntPtr h); }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    static extern void SHCreateItemFromParsingName(string chemin, IntPtr ctx, [In] ref Guid id, [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory o);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHGetSetFolderCustomSettings(ref REGLAGES r, string d, uint mode);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern void SHChangeNotify(int e, uint f, string a, IntPtr b);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);
    [DllImport("gdi32.dll", EntryPoint = "GetObjectW")] static extern int GetObject(IntPtr h, int n, out BITMAP b);
    [DllImport("gdi32.dll")] static extern int GetDIBits(IntPtr dc, IntPtr h, uint debut, uint n, byte[] bits, ref ENTETE i, uint usage);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);

    static readonly bool Windows = Environment.OSVersion.Platform == PlatformID.Win32NT;

    public static void Icone(string d, string ico)
    {
        if (!Windows) return;
        var r = new REGLAGES(); r.dwSize = (uint)Marshal.SizeOf(typeof(REGLAGES)); r.dwMask = 0x10;      // FCSM_ICONFILE
        r.pszIconFile = ico == null ? IntPtr.Zero : Marshal.StringToHGlobalUni(ico);
        try { SHGetSetFolderCustomSettings(ref r, d, 2); }                                               // FCS_FORCEWRITE
        finally { if (r.pszIconFile != IntPtr.Zero) Marshal.FreeHGlobal(r.pszIconFile); }
    }

    public static int IndexIcone(string d)
    {
        if (!Windows) return -1;
        var i = new INFOFICHIER();
        return SHGetFileInfo(d, 0, ref i, (uint)Marshal.SizeOf(typeof(INFOFICHIER)), 0x4000) == IntPtr.Zero ? -1 : i.iIcon;   // SHGFI_SYSICONINDEX
    }

    // Demande a l'Explorateur de redessiner sans F5 : l'ancienne image, le dossier, puis la liste qui le contient.
    public static void Prevenir(string d, int ancienne)
    {
        if (!Windows) return;
        if (ancienne >= 0) SHChangeNotify(0x00008000, 0x3003, IntPtr.Zero, new IntPtr(ancienne));   // SHCNE_UPDATEIMAGE
        SHChangeNotify(0x00000800, 0x0005, d, IntPtr.Zero);                                          // SHCNE_ATTRIBUTES
        SHChangeNotify(0x00002000, 0x1005, d, IntPtr.Zero);                                          // SHCNE_UPDATEITEM
        string parent = Path.GetDirectoryName(d);
        if (parent != null) SHChangeNotify(0x00001000, 0x3005, parent, IntPtr.Zero);                 // SHCNE_UPDATEDIR
    }

    // Vignette d'un fichier. seulement = true : rien si le fichier n'a pas de vraie vignette.
    public static Bitmap Vignette(string f, int t, bool seulement)
    {
        if (!Windows) return null;
        Guid id = new Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b");
        IShellItemImageFactory o; SHCreateItemFromParsingName(f, IntPtr.Zero, ref id, out o);
        IntPtr h = IntPtr.Zero;
        try {
            COTE c; c.cx = t; c.cy = t;
            if (o.GetImage(c, seulement ? 0x9 : 0x5, out h) != 0 || h == IntPtr.Zero) return null;       // BIGGERSIZEOK + THUMBNAILONLY ou ICONONLY
            return Copier(h);
        } finally { if (h != IntPtr.Zero) DeleteObject(h); Marshal.ReleaseComObject(o); }
    }

    static Bitmap Copier(IntPtr h)
    {
        BITMAP b; GetObject(h, Marshal.SizeOf(typeof(BITMAP)), out b);
        int w = b.bmWidth, n = Math.Abs(b.bmHeight);
        var i = new ENTETE { biSize = 40, biWidth = w, biHeight = -n, biPlanes = 1, biBitCount = 32 };
        var px = new byte[w * n * 4];
        IntPtr dc = GetDC(IntPtr.Zero);
        try { if (GetDIBits(dc, h, 0, (uint)n, px, ref i, 0) == 0) return null; } finally { ReleaseDC(IntPtr.Zero, dc); }
        bool alpha = false;
        for (int p = 3; p < px.Length; p += 4) if (px[p] != 0) { alpha = true; break; }
        if (!alpha) for (int p = 3; p < px.Length; p += 4) px[p] = 255;       // photo sans transparence
        var r = new Bitmap(w, n, PixelFormat.Format32bppPArgb);
        BitmapData v = r.LockBits(new Rectangle(0, 0, w, n), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
        for (int y = 0; y < n; y++) Marshal.Copy(px, y * w * 4, new IntPtr(v.Scan0.ToInt64() + (long)y * v.Stride), w * 4);
        r.UnlockBits(v);
        return r;
    }
}
