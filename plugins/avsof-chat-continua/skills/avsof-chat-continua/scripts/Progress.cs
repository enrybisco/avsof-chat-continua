using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using System.Diagnostics;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

public sealed class Barra : Window {
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll", EntryPoint="GetAsyncKeyState")] static extern short MouseButtonState(int button);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr w);
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr w);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int index);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h,int index,int flags);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr z,int x,int y,int w,int height,uint flags);
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
    public class Riga { public string id {get;set;} public string status {get;set;} public string title {get;set;} public string evidence {get;set;} }
    readonly string file, title;
    IntPtr host;
    readonly IntPtr handle;
    readonly DispatcherTimer timer = new DispatcherTimer();
    readonly DispatcherTimer clicEsterno = new DispatcherTimer();
    readonly StackPanel lista = new StackPanel();
    readonly HashSet<string> dettagli = new HashSet<string>();
    readonly Border fondo = new Border();
    readonly string status;
    readonly uint proprietario;
    AutomationElement pannello, editor;
    DateTime lettura, tentativo;
    Riga[] righe, correnti;
    string[][] storia=new string[0][];
    int fase=-1;
    bool aperta;
    int sx,sy,dx,dy;
    string ultimo;
    static Color C(string hex) {return (Color)ColorConverter.ConvertFromString(hex);}
    static SolidColorBrush B(string hex) {return new SolidColorBrush(C(hex));}
    static FrameworkElement Luce(string s) {
        bool attiva=s=="active", attesa=s=="pending";
        string colore=attiva?"#60D4FF":s=="done"?"#4EE3A1":s=="blocked"?"#FFB65C":"#97A2B3";
        Grid g=new Grid { Width=24,Height=24,VerticalAlignment=VerticalAlignment.Center };
        var sfumatura=new RadialGradientBrush { GradientOrigin=new Point(.29,.16), Center=new Point(.46,.39),RadiusX=.58,RadiusY=.61 };
        sfumatura.GradientStops.Add(new GradientStop(C("#F4FEFF"),0));
        sfumatura.GradientStops.Add(new GradientStop(C(colore),.53));
        sfumatura.GradientStops.Add(new GradientStop(C(attiva?"#1474C5":s=="done"?"#087E5C":"#AA5118"),1));
        if(!attesa) {
            g.Children.Add(new Ellipse{Width=24,Height=24,Fill=new RadialGradientBrush(C(colore),Color.FromArgb(0,0,0,0)),Opacity=attiva?.48:.25});
            var ombra=new RadialGradientBrush();
            ombra.GradientStops.Add(new GradientStop(C("#F0000309"),.22));
            ombra.GradientStops.Add(new GradientStop(C("#AD000308"),.53));
            ombra.GradientStops.Add(new GradientStop(C("#00000308"),1));
            g.Children.Add(new Ellipse{Width=19,Height=13,Fill=ombra,RenderTransform=new TranslateTransform(1.2,4.6)});
            g.Children.Add(new Ellipse{Width=12.4,Height=12.4,Fill=B(attiva?"#053E70":s=="done"?"#034434":"#733711"),RenderTransform=new TranslateTransform(.25,1.35)});
        }
        g.Children.Add(new Ellipse {Width=12,Height=12,Fill=attesa?(Brush)Brushes.Transparent:sfumatura,
            Stroke=B(colore),StrokeThickness=attesa?1.5:.6});
        if(!attesa)g.Children.Add(new Ellipse{Width=4.2,Height=1.8,Fill=B("#DFFFFFFF"),RenderTransform=new RotateTransform(-27),Margin=new Thickness(-3,-6,0,0)});
        if(attiva) {
            var rot=new RotateTransform();
            g.Children.Add(new Ellipse{Width=19,Height=19,Stroke=B("#6FDCFF"),Opacity=.25,StrokeThickness=1});
            var arco=new System.Windows.Shapes.Path{Data=Geometry.Parse("M 2.5,12 A 9.5,9.5 0 0 1 14.8,2.92"),Stroke=B("#ADF3FF"),
                StrokeThickness=2.15,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,
                RenderTransformOrigin=new Point(.5,.5),RenderTransform=rot,Width=24,Height=24};
            g.Children.Add(arco);
            if(SystemParameters.ClientAreaAnimation)rot.BeginAnimation(RotateTransform.AngleProperty,new DoubleAnimation(0,360,TimeSpan.FromSeconds(1.65)){RepeatBehavior=RepeatBehavior.Forever});
        } else if(!attesa) {
            g.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse(s=="done"?"M 8.9,12 L 11.1,14.2 15.1,9.9":"M 10.3,10 L 10.3,14 M 13.7,10 L 13.7,14"),
                Width=24,Height=24,Stroke=B("#03172F"),StrokeThickness=s=="done"?2.1:1.75,StrokeLineJoin=PenLineJoin.Round,
                StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round});
        }
        return g;
    }
    static TextBlock Testo(string t,string colore,double size) {
        return new TextBlock{Text=t,Foreground=B(colore),FontSize=size,FontFamily=new FontFamily("Segoe UI"),
            TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(4,0,4,0)};
    }
    static Button Pulsante(FrameworkElement contenuto,string nome,Action click) {
        var b=new Button{Content=contenuto,Focusable=false,Cursor=Cursors.Hand,
            Template=new ControlTemplate(typeof(Button)){VisualTree=new FrameworkElementFactory(typeof(ContentPresenter))}};
        AutomationProperties.SetName(b,nome);
        b.Click+=(a,e)=>{e.Handled=true;click();};
        return b;
    }
    static FrameworkElement Icona(string tipo,int lato,string tinta) {
        string d;
        switch(tipo) {
            case "chiudi":d="M6 6 L18 18 M18 6 L6 18";break;
            case "su":d="M5 15 L12 8 L19 15";break;
            case "giu":d="M5 9 L12 16 L19 9";break;
            case "destra":d="M9 5 L16 12 L9 19";break;
            case "indietro":d="M5 12 L12 5 L19 12 M5 19 L12 12 L19 19";break;
            case "avanti":d="M5 5 L12 12 L19 5 M5 12 L12 19 L19 12";break;
            default:d="M5 19 L18 6 M6 6 H18 V18";break;
        }
        var path=new System.Windows.Shapes.Path{Width=24,Height=24,Data=Geometry.Parse(d),Stroke=B(tinta),
            StrokeThickness=2.2,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round};
        return new Viewbox{Child=path,Width=lato,Height=lato,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
    }
    static Button Comando(string tipo,string nome,Action click) {
        var b=new Border{Child=Icona(tipo,17,"#D8E6FA"),Width=28,Background=Brushes.Transparent,Cursor=Cursors.Hand,CornerRadius=new CornerRadius(5)};
        b.MouseEnter+=(a,e)=>b.Background=B("#37455B");
        b.MouseLeave+=(a,e)=>b.Background=Brushes.Transparent;
        return Pulsante(b,nome,click);
    }
    Button Storico(string nome,int vai) {
        var testo=Testo(nome,"#92DCFF",12);
        var t=new Border{Child=testo,Background=Brushes.Transparent,Padding=new Thickness(4,0,4,0),CornerRadius=new CornerRadius(5)};
        t.MouseEnter+=(a,e)=>t.Background=B("#28465B");
        t.MouseLeave+=(a,e)=>t.Background=Brushes.Transparent;
        return Pulsante(t,nome,()=>{fase=vai;Disegna();Aggiorna();});
    }
    DockPanel RigaVista(Riga r,bool breve) {
        bool riepilogo=breve&&aperta, attiva=!riepilogo&&r.status=="active";
        var p=new DockPanel{Height=breve?26:28,Margin=new Thickness(4,0,3,0),Background=attiva?B("#12364B"):Brushes.Transparent};
        if(breve) {
            var x=Comando("chiudi","Close bar",()=>Close());DockPanel.SetDock(x,Dock.Right);p.Children.Add(x);
            var v=Comando(aperta?"giu":"su","Toggle progress list",Cambia);DockPanel.SetDock(v,Dock.Right);p.Children.Add(v);
            var n=Testo(righe.Count(a=>a.status=="done")+" / "+righe.Length,"#BFDBEE",12);
            DockPanel.SetDock(n,Dock.Right);p.Children.Add(n);
            if(riepilogo){
                var area=(ScrollViewer)lista.Children[0];
                var giu=Comando("avanti","Scroll down",area.PageDown);DockPanel.SetDock(giu,Dock.Right);p.Children.Add(giu);
                var su=Comando("indietro","Scroll up",area.PageUp);DockPanel.SetDock(su,Dock.Right);p.Children.Add(su);
            }
            p.Cursor=Cursors.Hand;p.MouseLeftButtonUp+=(a,e)=>{if(!e.Handled)Cambia();};
        }
        if(riepilogo){
            if(storia.Length==0)p.Children.Add(Testo("Progress","#D7E5F4",14));
            else if(fase<0)p.Children.Add(Storico("Review steps",0));
            else {
                p.Children.Add(Storico("Current status",-1));
                p.Children.Add(Comando("indietro","Previous step",()=>{fase=Math.Max(0,fase-1);Disegna();Aggiorna();}));
                p.Children.Add(Testo((fase+1)+" / "+storia.Length,"#DAEDFB",12));
                p.Children.Add(Comando("destra","Next step",()=>{fase=fase+1<storia.Length?fase+1:-1;Disegna();Aggiorna();}));
            }
            return p;
        }
        p.Children.Add(Luce(r.status));
        if(!breve) {
            var freccia=Icona(dettagli.Contains(r.id)?"giu":"destra",16,"#CDDAE8");
            freccia.Margin=new Thickness(3,0,4,0);
            DockPanel.SetDock(freccia,Dock.Right);p.Children.Add(freccia);
        }
        var l=Testo(r.title,attiva?"#F4FCFF":r.status=="blocked"?"#FFD595":"#D2DBE7",14);
        if(attiva)l.FontWeight=FontWeights.SemiBold;
        AutomationProperties.SetName(l,r.status+" "+r.title);
        if(!breve){l.TextWrapping=TextWrapping.Wrap;p.Height=double.NaN;p.MinHeight=28;}
        p.Children.Add(l);return p;
    }
    FrameworkElement Dettaglio(Riga r) {
        var parte=new StackPanel();
        bool visibile=dettagli.Contains(r.id);
        var riga=RigaVista(r,false);
        Brush baseRiga=r.status=="active"?B("#12364B"):visibile?B("#232F3E"):Brushes.Transparent;
        riga.Background=baseRiga;
        var b=Pulsante(riga,r.title,()=>{
            if(!dettagli.Add(r.id))dettagli.Remove(r.id);
            Disegna();Aggiorna();
            if(dettagli.Contains(r.id)&&aperta&&lista.Children[0] is ScrollViewer){
                var contenuto=(StackPanel)((ScrollViewer)lista.Children[0]).Content;
                int which=Array.FindIndex(righe,x=>x.id==r.id);
                if(which<0||which>=contenuto.Children.Count)return;
                var nuova=(FrameworkElement)contenuto.Children[which];
                Dispatcher.BeginInvoke(new Action(()=>nuova.BringIntoView()),DispatcherPriority.Loaded);
            }
        });
        AutomationProperties.SetAutomationId(b,"voce-"+r.id);
        b.MouseEnter+=(a,e)=>riga.Background=B("#28465B");
        b.MouseLeave+=(a,e)=>riga.Background=baseRiga;
        parte.Children.Add(b);
        if(visibile){
            var statusRiga=r.status=="done"?"Completed":r.status=="active"?"In progress":r.status=="blocked"?"Blocked":"Pending";
            var evidence=Testo(statusRiga+(String.IsNullOrWhiteSpace(r.evidence)?"":" · "+r.evidence),"#D4DEEC",14);
            evidence.TextWrapping=TextWrapping.Wrap;evidence.Margin=new Thickness(32,3,18,9);
            AutomationProperties.SetAutomationId(evidence,"evidence-"+r.id);
            parte.Children.Add(evidence);
        }
        return parte;
    }
    void Cambia() {aperta=!aperta;Disegna();Aggiorna();}
    void VerificaEsterno() {
        if(!aperta||!IsVisible)return;
        // Only the primary mouse button while expanded. Do not intercept input.
        if(GetForegroundWindow()!=host || (!IsMouseOver && (MouseButtonState(SystemParameters.SwapButtons?2:1)&0x8000)!=0))
            Cambia();
    }
    void Disegna() {
        if(!aperta||fase>=storia.Length)fase=-1;
        righe=fase<0?correnti:storia[fase].Select((s,i)=>new Riga{id=correnti[i].id,title=correnti[i].title,status=s,
            evidence=s==correnti[i].status?correnti[i].evidence:null}).ToArray();
        clicEsterno.IsEnabled=aperta;
        var prima=lista.Children.Count>0?lista.Children[0] as ScrollViewer:null;
        var posizione=prima==null?-1:prima.VerticalOffset;
        lista.Children.Clear();
        var r=righe.FirstOrDefault(x=>x.status=="active")??righe.FirstOrDefault(x=>x.status!="done")??righe.Last();
        fondo.Background=!aperta&&r.status=="active"?(Brush)new LinearGradientBrush(C("#19465E"),C("#102E43"),90):B("#151C27");
        if(aperta) {
            var contenuto=new StackPanel();
            foreach(var x in righe)contenuto.Children.Add(Dettaglio(x));
            var scroller=new ScrollViewer{Content=contenuto,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Focusable=false};
            lista.Children.Add(scroller);
            scroller.ScrollToVerticalOffset(fase<0&&posizione>=0&&dettagli.Count>0?posizione:Math.Max(0,28*(Array.IndexOf(righe,r)-3)));
        }
        var footer=RigaVista(r,true);
        if(!aperta)footer.Background=Brushes.Transparent;
        lista.Children.Add(footer);
    }
    AutomationElement identita, scroller, portale;
    static bool Laterale(AutomationElement e) {
        return e.Current.AutomationId.StartsWith("app-shell-tab-panel-");
    }
    bool Trova() {
        if(DateTime.UtcNow<tentativo)return false;
        tentativo=DateTime.UtcNow.AddSeconds(1);
        var root=AutomationElement.FromHandle(host);
        AutomationElement found=null,area=null,identity=null,scroll=null;
        foreach(AutomationElement ed in root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit))) {
            if(ed.Current.IsOffscreen||!ed.Current.ClassName.StartsWith("ProseMirror"))continue;
            AutomationElement container=null, panel=null;
            var node=ed;
            for(int i=0;i<8;i++){
                node=TreeWalker.ControlViewWalker.GetParent(node);
                if(node==null||node.Current.ControlType==ControlType.Document)break;
                if(node.Current.ClassName.Contains("scrollContainer"))container=node;
                if(Laterale(node)||node.Current.ClassName.Contains("group/thread-scroll-layout")){panel=node;break;}
            }
            if(container==null||panel==null||panel.Current.IsOffscreen)continue;
            var label=Laterale(panel)?panel:root.FindFirst(TreeScope.Descendants,new AndCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Document),
                new PropertyCondition(AutomationElement.AutomationIdProperty,"RootWebArea")));
            if(label==null||label.Current.IsOffscreen||label.Current.Name!=title)continue;
            if(found!=null)return false;
            found=ed;area=panel;identity=label;scroll=container;
        }
        if(found==null)return false;
        pannello=area;editor=found;identita=identity;scroller=scroll;
        var app=root.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.AutomationIdProperty,"root"));
        portale=app==null?null:TreeWalker.ControlViewWalker.GetParent(app);return true;
    }
    static bool Posizione(Rect p,Rect e,double k,out Rect fascia) {
        fascia=Rect.Empty;
        if(k<.5||e.IsEmpty||e.Width<230*k||!p.Contains(e)||e.Top-p.Top<115*k)return false;
        double sotto=(p.Bottom-e.Bottom)/k;
        if(sotto<46||sotto>96)return false;
        double left=Math.Max(p.Left+10*k,e.Left-16*k),right=Math.Min(p.Right-10*k,e.Right+16*k);
        fascia=new Rect(left,e.Top-74*k,right-left,55*k);
        return p.Contains(fascia);
    }
    bool SpazioLibero(Rect fascia,double k) {
        var cache=new CacheRequest();
        cache.Add(AutomationElement.IsOffscreenProperty);
        cache.Add(AutomationElement.BoundingRectangleProperty);
        cache.Add(AutomationElement.AutomationIdProperty);
        cache.AutomationElementMode=AutomationElementMode.None;
        using(cache.Activate()){
            foreach(var parent in new[]{scroller,portale}){
                if(parent==null)continue;
                foreach(AutomationElement child in parent.FindAll(TreeScope.Children,System.Windows.Automation.Condition.TrueCondition)){
                    if(child.Cached.IsOffscreen||(parent==portale&&child.Cached.AutomationId=="root"))continue;
                    Rect r=child.Cached.BoundingRectangle;
                    if(r.IsEmpty||r.Width<5*k||r.Height<5*k||r.Bottom<=fascia.Top+1*k||r.Top>=fascia.Bottom)continue;
                    if(r.Right<=fascia.Left||r.Left>=fascia.Right)continue;
                    return false;
                }
            }
        }
        return true;
    }
    void Nota(string testo) {
        if(ultimo==testo)return;
        try{File.WriteAllText(status,testo);ultimo=testo;}catch(IOException){}
    }
    void Sospendi(string motivo) {if(IsVisible)Hide();if(aperta){aperta=false;Disegna();}Nota(motivo);}
    void Aggiorna() {
        try {
            uint id; GetWindowThreadProcessId(host,out id);
            if(!IsWindow(host)||id!=proprietario||!File.Exists(file)){Close();return;}
            IntPtr fore=GetForegroundWindow();
            if(fore!=host && fore!=IntPtr.Zero){
                uint other; GetWindowThreadProcessId(fore,out other);
                if(other==proprietario){
                    if(IsVisible)Hide();
                    host=fore;new WindowInteropHelper(this).Owner=host;
                    pannello=editor=identita=scroller=null;tentativo=DateTime.MinValue;
                }
            }
            var stamp=File.GetLastWriteTimeUtc(file);
            if((DateTime.UtcNow-stamp).TotalMinutes>60) {Close();return;}
            if(stamp!=lettura) {
                var html=File.ReadAllText(file);
                const string key="<script type=\"application/json\" id=\"avsof-steps\">";
                int j=html.IndexOf(key,StringComparison.Ordinal);
                if(j<0) {Sospendi("missing data");return;}
                j+=key.Length;
                var nuovi=new JavaScriptSerializer().Deserialize<Riga[]>(html.Substring(j,html.IndexOf("</script>",j,StringComparison.Ordinal)-j));
                if(nuovi==null||nuovi.Length==0){Sospendi("no steps");return;}
                const string key2="<script type=\"application/json\" id=\"avsof-history\">";
                int h=html.IndexOf(key2,StringComparison.Ordinal);
                if(h>=0){
                    h+=key2.Length;
                    var fasi=new JavaScriptSerializer().Deserialize<string[][]>(html.Substring(h,html.IndexOf("</script>",h,StringComparison.Ordinal)-h));
                    storia=fasi.Where(c=>c.Length>0&&c.Length<=nuovi.Length).ToArray();
                }
                correnti=nuovi;lettura=stamp;Disegna();
            }
            if(!aperta&&!righe.Any(r=>r.status=="active")&&(DateTime.UtcNow-lettura).TotalSeconds>35){Close();return;}
            if(GetForegroundWindow()!=host||IsIconic(host)){Sospendi("inactive window");return;}
            if(editor==null&&!Trova()){Sospendi("chat not visible");return;}
            if(identita.Current.Name!=title||pannello.Current.IsOffscreen||editor.Current.IsOffscreen){
                pannello=editor=null;Sospendi("different chat");return;
            }
            Rect e=editor.Current.BoundingRectangle, p=pannello.Current.BoundingRectangle;
            double k=GetDpiForWindow(host)/96.0;
            Rect areaBarra;
            if(!Posizione(p,e,k,out areaBarra)||!SpazioLibero(areaBarra,k)){
                Sospendi("space in use");return;
            }
            double altezza=59;
            if(aperta) {
                double extra=Math.Min(28*righe.Length+78*dettagli.Count,Math.Min(392,Math.Floor((e.Top-p.Top)/k)-76));
                ((ScrollViewer)lista.Children[0]).Height=extra;altezza+=extra;
            }
            int left=(int)Math.Round(areaBarra.Left-7*k),top=(int)Math.Round(areaBarra.Bottom-altezza*k);
            int width=(int)Math.Round(areaBarra.Width+14*k),height=(int)Math.Round(altezza*k);
            if(GetForegroundWindow()!=host){Sospendi("inactive window");return;}
            if(!IsVisible||left!=sx||top!=sy||width!=dx||height!=dy){
                if(!IsVisible)Show();
                if(SetWindowPos(handle,IntPtr.Zero,left,top,width,height,0x0010|0x0040)){
                    sx=left;sy=top;dx=width;dy=height;
                }
            }
            Nota("visible "+left+" "+top+" "+width+" "+height+" editor "+e.Top+" items "+correnti.Length+" done "+correnti.Count(r=>r.status=="done")+" active "+String.Join(",",correnti.Where(r=>r.status=="active").Select(r=>r.id))+" snapshot "+fase);
        }catch(ElementNotAvailableException){pannello=editor=null;Sospendi("different chat");}
         catch(Exception ex){pannello=editor=null;Sospendi(ex.GetType().Name);}
    }
    Barra(IntPtr h,string nome,string percorso) {
        host=h;title=nome;file=percorso;status=System.IO.Path.ChangeExtension(file,"live");
        aperta=false;
        GetWindowThreadProcessId(host,out proprietario);
        Title="AVSOF · Chat continua";ShowInTaskbar=false;WindowStyle=WindowStyle.None;
        ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;Background=Brushes.Transparent;
        Left=-10000;Top=-10000;Width=320;Height=32;ShowActivated=false;Focusable=false;
        var superficie=new Grid();
        fondo.Child=lista;fondo.Padding=new Thickness(4,1,4,1);fondo.CornerRadius=new CornerRadius(10);
        fondo.Margin=new Thickness(7,4,7,27);
        var ombra=new Border{Margin=fondo.Margin,CornerRadius=fondo.CornerRadius,Background=B("#05090E"),IsHitTestVisible=false,
            Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=13,Direction=270,ShadowDepth=4,Opacity=.62,Color=C("#000308")}};
        var contatto=new Border{Margin=fondo.Margin,CornerRadius=fondo.CornerRadius,Background=B("#05090E"),IsHitTestVisible=false,
            Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=4,Direction=270,ShadowDepth=2,Opacity=.86,Color=C("#00030B")}};
        superficie.Children.Add(ombra);superficie.Children.Add(contatto);superficie.Children.Add(fondo);
        var firma=new StackPanel{Orientation=Orientation.Horizontal,Background=Brushes.Transparent};
        var logo=System.IO.Path.GetFullPath(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"..","assets","avsof.png"));
        if(File.Exists(logo)){
            var icona=new System.Windows.Media.Imaging.BitmapImage();
            icona.BeginInit();icona.CacheOption=System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
            icona.UriSource=new Uri(logo);icona.DecodePixelWidth=26;icona.EndInit();
            firma.Children.Add(new Image{Source=icona,Width=12,Height=12,VerticalAlignment=VerticalAlignment.Center});
        }
        var by=Testo("by AVSOF","#C6E5F8",10.5);by.Margin=new Thickness(8,0,4,0);firma.Children.Add(by);firma.Children.Add(Icona("link",12,"#8EDCFF"));
        var credito=Pulsante(firma,"by AVSOF · avsof.com",()=>{
            try{Process.Start(new ProcessStartInfo("https://avsof.com/"){UseShellExecute=true});}
            catch(System.ComponentModel.Win32Exception){Nota("browser unavailable");}
        });
        credito.VerticalAlignment=VerticalAlignment.Bottom;credito.HorizontalAlignment=HorizontalAlignment.Right;
        credito.Height=14;credito.Margin=new Thickness(0,0,17,8);
        superficie.Children.Add(credito);Content=superficie;
        var interop=new WindowInteropHelper(this);
        if(h!=IntPtr.Zero)interop.Owner=h;
        handle=interop.EnsureHandle();
        SetWindowLong(handle,-20,GetWindowLong(handle,-20)|0x08000000|0x80);
        timer.Interval=TimeSpan.FromMilliseconds(350);
        clicEsterno.Interval=TimeSpan.FromMilliseconds(25);
        clicEsterno.Tick+=(o,e)=>VerificaEsterno();
        timer.Tick+=(o,e)=>Aggiorna();
        Closed+=(o,e)=>{timer.Stop();clicEsterno.Stop();Nota("closed");Dispatcher.BeginInvokeShutdown(DispatcherPriority.Background);};
        timer.Start();
    }
    [STAThread] public static void Main() {
        Guid id;
        if(!Guid.TryParse(Environment.GetEnvironmentVariable("CODEX_THREAD_ID"),out id))return;
        var nome=Environment.GetEnvironmentVariable("AVSOF_CHAT_TITLE");
        var percorso=Environment.GetEnvironmentVariable("AVSOF_VIEW");
        if(String.IsNullOrWhiteSpace(nome)||!File.Exists(percorso)||new FileInfo(percorso).Directory.Name!=id.ToString())return;
        using(var mutex=new Mutex(false,"Local\\AVSOF-Chat-Continua-"+id)) {
            if(!mutex.WaitOne(0))return;
            try{
                SetThreadDpiAwarenessContext(new IntPtr(-4));
                int sessione=Process.GetCurrentProcess().SessionId;
                var ids=Process.GetProcessesByName("ChatGPT").Where(p=>p.SessionId==sessione).Select(p=>(uint)p.Id).ToArray();
                if(ids.Length==0)return;
                IntPtr target=IntPtr.Zero;
                for(int i=0;i<100 && target==IntPtr.Zero;i++){
                    var fore=GetForegroundWindow();uint pid;GetWindowThreadProcessId(fore,out pid);
                    if(ids.Contains(pid))target=fore;
                    else Thread.Sleep(150);
                }
                if(target==IntPtr.Zero)return;
                var w=new Barra(target,nome,percorso);
                Dispatcher.Run();
                GC.KeepAlive(w);
            }catch(Exception e){File.WriteAllText(System.IO.Path.ChangeExtension(percorso,"live"),"error "+e.GetType().Name);}
            finally{mutex.ReleaseMutex();}
        }
    }
}
