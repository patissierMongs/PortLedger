using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using Microsoft.VisualBasic.FileIO;

namespace PortLedger
{
    enum Finding { Connected, Listening, Bound, Recorded, Inactive, Unknown }
    enum Profile { T3, T4 }

    sealed class Entry
    {
        public string Alias { get; set; }
        public string Protocol { get; set; }
        public int Port { get; set; }
        public Finding Result;
        public bool Linked;
        public Decision Review;
        public string Verdict { get { return Ledger.Name(Review); } }
        public string Status { get { return Label(Result); } }
        public string Evidence { get { return Linked ? "연결됨" : "없음"; } }

        public static string Label(Finding value)
        {
            switch (value)
            {
                case Finding.Connected: return "연결 확인";
                case Finding.Listening: return "수신 대기";
                case Finding.Bound: return "UDP 바인딩";
                case Finding.Recorded: return "열림 기록";
                case Finding.Inactive: return "닫힘 기록";
                default: return "미확인";
            }
        }
    }

    static class LocalCheck
    {
        // Only loopback is eligible for a connection. No imported address is used.
        internal static bool Confirm(AddressFamily family, int port, Profile profile)
        {
            IPAddress loopback = family == AddressFamily.InterNetworkV6
                ? IPAddress.IPv6Loopback : IPAddress.Loopback;
            try
            {
                using (var client = new TcpClient(loopback.AddressFamily))
                {
                    var pending = client.BeginConnect(loopback, port, null, null);
                    using (var signal = pending.AsyncWaitHandle)
                    {
                        if (!signal.WaitOne(profile == Profile.T3 ? 1000 : 500)) return false;
                        client.EndConnect(pending);
                        return true;
                    }
                }
            }
            catch (SocketException) { return false; }
            catch (NotSupportedException) { return false; }
        }

        public static List<Entry> Run(Profile profile, Func<bool> stop)
        {
            var table = IPGlobalProperties.GetIPGlobalProperties();
            var rows = new List<Entry>();
            foreach (bool tcp in new[] { true, false })
            {
                var endpoints = tcp ? table.GetActiveTcpListeners() : table.GetActiveUdpListeners();
                foreach (var group in endpoints.GroupBy(x => x.Port).OrderBy(x => x.Key))
                {
                    if (stop()) throw new OperationCanceledException();
                    var result = tcp ? Finding.Listening : Finding.Bound;
                    if (tcp)
                    {
                        foreach (var ep in group)
                        {
                            var a = ep.Address;
                            if (!(a.Equals(IPAddress.Any) || a.Equals(IPAddress.IPv6Any) ||
                                  a.Equals(IPAddress.Loopback) || a.Equals(IPAddress.IPv6Loopback))) continue;
                            if (Confirm(ep.AddressFamily, ep.Port, profile))
                            {
                                result = Finding.Connected;
                                break;
                            }
                        }
                    }
                    rows.Add(new Entry { Alias = "로컬", Protocol = tcp ? "TCP" : "UDP",
                                         Port = group.Key, Result = result });
                }
            }
            return rows;
        }
    }

    static class Importer
    {
        static int Column(string[] names, params string[] options)
        {
            return Array.FindIndex(names, s => options.Contains(s.Trim().ToLowerInvariant()));
        }

        static Finding ParseState(string value)
        {
            switch (value.Trim().ToLowerInvariant())
            {
                case "open": case "열림": case "열림 기록": return Finding.Recorded;
                case "closed": case "닫힘": case "닫힘 기록": return Finding.Inactive;
                case "연결 확인": return Finding.Connected;
                case "수신 대기": return Finding.Listening;
                case "udp 바인딩": return Finding.Bound;
                default: return Finding.Unknown;
            }
        }

        // Build an index of names only. No pixels, paths or labels enter the report.
        static HashSet<string> Index(string folder, Func<bool> stop)
        {
            var index = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (String.IsNullOrEmpty(folder)) return index;
            foreach (string path in Directory.EnumerateFiles(folder, "*.png", System.IO.SearchOption.TopDirectoryOnly))
            {
                if (stop()) throw new OperationCanceledException();
                string name = Path.GetFileNameWithoutExtension(path);
                if (name.EndsWith("_strict", StringComparison.OrdinalIgnoreCase))
                    name = name.Substring(0, name.Length - 7);
                var parts = name.Split('_').ToList();
                if (parts.Count > 2 && (parts.Last().Equals("http", StringComparison.OrdinalIgnoreCase)
                    || parts.Last().Equals("https", StringComparison.OrdinalIgnoreCase)))
                    parts.RemoveAt(parts.Count - 1);
                int port;
                if (parts.Count < 2 || !Int32.TryParse(parts.Last(), out port)) continue;
                parts.RemoveAt(parts.Count - 1);
                int status;
                bool prefixed = parts.Count >= 3 && parts[0].Length == 3
                    && Int32.TryParse(parts[0], out status);
                index.Add(String.Join("_", parts.Skip(prefixed ? 2 : 0)) + "|" + port);
            }
            return index;
        }

        public static List<Entry> Read(string path, string images, Func<bool> stop)
        {
            if (new FileInfo(path).Length > 67108864) throw new InvalidDataException("CSV는 64MB 이하만 지원합니다.");
            var index = Index(images, stop);
            var aliases = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            var rows = new List<Entry>();
            using (var csv = new TextFieldParser(path, new UTF8Encoding(false, true), true))
            {
                csv.SetDelimiters(",");
                csv.HasFieldsEnclosedInQuotes = true;
                var head = csv.ReadFields();
                if (head == null) throw new InvalidDataException("빈 CSV입니다.");
                int host = Column(head, "host","hostname","ip","호스트","호스트명","주소","대상");
                int port = Column(head, "port","포트");
                int proto = Column(head, "protocol","proto","프로토콜");
                int state = Column(head, "state","status","상태");
                if (host < 0 || port < 0) throw new InvalidDataException("대상과 포트 열이 필요합니다.");
                int last = Math.Max(Math.Max(host, port), Math.Max(proto, state));
                while (!csv.EndOfData)
                {
                    if (stop()) throw new OperationCanceledException();
                    if (rows.Count >= 100000) throw new InvalidDataException("CSV는 10만 행까지 지원합니다.");
                    long line = csv.LineNumber;
                    var cells = csv.ReadFields();
                    int number;
                    if (cells == null || cells.Length <= last || String.IsNullOrWhiteSpace(cells[host])
                        || !Int32.TryParse(cells[port], out number) || number < 1 || number > 65535)
                        throw new InvalidDataException(line + "행의 대상 또는 포트를 확인하세요.");
                    var name = cells[host].Trim();
                    var kind = proto < 0 ? "TCP" : cells[proto].Trim().ToUpperInvariant();
                    if (kind != "TCP" && kind != "UDP")
                        throw new InvalidDataException(line + "행의 프로토콜을 확인하세요.");
                    if (!aliases.ContainsKey(name)) aliases.Add(name,"대상 " + (aliases.Count + 1).ToString("000"));
                    rows.Add(new Entry {
                        Alias = aliases[name], Port = number, Protocol = kind,
                        Result = state < 0 ? Finding.Unknown : ParseState(cells[state]),
                        Linked = kind == "TCP" && index.Contains(name + "|" + number)
                    });
                }
            }
            if (rows.Count == 0) throw new InvalidDataException("점검 데이터가 없습니다.");
            return rows;
        }
    }
}
