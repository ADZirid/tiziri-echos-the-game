// =============================================================================
//  MiniJson.cs — petit lecteur JSON (objets, tableaux, nombres, chaînes, booléens)
//  JsonUtility ne gère pas les dictionnaires : ce lecteur permet des fichiers de
//  données libres (index des sprites, dialogues, monde...).
// =============================================================================
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Tiziri
{
    public static class MiniJson
    {
        public static object Parse(string json)
        {
            int i = 0;
            return ParseValue(json, ref i);
        }

        static void Skip(string s, ref int i)
        {
            while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
        }

        static object ParseValue(string s, ref int i)
        {
            Skip(s, ref i);
            if (i >= s.Length) return null;
            char c = s[i];
            if (c == '{') return ParseObject(s, ref i);
            if (c == '[') return ParseArray(s, ref i);
            if (c == '"') return ParseString(s, ref i);
            if (c == 't' && string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return true; }
            if (c == 'f' && string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return false; }
            if (c == 'n' && string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return null; }
            return ParseNumber(s, ref i);
        }

        static Dictionary<string, object> ParseObject(string s, ref int i)
        {
            var d = new Dictionary<string, object>();
            i++; // {
            while (true)
            {
                Skip(s, ref i);
                if (i >= s.Length) break;
                if (s[i] == '}') { i++; break; }
                if (s[i] == ',') { i++; continue; }
                string key = ParseString(s, ref i);
                Skip(s, ref i);
                if (i < s.Length && s[i] == ':') i++;
                d[key] = ParseValue(s, ref i);
            }
            return d;
        }

        static List<object> ParseArray(string s, ref int i)
        {
            var l = new List<object>();
            i++; // [
            while (true)
            {
                Skip(s, ref i);
                if (i >= s.Length) break;
                if (s[i] == ']') { i++; break; }
                if (s[i] == ',') { i++; continue; }
                l.Add(ParseValue(s, ref i));
            }
            return l;
        }

        static string ParseString(string s, ref int i)
        {
            var sb = new StringBuilder();
            i++; // "
            while (i < s.Length)
            {
                char c = s[i++];
                if (c == '"') break;
                if (c == '\\' && i < s.Length)
                {
                    char e = s[i++];
                    switch (e)
                    {
                        case 'n': sb.Append('\n'); break;
                        case 't': sb.Append('\t'); break;
                        case 'r': break;
                        case 'b': break;
                        case 'f': break;
                        case 'u':
                            if (i + 4 <= s.Length)
                            {
                                sb.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber));
                                i += 4;
                            }
                            break;
                        default: sb.Append(e); break;
                    }
                }
                else sb.Append(c);
            }
            return sb.ToString();
        }

        static object ParseNumber(string s, ref int i)
        {
            int start = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            double v;
            double.TryParse(s.Substring(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture, out v);
            return v;
        }
    }

    /// <summary>Accès pratique et tolérant aux valeurs JSON.</summary>
    public static class J
    {
        public static Dictionary<string, object> O(object o) { return o as Dictionary<string, object> ?? new Dictionary<string, object>(); }
        public static List<object> L(object o) { return o as List<object> ?? new List<object>(); }

        public static object Get(Dictionary<string, object> d, string k) { object v; return d != null && d.TryGetValue(k, out v) ? v : null; }
        public static string S(Dictionary<string, object> d, string k, string def = "") { var v = Get(d, k); return v == null ? def : Convert.ToString(v, CultureInfo.InvariantCulture); }
        public static float F(Dictionary<string, object> d, string k, float def = 0f) { var v = Get(d, k); return v is double ? (float)(double)v : (v is bool ? ((bool)v ? 1f : 0f) : def); }
        public static int I(Dictionary<string, object> d, string k, int def = 0) { var v = Get(d, k); return v is double ? (int)Math.Round((double)v) : def; }
        public static bool B(Dictionary<string, object> d, string k, bool def = false) { var v = Get(d, k); return v is bool ? (bool)v : (v is double ? (double)v != 0 : def); }
        public static List<object> A(Dictionary<string, object> d, string k) { return L(Get(d, k)); }
        public static Dictionary<string, object> D(Dictionary<string, object> d, string k) { return O(Get(d, k)); }
        public static List<string> Strings(Dictionary<string, object> d, string k)
        {
            var r = new List<string>();
            foreach (var o in A(d, k)) r.Add(Convert.ToString(o, CultureInfo.InvariantCulture));
            return r;
        }

        // --- écriture (sauvegardes) ---
        public static string Write(object o)
        {
            var sb = new StringBuilder();
            Write(sb, o);
            return sb.ToString();
        }

        static void Write(StringBuilder sb, object o)
        {
            if (o == null) { sb.Append("null"); return; }
            if (o is string) { WriteStr(sb, (string)o); return; }
            if (o is bool) { sb.Append((bool)o ? "true" : "false"); return; }
            if (o is int || o is float || o is double || o is long)
            {
                sb.Append(Convert.ToDouble(o).ToString("R", CultureInfo.InvariantCulture)); return;
            }
            var d = o as System.Collections.IDictionary;
            if (d != null)
            {
                sb.Append('{'); bool first = true;
                foreach (System.Collections.DictionaryEntry e in d)
                {
                    if (!first) sb.Append(','); first = false;
                    WriteStr(sb, e.Key.ToString()); sb.Append(':'); Write(sb, e.Value);
                }
                sb.Append('}'); return;
            }
            var l = o as System.Collections.IEnumerable;
            if (l != null)
            {
                sb.Append('['); bool first = true;
                foreach (var x in l) { if (!first) sb.Append(','); first = false; Write(sb, x); }
                sb.Append(']'); return;
            }
            WriteStr(sb, o.ToString());
        }

        static void WriteStr(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                if (c == '"') sb.Append("\\\"");
                else if (c == '\\') sb.Append("\\\\");
                else if (c == '\n') sb.Append("\\n");
                else if (c < 32) sb.AppendFormat("\\u{0:x4}", (int)c);
                else sb.Append(c);
            }
            sb.Append('"');
        }
    }
}
