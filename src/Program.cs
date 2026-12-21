// FonteMt2BR: aplica a fonte Tahoma (estilo Metin2 BR) em clients de Metin2.
// Compatível com C# 5 / .NET Framework 4 (csc.exe que já vem no Windows).
using System;
using System.Reflection;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

[assembly: AssemblyTitle("FonteMt2BR")]
[assembly: AssemblyProduct("FonteMt2BR")]
[assembly: AssemblyDescription("Fonte classica do Metin2 BR para clients de Metin2")]
[assembly: AssemblyVersion("1.3.0.0")]
[assembly: AssemblyFileVersion("1.3.0.0")]

namespace Metin2FontPatcher
{
    class Options
    {
        public string Dir;
        public int FontSize = 13;
        public int ButtonFontSize = 12;
        public bool Spacing = true;
    }

    // Para onde vão as mensagens (a janela troca isto pela caixa de texto).
    static class Log
    {
        public static Action<string> Sink = delegate (string m) { Log.Line(m); };
        public static void Line() { Sink(""); }
        public static void Line(string m) { Sink(m); }
    }

    static partial class Program
    {
        const string BackupDirName = "fontpatch_backup";
        const string StateFileName = "state.txt";

        // ---------------------------------------------------------------- client

        internal static string FindClientDir()
        {
            var candidates = new List<string> { AppDomain.CurrentDomain.BaseDirectory, Environment.CurrentDirectory };
            foreach (var d in candidates)
            {
                string dir = d.TrimEnd('\\', '/');
                if (IsClientDir(dir)) return dir;
            }
            return null;
        }

        internal static bool IsClientDir(string dir)
        {
            try { return Directory.Exists(dir) && PackDirs(dir).Any(p => Directory.GetFiles(p, "*.eix").Length > 0); }
            catch { return false; }
        }

        static IEnumerable<string> PackDirs(string dir)
        {
            var l = new List<string>();
            if (Directory.Exists(Path.Combine(dir, "pack"))) l.Add(Path.Combine(dir, "pack"));
            l.Add(dir);
            return l;
        }

        static List<string> PackBases(string dir)
        {
            var r = new List<string>();
            foreach (var pd in PackDirs(dir))
                foreach (var eix in Directory.GetFiles(pd, "*.eix"))
                {
                    string b = eix.Substring(0, eix.Length - 4);
                    if (File.Exists(b + ".epk")) r.Add(b);
                }
            return r;
        }

        class ClientInfo
        {
            public string Dir;
            public string ExePath;
            public uint[] IndexKey;
            public uint[] SecurityKey;
            public List<string> PackBases;
        }

        static ClientInfo Analyze(string dir)
        {
            var ci = new ClientInfo { Dir = dir, PackBases = PackBases(dir) };
            string self = Process.GetCurrentProcess().MainModule.FileName;

            // Um .eix criptografado para testar chaves.
            byte[] sampleEix = null;
            foreach (var b in ci.PackBases)
            {
                byte[] x = File.ReadAllBytes(b + ".eix");
                if (x.Length >= 24 && BitConverter.ToUInt32(x, 0) == Mcoz.FourCC && BitConverter.ToInt32(x, 4) != 0) { sampleEix = x; break; }
            }
            if (sampleEix == null) throw new Exception("Os packs deste client não estão no formato EterPack/MCOZ suportado.");

            var exes = Directory.GetFiles(dir, "*.exe")
                .Where(p => !string.Equals(Path.GetFullPath(p), Path.GetFullPath(self), StringComparison.OrdinalIgnoreCase))
                .Where(p => new FileInfo(p).Length > 1000000)
                .OrderByDescending(p => new FileInfo(p).Length).ToList();

            if (Mcoz.KeyMatches(sampleEix, EterPack.DefaultIndexKey)) ci.IndexKey = EterPack.DefaultIndexKey;
            foreach (var exe in exes)
            {
                byte[] bytes = File.ReadAllBytes(exe);
                if (ci.IndexKey == null)
                {
                    Log.Line("Procurando a chave dos packs em " + Path.GetFileName(exe) + "...");
                    var k = FindKey(bytes, sampleEix);
                    Log.Line(k != null ? "  chave encontrada." : "  chave não encontrada.");
                    if (k == null) continue;
                    ci.IndexKey = k;
                }
                if (ci.ExePath == null && IndexOf(bytes, Encoding.ASCII.GetBytes("GetCharABCWidthsFloatW"), 0) >= 0) ci.ExePath = exe;
                if (ci.ExePath != null) break;
            }
            if (ci.IndexKey == null) throw new Exception("Não consegui achar a chave dos packs no executável do jogo (ele pode estar protegido/compactado).");
            return ci;
        }

        static uint[] FindKey(byte[] exe, byte[] mcozSample)
        {
            foreach (int step in new[] { 4, 1 })
                for (int i = 0; i + 16 <= exe.Length; i += step)
                {
                    uint a = BitConverter.ToUInt32(exe, i), b = BitConverter.ToUInt32(exe, i + 4);
                    if (a == 0 && b == 0) continue;
                    var k = new[] { a, b, BitConverter.ToUInt32(exe, i + 8), BitConverter.ToUInt32(exe, i + 12) };
                    if (Mcoz.KeyMatches(mcozSample, k)) return k;
                }
            return null;
        }

        // ---------------------------------------------------------------- apply

        internal static int Apply(Options opt)
        {
            Log.Line("Analisando o client...");
            var ci = Analyze(opt.Dir);
            Log.Line("Executável: " + (ci.ExePath != null ? Path.GetFileName(ci.ExePath) : "(não identificado)"));
            Log.Line();

            // Quais packs têm arquivos que vamos alterar?
            var targets = new Dictionary<string, List<string>>();
            foreach (var b in ci.PackBases)
            {
                EterPack p;
                try { p = EterPack.Open(b, ci.IndexKey); } catch { continue; }
                var names = p.Entries.Select(e => e.Name).Where(IsTarget).ToList();
                if (names.Count > 0) targets[b] = names;
            }

            var files = new List<string>();
            if (ci.ExePath != null) files.Add(ci.ExePath);
            foreach (var b in targets.Keys) { files.Add(b + ".eix"); files.Add(b + ".epk"); }

            PrepareBackup(opt.Dir, files);

            var report = new List<string>();
            if (ci.ExePath != null) PatchExe(ci.ExePath, opt, report);
            else report.Add("[pulado] Executável do jogo não identificado: fonte forçada e espaçamento não aplicados.");

            foreach (var kv in targets) PatchPack(kv.Key, ci, opt, report);

            SaveState(opt.Dir, files);

            Log.Line("Resultado:");
            foreach (var r in report) Log.Line("  " + r);
            Log.Line();
            Log.Line("Pronto! Abra o jogo para ver. Backup dos originais em: " + Path.Combine(opt.Dir, BackupDirName));
            return 0;
        }

        static bool IsTarget(string name)
        {
            string n = name.ToLowerInvariant().Replace('\\', '/');
            return n.EndsWith("/locale_game.txt") || n == "locale_game.txt"
                || n.EndsWith("uitooltip.py") || n == "ui.py" || n.EndsWith("/ui.py")
                || n.EndsWith("selectcharacterwindow.py")
                || n == "uiquest.py" || n.EndsWith("/uiquest.py");
        }

        static void PatchPack(string basePath, ClientInfo ci, Options opt, List<string> report)
        {
            var p = EterPack.Open(basePath, ci.IndexKey);
            string packName = Path.GetFileName(basePath);
            foreach (var e in p.Entries.Where(x => IsTarget(x.Name)).ToList())
            {
                byte[] data;
                try
                {
                    if (e.Type == 2 && ci.SecurityKey == null) ci.SecurityKey = FindSecurityKey(p, e, ci);
                    data = p.Read(e, ci.SecurityKey);
                }
                catch (Exception ex) { report.Add("[pulado] " + packName + "/" + e.Name + ": " + ex.Message); continue; }

                string text = Text.Latin1.GetString(data);
                string n = e.Name.ToLowerInvariant();
                string result; string what;
                if (n.EndsWith("locale_game.txt")) { result = PatchLocaleGame(text, opt.FontSize); what = "fonte Tahoma " + opt.FontSize; }
                else if (n.EndsWith("uitooltip.py")) { result = PatchTooltip(text); what = "tooltips mais largos"; }
                else if (n.EndsWith("selectcharacterwindow.py")) { result = PatchSelectCharacter(text); what = "\"Tempo de jogo\" sem cortar"; }
                else if (n.EndsWith("uiquest.py")) { result = PatchQuest(text); what = "janela de quest/NPC sem texto ou botões saindo"; }
                else { result = PatchUiButtons(text, opt.ButtonFontSize); what = "botões em Tahoma " + opt.ButtonFontSize; }

                if (result == null) { report.Add("[--] " + e.Name + ": nada a alterar (padrão não encontrado)"); continue; }
                if (result == text) { report.Add("[ok] " + e.Name + ": já estava aplicado"); continue; }
                p.Replace(e, Text.Latin1.GetBytes(result));
                report.Add("[ok] " + e.Name + ": " + what);
            }
            p.Save();
        }

        static uint[] FindSecurityKey(EterPack p, PackEntry e, ClientInfo ci)
        {
            byte[] raw = p.ReadRaw(e);
            if (Mcoz.KeyMatches(raw, EterPack.DefaultSecurityKey)) return EterPack.DefaultSecurityKey;
            if (ci.ExePath == null) throw new Exception("arquivo criptografado e executável não identificado");
            var k = FindKey(File.ReadAllBytes(ci.ExePath), raw);
            if (k == null) throw new Exception("não achei a chave deste arquivo");
            return k;
        }

        // ---------------------------------------------------------------- patches de texto

        static string PatchLocaleGame(string t, int size)
        {
            var re = new Regex(@"^(UI_(DEF|BOLD|ITALIC)_FONT(_LARGE|_SMALL)?)\t[^\r\n]*", RegexOptions.Multiline);
            if (!re.IsMatch(t)) return null;
            return re.Replace(t, m =>
            {
                int s = size;
                if (m.Groups[3].Value == "_LARGE") s = size + 2;
                else if (m.Groups[3].Value == "_SMALL") s = size - 2;
                string suf = m.Groups[2].Value == "BOLD" ? "b" : m.Groups[2].Value == "ITALIC" ? "i" : "";
                return m.Groups[1].Value + "\tTahoma:" + s + suf;
            });
        }

        static string PatchTooltip(string t)
        {
            bool found = false;
            t = AtLeast(t, @"^(DESC_WESTERN_MAX_WIDTH\s*=\s*)(\d+)", 280, ref found);
            t = AtLeast(t, @"^(\s+TOOL_TIP_WIDTH\s*=\s*)(\d+)", 260, ref found);
            t = AtLeast(t, @"^(\s+SKILL_TOOL_TIP_WIDTH\s*=\s*)(\d+)", 250, ref found);
            t = AtLeast(t, @"^(\s+PARTY_SKILL_TOOL_TIP_WIDTH\s*=\s*)(\d+)", 400, ref found);
            return found ? t : null;
        }

        static string AtLeast(string t, string pattern, int min, ref bool found)
        {
            var re = new Regex(pattern, RegexOptions.Multiline);
            if (re.IsMatch(t)) found = true;
            return re.Replace(t, m => int.Parse(m.Groups[2].Value) >= min ? m.Value : m.Groups[1].Value + min);
        }

        static string PatchUiButtons(string t, int size)
        {
            // Texto de botão: "def SetText(self, text...):  if not self.ButtonText:  textLine = TextLine()"
            var re = new Regex(@"(def SetText\(self, text[^)]*\):[ \t]*(?:\r?\n[ \t]*)+if not self\.ButtonText:[ \t]*\r?\n[ \t]*textLine = TextLine\()(""Tahoma:\d+"")?\)");
            if (!re.IsMatch(t)) return null;
            return re.Replace(t, m => m.Groups[1].Value + "\"Tahoma:" + size + "\")");
        }

        static string PatchQuest(string t)
        {
            // 1) O texto do NPC quebra linha por número de caracteres (60, ou 36 no estilo 3).
            //    Com Tahoma + espaçamento, 60 letras passam da janela: 60 -> 52 e 36 -> 31.
            var cnt = new Regex(@"(event\.SetRestrictedCount\(\s*idx\s*,\s*)(\d+)(\s*\))");
            bool found = cnt.IsMatch(t);
            t = cnt.Replace(t, m =>
            {
                int v = int.Parse(m.Groups[2].Value);
                int nv = v == 60 ? 52 : v == 36 ? 31 : v;
                return m.Groups[1].Value + nv + m.Groups[3].Value;
            });

            // 2) Botões de resposta além do fundo da janela: a janela cresce para caber todos.
            const string marker = "# FonteMt2BR: janela cresce para caber os botoes";
            var mk = new Regex(@"(def MakeEachButton\(self, i\):(?:(?!\n\tdef )[\s\S])*?)(\r?\n)(\t\t)return button");
            if (t.Contains(marker)) found = true;
            else if (mk.IsMatch(t))
            {
                found = true;
                t = mk.Replace(t, m =>
                {
                    string nl = m.Groups[2].Value, ind = m.Groups[3].Value;
                    return m.Groups[1].Value + nl
                        + ind + marker + nl
                        + ind + "try:" + nl
                        + ind + "\tbottom = button.GetLocalPosition()[1] + button.GetHeight() + 12" + nl
                        + ind + "\tif self.board.GetHeight() < bottom:" + nl
                        + ind + "\t\tself.board.SetSize(self.board.GetWidth(), bottom)" + nl
                        + ind + "except:" + nl
                        + ind + "\tpass" + nl
                        + ind + "return button";
                }, 1);
            }
            return found ? t : null;
        }

        static string PatchSelectCharacter(string t)
        {
            // Caixa do "Tempo de jogo": empurra 7 px (83 -> 90) para o texto caber.
            var slot = new Regex(@"(""character_play_time_slot"",[^{}]*?""x""\s*:\s*)83,");
            var value = new Regex(@"(""character_play_time_value"",[^{}]*?""x""\s*:\s*)83(\s*\+\s*91\s*/\s*2,)");
            bool already = Regex.IsMatch(t, @"""character_play_time_slot"",[^{}]*?""x""\s*:\s*90,");
            if (!slot.IsMatch(t)) return already ? t : null;
            t = slot.Replace(t, "${1}90,");
            t = value.Replace(t, "${1}90$2");
            return t;
        }

        // ---------------------------------------------------------------- patches no executável

        static void PatchExe(string exePath, Options opt, List<string> report)
        {
            byte[] b = File.ReadAllBytes(exePath);
            bool changed = false;
            string name = Path.GetFileName(exePath);

            // 1) Fonte forçada pelo codepage: "Tahoma\0\0Arial\0\0\0" -> "Tahoma\0\0Tahoma\0\0"
            byte[] arial = Encoding.ASCII.GetBytes("Tahoma\0\0Arial\0\0\0");
            byte[] tahoma = Encoding.ASCII.GetBytes("Tahoma\0\0Tahoma\0\0");
            int pos = IndexOf(b, arial, 0);
            if (pos >= 0)
            {
                Buffer.BlockCopy(tahoma, 0, b, pos, tahoma.Length - 0);
                changed = true;
                report.Add("[ok] " + name + ": fonte forçada Arial -> Tahoma");
            }
            else if (IndexOf(b, tahoma, 0) >= 0) report.Add("[ok] " + name + ": fonte forçada já era Tahoma");
            else report.Add("[--] " + name + ": tabela de fontes não encontrada (pode não ser necessária)");

            // 2) Espaçamento: avanço de cada letra +1 px.
            //    original: add esp,8 / cvttss2si eax,xmm0 / mov [ebp+X],eax
            //    novo:     pop eax / pop eax / cvttss2si eax,xmm0 / inc eax / mov [ebp+X],eax
            int call = FindGlyphFunction(b);
            byte[] orig = { 0x83, 0xC4, 0x08, 0xF3, 0x0F, 0x2C, 0xC0, 0x89, 0x45 };
            byte[] done = { 0x58, 0x58, 0xF3, 0x0F, 0x2C, 0xC0, 0x40, 0x89, 0x45 };
            byte[] undo = orig;
            int o = call >= 0 ? IndexOf(b, orig, call, call + 0x200) : -1;
            int d = call >= 0 ? IndexOf(b, done, call, call + 0x200) : -1;
            if (opt.Spacing)
            {
                if (o >= 0) { Buffer.BlockCopy(done, 0, b, o, done.Length); changed = true; report.Add("[ok] " + name + ": letras espaçadas (+1 px)"); }
                else if (d >= 0) report.Add("[ok] " + name + ": espaçamento já estava aplicado");
                else report.Add("[--] " + name + ": espaçamento não aplicado (código diferente do conhecido)");
            }
            else if (d >= 0)
            {
                Buffer.BlockCopy(undo, 0, b, d, undo.Length); changed = true;
                report.Add("[ok] " + name + ": espaçamento removido");
            }

            if (changed) File.WriteAllBytes(exePath, b);
        }

        // Acha a chamada a GetCharABCWidthsFloatW (call dword ptr [IAT]) e devolve o offset no arquivo.
        static int FindGlyphFunction(byte[] b)
        {
            try
            {
                int pe = BitConverter.ToInt32(b, 0x3C);
                if (BitConverter.ToUInt32(b, pe) != 0x4550) return -1;
                int nsec = BitConverter.ToUInt16(b, pe + 6), optSize = BitConverter.ToUInt16(b, pe + 20), opt = pe + 24;
                if (BitConverter.ToUInt16(b, opt) != 0x10B) return -1; // só PE32 (32 bits)
                uint imageBase = BitConverter.ToUInt32(b, opt + 28);
                var secs = new List<int[]>(); // va, raw, rawsize
                for (int i = 0; i < nsec; i++)
                {
                    int s = opt + optSize + i * 40;
                    secs.Add(new[] { BitConverter.ToInt32(b, s + 12), BitConverter.ToInt32(b, s + 20), BitConverter.ToInt32(b, s + 16) });
                }
                Func<int, int> r2f = rva =>
                {
                    foreach (var s in secs) if (rva >= s[0] && rva < s[0] + s[2]) return s[1] + rva - s[0];
                    return -1;
                };
                int imp = r2f(BitConverter.ToInt32(b, opt + 104));
                for (int dsc = imp; dsc > 0; dsc += 20)
                {
                    int oft = BitConverter.ToInt32(b, dsc), nameRva = BitConverter.ToInt32(b, dsc + 12), ft = BitConverter.ToInt32(b, dsc + 16);
                    if (nameRva == 0) break;
                    int th = r2f(oft != 0 ? oft : ft);
                    for (int i = 0; th >= 0; i += 4)
                    {
                        uint v = BitConverter.ToUInt32(b, th + i);
                        if (v == 0) break;
                        if ((v & 0x80000000) != 0) continue;
                        int nf = r2f((int)v);
                        if (nf < 0) continue;
                        int end = nf + 2; while (b[end] != 0) end++;
                        if (Encoding.ASCII.GetString(b, nf + 2, end - nf - 2) != "GetCharABCWidthsFloatW") continue;
                        uint iat = imageBase + (uint)ft + (uint)i;
                        byte[] pat = { 0xFF, 0x15, (byte)iat, (byte)(iat >> 8), (byte)(iat >> 16), (byte)(iat >> 24) };
                        return IndexOf(b, pat, 0);
                    }
                }
            }
            catch { }
            return -1;
        }

        static int IndexOf(byte[] hay, byte[] needle, int start, int end = -1)
        {
            if (end < 0 || end > hay.Length) end = hay.Length;
            for (int i = Math.Max(0, start); i + needle.Length <= end; i++)
            {
                int j = 0;
                while (j < needle.Length && hay[i + j] == needle[j]) j++;
                if (j == needle.Length) return i;
            }
            return -1;
        }

        // ---------------------------------------------------------------- backup / restaurar

        static string Sha1(string path)
        {
            using (var s = File.OpenRead(path)) using (var h = SHA1.Create())
                return BitConverter.ToString(h.ComputeHash(s)).Replace("-", "");
        }

        static Dictionary<string, string> LoadState(string dir)
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string f = Path.Combine(dir, BackupDirName, StateFileName);
            if (!File.Exists(f)) return d;
            foreach (var line in File.ReadAllLines(f))
            {
                int i = line.LastIndexOf('|');
                if (i > 0) d[line.Substring(0, i)] = line.Substring(i + 1);
            }
            return d;
        }

        static string Rel(string dir, string path) { return path.Substring(dir.Length).TrimStart('\\', '/'); }

        // Antes de alterar: se o arquivo é o que nós mesmos geramos, volta o original do backup
        // (assim dá para rodar de novo com outro tamanho). Se é um arquivo novo (atualização do
        // jogo), ele vira o novo backup.
        static void PrepareBackup(string dir, List<string> files)
        {
            var state = LoadState(dir);
            string bdir = Path.Combine(dir, BackupDirName);
            Directory.CreateDirectory(bdir);
            foreach (var f in files)
            {
                string rel = Rel(dir, f), bak = Path.Combine(bdir, rel), patched;
                if (state.TryGetValue(rel, out patched) && File.Exists(bak) && Sha1(f) == patched)
                    File.Copy(bak, f, true);
                else
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(bak));
                    File.Copy(f, bak, true);
                }
            }
        }

        static void SaveState(string dir, List<string> files)
        {
            var lines = files.Select(f => Rel(dir, f) + "|" + Sha1(f)).ToArray();
            File.WriteAllLines(Path.Combine(dir, BackupDirName, StateFileName), lines);
        }

        internal static int Restore(string dir)
        {
            var state = LoadState(dir);
            if (state.Count == 0) { Log.Line("Nenhum backup encontrado: nada a restaurar."); return 1; }
            string bdir = Path.Combine(dir, BackupDirName);
            foreach (var kv in state)
            {
                string f = Path.Combine(dir, kv.Key), bak = Path.Combine(bdir, kv.Key);
                if (!File.Exists(bak)) { Log.Line("[--] sem backup de " + kv.Key); continue; }
                if (File.Exists(f) && Sha1(f) != kv.Value)
                {
                    Log.Line("[--] " + kv.Key + " mudou desde o patch (atualização do jogo?): mantido como está.");
                    continue;
                }
                File.Copy(bak, f, true);
                Log.Line("[ok] " + kv.Key + " restaurado");
            }
            File.Delete(Path.Combine(bdir, StateFileName));
            Log.Line();
            Log.Line("Arquivos originais restaurados.");
            return 0;
        }
    }
}
