// Leitura/escrita de packs EterPack (.eix/.epk) do Metin2: MCOZ (LZO1X + XTEA).
// Compatível com C# 5 / .NET Framework 4 (csc.exe que já vem no Windows).
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Metin2FontPatcher
{
    static class Xtea
    {
        const uint Delta = 0x9E3779B9;

        public static void DecryptBlock(ref uint y, ref uint z, uint[] k)
        {
            uint sum = unchecked(Delta * 32);
            for (int n = 0; n < 32; n++)
            {
                z = unchecked(z - ((((y << 4) ^ (y >> 5)) + y) ^ (sum + k[(sum >> 11) & 3])));
                sum = unchecked(sum - Delta);
                y = unchecked(y - ((((z << 4) ^ (z >> 5)) + z) ^ (sum + k[sum & 3])));
            }
        }

        public static byte[] Decrypt(byte[] src, int off, int len, uint[] k)
        {
            byte[] o = new byte[len];
            Buffer.BlockCopy(src, off, o, 0, len);
            for (int i = 0; i + 8 <= len; i += 8)
            {
                uint y = BitConverter.ToUInt32(o, i), z = BitConverter.ToUInt32(o, i + 4);
                DecryptBlock(ref y, ref z, k);
                Put(o, i, y); Put(o, i + 4, z);
            }
            return o;
        }

        public static byte[] Encrypt(byte[] src, uint[] k)
        {
            byte[] o = (byte[])src.Clone();
            for (int i = 0; i + 8 <= o.Length; i += 8)
            {
                uint y = BitConverter.ToUInt32(o, i), z = BitConverter.ToUInt32(o, i + 4);
                uint sum = 0;
                for (int n = 0; n < 32; n++)
                {
                    y = unchecked(y + ((((z << 4) ^ (z >> 5)) + z) ^ (sum + k[sum & 3])));
                    sum = unchecked(sum + Delta);
                    z = unchecked(z + ((((y << 4) ^ (y >> 5)) + y) ^ (sum + k[(sum >> 11) & 3])));
                }
                Put(o, i, y); Put(o, i + 4, z);
            }
            return o;
        }

        public static void Put(byte[] b, int i, uint v)
        {
            b[i] = (byte)v; b[i + 1] = (byte)(v >> 8); b[i + 2] = (byte)(v >> 16); b[i + 3] = (byte)(v >> 24);
        }
    }

    static class Lzo
    {
        public static byte[] Decompress(byte[] src, int start, int outLen)
        {
            byte[] o = new byte[outLen];
            int ip = start, op = 0, t, m;
            int state; // 0 loop, 1 first_literal_run, 2 match, 3 match_done
            if (src[ip] > 17)
            {
                t = src[ip++] - 17;
                Buffer.BlockCopy(src, ip, o, op, t); ip += t; op += t;
                if (t < 4) { t = src[ip++]; state = 2; } else state = 1;
            }
            else state = 0;

            while (true)
            {
                if (state == 0)
                {
                    t = src[ip++];
                    if (t >= 16) { state = 2; goto match; }
                    if (t == 0) { while (src[ip] == 0) { t += 255; ip++; } t += 15 + src[ip++]; }
                    Buffer.BlockCopy(src, ip, o, op, t + 3); ip += t + 3; op += t + 3;
                    state = 1;
                }
                if (state == 1)
                {
                    t = src[ip++];
                    if (t >= 16) { state = 2; goto match; }
                    m = op - (1 + 0x0800) - (t >> 2) - (src[ip++] << 2);
                    for (int i = 0; i < 3; i++) o[op++] = o[m++];
                    state = 3; goto done;
                }
            match:
                t = src[ip - 1];
                if (t >= 64)
                {
                    m = op - 1 - ((t >> 2) & 7) - (src[ip++] << 3); t = (t >> 5) - 1;
                    for (int i = 0; i < t + 2; i++) o[op++] = o[m++];
                }
                else if (t >= 32)
                {
                    t &= 31;
                    if (t == 0) { while (src[ip] == 0) { t += 255; ip++; } t += 31 + src[ip++]; }
                    m = op - 1 - ((src[ip] >> 2) + (src[ip + 1] << 6)); ip += 2;
                    for (int i = 0; i < t + 2; i++) o[op++] = o[m++];
                }
                else if (t >= 16)
                {
                    m = op - ((t & 8) << 11);
                    t &= 7;
                    if (t == 0) { while (src[ip] == 0) { t += 255; ip++; } t += 7 + src[ip++]; }
                    m -= (src[ip] >> 2) + (src[ip + 1] << 6); ip += 2;
                    if (m == op) break; // fim do stream
                    m -= 0x4000;
                    for (int i = 0; i < t + 2; i++) o[op++] = o[m++];
                }
                else
                {
                    m = op - 1 - (t >> 2) - (src[ip++] << 2);
                    o[op++] = o[m++]; o[op++] = o[m++];
                }
            done:
                t = src[ip - 2] & 3;
                if (t == 0) { state = 0; continue; }
                Buffer.BlockCopy(src, ip, o, op, t); ip += t; op += t;
                ip++; // próximo opcode (lido em "match" via src[ip-1])
                state = 2;
                goto match;
            }
            if (op != outLen) throw new InvalidDataException("LZO: tamanho inesperado");
            return o;
        }

        // Stream LZO1X só com literais: válido para qualquer descompressor LZO1X.
        public static byte[] Store(byte[] data)
        {
            var ms = new MemoryStream();
            int n = data.Length;
            if (n <= 238) ms.WriteByte((byte)(17 + n));
            else
            {
                int t = n - 3 - 15;
                ms.WriteByte(0);
                while (t > 255) { ms.WriteByte(0); t -= 255; }
                ms.WriteByte((byte)t);
            }
            ms.Write(data, 0, n);
            ms.WriteByte(0x11); ms.WriteByte(0); ms.WriteByte(0);
            return ms.ToArray();
        }
    }

    static class Mcoz
    {
        public const uint FourCC = 0x5A4F434D; // "MCOZ"

        public static byte[] Decode(byte[] buf, uint[] key)
        {
            if (BitConverter.ToUInt32(buf, 0) != FourCC) throw new InvalidDataException("não é MCOZ");
            int enc = BitConverter.ToInt32(buf, 4), real = BitConverter.ToInt32(buf, 12);
            if (enc != 0)
            {
                if (key == null) throw new InvalidDataException("dados criptografados sem chave");
                byte[] body = Xtea.Decrypt(buf, 16, enc, key);
                if (BitConverter.ToUInt32(body, 0) != FourCC) throw new InvalidDataException("chave errada");
                return Lzo.Decompress(body, 4, real);
            }
            return Lzo.Decompress(buf, 20, real);
        }

        public static byte[] Encode(byte[] data, uint[] key)
        {
            byte[] comp = Lzo.Store(data);
            byte[] hdr = new byte[16];
            Xtea.Put(hdr, 0, FourCC); Xtea.Put(hdr, 8, (uint)comp.Length); Xtea.Put(hdr, 12, (uint)data.Length);
            byte[] body = new byte[4 + comp.Length];
            Xtea.Put(body, 0, FourCC); Buffer.BlockCopy(comp, 0, body, 4, comp.Length);
            if (key != null)
            {
                byte[] padded = new byte[(body.Length + 7) / 8 * 8];
                Buffer.BlockCopy(body, 0, padded, 0, body.Length);
                body = Xtea.Encrypt(padded, key);
                Xtea.Put(hdr, 4, (uint)body.Length);
            }
            byte[] r = new byte[16 + body.Length];
            Buffer.BlockCopy(hdr, 0, r, 0, 16); Buffer.BlockCopy(body, 0, r, 16, body.Length);
            return r;
        }

        // Testa uma chave decifrando só o primeiro bloco.
        public static bool KeyMatches(byte[] buf, uint[] key)
        {
            if (buf.Length < 24 || BitConverter.ToUInt32(buf, 0) != FourCC || BitConverter.ToInt32(buf, 4) == 0) return false;
            uint y = BitConverter.ToUInt32(buf, 16), z = BitConverter.ToUInt32(buf, 20);
            Xtea.DecryptBlock(ref y, ref z, key);
            return y == FourCC;
        }
    }

    static class Crc32
    {
        static readonly uint[] T = Make();
        static uint[] Make()
        {
            var t = new uint[256];
            for (uint i = 0; i < 256; i++) { uint c = i; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1; t[i] = c; }
            return t;
        }
        public static uint Of(byte[] b)
        {
            uint c = 0xFFFFFFFF;
            foreach (byte x in b) c = T[(c ^ x) & 0xFF] ^ (c >> 8);
            return c ^ 0xFFFFFFFF;
        }
    }

    class PackEntry
    {
        public int Offset;  // posição do registro dentro do índice
        public string Name;
        public int RealSize, DataSize, Position;
        public byte Type;
    }

    class EterPack
    {
        const int EntrySize = 192;
        public string BasePath;
        public byte[] Index;
        public List<PackEntry> Entries = new List<PackEntry>();
        uint[] indexKey;
        bool dirty;

        public static readonly uint[] DefaultIndexKey = { 45129401, 92367215, 681285731, 1710201 };
        public static readonly uint[] DefaultSecurityKey = { 78952482, 527348324, 1632942, 486274726 };

        public static EterPack Open(string basePath, uint[] indexKey)
        {
            var p = new EterPack();
            p.BasePath = basePath;
            p.indexKey = indexKey;
            p.Index = Mcoz.Decode(File.ReadAllBytes(basePath + ".eix"), indexKey);
            if (Encoding.ASCII.GetString(p.Index, 0, 4) != "EPKD") throw new InvalidDataException("índice sem EPKD");
            int count = BitConverter.ToInt32(p.Index, 8);
            if (12 + count * EntrySize != p.Index.Length) throw new InvalidDataException("formato de índice não suportado");
            for (int i = 0; i < count; i++)
            {
                int o = 12 + i * EntrySize;
                int end = o + 4; while (end < o + 165 && p.Index[end] != 0) end++;
                p.Entries.Add(new PackEntry
                {
                    Offset = o,
                    Name = Text.Latin1.GetString(p.Index, o + 4, end - (o + 4)),
                    RealSize = BitConverter.ToInt32(p.Index, o + 172),
                    DataSize = BitConverter.ToInt32(p.Index, o + 176),
                    Position = BitConverter.ToInt32(p.Index, o + 184),
                    Type = p.Index[o + 188],
                });
            }
            return p;
        }

        public byte[] ReadRaw(PackEntry e)
        {
            using (var fs = new FileStream(BasePath + ".epk", FileMode.Open, FileAccess.Read))
            {
                byte[] b = new byte[e.DataSize];
                fs.Position = e.Position;
                int r = 0; while (r < b.Length) { int n = fs.Read(b, r, b.Length - r); if (n <= 0) break; r += n; }
                return b;
            }
        }

        public byte[] Read(PackEntry e, uint[] securityKey)
        {
            byte[] raw = ReadRaw(e);
            switch (e.Type)
            {
                case 0: return raw;
                case 1: return Mcoz.Decode(raw, null);
                case 2: return Mcoz.Decode(raw, securityKey);
                default: throw new NotSupportedException("tipo de compressão " + e.Type + " não suportado");
            }
        }

        // Grava o novo conteúdo no fim do .epk (sem compressão) e aponta o índice para ele.
        public void Replace(PackEntry e, byte[] data)
        {
            long pos;
            using (var fs = new FileStream(BasePath + ".epk", FileMode.Append, FileAccess.Write))
            {
                pos = fs.Position;
                fs.Write(data, 0, data.Length);
            }
            if (pos > int.MaxValue) throw new IOException("pack grande demais");
            int o = e.Offset;
            Xtea.Put(Index, o + 172, (uint)data.Length);
            Xtea.Put(Index, o + 176, (uint)data.Length);
            Xtea.Put(Index, o + 180, Crc32.Of(data));
            Xtea.Put(Index, o + 184, (uint)pos);
            Index[o + 188] = 0;
            e.RealSize = e.DataSize = data.Length; e.Position = (int)pos; e.Type = 0;
            dirty = true;
        }

        public void Save()
        {
            if (!dirty) return;
            File.WriteAllBytes(BasePath + ".eix", Mcoz.Encode(Index, indexKey));
            dirty = false;
        }
    }

    static class Text
    {
        // ISO-8859-1: converte bytes <-> string sem perder nada (scripts têm comentários em coreano).
        public static readonly Encoding Latin1 = Encoding.GetEncoding(28591);
    }
}
