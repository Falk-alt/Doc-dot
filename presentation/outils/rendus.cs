// Dessine les icones montrees par la page de presentation avec le vrai moteur de DocDot (Linux, mono).
// Lancement : bash presentation/outils/rendus.sh
using System; using System.Drawing; using System.Drawing.Imaging; using System.Reflection;

static class Rendus
{
    static void Main(string[] a)
    {
        string[] noms = { "Rouge", "Orange", "Jaune", "Vert", "Bleu", "Violet", "Gris" };
        string[] hex = { "FF453A", "FF7A00", "FFD60A", "30D158", "0A84FF", "AF52DE", "8E8E93" };
        // Sous mono, la police ne peut pas etre chargee depuis le fichier : on prend Inter installee sur la machine.
        typeof(Dessin).GetField("police", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, new FontFamily(a[2]));
        using (var image = new Bitmap(a[0])) {
            var c = new Contenu { Image = image };
            for (int i = 0; i < noms.Length; i++) {
                Color couleur = ColorTranslator.FromHtml("#" + hex[i]);
                Ecrire(Dessin.Dossier(256, couleur, false, c, "216 Mo"), a[1], noms[i] + "-jaune");
                Ecrire(Dessin.Dossier(256, couleur, true, c, "216 Mo"), a[1], noms[i] + "-colore");
            }
            Color bleu = ColorTranslator.FromHtml("#0A84FF");
            foreach (int t in new int[] { 16, 32, 64, 128 }) Ecrire(Dessin.Dossier(t, bleu, false, c, "216 Mo"), a[1], "taille-" + t);
            Ecrire(Dessin.Dossier(256, bleu, false, null, "0 o"), a[1], "vide");
            using (var logo = new Bitmap(a[1] + "/logo-blanc.png"))
                Ecrire(Dessin.Dossier(256, bleu, false, new Contenu { Image = logo }, "2,4 Mo"), a[1], "sans-fond");
        }
    }

    static void Ecrire(Bitmap b, string dossier, string nom)
    {
        using (b) b.Save(dossier + "/" + nom + ".png", ImageFormat.Png);
    }
}
