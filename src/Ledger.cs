using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Security.Cryptography;

namespace PortLedger
{
    enum Decision { Pending, Checked, Hold }
    enum Origin { Local, Imported, Demo }
    sealed class Ledger
    {
        public readonly List<Entry> Rows;
        public readonly Origin Source;
        public readonly string Fingerprint;
        public bool Changed;
        public Ledger(List<Entry> rows, Origin source, string fingerprint)
        {
            Rows = rows;
            Source = source;
            Fingerprint = fingerprint;
        }
        public string SourceName { get { return Source == Origin.Local ? "이 PC" : Source == Origin.Demo ? "가상 예시" : "가져온 자료"; } }
        public static string Name(Decision d)
        {
            return d == Decision.Checked ? "확인" : d == Decision.Hold ? "보류" : "미검토";
        }
        public int Count(Decision d) { return Rows.Count(x => x.Review == d); }
        public int Total { get { return Rows.Count; } }
        public int Linked { get { return Rows.Count(r => r.Linked); } }
        public int Progress { get { return Total == 0 ? 0 : 100 * (Total - Count(Decision.Pending)) / Total; } }
        static string Digest(Stream s)
        {
            using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(s)).Replace("-","");
        }
        public static Ledger Local(Profile level, Func<bool> cancel)
        {
            var rows = LocalCheck.Run(level,cancel);
            if(rows.Count==0) throw new InvalidDataException("수신 중인 포트가 없습니다.");
            var signature=String.Join("\n",rows.Select(r=>r.Protocol+"|"+r.Port+"|"+r.Result));
            using(var data=new MemoryStream(Encoding.UTF8.GetBytes(signature)))
                return new Ledger(rows,Origin.Local,Digest(data));
        }
        public static Ledger Import(string file, string folder, Func<bool> cancel)
        {
            using (var stream = new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read))
            {
                var rows=Importer.Read(file,folder,cancel);
                string fileDigest=Digest(stream);
                string links=String.Join("",rows.Select(r=>r.Linked ? "1":"0"));
                using(var key=new MemoryStream(Encoding.UTF8.GetBytes(fileDigest+links)))
                    return new Ledger(rows,Origin.Imported,Digest(key));
            }
        }
        public static Ledger Demo()
        {
            var rows=new List<Entry>();
            int[] ports={443,80,8080,123,443,8443,53,80,443,8080,123,443};
            for(int i=0;i<ports.Length;i++)
            {
                bool udp=ports[i]==123 || ports[i]==53;
                rows.Add(new Entry {Alias="대상 "+(i/3+1).ToString("000"),Protocol=udp?"UDP":"TCP",Port=ports[i],
                    Result=i==2||i==7? Finding.Unknown : i==5? Finding.Inactive : Finding.Recorded,
                    Linked=!udp && i!=2 && i!=5 && i!=7,
                    Review=i==2||i==7 ? Decision.Hold : i<9 ? Decision.Checked : Decision.Pending });
            }
            return new Ledger(rows,Origin.Demo,"DEMO-1");
        }

        // Local checkpoint contains only an input fingerprint and review flags.
        public void SaveReview(string path)
        {
            var data=new StringBuilder("PL1|"+Source+"|"+Fingerprint+"\n");
            foreach(var row in Rows) data.Append((char)('0'+(int)row.Review));
            WriteNew(path,data.ToString());
            Changed=false;
        }
        public void Restore(string path)
        {
            if(new FileInfo(path).Length>101000) throw new InvalidDataException("진행 파일 크기가 올바르지 않습니다.");
            string[] lines=File.ReadAllLines(path,Encoding.UTF8);
            if(lines.Length!=2 || lines[0]!="PL1|"+Source+"|"+Fingerprint || lines[1].Length!=Total ||
                lines[1].Any(c=>c<'0'||c>'2'))
                throw new InvalidDataException("입력 또는 캡처 연결 상태가 다르거나 진행 파일이 손상되었습니다.");
            for(int i=0;i<Total;i++) Rows[i].Review=(Decision)(lines[1][i]-'0');
            Changed=false;
        }
        public static void WriteNew(string path,string data)
        {
            using(var fs=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            using(var writer=new StreamWriter(fs,new UTF8Encoding(false))) writer.Write(data);
        }
    }
}
