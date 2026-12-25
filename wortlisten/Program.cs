// Baut aus Haeufigkeitsliste + Hunspell-Woerterbuch die kompakten Wörterlisten.
// Aufruf: Datenbau <ordner mit rohdaten> <ausgabeordner>
using System.Collections.Concurrent;
using System.IO.Compression;
using System.Text;
using WeCantSpell.Hunspell;

var roh = args[0]; var aus = args[1];
var de = WordList.CreateFromFiles(Path.Combine(roh, "de.dic"), Path.Combine(roh, "de.aff"));
var en = WordList.CreateFromFiles(Path.Combine(roh, "en.dic"), Path.Combine(roh, "en.aff"));

static bool NurBuchstaben(string w) => w.All(c => c is >= 'a' and <= 'z' or 'ä' or 'ö' or 'ü' or 'ß');
static string Gross(string w) => char.ToUpperInvariant(w[0]) + w[1..];
static bool Zusammengesetzt(SpellCheckResult r) => (r.Info & SpellCheckResultType.Compound) != 0;

// "muß", "weiss", "lhr" (Lesefehler fuer "ihr") sind Fehler und keine Namen
bool Altschreibung(string w) => new[] { w.Replace("ß", "ss"), w.Replace("ss", "ß"), w[0] == 'l' ? "i" + w[1..] : w, w.Replace("ae", "ä").Replace("oe", "ö").Replace("ue", "ü") }.Any(v => v != w && (de.Check(v) || de.Check(Gross(v))));

// Klein geschrieben gibt es diese nur als seltene Verbform; gemeint ist fast immer das Nomen.
var immerGross = "weihnachten weihnacht ostern abend tag tage nacht frau mann kind hand stadt welt haus geld gott jahr herz hunger durst träume befehle beweise schmerzen kriege taten wiedersehen spaß film musik liebe schule arbeit".Split(' ').ToHashSet();

var zeilen = File.ReadLines(Path.Combine(roh, "de_full.txt")).Select(l => l.Split(' '))
    .Where(t => t.Length == 2 && t[0].Length is >= 2 and <= 28 && NurBuchstaben(t[0]))
    .Select(t => (wort: t[0], freq: long.Parse(t[1]))).Where(t => t.freq >= 4).ToArray();

var ergebnis = new ConcurrentBag<(string wort, long freq, char art)>();
Parallel.ForEach(zeilen, z =>
{
    var klein = de.CheckDetails(z.wort); var gross = de.CheckDetails(Gross(z.wort));
    bool k = klein.Correct && !Zusammengesetzt(klein), g = gross.Correct && !Zusammengesetzt(gross);
    if (immerGross.Contains(z.wort) && gross.Correct) ergebnis.Add((Gross(z.wort), z.freq, 'w'));
    else if (k) ergebnis.Add((z.wort, z.freq, 'w'));
    else if (g) ergebnis.Add((Gross(z.wort), z.freq, 'w'));
    else if (klein.Correct || gross.Correct) { if (z.freq >= 15) ergebnis.Add((klein.Correct ? z.wort : Gross(z.wort), z.freq, 'z')); }
    else if (z.freq >= 400 && !Altschreibung(z.wort)) ergebnis.Add((z.wort, z.freq, 'n')); // Namen & Fremdwoerter: bekannt, aber nie vorschlagen
});

// ---- Nomen, die klein geschrieben auch etwas anderes sein koennen (essen/Essen, frage/Frage) ----
var nomen = new HashSet<string>();
foreach (var z in File.ReadLines(Path.Combine(roh, "nouns.csv")).Skip(1))
{
    if (!z.Contains("Substantiv") || z.Contains("Affix") || z.Contains("Abkürzung") || z.Contains("Eigenname") || z.Contains("Nachname") || z.Contains("Vorname") || z.Contains("Toponym")) continue;
    foreach (var f in z.Split(',')) if (f.Length > 2 && char.IsUpper(f[0]) && NurBuchstaben(f.ToLowerInvariant()) && !f.Skip(1).Any(char.IsUpper)) nomen.Add(f.ToLowerInvariant());
}
var gross_n = new Dictionary<string, int>(); var klein_v = new Dictionary<string, int>(); var klein_x = new Dictionary<string, int>();
foreach (var z in File.ReadLines(Path.Combine(roh, "gsd-train.conllu")))
{
    var t = z.Split('\t'); if (t.Length < 5 || t[0] == "1" || !NurBuchstaben(t[1].ToLowerInvariant())) continue; var k = t[1].ToLowerInvariant();
    var d = char.IsUpper(t[1][0]) ? t[3] is "NOUN" ? gross_n : null : t[3] is "VERB" or "NOUN" or "X" or "PROPN" ? klein_v : klein_x; if (d != null) d[k] = d.GetValueOrDefault(k) + 1;
}
bool Adjektiv(string w) { foreach (var e in new[] { "en", "em", "er", "es", "e", "" }) if (w.EndsWith(e) && w.Length - e.Length >= 3) { var r = de.CheckDetails(w[..^e.Length] + "em"); if (r.Correct && !Zusammengesetzt(r)) return true; } return false; }
var mehrdeutig = new List<string>();
foreach (var e in ergebnis.Where(e => e.art == 'w' && char.IsLower(e.wort[0]) && nomen.Contains(e.wort)))
{
    int g = gross_n.GetValueOrDefault(e.wort), v = klein_v.GetValueOrDefault(e.wort), x = klein_x.GetValueOrDefault(e.wort);
    if (e.wort is "klasse" or "spitze" or "paar" or "weg" or "mal" or "top") continue; if (e.wort is "heim" or "recht" or "fall") { mehrdeutig.Add(e.wort + "\tk"); continue; }
    if (x > 0 && x >= g || g == 0 && Adjektiv(e.wort)) continue;
    mehrdeutig.Add($"{e.wort}\t{(g >= 2 && g >= 4 * (v + x) ? 'g' : 'k')}");
}
Console.WriteLine($"mehrdeutige Nomen: {mehrdeutig.Count}, davon meist gross {mehrdeutig.Count(m => m.EndsWith('g'))}");
// Nomen aus Wiktionary, die Hunspell nicht kennt: bekannt, also nicht als Fehler behandeln
var schonDa = ergebnis.Select(e => e.wort.ToLowerInvariant()).ToHashSet();
var zusatz = nomen.Where(n => n.Length <= 20 && !schonDa.Contains(n)).AsParallel().Where(n => !de.Check(Gross(n))).ToHashSet();
Console.WriteLine($"zusaetzliche Nomen: {zusatz.Count}");

var englisch = File.ReadLines(Path.Combine(roh, "en_50k.txt")).Select(l => l.Split(' ')[0])
    .Where(w => w.Length >= 2 && w.All(c => c is >= 'a' and <= 'z') && en.Check(w)).Distinct().ToArray();

void Schreibe(string name, IEnumerable<string> z)
{
    using var s = new StreamWriter(new GZipStream(File.Create(Path.Combine(aus, name)), CompressionLevel.SmallestSize), new UTF8Encoding(false)) { NewLine = "\n" };
    foreach (var l in z) s.WriteLine(l);
}
var fertig = ergebnis.Select(e => e.art == 'z' && nomen.Contains(e.wort.ToLowerInvariant()) ? (wort: Gross(e.wort.ToLowerInvariant()), e.freq, art: 'w') : e).ToList();
var drin = fertig.Select(e => e.wort.ToLowerInvariant()).ToHashSet();
fertig.AddRange(zeilen.Where(z => nomen.Contains(z.wort) && !drin.Contains(z.wort) && z.wort.Length > 5 && de.Check(Gross(z.wort))).Select(z => (Gross(z.wort), z.freq, 'w')));
var liste = fertig.OrderBy(e => e.wort.ToLowerInvariant(), StringComparer.Ordinal).ToArray();
Schreibe("woerter.txt.gz", liste.Select(e => $"{e.wort}\t{e.freq}\t{e.art}"));
Schreibe("englisch.txt.gz", englisch);
Schreibe("mehrdeutig.txt.gz", mehrdeutig.Order(StringComparer.Ordinal));
Schreibe("zusatz.txt.gz", zusatz.Order(StringComparer.Ordinal));
// ---- Englisch: haeufige Woerter mit Haeufigkeit (auf die Groesse der deutschen Liste umgerechnet) ----
var enWoerter = File.ReadLines(Path.Combine(roh, "en_50k.txt")).Select(l => l.Split(' ')).Where(t => t.Length == 2 && t[0].Length >= 2 && t[0].All(c => c is >= 'a' and <= 'z'))
    .Select(t => (wort: t[0], freq: Math.Max(1, long.Parse(t[1]) / 4))).Select(e => en.Check(e.wort) ? (e.wort, e.freq, art: 'w') : en.Check(Gross(e.wort)) ? (Gross(e.wort), e.freq, 'w') : e.freq >= 400 ? (e.wort, e.freq, 'n') : default).Where(e => e.Item1 != null).ToArray();
Schreibe("en-woerter.txt.gz", enWoerter.OrderBy(e => e.Item1.ToLowerInvariant(), StringComparer.Ordinal).Select(e => $"{e.Item1}\t{e.Item2}\t{e.Item3}"));

// ---- Geschlecht und Faelle der Nomen, fuer "mit den Auto" -> "mit dem Auto" ----
// Bits: 1/2/4 = Nominativ m/f/n, 8/16/32 = Dativ m/f/n, 64/128/256 = Akkusativ m/f/n, 512 = Dativ Plural, 1024 = irgendein Plural
var faelle = new Dictionary<string, int>(); var kopf = File.ReadLines(Path.Combine(roh, "nouns.csv")).First().Split(',');
foreach (var z in File.ReadLines(Path.Combine(roh, "nouns.csv")).Skip(1))
{
    if (z.Contains('"')) continue; var t = z.Split(','); if (t.Length < kopf.Length - 1 || !t[1].Contains("Substantiv") && !z.Contains("Substantiv")) continue;
    int g = 0; for (int i = 2; i <= 6 && i < t.Length; i++) g |= t[i] switch { "m" => 1, "f" => 2, "n" => 4, _ => 0 };
    for (int i = 7; i < t.Length && i < kopf.Length; i++)
    {
        if (t[i].Length < 2 || !char.IsUpper(t[i][0])) continue; var k = t[i].ToLowerInvariant(); if (!NurBuchstaben(k)) continue; var f = kopf[i];
        int b = f.Contains("plural") ? 1024 | (f.StartsWith("dativ") ? 512 : 0) : g == 0 ? 0 : f.StartsWith("nominativ") ? g : f.StartsWith("dativ") ? g << 3 : f.StartsWith("akkusativ") ? g << 6 : 0;
        if (b != 0) faelle[k] = faelle.GetValueOrDefault(k) | b;
    }
}
// ---- Welche Art von Wort nach welchem kommt ("ich" -> "-e", "der" -> Nomen), fuer die Reihenfolge der Vorschlaege ----
// Eine Zeile je Wort davor: Wert fuer alles andere, dann Art:Wert. Art ist =wort bei den 300 haeufigsten, N + letzter Buchstabe bei Nomen, sonst die letzten zwei Buchstaben.
var beispiele = new List<List<(string wort, string art)>>(); var einer = new List<(string, string)>();
foreach (var z in new[] { "gsd-train.conllu", "gsd-test.conllu" }.SelectMany(f => File.ReadLines(Path.Combine(roh, f))))
{
    if (z.Trim() == "") { if (einer.Count > 0) beispiele.Add(einer); einer = []; continue; } var t = z.Split('\t'); if (t.Length > 3 && t[0].All(char.IsDigit)) einer.Add((t[1], t[3]));
}
var haeufigste = beispiele.SelectMany(b => b).Where(x => x.wort.All(char.IsLetter)).GroupBy(x => x.wort.ToLowerInvariant()).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).Take(300).Select(g => g.Key).ToHashSet();
string Wortart(string w, string art) { var k = w.ToLowerInvariant(); return haeufigste.Contains(k) ? "=" + k : art is "NOUN" or "PROPN" ? "N" + k[^1] : k[^2..]; }
var einzeln = new Dictionary<string, int>(); var paare = new Dictionary<string, Dictionary<string, int>>();
foreach (var satz in beispiele)
{
    var davor = "^";
    foreach (var (w, art) in satz)
    {
        if (art == "PUNCT") { if (w is "." or "!" or "?" or ":") davor = "^"; continue; }
        if (w.Length > 3 && w.All(char.IsLetter)) { var k = Wortart(w, art); einzeln[k] = einzeln.GetValueOrDefault(k) + 1; if (!paare.TryGetValue(davor, out var d)) paare[davor] = d = []; d[k] = d.GetValueOrDefault(k) + 1; }
        davor = w.ToLowerInvariant();
    }
}
double gesamt = einzeln.Values.Sum(); const double glatt = 15; string Kurz(double x) => Math.Clamp(x, -3, 3).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
Schreibe("folge.txt.gz", paare.Where(p => p.Value.Values.Sum() >= 25).OrderBy(p => p.Key, StringComparer.Ordinal).Select(p =>
{
    double m = p.Value.Values.Sum() + glatt; return p.Key + "\t" + string.Join(' ', p.Value.Where(x => einzeln[x.Key] >= 20).OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => { double an = einzeln[x.Key] / gesamt; return $"{x.Key}:{Kurz(Math.Log((x.Value + glatt * an) / m / an))}"; }).Prepend(Kurz(Math.Log(glatt / m))));
}).Prepend("eigen\t" + string.Join(' ', haeufigste.Order(StringComparer.Ordinal))));
var gebraucht = liste.Where(e => e.art == 'w').Select(e => e.wort.ToLowerInvariant()).ToHashSet(); foreach (var w in "stream streamer chat clip discord server account channel follower sub mod bot".Split(' ')) gebraucht.Add(w);
foreach (var (w, b) in new[] { ("stream", 1 | 8 | 64), ("chat", 1 | 8 | 64), ("clip", 1 | 8 | 64), ("server", 1 | 8 | 64 | 1024), ("discord", 1 | 8 | 64 | 4 | 32 | 256), ("account", 1 | 8 | 64), ("channel", 1 | 8 | 64), ("streamer", 1 | 8 | 64 | 1024) }) faelle[w] = faelle.GetValueOrDefault(w) | b;
Schreibe("faelle.txt.gz", faelle.Where(f => gebraucht.Contains(f.Key)).OrderBy(f => f.Key, StringComparer.Ordinal).Select(f => $"{f.Key}\t{f.Value}"));
Console.WriteLine($"Faelle: {faelle.Count(f => gebraucht.Contains(f.Key))}, Englisch: {enWoerter.Length}");
foreach (var f in new[] { "de.dic", "de.aff", "en.dic", "en.aff" })
{
    using var g = new GZipStream(File.Create(Path.Combine(aus, f + ".gz")), CompressionLevel.SmallestSize);
    using var r = File.OpenRead(Path.Combine(roh, f)); r.CopyTo(g);
}
Console.WriteLine($"gelesen {zeilen.Length}, w={liste.Count(e => e.art == 'w')} z={liste.Count(e => e.art == 'z')} n={liste.Count(e => e.art == 'n')} englisch={englisch.Length}");
