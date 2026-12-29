using System;
using System.IO;

namespace Casino
{
    /// GZip açma (RFC 1951/1952), saf C#. Unity 6 WebGL release derlemesinde GZipStream/DeflateStream donuyor;
    /// kişi modelleri System.IO.Compression'a girmeden buradan açılır. Sonuç GZipStream ile aynıdır.
    public static class Gzip
    {
        const int MaxBits = 15;

        /// Uzunluğa göre simge sayıları ve sıralı simgeler (zlib puff ile aynı yöntem).
        sealed class Huff
        {
            public readonly short[] count = new short[MaxBits + 1];
            public readonly short[] symbol;
            public Huff(int n) => symbol = new short[n];
        }

        /// Deflate akışını LSB'den okuyan bit okuyucu.
        sealed class Bits
        {
            readonly byte[] src; readonly int end; int at, buf, cnt;
            public Bits(byte[] src, int at, int end) { this.src = src; this.at = at; this.end = end; }
            public int Bit()
            {
                if (cnt == 0) { if (at >= end) throw new InvalidDataException("GZip verisi kesik"); buf = src[at++]; cnt = 8; }
                int b = buf & 1; buf >>= 1; cnt--; return b;
            }
            public int Value(int n) { int v = 0; for (int i = 0; i < n; i++) v |= Bit() << i; return v; }
            public void Align() { buf = 0; cnt = 0; }
            public int Byte() { Align(); if (at >= end) throw new InvalidDataException("GZip verisi kesik"); return src[at++]; }
        }

        static readonly short[] LengthBase = { 3, 4, 5, 6, 7, 8, 9, 10, 11, 13, 15, 17, 19, 23, 27, 31, 35, 43, 51, 59, 67, 83, 99, 115, 131, 163, 195, 227, 258 };
        static readonly short[] LengthExtra = { 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 4, 4, 4, 4, 5, 5, 5, 5, 0 };
        static readonly short[] DistBase = { 1, 2, 3, 4, 5, 7, 9, 13, 17, 25, 33, 49, 65, 97, 129, 193, 257, 385, 513, 769, 1025, 1537, 2049, 3073, 4097, 6145, 8193, 12289, 16385, 24577 };
        static readonly short[] DistExtra = { 0, 0, 0, 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7, 8, 8, 9, 9, 10, 10, 11, 11, 12, 12, 13, 13 };
        static readonly byte[] Order = { 16, 17, 18, 0, 8, 7, 9, 6, 10, 5, 11, 4, 12, 3, 13, 2, 14, 1, 15 };
        static readonly Huff FixedLit = Fixed(288, 8, 9, 7, 8), FixedDist = Fixed(30, 5, 5, 5, 5);

        static Huff Make(short[] lengths)
        {
            var h = new Huff(lengths.Length);
            Build(h, lengths, lengths.Length);
            return h;
        }

        static Huff Fixed(int n, int lit, int high, int end, int endHigh)
        {
            var lengths = new short[n];
            for (int i = 0; i < n; i++) lengths[i] = (short)(i < 144 ? lit : i < 256 ? high : i < 280 ? end : endHigh);
            return Make(lengths);
        }

        static void Build(Huff h, short[] lengths, int n)
        {
            for (int i = 0; i <= MaxBits; i++) h.count[i] = 0;
            for (int i = 0; i < n; i++) h.count[lengths[i]]++;
            if (h.count[0] == n) return;
            int left = 1;
            for (int len = 1; len <= MaxBits; len++)
            {
                left <<= 1; left -= h.count[len];
                if (left < 0) throw new InvalidDataException("GZip Huffman tablosu bozuk");
            }
            var offs = new int[MaxBits + 1];
            offs[1] = 0;
            for (int len = 1; len < MaxBits; len++) offs[len + 1] = offs[len] + h.count[len];
            for (int sym = 0; sym < n; sym++) if (lengths[sym] != 0) h.symbol[offs[lengths[sym]]++] = (short)sym;
        }

        static int Decode(Bits bits, Huff h)
        {
            int code = 0, first = 0, index = 0;
            for (int len = 1; len <= MaxBits; len++)
            {
                code |= bits.Bit();
                int count = h.count[len];
                if (code - count < first) return h.symbol[index + (code - first)];
                index += count; first += count; first <<= 1; code <<= 1;
            }
            throw new InvalidDataException("GZip Huffman kodu bozuk");
        }

        static void Ensure(ref byte[] dst, int need)
        {
            if (dst == null) dst = new byte[Math.Max(need, 1024)];
            else if (need > dst.Length) Array.Resize(ref dst, Math.Max(need, dst.Length * 2));
        }

        /// GZip'li src[0..length)'yi açar, sonucu dst'ye yazar (gerekirse büyütür) ve açılan boyu döndürür.
        public static int Unpack(byte[] src, int length, ref byte[] dst)
        {
            if (src == null || length < 18 || src[0] != 0x1f || src[1] != 0x8b || src[2] != 8) throw new InvalidDataException("GZip değil");
            int flags = src[3], pos = 10;
            if ((flags & 4) != 0) { int xlen = src[pos] | src[pos + 1] << 8; pos += 2 + xlen; }
            if ((flags & 8) != 0) { while (pos < length && src[pos] != 0) pos++; pos++; }
            if ((flags & 16) != 0) { while (pos < length && src[pos] != 0) pos++; pos++; }
            if ((flags & 2) != 0) pos += 2;
            if (pos >= length - 8) throw new InvalidDataException("GZip başlığı bozuk");
            long size = (uint)(src[length - 4] | src[length - 3] << 8 | src[length - 2] << 16 | src[length - 1] << 24);
            if (dst == null || dst.Length < size) dst = new byte[size > 0 && size <= int.MaxValue ? (int)size : 1 << 20];
            var bits = new Bits(src, pos, length - 8);
            int outLen = 0;
            bool last;
            do
            {
                last = bits.Bit() != 0;
                int type = bits.Value(2);
                if (type == 0)
                {
                    int len = bits.Byte() | bits.Byte() << 8, nlen = bits.Byte() | bits.Byte() << 8;
                    if ((len ^ 0xffff) != nlen) throw new InvalidDataException("GZip saklanan blok bozuk");
                    Ensure(ref dst, outLen + len);
                    for (int i = 0; i < len; i++) dst[outLen++] = (byte)bits.Byte();
                }
                else if (type == 1 || type == 2)
                {
                    Huff lit, dist;
                    if (type == 1) { lit = FixedLit; dist = FixedDist; }
                    else
                    {
                        int nlit = bits.Value(5) + 257, ndist = bits.Value(5) + 1, ncode = bits.Value(4) + 4;
                        var lengths = new short[320];
                        for (int i = 0; i < ncode; i++) lengths[Order[i]] = (short)bits.Value(3);
                        var code = new Huff(19); Build(code, lengths, 19);
                        var all = new short[nlit + ndist];
                        int have = 0;
                        while (have < all.Length)
                        {
                            int sym = Decode(bits, code);
                            if (sym < 16) all[have++] = (short)sym;
                            else
                            {
                                int repeat, value = 0;
                                if (sym == 16) { if (have == 0) throw new InvalidDataException("GZip uzunluk tekrarı bozuk"); value = all[have - 1]; repeat = 3 + bits.Value(2); }
                                else if (sym == 17) repeat = 3 + bits.Value(3);
                                else if (sym == 18) repeat = 11 + bits.Value(7);
                                else throw new InvalidDataException("GZip uzunluk simgesi bozuk");
                                if (have + repeat > all.Length) throw new InvalidDataException("GZip uzunluk tablosu taştı");
                                while (repeat-- > 0) all[have++] = (short)value;
                            }
                        }
                        lit = new Huff(nlit); Build(lit, all, nlit);
                        var dlen = new short[ndist]; Array.Copy(all, nlit, dlen, 0, ndist);
                        dist = new Huff(ndist); Build(dist, dlen, ndist);
                    }
                    while (true)
                    {
                        int sym = Decode(bits, lit);
                        if (sym < 256) { Ensure(ref dst, outLen + 1); dst[outLen++] = (byte)sym; }
                        else if (sym == 256) break;
                        else
                        {
                            sym -= 257;
                            if (sym >= 29) throw new InvalidDataException("GZip uzunluk kodu bozuk");
                            int len = LengthBase[sym] + bits.Value(LengthExtra[sym]);
                            int dsym = Decode(bits, dist);
                            if (dsym >= 30) throw new InvalidDataException("GZip mesafe kodu bozuk");
                            int distance = DistBase[dsym] + bits.Value(DistExtra[dsym]);
                            if (distance > outLen) throw new InvalidDataException("GZip mesafe bozuk");
                            Ensure(ref dst, outLen + len);
                            for (int i = 0; i < len; i++) { dst[outLen] = dst[outLen - distance]; outLen++; }
                        }
                    }
                }
                else throw new InvalidDataException("GZip blok türü bozuk");
            } while (!last);
            return outLen;
        }
    }
}
