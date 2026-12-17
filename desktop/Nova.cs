using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Printing;
using System.Web.Script.Serialization;
using System.Globalization;
using System.Threading;

public class Party {
 public string name="",phone="",email="",gst="",state="",pin="",address="",ship="",bank="",upi="",terms="",logo="";
 public string Details(){return String.Join("  •  ",new[]{address,state,pin,phone,email,gst==""?"":"GSTIN "+gst,ship==""?"":"Ship to "+ship}.Where(v=>!String.IsNullOrWhiteSpace(v)));}
}
public class Item {
 public string title="",hsn="",unit="pcs";
 public decimal qty=1,rate,disc,tax;
 public decimal Gross(){return R(qty*rate);}
 public decimal Discount(){return R(Gross()*disc/100);}
 public decimal Base(string mode){decimal n=Gross()-Discount();return mode=="Inclusive"?R(n*100/(100+tax)):n;}
 public decimal Tax(string mode){return mode=="Inclusive"?Gross()-Discount()-Base(mode):mode=="Exclusive"?R(Base(mode)*tax/100):0;}
 public decimal Amount(string mode){return Base(mode)+Tax(mode);}
 public static decimal R(decimal x){return Math.Round(x,2,MidpointRounding.AwayFromZero);}
}
public class Bill {
 public int no;
 public Party biz=new Party(),buyer=new Party();
 public List<Item> lines=new List<Item>();
 public string date=DateTime.Today.ToString("yyyy-MM-dd"),due="",@ref="",place="",notes="",mode="Exclusive",split="CGST + SGST",method="Cash";
 public decimal paid,extra;
 public decimal Base(){return lines.Sum(x=>x.Base(mode));}
 public decimal Tax(){return lines.Sum(x=>x.Tax(mode));}
 public decimal Total(){return Base()+Tax()+extra;}
 public decimal Due(){return Total()-paid;}
 public string TaxText(){decimal half=Decimal.Floor(Tax()*50)/100;return mode=="No GST"?"No GST":split=="IGST"?"IGST "+App.M(Tax()):"CGST "+App.M(half)+"    SGST "+App.M(Tax()-half);}
}
public class Store {
 public Party biz=new Party();
 public List<Bill> bills=new List<Bill>();
 public List<Party> people=new List<Party>();
 public List<Item> items=new List<Item>();
 public string paper="A4";
 public int Next(){return bills.Select(x=>x.no).DefaultIfEmpty(100).Max()+1;}
}
public class App:Form {
 static JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=134217728};
 static string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Novacraft","NovaInvoiceDesktop");
 static string file=Path.Combine(folder,"Invoices.json");
 static Color navy=Color.FromArgb(16,40,66),green=Color.FromArgb(0,122,102),bg=Color.FromArgb(241,245,249);
 Store db=new Store();
 Bill draft;
 Panel body=new Panel(),nav=new Panel();
 DataGridView grid;
 Label summary;
 ComboBox mode,split,method,size;
 TextBox paid,extra,notes,reference,place;
 DateTimePicker issue,due;
 Dictionary<string,TextBox> customer;
 string logo;
 bool loading;
 public static string M(decimal n){return "₹"+n.ToString("N2",CultureInfo.GetCultureInfo("en-IN"));}
 static T Clone<T>(T o){return json.Deserialize<T>(json.Serialize(o));}
 static Store Parse(string s){
  if(s.TrimStart().StartsWith("{\"logos\"")){
   var wrap=json.Deserialize<Dictionary<string,object>>(s);
   var logos=(System.Collections.IList)wrap["logos"];
   s=System.Text.RegularExpressions.Regex.Replace((string)wrap["body"],"\"logo\":([0-9]+)",m=>"\"logo\":"+json.Serialize(logos[Int32.Parse(m.Groups[1].Value)]));
  }
  if(!s.Contains("\"biz\"")||!s.Contains("\"bills\""))throw new Exception("Please choose a NovaInvoice backup.");
  var data=json.Deserialize<Store>(s);
  if(data.biz==null||data.bills==null||data.items==null||data.people==null||data.bills.Any(x=>x.no<101||x.lines==null||x.buyer==null||x.biz==null||x.Total()<0)||data.bills.GroupBy(x=>x.no).Any(g=>g.Count()>1))throw new Exception("Invalid records.");
  return data;
 }
 static void Write(Store data,string path){
  Directory.CreateDirectory(Path.GetDirectoryName(path));
  string tmp=path+"."+Guid.NewGuid()+".tmp";
  File.WriteAllText(tmp,json.Serialize(data),new UTF8Encoding(false));
  if(File.Exists(path))File.Replace(tmp,path,path+".previous",true);else File.Move(tmp,path);
 }
 void Commit(Store data){Write(data,file);db=data;}
 static void Info(string s){MessageBox.Show(s,"NovaInvoice Desktop",MessageBoxButtons.OK,MessageBoxIcon.Information);}
 static bool Ask(string s){return MessageBox.Show(s,"NovaInvoice Desktop",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes;}
 static void Safe(Action a){try{a();}catch(Exception e){Info(e.Message);}}
 static Image Decode(string s){
  if(String.IsNullOrEmpty(s))return null;
  using(var stream=new MemoryStream(Convert.FromBase64String(s.Substring(s.IndexOf(',')+1))))
  using(var img=Image.FromStream(stream))return new Bitmap(img);
 }
 static Font F(float n,bool bold=false){return new Font("Segoe UI",n,bold?FontStyle.Bold:FontStyle.Regular);}
 static T At<T>(Control p,T c,int x,int y,int w,int h) where T:Control{
  c.SetBounds(x,y,w,h);p.Controls.Add(c);return c;
 }
 Label L(string s,int x,int y,int w,int h=23,float n=9,bool bold=false){
  return At(body,new Label{Text=s,Font=F(n,bold),ForeColor=navy,TextAlign=ContentAlignment.MiddleLeft},x,y,w,h);
 }
 Button B(string s,int x,int y,int w,Action action,bool primary=false){
  var b=At(body,new Button{Text=s,BackColor=primary?green:Color.White,ForeColor=primary?Color.White:navy,FlatStyle=FlatStyle.Flat,Font=F(9,true),Cursor=Cursors.Hand},x,y,w,36);
  b.FlatAppearance.BorderSize=0;b.Click+=(o,e)=>Safe(action);return b;
 }
 TextBox T(string label,string value,int x,int y,int width){
  L(label,x,y,width);return At(body,new TextBox{Text=value,Font=F(10)},x,y+24,width,28);
 }
 ComboBox C(string label,string value,int x,int y,int w,params string[] values){
  L(label,x,y,w);var c=At(body,new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Font=F(10)},x,y+23,w,30);
  c.Items.AddRange(values);c.SelectedIndex=Math.Max(0,Array.IndexOf(values,value));return c;
 }
 void Page(string title,string caption){
  loading=true;body.SuspendLayout();body.AutoScrollPosition=Point.Empty;
  while(body.Controls.Count>0)body.Controls[0].Dispose();
  L(title,24,11,480,39,19,true);L(caption,26,50,870);
 }
 void Ready(){body.ResumeLayout(true);body.AutoScrollPosition=Point.Empty;loading=false;}
 void Nav(string text,int y,Action a){
  var b=At(nav,new Button{Text="    "+text,Font=F(10,true),FlatStyle=FlatStyle.Flat,BackColor=navy,ForeColor=Color.White,TextAlign=ContentAlignment.MiddleLeft,Cursor=Cursors.Hand},0,y,185,46);
  b.FlatAppearance.BorderSize=0;b.FlatAppearance.MouseOverBackColor=green;
  b.Click+=(o,e)=>Safe(delegate{if(grid!=null&&!grid.IsDisposed&&mode!=null&&!mode.IsDisposed)ReadDraft(false);a();});
 }
 public App(bool testing){
  Text="NovaInvoice Desktop 2.1   •   Novacraft Technology";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  Font=F(9);BackColor=bg;Size=new Size(1230,830);MinimumSize=new Size(810,560);StartPosition=FormStartPosition.CenterScreen;WindowState=FormWindowState.Maximized;
  body.Dock=DockStyle.Fill;body.AutoScroll=true;Controls.Add(body);nav.Dock=DockStyle.Left;nav.Width=185;nav.BackColor=navy;Controls.Add(nav);
  At(nav,new PictureBox{Image=Icon.ToBitmap(),SizeMode=PictureBoxSizeMode.Zoom},12,20,42,42);
  At(nav,new Label{Text="NovaInvoice",ForeColor=Color.White,Font=F(14,true)},53,27,132,36);
  At(nav,new Label{Text="DESKTOP    /    2.1",ForeColor=Color.Turquoise},22,74,160,24);
  Nav("Invoice editor",126,Editor);Nav("Sales register",172,Register);Nav("Customers",218,()=>DirectoryPage(true));Nav("Products & services",264,()=>DirectoryPage(false));Nav("Business profile",330,Profile);Nav("Backup & restore",376,Backup);
  At(nav,new Label{Text="OFFLINE\nNovacraft Technology",ForeColor=Color.LightSteelBlue,Anchor=AnchorStyles.Bottom|AnchorStyles.Left},19,nav.Height-65,165,56);
  if(!testing&&File.Exists(file))db=Parse(File.ReadAllText(file));
  if(String.IsNullOrWhiteSpace(db.biz.name))Profile();else Editor();
 }
 Dictionary<string,TextBox> Fields(Party p,bool biz,int y){
  var map=new Dictionary<string,TextBox>();
  string[] keys=biz?new[]{"name","phone","email","gst","state","pin","address","bank","upi","terms"}:new[]{"name","phone","email","gst","state","pin","address","ship"};
  string[] labels={"Name","Mobile / phone","Email","GSTIN","State and code","PIN code","Billing address",biz?"Bank, account and IFSC":"Shipping address","UPI ID","Default terms"};
  for(int i=0;i<keys.Length;i++){
   string k=keys[i];int cols=biz?2:4,w=biz?366:232;
   map[k]=T(labels[i],(string)typeof(Party).GetField(k).GetValue(p),25+i%cols*w,y+i/cols*57,w-12);
  }
  return map;
 }
 Party Read(Dictionary<string,TextBox> map){
  var p=new Party();foreach(var kv in map)typeof(Party).GetField(kv.Key).SetValue(p,kv.Value.Text.Trim());return p;
 }
 void Profile(){
  Page("Business profile","Your details and logo are saved on this PC. Issued invoices keep their original details.");
  var fields=Fields(db.biz,true,92);logo=db.biz.logo;
  var pic=At(body,new PictureBox{BackColor=Color.White,Image=Decode(logo),SizeMode=PictureBoxSizeMode.Zoom},26,404,145,112);
  B("Choose logo",188,414,150,delegate{
   using(var d=new OpenFileDialog{Filter="Logo image|*.png;*.jpg;*.jpeg;*.bmp"}){
    if(d.ShowDialog()!=DialogResult.OK)return;
    using(var img=Image.FromFile(d.FileName))
    using(var ms=new MemoryStream()){
     double scale=Math.Min(1,300d/Math.Max(img.Width,img.Height));
     using(var small=new Bitmap(img,Math.Max(1,(int)(img.Width*scale)),Math.Max(1,(int)(img.Height*scale))))small.Save(ms,System.Drawing.Imaging.ImageFormat.Png);
     logo="data:image/png;base64,"+Convert.ToBase64String(ms.ToArray());pic.Image=Decode(logo);
    }
   }
  });
  B("Remove logo",188,462,150,delegate{logo="";pic.Image=null;});
  B("Save business profile",25,554,218,delegate{
   Party p=Read(fields);if(p.name=="")throw new Exception("Business name is required.");p.logo=logo;
   var next=Clone(db);next.biz=p;Commit(next);
   if(draft!=null&&!db.bills.Any(b=>b.no==draft.no))draft.biz=Clone(p);
   Editor();
  },true);
  Ready();
 }
 DataGridView Table(int y,int h,bool edit,params string[] names){
  var g=At(body,new DataGridView{BackgroundColor=Color.White,BorderStyle=BorderStyle.None,AllowUserToAddRows=false,AllowUserToDeleteRows=false,ReadOnly=!edit,RowHeadersVisible=false,MultiSelect=false,SelectionMode=edit?DataGridViewSelectionMode.CellSelect:DataGridViewSelectionMode.FullRowSelect,EnableHeadersVisualStyles=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill},25,y,917,h);
  g.ColumnHeadersDefaultCellStyle.BackColor=navy;g.ColumnHeadersDefaultCellStyle.ForeColor=Color.White;g.ColumnHeadersHeight=34;g.RowTemplate.Height=32;g.AlternatingRowsDefaultCellStyle.BackColor=Color.AliceBlue;
  foreach(var n in names){int i=g.Columns.Add("c"+g.Columns.Count,n);g.Columns[i].SortMode=DataGridViewColumnSortMode.NotSortable;}
  g.Columns[0].FillWeight=225;return g;
 }
 Bill NewBill(){return new Bill{no=db.Next(),biz=Clone(db.biz),notes=db.biz.terms};}
 void Row(Item i){grid.Rows.Add(i.title,i.hsn,i.unit,i.qty,i.rate,i.disc,i.tax,M(i.Amount(draft.mode)));}
 static decimal Num(object value){
  string s=Convert.ToString(value).Trim();if(s=="")return 0;
  decimal n;if(!decimal.TryParse(s,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out n)||n>1000000000)throw new Exception("Use positive numbers with a decimal point.");return n;
 }
 void ReadDraft(bool strict){
  if(loading)return;
  grid.EndEdit();draft.buyer=Read(customer);draft.date=issue.Value.ToString("yyyy-MM-dd");draft.due=due.Checked?due.Value.ToString("yyyy-MM-dd"):"";
  draft.@ref=reference.Text;draft.place=place.Text;draft.notes=notes.Text;draft.method=method.Text;draft.mode=mode.Text;draft.split=split.Text;
  draft.paid=Item.R(Num(paid.Text));draft.extra=Item.R(Num(extra.Text));
  var rows=new List<Item>();
  foreach(DataGridViewRow r in grid.Rows){
   var c=r.Cells;string title=Convert.ToString(c[0].Value).Trim();
   if(title==""&&Num(c[4].Value)==0){c[7].Value="";continue;}
   var i=new Item{title=title,hsn=Convert.ToString(c[1].Value),unit=Convert.ToString(c[2].Value),qty=Num(c[3].Value),rate=Item.R(Num(c[4].Value)),disc=Num(c[5].Value),tax=Num(c[6].Value)};
   if(strict&&(i.title==""||i.qty<=0||i.disc>100||i.tax>100))throw new Exception("Check item name, quantity, discount and GST.");
   rows.Add(i);c[7].Value=M(i.Amount(draft.mode));
  }
  draft.lines=rows;
  if(strict&&(rows.Count==0||draft.buyer.name==""||draft.Due()<0||due.Checked&&due.Value.Date<issue.Value.Date))throw new Exception("Check customer, items, amount received and due date.");
  summary.Text="Base   "+M(draft.Base())+"      GST   "+M(draft.Tax())+"      Total   "+M(draft.Total())+"      Balance   "+M(draft.Due());
 }
 bool updating;
 void Recalc(){
  if(loading||updating)return;updating=true;
  try{ReadDraft(false);}catch(Exception e){summary.Text=e.Message;}finally{updating=false;}
 }
 DateTimePicker DateBox(string label,string value,int x){
  L(label,x,78,150);DateTime dt;
  var d=At(body,new DateTimePicker{Format=DateTimePickerFormat.Short,ShowCheckBox=label=="Due date"},x,103,142,28);
  if(DateTime.TryParse(value,out dt))d.Value=dt;else d.Checked=false;return d;
 }
 void Editor(){
  if(db.biz.name==""){Profile();return;}
  if(draft==null)draft=NewBill();
  Page("Invoice  #"+draft.no,draft.biz.name+"    /    "+(db.bills.Any(x=>x.no==draft.no)?"Editing saved invoice":"New invoice"));
  B("New",524,19,82,delegate{if(Ask("Discard current edits and start a new invoice?")){draft=null;Editor();}});
  B("Preview",616,19,100,delegate{ReadDraft(true);Preview(draft,size.Text);});
  B("Save invoice",727,19,142,SaveBill,true);
  issue=DateBox("Invoice date",draft.date,25);due=DateBox("Due date",draft.due,180);
  reference=T("PO / reference",draft.@ref,335,78,166);place=T("Place of supply",draft.place,515,78,182);
  var clients=C("Saved customer","Select customer",710,78,232,new[]{"Select customer"}.Concat(db.people.Select(x=>x.name+"  "+x.phone)).ToArray());
  customer=Fields(draft.buyer,false,135);
  clients.SelectedIndexChanged+=(o,e)=>{if(clients.SelectedIndex>0)foreach(var kv in customer)kv.Value.Text=(string)typeof(Party).GetField(kv.Key).GetValue(db.people[clients.SelectedIndex-1]);};
  mode=C("GST pricing",draft.mode,25,254,140,"Exclusive","Inclusive","No GST");
  split=C("Tax type",draft.split,178,254,145,"CGST + SGST","IGST");
  var products=C("Catalogue","Select item",337,254,222,new[]{"Select item"}.Concat(db.items.Select(x=>x.title)).ToArray());
  B("+ Add item",574,269,109,delegate{
   grid.EndEdit();var i=products.SelectedIndex>0?Clone(db.items[products.SelectedIndex-1]):new Item();i.qty=1;i.disc=0;
   if(grid.Rows.Count==1&&String.IsNullOrWhiteSpace(Convert.ToString(grid[0,0].Value))&&products.SelectedIndex>0)grid.Rows.Clear();
   Row(i);grid.CurrentCell=grid[0,grid.Rows.Count-1];Recalc();
  });
  B("Remove row",695,269,112,delegate{if(grid.CurrentRow!=null)grid.Rows.RemoveAt(grid.CurrentRow.Index);if(grid.Rows.Count==0)Row(new Item());Recalc();});
  grid=Table(318,178,true,"Product / service","HSN/SAC","Unit","Qty","Rate","Disc %","GST %","Amount");
  grid.Columns[7].ReadOnly=true;grid.Columns[7].FillWeight=150;
  if(draft.lines.Count==0)Row(new Item());else foreach(var i in draft.lines)Row(i);
  extra=T("Other charges after tax",draft.extra.ToString(),25,502,166);paid=T("Received ₹",draft.paid.ToString(),205,502,148);
  method=C("Payment",draft.method,365,502,140,"Cash","UPI","Card","Bank transfer","Cheque","Credit");
  size=C("Print size",db.paper,519,502,115,"A4","A5","Letter","80mm","58mm");
  notes=T("Notes / terms",draft.notes,646,502,296);
  summary=L("",25,565,917,50,12,true);summary.BackColor=Color.FromArgb(214,242,235);
  B("Print",25,632,130,delegate{ReadDraft(true);Print(draft,size.Text);});
  B("Save PDF",165,632,130,delegate{ReadDraft(true);SavePdf(draft,size.Text);},true);
  B("Save & preview",776,632,166,delegate{var bill=draft;string paper=size.Text;SaveBill();if(draft==null)Preview(bill,paper);},true);
  grid.CellEndEdit+=(o,e)=>Recalc();mode.SelectedIndexChanged+=(o,e)=>Recalc();extra.TextChanged+=(o,e)=>Recalc();paid.TextChanged+=(o,e)=>Recalc();
  Ready();Recalc();
 }
 void SaveBill(){
  ReadDraft(true);if(db.bills.Any(b=>b.no==draft.no)&&!Ask("Replace saved invoice #"+draft.no+"?"))return;
  var next=Clone(db);next.paper=size.Text;
  next.bills.RemoveAll(x=>x.no==draft.no);next.bills.Add(Clone(draft));
  next.people.RemoveAll(x=>x.name==draft.buyer.name&&x.phone==draft.buyer.phone);next.people.Add(Clone(draft.buyer));
  foreach(var i in draft.lines){next.items.RemoveAll(x=>x.title==i.title);next.items.Add(Clone(i));}
  Commit(next);draft=null;Register();
 }
 void Register(){
  Page("Sales register","Select a bill to print, copy or update the amount received.");
  var q=T("Search by name, mobile, number or date","",25,80,340);
  var filter=C("Status","All",382,80,140,"All","Due","Paid");
  var paper=C("Paper",db.paper,540,80,120,"A4","A5","Letter","80mm","58mm");
  var g=Table(154,365,false,"Customer","Invoice","Date","GST","Total","Paid","Balance");
  var total=L("",25,526,918,44,11,true);
  Action refresh=delegate{
   g.Rows.Clear();decimal sales=0,tax=0,balance=0;
   foreach(var b in db.bills.OrderByDescending(x=>x.no)){
    if((b.no+" "+b.date+" "+b.buyer.name+" "+b.buyer.phone).IndexOf(q.Text,StringComparison.OrdinalIgnoreCase)<0||filter.Text=="Due"&&b.Due()==0||filter.Text=="Paid"&&b.Due()!=0)continue;
    g.Rows[g.Rows.Add(b.buyer.name,b.no,b.date,M(b.Tax()),M(b.Total()),M(b.paid),M(b.Due()))].Tag=b;
    sales+=b.Total();tax+=b.Tax();balance+=b.Due();
   }
   total.Text=g.Rows.Count+" invoices      Sales "+M(sales)+"      GST "+M(tax)+"      Outstanding "+M(balance);
  };
  q.TextChanged+=(o,e)=>refresh();filter.SelectedIndexChanged+=(o,e)=>refresh();refresh();
  Func<Bill> selected=delegate{if(g.CurrentRow==null)throw new Exception("Select an invoice.");return (Bill)g.CurrentRow.Tag;};
  B("Preview",25,575,105,()=>Preview(selected(),paper.Text));
  B("Print",140,575,115,()=>Print(selected(),paper.Text),true);
  B("Edit / payment",265,575,145,delegate{var b=selected();if(draft==null||Ask("Replace the open draft?")){draft=Clone(b);Editor();}});
  B("Copy bill",420,575,107,delegate{var b=Clone(selected());if(draft!=null&&!Ask("Replace the open draft?"))return;draft=NewBill();draft.lines=b.lines;draft.buyer=b.buyer;draft.mode=b.mode;draft.split=b.split;draft.place=b.place;Editor();});
  B("Save PDF",670,575,115,()=>SavePdf(selected(),paper.Text),true);
  B("Export CSV",538,575,121,()=>Export(g));
  B("+ New invoice",775,22,150,delegate{if(draft==null||Ask("Discard the open draft?")){draft=null;Editor();}},true);
  Ready();
 }
 static string Csv(object v){
  string s=Convert.ToString(v);if("=+-@".Any(c=>s.TrimStart().StartsWith(c.ToString())))s="'"+s;
  return "\""+s.Replace("\"","\"\"")+"\"";
 }
 void Export(DataGridView g){
  using(var d=new SaveFileDialog{Filter="CSV|*.csv",FileName="Sales-"+DateTime.Today.ToString("yyyyMMdd")+".csv"}){
   if(d.ShowDialog()!=DialogResult.OK)return;
   using(var w=new StreamWriter(d.FileName,false,new UTF8Encoding(true))){
    w.WriteLine("Number,Date,Customer,Phone,GSTIN,Base,GST,Total,Paid,Balance");
    foreach(DataGridViewRow r in g.Rows){var b=(Bill)r.Tag;w.WriteLine(String.Join(",",new object[]{b.no,b.date,b.buyer.name,b.buyer.phone,b.buyer.gst,b.Base(),b.Tax(),b.Total(),b.paid,b.Due()}.Select(Csv)));}
   }
  }
 }
 void DirectoryPage(bool people){
  Page(people?"Customers":"Products & services","Entries are saved when you issue an invoice. Select them in the invoice editor.");
  var search=T("Search","",25,87,370);
  var g=Table(157,410,false,people?new[]{"Name","Phone","GSTIN","Email","Address"}:new[]{"Product","HSN / SAC","Unit","Rate","GST %"});
  if(people){foreach(var c in db.people)g.Rows.Add(c.name,c.phone,c.gst,c.email,c.address);}
  else foreach(var i in db.items)g.Rows.Add(i.title,i.hsn,i.unit,M(i.rate),i.tax);
  search.TextChanged+=(o,e)=>{g.CurrentCell=null;foreach(DataGridViewRow r in g.Rows)r.Visible=r.Cells.Cast<DataGridViewCell>().Any(c=>Convert.ToString(c.Value).IndexOf(search.Text,StringComparison.OrdinalIgnoreCase)>=0);};
  Ready();
 }
 void Backup(){
  Page("Backup & restore","Your records are kept on this computer. Copy backups to a separate drive regularly.");
  L(db.bills.Count+" invoices    •    "+db.people.Count+" customers    •    "+db.items.Count+" products",25,109,870,42,13,true);
  L(file,25,169,900,50);
  B("Save backup",25,239,185,delegate{
   using(var d=new SaveFileDialog{Filter="NovaInvoice backup|*.json",FileName="NovaInvoice-"+DateTime.Now.ToString("yyyyMMdd-HHmm")+".json"}){
    if(d.ShowDialog()!=DialogResult.OK)return;
    if(String.Equals(file,d.FileName,StringComparison.OrdinalIgnoreCase))throw new Exception("Choose a separate location.");
    Write(db,d.FileName);Info("Backup saved.");
   }
  },true);
  B("Restore / import v1",229,239,205,delegate{
   using(var d=new OpenFileDialog{Filter="NovaInvoice backup|*.json"}){
    if(d.ShowDialog()!=DialogResult.OK)return;
    var data=Parse(File.ReadAllText(d.FileName));
    if(!Ask("Replace current records and draft with "+data.bills.Count+" invoices for "+data.biz.name+"? A local copy will be saved first."))return;
    Write(db,Path.Combine(folder,"Before-restore-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".json"));Commit(data);draft=null;Editor();
   }
  });
  L("To migrate from version 1, export its JSON backup and select Restore / import v1 here.\nBackups contain customer details. Keep them private. Uninstalling retains your data.",25,310,870,82,10);
  Ready();
 }
 // Print and PDF share a 300 dpi surface. The layout uses a 756-unit content grid.
 class Sheet {
  Graphics g; Bill b; int next,number; float k,H;
  Color ink=Color.FromArgb(21,44,68),accent=Color.FromArgb(0,111,101),muted=Color.FromArgb(66,88,106),
   pale=Color.FromArgb(240,245,249),mint=Color.FromArgb(225,245,241),edge=Color.FromArgb(183,199,211);
  public Sheet(Bill bill){b=bill;}
  static string Join(params string[] parts){return String.Join("   •   ",parts.Where(x=>!String.IsNullOrWhiteSpace(x)));}
  static string Date(string s){DateTime dt;return DateTime.TryParse(s,out dt)?dt.ToString("dd MMM yyyy"):s;}
  Font FontAt(float n,bool strong){return new Font("Segoe UI",n*k,strong?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);}
  float Measure(string s,float w,float n,bool strong=false){
   if(String.IsNullOrWhiteSpace(s))return 0;
   using(var f=FontAt(n,strong))return (float)Math.Ceiling(g.MeasureString(s,f,(int)(w*k)).Height/k)+2;
  }
  void Txt(string s,float x,float y,float w,float h,float n,Color color,bool strong=false,int align=0){
   if(String.IsNullOrWhiteSpace(s))return;
   using(var brush=new SolidBrush(color))
   using(var fmt=new StringFormat{Alignment=(StringAlignment)align,LineAlignment=StringAlignment.Center})
   using(var f=FontAt(n,strong))g.DrawString(s,f,brush,new RectangleF(x*k,y*k,w*k,h*k),fmt);
  }
  void Rect(float x,float y,float w,float h,Color color){
   using(var brush=new SolidBrush(color))g.FillRectangle(brush,x*k,y*k,w*k,h*k);
  }
  void Box(float x,float y,float w,float h){
   using(var pen=new Pen(edge,k*.8f))g.DrawRectangle(pen,x*k,y*k,w*k,h*k);
  }
  string[] Cells(Item i,int pos){
   return new[]{(pos+1).ToString(),i.title,i.hsn,i.qty.ToString("0.###")+" "+i.unit,M(i.rate),i.disc.ToString("0.##")+"%",b.mode=="No GST"?"—":i.tax.ToString("0.##")+"%\n"+M(i.Tax(b.mode)),M(i.Amount(b.mode))};
  }
  float[] widths={36,192,79,78,109,62,85,115};
  int[] align={1,0,1,1,2,2,2,2};
  string[] headings={"#","Item / service","HSN / SAC","Qty","Rate","Disc.","GST","Amount"};
  public bool Draw(Graphics canvas,float width,float height){
   g=canvas;k=width/756f;H=height/k;number++;
   g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
   Party p=b.biz,c=b.buyer;
   string business=String.Join("\n",new[]{Join(p.address,p.state,p.pin),Join(p.phone,p.email),String.IsNullOrWhiteSpace(p.gst)?"":"GSTIN  "+p.gst}.Where(x=>!String.IsNullOrWhiteSpace(x)));
   string contact=String.Join("\n",new[]{Join(c.address,c.state,c.pin),Join(c.phone,c.email),String.IsNullOrWhiteSpace(c.gst)?"":"GSTIN  "+c.gst}.Where(x=>!String.IsNullOrWhiteSpace(x)));
   string shipping=String.IsNullOrWhiteSpace(c.ship)?(String.IsNullOrWhiteSpace(c.address)?"Same as billing address":Join(c.address,c.state,c.pin)):c.ship;
   float lx=String.IsNullOrEmpty(p.logo)?15:113;
   var totals=new List<KeyValuePair<string,string>>();
   Action<string,decimal> add=(name,n)=>totals.Add(new KeyValuePair<string,string>(name,M(n)));
   add("Subtotal",b.lines.Sum(i=>i.Gross()));
   decimal discount=b.lines.Sum(i=>i.Discount());
   if(discount>0)add("Discount",-discount);
   if(b.mode!="No GST"){
    add("Taxable value",b.Base());
    if(b.split=="IGST")add("IGST",b.Tax());
    else{decimal half=Decimal.Floor(b.Tax()*50)/100;add("CGST",half);add("SGST",b.Tax()-half);}
   }
   if(b.extra!=0)add("Other charges",b.extra);
   add("Grand total",b.Total());add("Received",b.paid);add("Balance due",b.Due());
   string pay=String.Join("\n",new[]{b.method,p.bank,String.IsNullOrWhiteSpace(p.upi)?"":"UPI  "+p.upi}.Where(x=>!String.IsNullOrWhiteSpace(x)));
   string terms=b.notes??"";
   float titleH=Measure(p.name,530-lx,24,true),top=Math.Max(114,36+titleH+Measure(business,530-lx,13));
   float metaH=Math.Max(62,39+new[]{Date(b.date),Date(b.due),b.@ref,b.place}.Max(x=>Measure(x,162,14,true)));
   float addrH=Math.Max(132,53+Math.Max(Measure(c.name,348,17,true)+Measure(contact,348,13),Measure(shipping,348,14)));
   float table=top+metaH+addrH+34;
   float summaryH=Math.Max(34+totals.Count*27,55+Measure(pay,389,14)+(terms.Length==0?0:32+Measure(terms,389,13)));
   float end=H-127-summaryH;
   if(end-table<36)throw new Exception("Shorten the address or notes to leave room for invoice items.");
   float font=14,pad=16;var heights=new List<float>();
   for(int level=0;level<=6;level++){
    font=14-level*.5f;pad=16-level*2;
    heights.Clear();float used=0;
    for(int j=next;j<b.lines.Count;j++){
     string[] row=Cells(b.lines[j],j);float max=0;
     for(int z=0;z<8;z++)max=Math.Max(max,Measure(row[z],widths[z]-12,font,z==7));
     heights.Add(max+pad);used+=max+pad;
     if(used>end-table)break;
    }
    if(used<=end-table)break;
   }
   int take=0;float allocated=0;
   foreach(float h in heights){if(allocated+h>end-table)break;allocated+=h;take++;}
   if(take==0)throw new Exception("An item is too tall for this page. Shorten the description.");
   bool more=next+take<b.lines.Count;
   if(more){
    end=H-64;
    while(next+take<b.lines.Count){
     var row=Cells(b.lines[next+take],next+take);float max=0;
     for(int z=0;z<8;z++)max=Math.Max(max,Measure(row[z],widths[z]-12,font,z==7));
     if(allocated+max+pad>end-table||next+take+1==b.lines.Count)break;
     if(take<heights.Count)heights[take]=max+pad;else heights.Add(max+pad);
     allocated+=max+pad;take++;
    }
   }
   Rect(0,0,756,5,accent);
   using(var image=Decode(p.logo)){
    if(image!=null){
     float r=Math.Min(86f/image.Width,86f/image.Height);
     g.DrawImage(image,(13+(86-image.Width*r)/2)*k,(top-image.Height*r)*k/2,image.Width*r*k,image.Height*r*k);
    }
   }
   Txt(p.name,lx,15,530-lx,titleH,24,ink,true);
   Txt(business,lx,18+titleH,530-lx,top-titleH-26,13,muted);
   Txt(b.mode=="No GST"?"INVOICE":"TAX INVOICE",530,top/2-36,211,36,27,accent,true,2);
   Txt("# "+b.no,530,top/2+2,211,30,20,ink,true,2);
   Rect(0,top,756,metaH,pale);
   string[] labels={"INVOICE DATE","DUE DATE","REFERENCE","PLACE OF SUPPLY"};
   string[] vals={Date(b.date),Date(b.due),b.@ref,b.place};
   for(int j=0;j<4;j++){
    float x=189*j+13;
    Txt(labels[j],x,top+8,162,19,11,muted,true);
    Txt(String.IsNullOrWhiteSpace(vals[j])?"—":vals[j],x,top+26,162,metaH-32,14,ink,true);
    if(j>0)Rect(x-13,top+12,1,metaH-24,edge);
   }
   float y=top+metaH;
   Txt("BILL TO",14,y+12,350,20,12,accent,true);
   float cn=Measure(c.name,348,17,true);
   Txt(c.name,14,y+34,348,cn,17,ink,true);
   Txt(contact,14,y+36+cn,348,Measure(contact,348,13),13,muted);
   Rect(378,y+16,1,addrH-32,edge);
   Txt("SHIP TO",393,y+12,348,20,12,accent,true);
   Txt(shipping,393,y+34,348,Measure(shipping,348,14),14,ink);
   Rect(0,table-34,756,34,ink);
   float col=0;
   for(int j=0;j<8;j++){
    Txt(headings[j],col+4,table-34,widths[j]-8,34,12,Color.White,true,align[j]);
    col+=widths[j];
   }
   float fill=Math.Min(20,(end-table-allocated)/take);
   y=table;
   for(int j=0;j<take;j++){
    var cell=Cells(b.lines[next+j],next+j);float h=heights[j]+fill;
    if(j%2==1)Rect(0,y,756,h,Color.FromArgb(248,250,252));
    col=0;
    for(int z=0;z<8;z++){
     Txt(cell[z],col+6,y,widths[z]-12,h,font,ink,z==7,align[z]);col+=widths[z];
    }
    y+=h;Rect(0,y,756,.8f,edge);
   }
   while(y+47<end){y+=47;Rect(0,y,756,.6f,pale);}
   col=0;
   for(int j=0;j<7;j++){col+=widths[j];Rect(col,table,.8f,end-table,edge);}
   Box(0,table,756,end-table);next+=take;
   if(more)Txt("Continued on page "+(number+1),15,end+4,725,30,14,ink,true,2);
   else{
    float sy=end+14;
    Txt("PAYMENT DETAILS",14,sy,386,20,12,accent,true);
    float ph=Measure(pay,389,14);
    Txt(pay,14,sy+22,389,ph,14,ink);
    if(terms.Length>0){
     Txt("NOTES & TERMS",14,sy+ph+32,389,19,12,accent,true);
     Txt(terms,14,sy+ph+53,389,Measure(terms,389,13),13,muted);
    }
    float ty=sy;
    foreach(var t in totals){
     bool grand=t.Key=="Grand total",balance=t.Key=="Balance due";
     Color color=grand?Color.White:balance?accent:ink;
     if(grand||balance)Rect(422,ty,334,27,grand?ink:mint);
     Txt(t.Key,433,ty,140,27,14,color,grand||balance);
     Txt(t.Value,568,ty,178,27,grand?16:14,color,true,2);ty+=27;
    }
    Rect(0,H-119,756,.9f,edge);
    Txt("Thank you for your business.",14,H-101,371,62,17,ink,true);
    Rect(507,H-59,232,1,muted);
    Txt("Authorised signatory",507,H-58,232,26,12,muted,true,1);
   }
   Rect(0,H-28,756,1,accent);
   Txt("Invoice #"+b.no+"    /    "+(b.mode=="No GST"?"No GST":"GST "+b.mode.ToLowerInvariant()),5,H-27,610,27,11,muted);
   Txt("Page "+number,620,H-27,130,27,11,muted,true,2);
   return more;
  }
 }
 static void Dimensions(string paper,Bill b,out int w,out int h,out int m){
  w=827;h=1169;m=35;
  if(paper=="A5"){w=583;h=827;}if(paper=="Letter"){w=850;h=1100;}
  if(paper.EndsWith("mm")){w=paper=="58mm"?228:315;h=Math.Min(12000,650+b.lines.Count*100);m=14;}
 }
 static Bitmap Raster(Sheet sheet,int w,int h,out bool more){
  var bmp=new Bitmap(w*3,h*3,System.Drawing.Imaging.PixelFormat.Format24bppRgb);
  try{using(var g=Graphics.FromImage(bmp)){g.Clear(Color.White);more=sheet.Draw(g,w*3,h*3);}return bmp;}
  catch{bmp.Dispose();throw;}
 }
 static string Pt(int n){return (n*.72).ToString("0.##",CultureInfo.InvariantCulture);}
 static int ExportPdf(Bill b,string paper,string path){
  int w,h,m;Dimensions(paper,b,out w,out h,out m);
  var sheet=new Sheet(b);var roll=new Renderer(b,true);
  int pages=0;bool more=true;
  string tmp=path+"."+Guid.NewGuid()+".tmp";
  try{
   using(var stream=File.Create(tmp)){
    var offsets=new Dictionary<int,long>();
    Action<string> write=s=>{var bytes=Encoding.ASCII.GetBytes(s);stream.Write(bytes,0,bytes.Length);};
    Action<int> start=n=>{offsets[n]=stream.Position;write(n+" 0 obj\n");};
    write("%PDF-1.4\n");start(1);write("<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
    while(more){
     int id=3+pages*3;pages++;
     if(pages>b.lines.Count+15)throw new Exception("Unable to paginate the invoice.");
     bool thermal=paper.EndsWith("mm");
     using(var image=thermal?new Bitmap(w-2*m,h-2*m):Raster(sheet,w-2*m,h-2*m,out more)){
      if(thermal){using(var g=Graphics.FromImage(image)){g.Clear(Color.White);more=roll.Draw(g,image.Width,image.Height);}}
      start(id);
      write("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 "+Pt(w)+" "+Pt(h)+"] /Resources << /XObject << /Im "+(id+1)+" 0 R >> >> /Contents "+(id+2)+" 0 R >>\nendobj\n");
      using(var ms=new MemoryStream()){
       var codec=System.Drawing.Imaging.ImageCodecInfo.GetImageEncoders().First(x=>x.MimeType=="image/jpeg");
       using(var settings=new System.Drawing.Imaging.EncoderParameters(1)){
        settings.Param[0]=new System.Drawing.Imaging.EncoderParameter(System.Drawing.Imaging.Encoder.Quality,95L);
        image.Save(ms,codec,settings);
       }
       start(id+1);write("<< /Type /XObject /Subtype /Image /Width "+image.Width+" /Height "+image.Height+" /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length "+ms.Length+" >>\nstream\n");
       ms.WriteTo(stream);write("\nendstream\nendobj\n");
      }
      string content="q "+Pt(w-2*m)+" 0 0 "+Pt(h-2*m)+" "+Pt(m)+" "+Pt(m)+" cm /Im Do Q\n";
      start(id+2);write("<< /Length "+content.Length+" >>\nstream\n"+content+"endstream\nendobj\n");
     }
    }
    start(2);write("<< /Type /Pages /Count "+pages+" /Kids ["+String.Join(" ",Enumerable.Range(0,pages).Select(i=>(3+3*i)+" 0 R"))+"] >>\nendobj\n");
    long pos=stream.Position;write("xref\n0 "+(offsets.Count+1)+"\n0000000000 65535 f \n");
    for(int i=1;i<=offsets.Count;i++)write(offsets[i].ToString("D10")+" 00000 n \n");
    write("trailer\n<< /Size "+(offsets.Count+1)+" /Root 1 0 R >>\nstartxref\n"+pos+"\n%%EOF\n");
   }
   if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
   return pages;
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 void SavePdf(Bill b,string paper){
  using(var d=new SaveFileDialog{Filter="PDF document|*.pdf",FileName="Invoice-"+b.no+".pdf",DefaultExt="pdf",AddExtension=true}){
   if(d.ShowDialog(this)!=DialogResult.OK)return;
   int pages=ExportPdf(b,paper,d.FileName);Info("PDF saved  •  "+pages+" page(s)\n"+d.FileName);
  }
 }
 class Renderer {
  Bill bill;bool roll;int index,page;List<Tuple<string,float,bool>> rows;
  public Renderer(Bill b,bool thermal){bill=b;roll=thermal;}
  public void Reset(){index=page=0;}
  void Line(string s,float n,bool strong=false){if(!String.IsNullOrWhiteSpace(s))rows.Add(Tuple.Create(s,n,strong));}
  public bool Draw(Graphics g,float width,float height){
   page++;var b=bill;var p=b.biz;rows=new List<Tuple<string,float,bool>>();
   Line(p.name,16,true);Line(p.Details(),10);
   Line((b.mode=="No GST"?"INVOICE":"TAX INVOICE")+"   #"+b.no+"     "+b.date+"     •     "+page,13,true);
   Line((b.due==""?"":"Due "+b.due+"   ")+(b.@ref==""?"":"Ref "+b.@ref+"   ")+(b.place==""?"":"Supply "+b.place),10);
   Line("Bill to   "+b.buyer.name,11,true);Line(b.buyer.Details(),10);
   int header=rows.Count;
   foreach(var i in b.lines){
    string label=i.title+(String.IsNullOrEmpty(i.hsn)?"":"   ["+i.hsn+"]");
    string detail=i.qty.ToString("0.###")+" "+i.unit+" × "+M(i.rate)+(i.disc>0?"   −"+i.disc+"%":"")+(b.mode=="No GST"?"":"    GST "+i.tax+"%  "+M(i.Tax(b.mode)));
    Line(label+(roll?"\n":"     ")+detail+(roll?"\n":"      ")+"= "+M(i.Amount(b.mode)),10);
   }
   int footer=rows.Count;
   Line(b.mode+"   •   Discount "+M(b.lines.Sum(i=>i.Discount()))+"    Base "+M(b.Base()),10);
   Line(b.TaxText()+(b.extra>0?"    Other charges "+M(b.extra):""),10);
   Line("TOTAL   "+M(b.Total()),14,true);
   Line("Received ("+b.method+") "+M(b.paid)+"    Balance "+M(b.Due()),11,true);
   Line(p.bank,10);Line(p.upi==""?"":"UPI   "+p.upi,10);Line(b.notes,10);Line("Authorised signatory",10,true);
   using(var logo=Decode(p.logo)){
    float fs=roll?.76f:1f;
    float[] heights=new float[rows.Count];
    float logoW=logo==null?0:Math.Min(84,width*.25f);
    for(;;){
     for(int j=0;j<rows.Count;j++){
      var row=rows[j];using(var f=F(row.Item2*fs,row.Item3)){
       heights[j]=(float)Math.Ceiling(g.MeasureString(row.Item1,f,(int)(width-(j==0?logoW:0)-3)).Height)+5;
       if(j==0&&logo!=null)heights[j]=Math.Max(heights[j],logoW*.7f+5);
      }
     }
     if(roll||heights.Sum()<=height-8||fs<=.76f)break;fs-=.05f;
    }
    if(logo!=null){float k=Math.Min(logoW/logo.Width,logoW*.7f/logo.Height);g.DrawImage(logo,width-logoW,0,logo.Width*k,logo.Height*k);}
    float y=0;
    for(int j=0;j<rows.Count;j++){
     if(j>=header&&j<header+index)continue;
     if(j>=header&&y+heights[j]>height-3){
      if(j==header+index&&y<=heights.Take(header).Sum()+1)throw new Exception("Content is too tall. Select a larger paper size or shorten the description.");
      return true;
     }
     var row=rows[j];using(var f=F(row.Item2*fs,row.Item3)){
      g.DrawString(row.Item1,f,j==footer+2?Brushes.Teal:Brushes.Black,new RectangleF(0,y,width-(j==0?logoW:0),heights[j]));
     }
     y+=heights[j];if(j>=header)index++;
     if(j>=header-1&&j<footer)g.DrawLine(Pens.LightGray,0,y-2,width,y-2);
    }
   }
   return false;
  }
 }
 static void SetPaper(PrintDocument d,string paper,Bill b){
  int w,h,m;Dimensions(paper,b,out w,out h,out m);
  var ps=d.PrinterSettings.PaperSizes.Cast<PaperSize>().FirstOrDefault(x=>Math.Abs(x.Width-w)<3&&Math.Abs(x.Height-h)<4);
  d.DefaultPageSettings.PaperSize=ps??new PaperSize(paper,w,h);d.DefaultPageSettings.Margins=new Margins(m,m,m,m);d.DefaultPageSettings.Landscape=false;
 }
 static PrintDocument Document(Bill b,string paper){
  var d=new PrintDocument{DocumentName="NovaInvoice-"+b.no,OriginAtMargins=true};
  var renderer=new Renderer(b,true);Sheet sheet=null;
  d.BeginPrint+=(o,e)=>{renderer.Reset();sheet=new Sheet(b);};
  d.PrintPage+=(o,e)=>{
   int w=e.MarginBounds.Width,h=e.MarginBounds.Height;
   if(paper.EndsWith("mm"))e.HasMorePages=renderer.Draw(e.Graphics,w,h);
   else{
    bool more;
    using(var image=Raster(sheet,w,h,out more)){
     e.Graphics.DrawImage(image,new Rectangle(0,0,w,h));e.HasMorePages=more;
    }
   }
  };
  SetPaper(d,paper,b);return d;
 }
 void Preview(Bill b,string paper){
  using(var d=Document(b,paper))
  using(var v=new PrintPreviewDialog{Document=d,WindowState=FormWindowState.Maximized,UseAntiAlias=true,Icon=Icon}){v.PrintPreviewControl.AutoZoom=true;v.ShowDialog(this);}
 }
 void Print(Bill b,string paper){
  using(var d=Document(b,paper))
  using(var v=new PrintDialog{Document=d,UseEXDialog=true,AllowSomePages=false}){
   if(v.ShowDialog(this)==DialogResult.OK){SetPaper(d,paper,b);d.Print();}
  }
 }
 static void Check(bool ok){if(!ok)throw new Exception("Test assertion failed");}
 static void Test(){
  using(var a=new App(true)){
   a.db.biz.name="Nova Test";a.Editor();a.customer["name"].Text="Customer";a.grid[0,0].Value="Repair";a.grid[4,0].Value="118";a.grid[6,0].Value="18";a.mode.SelectedIndex=1;a.ReadDraft(true);
   Bill b=a.draft;Check(b.no==101&&b.Base()==100&&b.Tax()==18&&b.Total()==118);
   b.mode="Exclusive";Check(b.Total()==139.24m);b.mode="No GST";Check(b.Total()==118);
   b.mode="Inclusive";a.db.bills.Add(Clone(b));Check(a.db.Next()==102);
   string tmp=Path.GetTempFileName();try{Write(a.db,tmp);Write(a.db,tmp);Check(Parse(File.ReadAllText(tmp)).bills[0].Total()==118);}finally{File.Delete(tmp);File.Delete(tmp+".previous");}
   a.Register();a.DirectoryPage(true);a.DirectoryPage(false);a.Backup();
   var sample=new Bill{no=101,date="2026-12-17",due="2026-12-19",mode="No GST",paid=1000,place="Rajasthan",@ref="PO-1024",notes="Please quote the invoice number when making a payment."};
   sample.biz.name="Novacraft Technology";sample.biz.address="Jaipur";sample.biz.state="Rajasthan";sample.biz.email="billing@example.com";
   sample.buyer.name="Sample Customer";sample.buyer.address="Malviya Nagar, Jaipur";sample.buyer.state="Rajasthan";sample.buyer.pin="302017";
   using(var icon=new Icon("Nova.ico"))using(var bitmap=icon.ToBitmap())using(var buffer=new MemoryStream()){
    bitmap.Save(buffer,System.Drawing.Imaging.ImageFormat.Png);sample.biz.logo="data:image/png;base64,"+Convert.ToBase64String(buffer.ToArray());
   }
   sample.lines.Add(new Item{title="Wireless keyboard",hsn="8471",qty=2,rate=1500,disc=2});
   sample.lines.Add(new Item{title="USB-C docking station",hsn="8471",qty=2,rate=3000,disc=2});
   sample.lines.Add(new Item{title="External SSD",hsn="8523",qty=2,rate=5000,disc=2});
   Check(sample.Total()==18620&&sample.Due()==17620);
   Check(ExportPdf(sample,"A4","Sample-Invoice.pdf")==1);
   sample.mode="Exclusive";foreach(var item in sample.lines)item.tax=18;
   foreach(string format in new[]{"A5","Letter","A4"}){
    string path=Path.GetTempFileName();try{Check(ExportPdf(sample,format,path)==1);}finally{File.Delete(path);}
   }
   for(int i=0;i<65;i++)sample.lines.Add(Clone(sample.lines[0]));
   var sheets=new Sheet(sample);
   int count=0;bool again=true;while(again){using(var bitmap=Raster(sheets,757,1099,out again)){count++;Check(count<15);}}Check(count>1);
   using(var bmp=new Bitmap(1200,1600))using(var g=Graphics.FromImage(bmp)){
    g.PageUnit=GraphicsUnit.Pixel;
    foreach(int w in new[]{757,513,780,287,200}){
     var r=new Renderer(b,w<300);Check(!r.Draw(g,w,w==513?757:1099));
    }
    for(int i=0;i<120;i++)b.lines.Add(Clone(b.lines[0]));
    var multi=new Renderer(b,false);int pages=1;while(multi.Draw(g,757,1099)){pages++;Check(pages<25);}Check(pages>1);
   }
  }
 }
 [STAThread] public static int Main(string[] args){
  bool test=args.Contains("--test");
  try{
   CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("en-IN");
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
   if(test){Test();File.WriteAllText("test.log","Desktop UI, GST, storage, 5 layouts and pagination passed.");return 0;}
   bool first;using(var mutex=new Mutex(true,"Local\\NovacraftInvoiceDesktopV2",out first)){
    if(!first){Info("NovaInvoice Desktop is already running.");return 0;}
    Application.Run(new App(false));
   }
   return 0;
  }catch(Exception ex){if(test)File.WriteAllText("test.log",ex.ToString());else Info(ex.Message);return 1;}
 }
}
