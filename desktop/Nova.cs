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
  Text="NovaInvoice Desktop 2.0   •   Novacraft Technology";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  Font=F(9);BackColor=bg;Size=new Size(1230,830);MinimumSize=new Size(810,560);StartPosition=FormStartPosition.CenterScreen;WindowState=FormWindowState.Maximized;
  body.Dock=DockStyle.Fill;body.AutoScroll=true;Controls.Add(body);nav.Dock=DockStyle.Left;nav.Width=185;nav.BackColor=navy;Controls.Add(nav);
  At(nav,new PictureBox{Image=Icon.ToBitmap(),SizeMode=PictureBoxSizeMode.Zoom},12,20,42,42);
  At(nav,new Label{Text="NovaInvoice",ForeColor=Color.White,Font=F(14,true)},53,27,132,36);
  At(nav,new Label{Text="DESKTOP    /    2.0",ForeColor=Color.Turquoise},22,74,160,24);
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
  B("Print / PDF",25,632,130,delegate{ReadDraft(true);Print(draft,size.Text);});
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
  B("Print / PDF",140,575,115,()=>Print(selected(),paper.Text),true);
  B("Edit / payment",265,575,145,delegate{var b=selected();if(draft==null||Ask("Replace the open draft?")){draft=Clone(b);Editor();}});
  B("Copy bill",420,575,107,delegate{var b=Clone(selected());if(draft!=null&&!Ask("Replace the open draft?"))return;draft=NewBill();draft.lines=b.lines;draft.buyer=b.buyer;draft.mode=b.mode;draft.split=b.split;draft.place=b.place;Editor();});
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
  int w=827,h=1169,m=35;
  if(paper=="A5"){w=583;h=827;}if(paper=="Letter"){w=850;h=1100;}
  if(paper.EndsWith("mm")){w=paper=="58mm"?228:315;h=Math.Min(12000,650+b.lines.Count*100);m=14;}
  var ps=d.PrinterSettings.PaperSizes.Cast<PaperSize>().FirstOrDefault(x=>Math.Abs(x.Width-w)<3&&Math.Abs(x.Height-h)<4);
  d.DefaultPageSettings.PaperSize=ps??new PaperSize(paper,w,h);d.DefaultPageSettings.Margins=new Margins(m,m,m,m);d.DefaultPageSettings.Landscape=false;
 }
 static PrintDocument Document(Bill b,string paper){
  var d=new PrintDocument{DocumentName="NovaInvoice-"+b.no,OriginAtMargins=true};
  var renderer=new Renderer(b,paper.EndsWith("mm"));
  d.BeginPrint+=(o,e)=>renderer.Reset();
  d.PrintPage+=(o,e)=>{e.HasMorePages=renderer.Draw(e.Graphics,e.MarginBounds.Width,e.MarginBounds.Height);};
  SetPaper(d,paper,b);return d;
 }
 void Preview(Bill b,string paper){
  using(var d=Document(b,paper))
  using(var v=new PrintPreviewDialog{Document=d,Width=1040,Height=780,UseAntiAlias=true,Icon=Icon})v.ShowDialog(this);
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
