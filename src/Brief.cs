using System;
using System.Text;
using System.Linq;
using System.Globalization;

namespace PortLedger
{
    static class Brief
    {
        const string Start=@"<!doctype html><html lang='ko'><head><meta charset='utf-8'>
<meta name='viewport' content='width=device-width,initial-scale=1'>
<meta http-equiv='Content-Security-Policy' content=""default-src 'none';style-src 'unsafe-inline'"">
<title>점검 검토 보고서 | Port Ledger</title>
<style>
*{box-sizing:border-box}body{margin:0;color:#132b45;background:#e8edf3;font:15px/1.55 'Malgun Gothic',sans-serif;font-variant-numeric:tabular-nums}
main{max-width:860px;margin:32px auto;background:white;padding:46px 54px;box-shadow:0 6px 24px #0b224212}
header,footer,.flex{display:flex;align-items:center;justify-content:space-between;gap:14px}
header{padding-bottom:17px;border-bottom:2px solid #152e4c}
b{font-weight:700}header b{font:700 15px Arial;letter-spacing:1.6px}
em{font-style:normal;background:#e9efff;color:#2143ac;border-radius:3px;padding:5px 11px;font-weight:bold;font-size:12px}
h1{font-size:32px;letter-spacing:-1.2px;line-height:1.2;margin:36px 0 7px}
h2{font-size:17px;margin:30px 0 10px;letter-spacing:-.4px}
p{margin:0;color:#596b80;font-size:14px}
.hero{margin-top:24px;background:#132c4c;padding:22px 26px;color:white;border-radius:8px}
.hero strong{font:700 42px Arial;letter-spacing:-1px;margin-left:12px}
.hero .flex{align-items:baseline}.hero span{font-size:14px;color:#dce7ff}
.bar{display:flex;overflow:hidden;height:12px;background:#59718e;margin:16px 0 10px;border-radius:3px}
.legend{display:flex;gap:20px;flex-wrap:wrap}.legend span:before{content:'';display:inline-block;width:9px;height:9px;margin-right:6px;background:var(--c);border-radius:50%}
.grid{display:grid;grid-template-columns:1fr 1fr;gap:32px}
table{width:100%;border-collapse:collapse;text-align:right;font-size:14px}
tr{border-bottom:1px solid #dce4ed}td,th{padding:9px 6px}th{color:#526984;background:#f2f5f9;font-size:12px;font-weight:600}
td:first-child,th:first-child{text-align:left}td:last-child{font-weight:bold}
tfoot{background:#eff5ff}
.note{padding:16px 18px;border-left:4px solid #315acc;background:#f3f6fe;margin:26px 0 16px}
.note b{color:#244ab5}.note p{margin-top:5px}
footer{margin-top:24px;padding-top:14px;border-top:1px solid #c6d3e1;color:#50637b;font-size:12px}
@media(max-width:660px){main{margin:0;padding:22px}.grid{display:block}.hero .flex{display:block}.hero strong{font-size:32px}.legend{gap:10px}h1{font-size:25px}}
@page{size:A4;margin:14mm}
@media print{body,main{background:white;margin:0;padding:0;box-shadow:none}main{width:100%;max-width:none}.hero{background:white;color:#132b45;border:1px solid #8295ad}.hero span{color:#132b45}.grid{display:grid;gap:18px}.bar,.legend,.note{-webkit-print-color-adjust:exact;print-color-adjust:exact}h1{margin-top:24px}.note{break-inside:avoid}footer{margin-top:18px}}
</style></head><body><main><header><b>PORT LEDGER</b><em>";
        static string Percent(int n,int total)
        {
            return total==0 ? "0" : (100.0*n/total).ToString("0.##", CultureInfo.InvariantCulture);
        }
        // Only predefined captions, enums and counts are rendered.
        public static string Render(Ledger book)
        {
            var b=new StringBuilder(Start);
            int pending=book.Count(Decision.Pending),hold=book.Count(Decision.Hold);
            b.Append(book.SourceName).Append("</em></header><h1>점검 검토 보고서</h1><p>전체 ")
                .Append(book.Total).Append("개 항목의 검토 진행 상황과 증적 연결 현황</p>");
            b.Append("<section class='hero'><div class='flex'><div>검토 진행률<strong>").Append(book.Progress)
                .Append("%</strong></div><span>확인 또는 보류로 분류한 항목 ").Append(book.Total-pending)
                .Append("건</span></div><div class='bar'>");
            var states=new[]{Decision.Checked,Decision.Hold,Decision.Pending};
            string[] colors={"#50d9c1","#ffbc5c","#91a6c3"};
            for(int i=0;i<3;i++) b.Append("<i style='background:").Append(colors[i]).Append(";width:")
                .Append(Percent(book.Count(states[i]),book.Total)).Append("%'></i>");
            b.Append("</div><div class='legend'>");
            for(int i=0;i<3;i++) b.Append("<span style='--c:").Append(colors[i]).Append("'>")
                .Append(Ledger.Name(states[i])).Append(" ").Append(book.Count(states[i])).Append("건</span>");
            b.Append("</div></section><h2>01 &nbsp; 프로토콜별 검토 현황</h2><table><thead><tr><th>구분</th><th>전체</th><th>확인</th><th>보류</th><th>미검토</th></tr></thead><tbody>");
            foreach(string p in new[]{"TCP","UDP","합계"})
            {
                var entries=book.Rows.Where(r=>p=="합계" || r.Protocol==p).ToList();
                if(p=="합계") b.Append("</tbody><tfoot>");
                b.Append("<tr><td>").Append(p).Append("</td><td>").Append(entries.Count).Append("</td>");
                foreach(var s in states)b.Append("<td>").Append(entries.Count(r=>r.Review==s)).Append("</td>");
                b.Append("</tr>");
            }
            b.Append("</tfoot></table><div class='grid'><section><h2>02 &nbsp; 포트 상태</h2><table>");
            foreach(Finding result in Enum.GetValues(typeof(Finding)))
            {
                int n=book.Rows.Count(r=>r.Result==result);
                if(n!=0)b.Append("<tr><td>").Append(Entry.Label(result)).Append("</td><td>").Append(n).Append("건</td></tr>");
            }
            int tcp=book.Rows.Count(r=>r.Protocol=="TCP");
            b.Append("</table></section><section><h2>03 &nbsp; 캡처 연결</h2><table><tr><td>TCP 항목</td><td>").Append(tcp)
             .Append("건</td></tr><tr><td>파일 연결</td><td>").Append(book.Linked).Append("건</td></tr><tr><td>미연결</td><td>")
             .Append(tcp-book.Linked).Append("건</td></tr></table></section></div>");
            b.Append("<section class='note'><b>").Append(pending+hold==0?"검토 완료":"추가 확인이 필요한 항목 "+(pending+hold)+"건")
                .Append("</b><p>").Append(pending+hold==0?"모든 항목이 확인 상태입니다.":"보류 "+hold+"건과 미검토 "+pending+"건이 남아 있습니다.")
                .Append(" 검토 상태는 작업자가 지정한 분류입니다.</p></section>");
            b.Append("<p>행 단위로 집계했습니다. 파일 연결은 이름을 기준으로 하며 캡처 내용을 검증하지 않습니다. 로컬 수신 상태만으로 외부 접속 가능 여부를 판단할 수 없습니다.</p>");
            return b.Append("<footer><span>주소 · 포트 번호 · 계정 · 원본 이미지 제외</span><b>PORT LEDGER</b></footer></main></body></html>").ToString();
        }
    }
}
