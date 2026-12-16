using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.ComponentModel;
using System.Collections.Generic;
using System.Reflection;

[assembly: AssemblyTitle("Port Ledger")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace PortLedger
{
    sealed class Desk : Form
    {
        static readonly Color Navy=Color.FromArgb(19,42,71), Ink=Color.FromArgb(19,42,67),
            Blue=Color.FromArgb(43,83,199), Gray=Color.FromArgb(79,99,123), Paper=Color.FromArgb(244,247,251),
            Border=Color.FromArgb(214,223,234), White=Color.White, Teal=Color.FromArgb(4,112,101);
        readonly Panel rail=new Panel(), body=new Panel();
        readonly Button[] nav=new Button[3];
        readonly Label footer;
        readonly Panel[] pages=new Panel[3];
        readonly ComboBox profile, filter;
        readonly Label origin, count, rate, checkCount, holdCount, leftCount, linkedCount, active;
        readonly Panel progress;
        readonly Button cancel, demo, import, local;
        readonly DataGridView grid=new DataGridView();
        readonly BackgroundWorker worker=new BackgroundWorker { WorkerSupportsCancellation=true };
        Ledger book;
        int page;

        static T Put<T>(Control parent,T c,int x,int y,int w,int h) where T:Control
        {
            c.SetBounds(x,y,w,h);
            parent.Controls.Add(c);
            return c;
        }
        static Font Face(float px,bool bold)
        {
            return new Font("Malgun Gothic",px,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
        }
        static Label TextAt(Control p,string text,int x,int y,int w,int h,float px,Color color,bool bold=false)
        {
            return Put(p,new Label {Text=text,ForeColor=color,Font=Face(px,bold),BackColor=Color.Transparent,
                TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true},x,y,w,h);
        }
        static Panel Box(Control parent,int x,int y,int w,int h)
        {
            var b=Put(parent,new Panel {BackColor=White},x,y,w,h);
            b.Paint+=(s,e)=>ControlPaint.DrawBorder(e.Graphics,b.ClientRectangle,Border,ButtonBorderStyle.Solid);
            return b;
        }
        static Button Btn(Control p,string text,int x,int y,int w,EventHandler click,bool solid=false)
        {
            var b=Put(p,new Button {Text=text,ForeColor=solid?White:Ink,BackColor=solid?Blue:White,
                FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,Font=Face(14,true)},x,y,w,41);
            b.FlatAppearance.BorderSize=solid?0:1;
            b.FlatAppearance.BorderColor=Border;
            b.Click+=click;
            return b;
        }
        static ComboBox Pick(Control c,string[] options,int x,int y,int width)
        {
            var box=Put(c,new ComboBox {DropDownStyle=ComboBoxStyle.DropDownList,Font=Face(16,false),
                ForeColor=Ink,BackColor=White},x,y,width,32);
            box.Items.AddRange(options); box.SelectedIndex=0;
            return box;
        }
        Panel Page(int i,string title,string hint)
        {
            var p=Put(body,new Panel {Visible=false,Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Bottom|AnchorStyles.Right},0,0,body.Width,body.Height);
            pages[i]=p;
            TextAt(p,"WORKSPACE    /    0"+(i+1),32,22,350,24,13,Blue,true);
            TextAt(p,title,30,49,740,52,31,Ink,true);
            TextAt(p,hint,32,103,760,31,15,Gray);
            return p;
        }
        Label Metric(Control c,int x,string label,Color color)
        {
            var card=Box(c,x,157,179,110);
            TextAt(card,label,17,10,144,27,14,Gray,true);
            return TextAt(card,"0",15,38,155,59,30,color,true);
        }
        public Desk()
        {
            Text="Port Ledger";
            AutoScaleMode=AutoScaleMode.None;
            Font=Face(15,false); ForeColor=Ink; BackColor=Paper;
            ClientSize=new Size(1110,700);
            MinimumSize=new Size(1020,715);
            StartPosition=FormStartPosition.CenterScreen;
            rail.BackColor=Navy;
            Put(this,rail,0,0,212,ClientSize.Height).Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Bottom;
            Put(this,body,212,0,ClientSize.Width-212,ClientSize.Height-52).Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Bottom|AnchorStyles.Right;
            footer=TextAt(this,"준비됨",244,ClientSize.Height-48,ClientSize.Width-270,40,14,Gray);
            footer.Anchor=AnchorStyles.Left|AnchorStyles.Bottom|AnchorStyles.Right;
            string[] labels={"자료 준비","항목 검토","보고서"};
            TextAt(rail,"Port Ledger",20,29,184,46,25,White,true);
            TextAt(rail,"LOCAL  /  DESKTOP",23,75,180,23,12,Color.FromArgb(118,215,204),true);
            for(int i=0;i<3;i++)
            {
                int which=i;
                nav[i]=Btn(rail,"  0"+(i+1)+"     "+labels[i],14,149+i*57,184,(s,e)=>Go(which),true);
                nav[i].Height=48;nav[i].TextAlign=ContentAlignment.MiddleLeft;
            }
            origin=TextAt(rail,"자료 없음",22,ClientSize.Height-110,175,30,14,White,true);
            origin.Anchor=AnchorStyles.Left|AnchorStyles.Bottom;
            TextAt(rail,"기기 내 처리",22,ClientSize.Height-75,175,28,13,Color.LightSteelBlue).Anchor=origin.Anchor;
            var p=Page(0,"점검 자료 준비","이 PC의 포트 상태를 확인하거나, 저장해 둔 결과를 불러오세요.");
            var a=Box(p,32,154,362,243);
            TextAt(a,"LOCAL",22,18,200,28,13,Teal,true);
            TextAt(a,"이 PC 점검",21,52,310,36,21,Ink,true);
            TextAt(a,"TCP 수신 포트와 UDP 바인딩을 확인합니다.\n연결 확인은 루프백에서만 진행합니다.",22,97,327,58,14,Gray);
            profile=Pick(a,new[]{"T3","T4"},23,176,91);
            local=Btn(a,"점검 시작",126,170,209,(s,e)=>Start(null,null),true);
            var b=Box(p,411,154,362,243);
            TextAt(b,"IMPORT",22,18,220,28,13,Teal,true);
            TextAt(b,"기존 점검표",21,52,310,36,21,Ink,true);
            TextAt(b,"CSV를 열고 PNG 폴더를 선택하면\n파일명으로 증적을 연결합니다.",22,97,317,58,14,Gray);
            import=Btn(b,"CSV 불러오기",23,170,310,Choose);
            var practice=Box(p,32,415,741,97);
            TextAt(practice,"예시로 둘러보기",20,10,350,32,17,Ink,true);
            TextAt(practice,"가상 데이터로 검토부터 보고서 저장까지 체험합니다.",20,43,500,34,14,Gray);
            demo=Btn(practice,"예시 열기",568,27,150,delegate {if(CanReplace()) Set(Ledger.Demo());});
            cancel=Btn(p,"중지",32,540,102,(s,e)=>{worker.CancelAsync();cancel.Enabled=false;});
            cancel.Visible=false;
            TextAt(p,"대상 주소와 파일 경로는 보고서에 저장하지 않습니다.",150,540,610,38,14,Gray);

            p=Page(1,"항목 검토","한 번에 여러 행을 선택해 같은 상태를 지정할 수 있습니다.");
            filter=Pick(p,new[]{"전체","미검토","확인","보류","캡처 연결"},32,154,148);
            filter.SelectedIndexChanged+=(s,e)=>RefreshRows();
            count=TextAt(p,"",192,150,190,35,14,Gray);
            Btn(p,"진행 불러오기",479,147,140,Restore);
            Btn(p,"진행 저장",629,147,144,Checkpoint);
            Put(p,grid,32,207,p.Width-64,p.Height-292).Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Bottom|AnchorStyles.Right;
            grid.AllowUserToAddRows=false;grid.AllowUserToDeleteRows=false;grid.AllowUserToResizeRows=false;
            grid.RowHeadersVisible=false;grid.ReadOnly=true;grid.MultiSelect=true;grid.SelectionMode=DataGridViewSelectionMode.FullRowSelect;
            grid.EnableHeadersVisualStyles=false;grid.AutoGenerateColumns=false;grid.BackgroundColor=White;
            grid.BorderStyle=BorderStyle.None;grid.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;grid.GridColor=Border;
            grid.ColumnHeadersHeight=40;grid.RowTemplate.Height=36;grid.ColumnHeadersDefaultCellStyle.BackColor=Navy;
            grid.ColumnHeadersDefaultCellStyle.ForeColor=White;grid.DefaultCellStyle.SelectionBackColor=Color.FromArgb(214,228,255);
            grid.DefaultCellStyle.SelectionForeColor=Ink;grid.AlternatingRowsDefaultCellStyle.BackColor=Color.FromArgb(248,250,253);
            grid.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;
            var keys=new[]{"Alias","Protocol","Port","Status","Evidence","Verdict"};
            var names=new[]{"대상","프로토콜","포트","관측 상태","캡처","검토"};
            for(int i=0;i<keys.Length;i++)grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName=keys[i],
                HeaderText=names[i],SortMode=DataGridViewColumnSortMode.NotSortable,FillWeight=i==3?135:95 });
            grid.CellFormatting+=(s,e)=>{if(e.ColumnIndex==5 && e.Value!=null)e.CellStyle.ForeColor=e.Value.ToString()=="보류"?Color.SaddleBrown:e.Value.ToString()=="확인"?Teal:Gray;};
            var bottom=AnchorStyles.Left|AnchorStyles.Bottom;
            Btn(p,"확인",32,p.Height-64,98,(s,e)=>Mark(Decision.Checked),true).Anchor=bottom;
            Btn(p,"보류",139,p.Height-64,98,(s,e)=>Mark(Decision.Hold)).Anchor=bottom;
            Btn(p,"미검토",246,p.Height-64,98,(s,e)=>Mark(Decision.Pending)).Anchor=bottom;
            Btn(p,"보고서 보기  →",600,p.Height-64,173,(s,e)=>Go(2),true).Anchor=bottom;

            p=Page(2,"검토 보고서","현재 검토 결과를 단일 HTML 파일로 저장합니다. 필터와 관계없이 전체 항목을 집계합니다.");
            checkCount=Metric(p,32,"확인",Teal);holdCount=Metric(p,219,"보류",Color.SaddleBrown);
            leftCount=Metric(p,406,"미검토",Ink);linkedCount=Metric(p,593,"캡처 연결",Blue);
            var card=Box(p,32,287,740,150);
            TextAt(card,"검토 진행률",20,15,300,32,18,Ink,true);
            rate=TextAt(card,"0%",589,12,126,36,22,Blue,true);rate.TextAlign=ContentAlignment.MiddleRight;
            progress=Put(card,new Panel {BackColor=Border},23,64,692,14);
            progress.Paint+=(s,e)=>{ if(book!=null) using(var brush=new SolidBrush(Blue)) e.Graphics.FillRectangle(brush,0,0,progress.Width*book.Progress/100,progress.Height); };
            active=TextAt(card,"",21,93,694,36,14,Gray);
            TextAt(p,"건수만 포함합니다. 주소, 포트 번호, 작성자, 이미지, 파일 경로는 제외합니다.",32,453,754,36,14,Gray);
            Btn(p,"검토로 돌아가기",32,511,177,(s,e)=>Go(1));
            Btn(p,"HTML 보고서 저장",546,511,226,Export,true);
            worker.DoWork+=Work;
            worker.RunWorkerCompleted+=Done;
            FormClosing+=(s,e)=>{if(worker.IsBusy){worker.CancelAsync();footer.Text="작업을 중지한 뒤 창을 닫아 주세요.";e.Cancel=true;}else e.Cancel=!CanReplace();};
            Go(0);
        }

        bool CanReplace()
        {
            return book==null || !book.Changed ||
                MessageBox.Show(this,"저장하지 않은 검토 변경 사항을 버릴까요?","진행 확인",MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
        }
        void Go(int index)
        {
            if(worker.IsBusy) return;
            if(index!=0 && book==null){footer.Text="자료를 불러오거나 예시를 먼저 열어 주세요.";return;}
            page=index;
            for(int i=0;i<3;i++){nav[i].BackColor=i==index?Blue:Navy;pages[i].Visible=i==index;}
            if(index==2)
            {
                checkCount.Text=book.Count(Decision.Checked).ToString("N0");
                holdCount.Text=book.Count(Decision.Hold).ToString("N0");
                leftCount.Text=book.Count(Decision.Pending).ToString("N0");
                linkedCount.Text=book.Linked.ToString("N0");
                active.Text="전체 "+book.Total.ToString("N0")+"건 중 확인 또는 보류로 분류한 항목의 비율입니다.";
                rate.Text=book.Progress+"%";progress.Invalidate();
            }
            footer.Text=index==0?"자료는 외부로 전송되지 않습니다.":index==1?"검토 상태를 보관하려면 진행 저장을 선택하세요.":"저장한 HTML을 브라우저에서 열어 인쇄할 수 있습니다.";
        }
        void Set(Ledger value)
        {
            book=value;origin.Text=value.SourceName+"   /   "+value.Total.ToString("N0")+"건";
            filter.SelectedIndex=0;Go(1);RefreshRows();
        }
        void RefreshRows()
        {
            if(book==null)return;
            int f=filter.SelectedIndex;
            var selected=book.Rows.Where(r=>f==0 || (f==4 ? r.Linked : (int)r.Review==f-1)).ToList();
            grid.DataSource=selected;
            count.Text=selected.Count.ToString("N0")+" / "+book.Total.ToString("N0")+"건";
        }
        void Mark(Decision value)
        {
            if(grid.SelectedRows.Count==0){footer.Text="검토할 항목을 선택하세요.";return;}
            int next=grid.SelectedRows.Cast<DataGridViewRow>().Max(r=>r.Index);
            int changed=grid.SelectedRows.Count;
            foreach(DataGridViewRow r in grid.SelectedRows)((Entry)r.DataBoundItem).Review=value;
            book.Changed=true;
            bool keep=filter.SelectedIndex==0||filter.SelectedIndex==4||filter.SelectedIndex==(int)value+1;
            if(!keep)RefreshRows();else grid.Invalidate();
            if(grid.RowCount>0)
            {
                int i=keep?Math.Min(next+1,grid.RowCount-1):Math.Min(next-changed+1,grid.RowCount-1);
                grid.ClearSelection();grid.CurrentCell=grid.Rows[i].Cells[0];grid.Rows[i].Selected=true;
            }
            footer.Text=changed+"건을 "+Ledger.Name(value)+" 상태로 변경했습니다.";
        }
        void Choose(object sender,EventArgs e)
        {
            if(!CanReplace())return;
            using(var picker=new OpenFileDialog {Filter="CSV (*.csv)|*.csv",RestoreDirectory=true})
            {
                if(picker.ShowDialog(this)!=DialogResult.OK)return;
                string folder=null;
                using(var dir=new FolderBrowserDialog {Description="PNG 폴더를 선택하세요. 취소하면 CSV만 읽습니다.",ShowNewFolderButton=false})
                    if(dir.ShowDialog(this)==DialogResult.OK)folder=dir.SelectedPath;
                Start(picker.FileName,folder);
            }
        }
        void Busy(bool enabled)
        {
            demo.Enabled=local.Enabled=import.Enabled=profile.Enabled=rail.Enabled=!enabled;
            cancel.Visible=cancel.Enabled=enabled;
        }
        void Start(string path,string folder)
        {
            if(path==null && !CanReplace())return;
            Busy(true);footer.Text=path==null?"이 PC의 상태를 확인하고 있습니다.":"점검 자료를 읽고 있습니다.";
            worker.RunWorkerAsync(new object[]{path,folder,(Profile)profile.SelectedIndex});
        }
        void Work(object sender,DoWorkEventArgs e)
        {
            var args=(object[])e.Argument;
            Func<bool> stop=()=>worker.CancellationPending;
            try
            {
                e.Result=args[0]==null?Ledger.Local((Profile)args[2],stop):Ledger.Import((string)args[0],(string)args[1],stop);
                if(stop())e.Cancel=true;
            }
            catch(OperationCanceledException){e.Cancel=true;}
        }
        void Done(object sender,RunWorkerCompletedEventArgs e)
        {
            Busy(false);
            if(e.Cancelled) footer.Text="작업을 중지했습니다.";
            else if(e.Error!=null) footer.Text=e.Error is InvalidDataException?e.Error.Message:"읽을 수 없습니다. 파일 형식과 권한을 확인하세요.";
            else Set((Ledger)e.Result);
        }
        void Checkpoint(object sender,EventArgs e){Save(false);}
        void Export(object sender,EventArgs e){Save(true);}
        void Save(bool html)
        {
            using(var dlg=new SaveFileDialog {Filter=html?"HTML (*.html)|*.html":"진행 파일 (*.plr)|*.plr",
                FileName=html?"review.html":"review.plr",OverwritePrompt=false,RestoreDirectory=true})
            {
                if(dlg.ShowDialog(this)!=DialogResult.OK)return;
                try
                {
                    if(html)Ledger.WriteNew(dlg.FileName,Brief.Render(book));else book.SaveReview(dlg.FileName);
                    footer.Text=html?"HTML 저장 완료 · 진행 상태는 검토 화면에서 별도로 저장하세요.":"진행 상태를 저장했습니다.";
                }
                catch(IOException){footer.Text="저장할 수 없습니다. 다른 이름으로 저장하세요.";}
                catch(UnauthorizedAccessException){footer.Text="쓰기 권한을 확인하세요.";}
            }
        }
        void Restore(object sender,EventArgs e)
        {
            if(!CanReplace())return;
            using(var dlg=new OpenFileDialog {Filter="진행 파일 (*.plr)|*.plr",RestoreDirectory=true})
            {
                if(dlg.ShowDialog(this)!=DialogResult.OK)return;
                try{book.Restore(dlg.FileName);RefreshRows();footer.Text="진행 상태를 복원했습니다.";}
                catch(InvalidDataException ex){footer.Text=ex.Message;}
                catch(IOException){footer.Text="진행 파일을 읽을 수 없습니다.";}
                catch(UnauthorizedAccessException){footer.Text="읽기 권한을 확인하세요.";}
            }
        }

#if PREVIEW
        internal void Preview(string folder)
        {
            Set(Ledger.Demo());
            for(int i=0;i<3;i++)
            {
                Go(i); PerformLayout(); Update();
                using(var image=new Bitmap(ClientSize.Width,ClientSize.Height))
                {
                    using(var frame=new Bitmap(Width,Height))
                    {
                        DrawToBitmap(frame,new Rectangle(0,0,Width,Height));
                        Point offset=PointToScreen(Point.Empty);
                        using(var g=Graphics.FromImage(image)) g.DrawImageUnscaled(frame,Left-offset.X,Top-offset.Y);
                    }
                    image.Save(Path.Combine(folder,"view"+i+".png"));
                }
            }
        }
#endif
        [STAThread] static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
#if PREVIEW
            using(var w=new Desk())
            {
                w.Location=new Point(-9000,-9000);w.StartPosition=FormStartPosition.Manual;
                w.Opacity=0;
                w.ShowInTaskbar=false;
                w.Show();
                w.Preview("out");
                w.Close();
            }
#else
            Application.Run(new Desk());
#endif
        }
    }
}
