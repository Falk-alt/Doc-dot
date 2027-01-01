// DocDot.exe : installation, desinstallation et clic droit, sans PowerShell ni VBScript.
// Le dessin et l'application residente restent dans DocDot.cs (partage avec la version en scripts).
// Contrainte : C# 5, compilateur fourni avec Windows.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

static class Programme
{
    const string Cle = @"Software\Classes\Directory\shell\DocDot";
    const string Demarrage = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string Applications = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\DocDot";
    const string Menu11 = @"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}";

    static readonly string Installe = Path.Combine(DocDot.Racine, "DocDot.exe");
    static readonly bool Muet = Environment.GetEnvironmentVariable("DOCDOT_MUET") == "1";

    [STAThread]
    public static int Main(string[] a)
    {
        string action = a.Length > 0 ? a[0].ToLowerInvariant() : "";
        try {
            if (action == "clic" && a.Length > 1) { Clic(a); return 0; }
            if (action == "" || action == "installer" || action.StartsWith("desinstaller") || action == "menudirect") Application.EnableVisualStyles();
            if (action == "") return Accueil();
            if (action == "installer") return Installer();
            if (action == "desinstaller") return Desinstaller();
            if (action == "desinstaller-ici") return Supprimer();
            if (action == "menudirect") { MenuDirect(); return 0; }
            return DocDot.Main(a);                  // agent et commandes du moteur
        } catch (Exception e) {
            DocDot.Noter("ERREUR " + string.Join(" | ", a) + " : " + e.Message);
            DocDot.Dire(e is Avis ? e.Message : DocDot.T("Cette action n'a pas abouti.", "This action didn't work.") + "\n\n" + e.Message);
            return 1;
        }
    }

    static bool Demander(string texte, MessageBoxButtons boutons, DialogResult attendu)
    {
        return Muet || MessageBox.Show(texte, "DocDot", boutons, MessageBoxIcon.Question, MessageBoxDefaultButton.Button1,
                                       MessageBoxOptions.DefaultDesktopOnly) == attendu;
    }

    // Double-clic sur le fichier telecharge, ou sur celui deja installe.
    static int Accueil()
    {
        if (!File.Exists(Installe)) return Installer();
        if (Muet) return Installer();
        DialogResult r = MessageBox.Show(DocDot.T("DocDot est d\u00e9j\u00e0 install\u00e9.\n\nOui : r\u00e9installer ou mettre \u00e0 jour.\nNon : d\u00e9sinstaller.",
                "DocDot is already installed.\n\nYes: reinstall or update.\nNo: uninstall."), "DocDot",
            MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button3, MessageBoxOptions.DefaultDesktopOnly);
        return r == DialogResult.Yes ? Installer() : r == DialogResult.No ? Desinstaller() : 0;
    }

    // ---------------------------------------------------------------- Installation

    static int Installer()
    {
        if (!Demander(DocDot.Anglais
                    ? "Install DocDot for your account?\n\nWhat gets added, without administrator rights:\n"
                    + "\u2022 a \"DocDot\" menu when you right-click a folder\n"
                    + "\u2022 a small app that starts with Windows\n"
                    + "\u2022 the folder " + DocDot.Racine + "\n"
                    + "\u2022 DocDot in the list of installed apps, so you can remove it"
                    : "Installer DocDot pour ton compte ?\n\nCe qui sera ajout\u00e9, sans droits administrateur :\n"
                    + "\u2022 un menu \u00ab DocDot \u00bb au clic droit sur les dossiers\n"
                    + "\u2022 une petite application lanc\u00e9e au d\u00e9marrage de Windows\n"
                    + "\u2022 le dossier " + DocDot.Racine + "\n"
                    + "\u2022 DocDot dans la liste des applications install\u00e9es, pour le retirer",
                    MessageBoxButtons.OKCancel, DialogResult.OK)) return 0;

        Directory.CreateDirectory(DocDot.Racine);
        Arreter();
        string moi = Assembly.GetExecutingAssembly().Location;
        // La police d'abord : si elle resiste, rien d'autre n'a encore ete remplace.
        Extraire("Inter-SemiBold.ttf"); Extraire("Inter-LICENCE.txt");
        if (!string.Equals(moi, Installe, StringComparison.OrdinalIgnoreCase)) Reessayer(delegate { File.Copy(moi, Installe, true); });
        // Fichiers de l'ancienne version en scripts.
        foreach (string f in new string[] { "DocDot.cs", "DocDot.ps1", "Lanceur.vbs" }) File.Delete(Path.Combine(DocDot.Racine, f));

        string icones = Path.Combine(DocDot.Racine, "icones");
        if (DocDot.Main(new string[] { "icones", icones }) != 0) return 1;

        RegistryKey u = Registry.CurrentUser;
        u.DeleteSubKeyTree(Cle, false);
        using (RegistryKey r = u.CreateSubKey(Cle)) {
            r.SetValue("MUIVerb", "DocDot"); r.SetValue("SubCommands", ""); r.SetValue("Position", "Top");
            r.SetValue("Icon", Path.Combine(icones, "Bleu.ico"));
        }
        int i = 1;
        foreach (string c in new string[] { "Rouge", "Orange", "Jaune", "Vert", "Bleu", "Violet", "Gris" })
            Entree(i++, NomCouleur(c), "couleur " + c, Path.Combine(icones, c + ".ico"), false);
        Entree(8, DocDot.T("Autre couleur...", "Other color..."), "choisir", null, false);
        Entree(9, DocDot.T("Actualiser l'aper\u00e7u", "Refresh preview"), "actualiser", null, true);
        Entree(10, DocDot.T("Style : jaune ou color\u00e9 (tous les dossiers)", "Style: yellow or colored (all folders)"), "style", null, false);
        Entree(11, DocDot.T("Retirer la pastille", "Remove dot"), "retirer", null, true);

        using (RegistryKey r = u.CreateSubKey(Demarrage)) r.SetValue("DocDot", "\"" + Installe + "\" agent");
        using (RegistryKey r = u.CreateSubKey(Applications)) {
            r.SetValue("DisplayName", "DocDot");
            r.SetValue("DisplayVersion", Assembly.GetExecutingAssembly().GetName().Version.ToString(3));
            r.SetValue("Publisher", "Falk-alt");
            r.SetValue("DisplayIcon", Installe);
            r.SetValue("InstallLocation", DocDot.Racine);
            r.SetValue("UninstallString", "\"" + Installe + "\" desinstaller");
            r.SetValue("NoModify", 1, RegistryValueKind.DWord); r.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        }

        DocDot.Main(new string[] { "tout" });        // redessine les dossiers deja colores
        DemarrerAgent();
        DocDot.Noter("Installe");
        DocDot.Dire(DocDot.T("DocDot est install\u00e9.\n\nClic droit sur un dossier > DocDot.", "DocDot is installed.\n\nRight-click a folder > DocDot."));
        return 0;
    }

    // Le nom affiche change avec la langue ; la commande garde le nom francais, compris par le moteur.
    static string NomCouleur(string c)
    {
        switch (c) {
            case "Rouge": return DocDot.T(c, "Red");
            case "Jaune": return DocDot.T(c, "Yellow");
            case "Vert": return DocDot.T(c, "Green");
            case "Bleu": return DocDot.T(c, "Blue");
            case "Violet": return DocDot.T(c, "Purple");
            case "Gris": return DocDot.T(c, "Gray");
            default: return c;                          // Orange
        }
    }

    static void Entree(int num, string texte, string commande, string icone, bool separateur)
    {
        using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Cle + @"\shell\" + num.ToString("00"))) {
            k.SetValue("MUIVerb", texte);
            if (icone != null) k.SetValue("Icon", icone);
            if (separateur) k.SetValue("CommandFlags", 0x20, RegistryValueKind.DWord);
            using (RegistryKey c = k.CreateSubKey("command")) c.SetValue("", "\"" + Installe + "\" clic " + commande + " \"%1\"");
        }
    }

    static void Extraire(string nom)
    {
        using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(nom)) {
            if (s == null) throw new Avis(DocDot.T("Fichier manquant dans le programme : ", "File missing from the program: ") + nom);
            var lu = new MemoryStream();
            s.CopyTo(lu);
            byte[] neuf = lu.ToArray();
            string cible = Path.Combine(DocDot.Racine, nom);
            // Un fichier deja identique (la police) est laisse en place.
            if (File.Exists(cible) && Convert.ToBase64String(File.ReadAllBytes(cible)) == Convert.ToBase64String(neuf)) return;
            Reessayer(delegate { File.WriteAllBytes(cible, neuf); });
        }
    }

    // Reessaie pendant 10 s : l'ancienne application peut tenir un fichier un instant apres avoir rendu son verrou.
    static void Reessayer(Action geste)
    {
        for (int essai = 1; ; essai++) {
            try { geste(); return; }
            catch (IOException) { if (essai >= 40) throw; }
            catch (UnauthorizedAccessException) { if (essai >= 40) throw; }
            Thread.Sleep(250);
        }
    }

    // ---------------------------------------------------------------- Desinstallation

    static int Desinstaller()
    {
        if (!Demander(DocDot.T("D\u00e9sinstaller DocDot ?\n\nLes pastilles seront retir\u00e9es et les dossiers reprendront leur ic\u00f4ne d'origine.",
                               "Uninstall DocDot?\n\nThe dots will be removed and folders will get their original icons back."),
                      MessageBoxButtons.OKCancel, DialogResult.OK)) return 0;
        // Un programme ne peut pas supprimer le dossier d'ou il tourne : on continue depuis une copie temporaire.
        string moi = Assembly.GetExecutingAssembly().Location;
        if (moi.StartsWith(DocDot.Racine + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) {
            string copie = Path.Combine(Path.GetTempPath(), "DocDot-desinstallation.exe");
            File.Copy(moi, copie, true);
            Process.Start(new ProcessStartInfo(copie, "desinstaller-ici") { UseShellExecute = false });
            return 0;
        }
        return Supprimer();
    }

    static int Supprimer()
    {
        Directory.CreateDirectory(DocDot.Racine);
        Arreter();
        if (DocDot.Main(new string[] { "toutretirer" }) != 0)
            throw new Avis(DocDot.T("Certaines pastilles n'ont pas pu \u00eatre retir\u00e9es (disque d\u00e9branch\u00e9 ?). Rien n'a \u00e9t\u00e9 supprim\u00e9.",
                                    "Some dots couldn't be removed (drive unplugged?). Nothing was deleted."));
        RegistryKey u = Registry.CurrentUser;
        u.DeleteSubKeyTree(Cle, false);
        u.DeleteSubKeyTree(Applications, false);
        using (RegistryKey r = u.OpenSubKey(Demarrage, true)) if (r != null) r.DeleteValue("DocDot", false);
        // Le programme qui a lance la copie temporaire peut mettre un instant a se fermer.
        for (int essai = 0; Directory.Exists(DocDot.Racine); essai++) {
            try { Directory.Delete(DocDot.Racine, true); }
            catch (Exception) { if (essai >= 20) throw; Thread.Sleep(250); }
        }
        if (!Muet) MessageBox.Show(DocDot.T("DocDot est d\u00e9sinstall\u00e9.", "DocDot is uninstalled."), "DocDot", MessageBoxButtons.OK, MessageBoxIcon.Information,
                                   MessageBoxDefaultButton.Button1, MessageBoxOptions.DefaultDesktopOnly);
        return 0;
    }

    // ---------------------------------------------------------------- Clic droit et application residente

    static bool AgentLance()
    {
        try {
            using (new FileStream(Path.Combine(DocDot.Racine, "agent.lock"), FileMode.Open, FileAccess.ReadWrite, FileShare.None)) return false;
        } catch (FileNotFoundException) { return false; }
        catch (DirectoryNotFoundException) { return false; }
        catch (IOException) { return true; }
    }

    static void DemarrerAgent()
    {
        if (AgentLance()) return;
        Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, "agent") { UseShellExecute = false });
    }

    static void Deposer(IList<string> lignes)
    {
        string file = Path.Combine(DocDot.Racine, "file");
        Directory.CreateDirectory(file);
        string nom = Path.Combine(file, DateTime.UtcNow.Ticks.ToString("D19") + "-" + Process.GetCurrentProcess().Id);
        File.WriteAllLines(nom + ".tmp", new List<string>(lignes).ToArray(), Encoding.Unicode);
        File.Move(nom + ".tmp", nom + ".ask");
    }

    // a = { "clic", action, ... } : on depose la demande et l'application residente l'execute.
    static void Clic(string[] a)
    {
        var demande = new List<string>(a); demande.RemoveAt(0);
        // La palette de couleurs doit s'ouvrir au premier plan : elle reste dans ce programme.
        if (demande[0] == "choisir") { DocDot.Main(demande.ToArray()); DemarrerAgent(); return; }
        Deposer(demande);
        DemarrerAgent();
    }

    // Demande a l'application residente (scripts ou .exe) de se fermer et attend qu'elle l'ait fait.
    static void Arreter()
    {
        if (!AgentLance()) return;
        Deposer(new string[] { "quitter" });
        for (int essai = 0; essai < 40; essai++) {
            Thread.Sleep(250);
            if (!AgentLance()) return;
        }
        throw new Avis(DocDot.T("DocDot est encore ouvert. Red\u00e9marre le PC puis recommence.", "DocDot is still open. Restart your PC and try again."));
    }

    // Menu complet de Windows 11 des le premier clic droit (reglage facultatif, DocDot.exe menudirect).
    static void MenuDirect()
    {
        bool actif;
        using (RegistryKey k = Registry.CurrentUser.OpenSubKey(Menu11)) actif = k != null;
        if (!Demander(DocDot.T((actif ? "R\u00e9tablir le menu de Windows 11" : "Afficher le menu complet d\u00e8s le premier clic droit")
                      + " ?\n\nL'Explorateur va red\u00e9marrer.",
                      (actif ? "Bring back the Windows 11 menu" : "Show the full menu on the first right-click")
                      + "?\n\nFile Explorer will restart."), MessageBoxButtons.OKCancel, DialogResult.OK)) return;
        if (actif) Registry.CurrentUser.DeleteSubKeyTree(Menu11, false);
        else using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Menu11 + @"\InprocServer32")) k.SetValue("", "");
        foreach (Process p in Process.GetProcessesByName("explorer")) p.Kill();
        Thread.Sleep(3000);
        if (Process.GetProcessesByName("explorer").Length == 0) Process.Start("explorer.exe");
    }
}
