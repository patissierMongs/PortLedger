using System;
using System.Text;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Linq;

namespace PortLedger
{
    static class Tests
    {
        static int count;
        static void Check(bool value,string label)
        {
            if(!value) throw new Exception(label);
            Console.WriteLine("PASS  " + label); count++;
        }
        static void Throws<T>(Action start,string label) where T:Exception
        {
            try {start();}catch(T){Check(true,label);return;}
            throw new Exception(label);
        }
        static void Main()
        {
            var demo=Ledger.Demo();
            Check(demo.Total==12 && demo.Count(Decision.Hold)==2 && demo.Progress==75 && demo.Linked==6,"example totals");
            var sample=Brief.Render(demo);
            Check(sample.Contains("75%") && sample.Contains("추가 확인이 필요한 항목 5건"),"report totals");
            File.WriteAllText(Path.Combine("out","example.html"),sample,new UTF8Encoding(false));
            var dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")));
            string csv=Path.Combine(dir.FullName,"source.csv"), checkpoint=Path.Combine(dir.FullName,"review.plr");
            string png=Path.Combine(dir.FullName,"200_ok_alpha.example_18443_https.png");
            Func<bool> go=()=>false;
            try
            {
                File.WriteAllText(csv,"호스트,프로토콜,포트,상태,메모\r\nalpha.example,tcp,18443,open,\"a,b\"\r\nalpha.example,udp,18443,open,b\r\nbeta.example,tcp,12345,unknown,\"a\nb\"",Encoding.UTF8);
                File.WriteAllBytes(png,new byte[0]);
                var book=Ledger.Import(csv,dir.FullName,go);
                Check(book.Total==3 && book.Rows[0].Alias==book.Rows[1].Alias && book.Rows[0].Alias!=book.Rows[2].Alias,"multiline CSV and aliases");
                Check(book.Linked==1 && book.Rows[0].Linked && book.Rows[2].Result==Finding.Unknown,"file name evidence");
                book.Rows[0].Alias="<script>alert(0)</script>";
                book.Rows[1].Review=Decision.Checked;book.Rows[2].Review=Decision.Hold;
                var output=Brief.Render(book);
                Check(!output.Contains("<script>") && !output.Contains("18443") && !output.Contains(".example")
                    && !output.Contains("12345") && !output.Contains(dir.FullName) && !output.Contains("a,b"),"redacted output");
                book.SaveReview(checkpoint);
                Check(!File.ReadAllText(checkpoint).Contains(".example"),"no names in checkpoint");
                Throws<IOException>(()=>book.SaveReview(checkpoint),"overwrite guard");
                var second=Ledger.Import(csv,dir.FullName,go);
                second.Restore(checkpoint);
                Check(second.Rows[1].Review==Decision.Checked && second.Rows[2].Review==Decision.Hold,"resume");
                Throws<InvalidDataException>(()=>Ledger.Import(csv,null,go).Restore(checkpoint),"changed links refused");
                Throws<OperationCanceledException>(()=>Ledger.Import(csv,null,()=>true),"cancel");
                File.AppendAllText(checkpoint,"X");
                Throws<InvalidDataException>(()=>second.Restore(checkpoint),"malformed checkpoint");
                File.WriteAllText(csv,"host,port\nalpha.example,65536\n");
                Throws<InvalidDataException>(()=>Ledger.Import(csv,null,go),"invalid port");
                File.WriteAllText(csv,"host,port,proto\nalpha.example,80,bad\n");
                Throws<InvalidDataException>(()=>Ledger.Import(csv,null,go),"invalid protocol");
                var data=new StringBuilder("host,proto,port,state\n");
                for(int i=0;i<50000;i++)data.Append("alpha.example,tcp,443,open\n");
                File.WriteAllText(csv,data.ToString());
                Check(Ledger.Import(csv,null,go).Total==50000,"50000 synthetic rows");
                var listener=new TcpListener(IPAddress.Loopback,0);
                try
                {
                    listener.Start();
                    int port=((IPEndPoint)listener.LocalEndpoint).Port;
                    foreach(Profile p in Enum.GetValues(typeof(Profile)))
                        Check(LocalCheck.Confirm(AddressFamily.InterNetwork,port,p),"test listener "+p);
                }
                finally {listener.Stop();}
            }
            finally
            {
                File.Delete(csv); File.Delete(png); File.Delete(checkpoint); dir.Delete();
            }
            Console.WriteLine(count+" checks passed");
        }
    }
}
