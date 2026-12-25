using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Reflection;

[assembly:AssemblyTitle("AimForge · 岚川行动")]
[assembly:AssemblyProduct("AimForge Desktop")]
[assembly:AssemblyVersion("4.50.0.0")]

namespace Forge {
sealed class Audio : IDisposable {
    [DllImport("winmm.dll",EntryPoint="PlaySoundW")] static extern bool PlaySound(IntPtr bytes,IntPtr module,uint flags);
    readonly GCHandle[] buffers=new GCHandle[6+Catalog.Gear.Length*2];
    public Audio(){
        var rand=new Random(22);
        int[] tones={202,367,719,104,485,302,258,186,88,325};
        for(int k=0;k<buffers.Length;k++){
            int samples=k==5?10340:k==3?1560:k>=6?7480:4560;
            using(var m=new MemoryStream())
            using(var w=new BinaryWriter(m)){
                w.Write(0x46464952);w.Write(36+samples*2);w.Write(0x45564157);
                w.Write(0x20746d66);w.Write(16);w.Write((short)1);w.Write((short)1);
                w.Write(22050);w.Write(44100);w.Write((short)2);w.Write((short)16);
                w.Write(0x61746164);w.Write(samples*2);
                for(int i=0;i<samples;i++){
                    double t=i/22050.0,f=t*2*Math.PI,n=rand.NextDouble()*2-1;
                    double v=Math.Exp(-t*31)*(.49*Math.Sin(f*(156-350*t))+.42*n);
                    if(k==1)v+=Math.Sin(1190*f)*.38*Math.Exp(-t*22);
                    if(k==2)v=Math.Exp(-t*21)*Math.Sin(f*236);
                    if(k==3)v=Math.Exp(-t*64)*Math.Sin(f*687)*.52;
                    if(k==4)v=(n+.6*Math.Sin(f*490))*(Math.Exp(-t*78)+Math.Exp(-Math.Abs(t-.087)*99));
                    if(k==5)v=Math.Exp(-(t%.15)*16)*.65*Math.Sin(f*(t<.15?523:t<.3?659:784));
                    if(k>=6){
                        int g=(k-6)/2;double rate=Catalog.Restore[g],note=tones[g];
                        double phase=f*note*(1.1-.31*Math.Min(1,t*11));
                        v=(.73*Math.Sin(phase)+.28*Math.Sin(phase*2.013)+.19*Math.Sin(f*(g==3?64:118)))*Math.Exp(-t*rate);
                        v+=.49*n*Math.Exp(-t*64);
                        if(g==4)v+=.34*Math.Sin(f*(note+42))*Math.Exp(-t*11);
                        if((k&1)>0 && t>.014)v+=.55*Math.Sin(f*1298)*Math.Exp(-(t-.014)*23);
                    }
                    w.Write((short)(v*8700));
                }
                buffers[k]=GCHandle.Alloc(m.ToArray(),GCHandleType.Pinned);
            }
        }
    }
    public void Play(int id){PlaySound(buffers[id].AddrOfPinnedObject(),IntPtr.Zero,7);}
    public void Dispose(){PlaySound(IntPtr.Zero,IntPtr.Zero,0);foreach(var h in buffers)if(h.IsAllocated)h.Free();}
}

sealed class GameWindow : Form {
    [StructLayout(LayoutKind.Sequential)]struct Device {public ushort page,usage;public uint flags;public IntPtr handle;}
    [DllImport("user32.dll")]static extern bool RegisterRawInputDevices(ref Device dev,uint count,uint size);
    readonly MouseLook mouse=new MouseLook();
    [DllImport("winmm.dll")]static extern int timeBeginPeriod(uint ms);
    [DllImport("winmm.dll")]static extern int timeEndPeriod(uint ms);
    readonly Profile user;
    readonly Interface ui;
    readonly Audio audio=new Audio();
    readonly Port port=new Port(true),range=new Port();
    readonly Scene scene=new Scene();
    readonly Stopwatch clock=Stopwatch.StartNew();
    readonly bool test;
    Dx dx;
    Rectangle restore;
    bool dirty=true,ready,locked,raw,dragResize,active,resetTime=true,disposed;
    Page previous,pressedPage;
    int pressedAction;
    MouseButtons dragButton;
    Point lastModelPoint;
    void EndDrag(){
        if(dragButton==MouseButtons.None)return;
        ui.draggingModel=false;dragButton=MouseButtons.None;Capture=false;ui.hover=0;Cursor=Cursors.Default;dirty=true;
    }
    protected override void OnMouseCaptureChanged(EventArgs e){
        base.OnMouseCaptureChanged(e);
        if(!Capture){EndDrag();ui?.CancelItem();ui?.ClearHold();ui?.CancelChart();}
    }
    double lastTime,fpsTime;
    int frames;
    Round R=>ui.round;
    bool Playing=>ui.screen==Page.Game;
    protected override bool ShowWithoutActivation=>test;
    public GameWindow(bool verify){
        test=verify;
        user=new Profile(test?null:Profile.Folder);
        ui=new Interface(user,port);
        Text="AimForge  /  岚川行动";
        AutoScaleMode=AutoScaleMode.None;
        SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.Opaque|ControlStyles.UserPaint,true);
        BackColor=Color.FromArgb(6,16,19);
        StartPosition=FormStartPosition.CenterScreen;
        Rectangle a=Screen.PrimaryScreen.WorkingArea;
        float k=Math.Min(1,Math.Min((a.Width-36)/1440f,(a.Height-70)/810f));
        ClientSize=new Size((int)(1440*k),(int)(810*k));MinimumSize=new Size(800,490);
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        KeyPreview=true;
        Shown+=(s,e)=>{
            Device dev=new Device{page=1,usage=2,handle=Handle};
            raw=RegisterRawInputDevices(ref dev,1,(uint)Marshal.SizeOf(typeof(Device)));
            ready=true;
        };
        ResizeBegin+=(s,e)=>{dragResize=true;PauseGame();};
        ResizeEnd+=(s,e)=>{dragResize=false;dirty=true;};
        Activated+=(s,e)=>{active=true;resetTime=true;dirty=true;};
        Deactivate+=(s,e)=>{active=false;EndDrag();Array.Clear(down,0,down.Length);PauseGame();Unlock();};
        FormClosing+=(s,e)=>{ready=false;Unlock();if(R!=null&&R.mode==0&&!R.done)R.Finish(false);user.Save();};
    }
    protected override void OnPaint(PaintEventArgs e){dirty=true;}
    protected override void OnPaintBackground(PaintEventArgs e){}
    protected override void OnResize(EventArgs e){
        base.OnResize(e);dirty=true;
        if(ready && WindowState==FormWindowState.Minimized)PauseGame();
    }
    void Rebuild(){
        dx?.Dispose();dx=null;
        dx=new Dx(Handle,ClientSize.Width,ClientSize.Height);
        ui.Resize(dx.W,dx.H);dirty=true;resetTime=true;
        if(locked)CenterPointer();
    }
    void Toggle(){
        if(ui.full){
            FormBorderStyle=FormBorderStyle.Sizable;Bounds=restore;
        }else{
            Rectangle target=Screen.FromControl(this).Bounds;
            if(WindowState==FormWindowState.Maximized)WindowState=FormWindowState.Normal;
            restore=Bounds;FormBorderStyle=FormBorderStyle.None;Bounds=target;
        }
        ui.full=!ui.full;dirty=true;resetTime=true;
    }
    void Lock(){
        if(locked||!active||test||R!=null&&(R.MapOpen||R.Panel))return;
        Cursor=Cursors.Default;locked=true;
        CenterPointer();Cursor.Hide();
    }
    Point Center=>PointToScreen(new Point(ClientSize.Width/2,ClientSize.Height/2));
    void CenterPointer(){
        mouse.Reset();
        Cursor.Clip=RectangleToScreen(ClientRectangle);
        Cursor.Position=Center;
    }
    void ReadPointer(){
        if(!locked||!active||!mouse.Pending)return;
        Point center=Center,position=Cursor.Position;
        mouse.FinishFrame(R,position,center);
        if(position!=center)Cursor.Position=center;
    }
    void Unlock(){
        if(!locked)return;
        locked=false;mouse.Reset();Cursor.Clip=Rectangle.Empty;Cursor.Show();
    }
    void ShowPage(Page p){
        ui.CancelSale();ui.CancelItem();ui.CancelChart();ui.ClearHold();EndDrag();ui.studio=false;ui.feedback="";
        if(p!=Page.Shop)ui.shopFocus=-1;
        if(p==Page.Gear)ui.inspectId=-1;
        if(p==Page.Lobby||p==Page.Training)ui.branch=p;
        if(p!=Page.Game){R?.ReleaseInput();Unlock();}else Lock();
        ui.screen=p;ui.hover=0;Cursor=Cursors.Default;dirty=true;resetTime=true;
    }
    void PauseGame(){if(Playing)ShowPage(Page.Pause);}
    void EnterBranch(Page branch){
        ui.branch=branch;ShowPage(branch);
    }
    void LeaveRound(){
        if(ui.screen==Page.Pause && R.mode==1){R.Finish(true);ShowPage(Page.Results);return;}
        if(R!=null&&R.mode==0&&!R.done){R.Finish(false);ShowPage(Page.Results);return;}
        ui.round=null;user.Save();ShowPage(ui.branch);
    }
    void Cycle(int delta){
        if(ui.screen==Page.Training){
            // Training order is 2..7, followed by 1 (free range).
            int index=ui.drill==1?6:ui.drill-2;
            int next=(index+delta+7)%7;
            ui.hover=0;SelectAction(Act.Mode+(next==6?1:next+2));
        }
    }
    void Begin(){
        ui.round=new Round(user,ui.selected<2?port:range,ui.selected);if(R.mode==0)R.LoadPrepared(true);if(!test)R.sound=audio.Play;
        ShowPage(Page.Game);
    }
    void Return(){
        switch(ui.screen){
            case Page.Game:PauseGame();break;
            case Page.Pause:ShowPage(Page.Game);break;
            case Page.Gear:
                if(ui.studio){EndDrag();ui.studio=false;dirty=true;}else ShowPage(previous);
                break;
            case Page.Settings:case Page.Help:case Page.History:ShowPage(previous);break;
            case Page.Confirm:ShowPage(Page.History);break;
            case Page.Results:LeaveRound();break;
            case Page.Warehouse:if(ui.details){ui.details=false;ShowPage(Page.Warehouse);}else ShowPage(Page.Lobby);break;
            case Page.Shop:ShowPage(ui.shopFocus>=0?Page.Outfit:Page.Lobby);break;
            default:ShowPage(Page.Lobby);break;
        }
    }
    void SelectAction(int id,bool twice=false){
        if(id==0)return;
        dirty=true;
        if(ui.screen==Page.Settings){
            if(id==107){ui.limitText="";return;}
            ui.limitText=null;
            if(id==108){user.safeLimit=-1;user.Save();return;}
        }
        if(!test && user.cfg[8]!=0)audio.Play(3);
        if(id>Act.Mode && id<Act.Mode+8 && ui.screen==Page.Training){ui.drill=id-Act.Mode;if(twice)Begin();return;}
        if(id>=Act.Item && id<Act.Item+Catalog.Gear.Length){
            int pick=id-Act.Item;
            ui.inspectId=pick;if(R!=null&&R.mode==1)R.Equip(pick);
            if(twice)Return();return;
        }
        if(id>=184&&id<188&&ui.screen==Page.Outfit){
            ui.shopFocus=id-184;ui.ResetTrade(false,3);ShowPage(Page.Shop);return;
        }
        if(id==188&&ui.screen==Page.Shop&&ui.shopFocus>=0){ShowPage(Page.Outfit);return;}
        if(id==418){ui.ResetTrade(true);ShowPage(Page.Shop);return;}
        if((id==470||id==471)&&(ui.Preparing||ui.screen==Page.Extraction)){
            user.classified=id==471;user.Save();ui.feedback=user.classified?"机密    高价值物资增加，门禁耐久消耗 2 点":"普通    门禁耐久消耗 1 点";return;
        }
        if(id>=420){if(!twice)ui.TradeAction(id);return;}
        if(id>=410&&id<=417){
            if(id<=412){ui.arsenal=id!=410;ui.stackPage=0;if(id==412)ui.slot=1;}
            else if(id==413||id==415){ui.manual=true;ui.fitting=id==413;ShowPage(Page.Outfit);}
            else if(id==414){ui.details=true;ui.reportIndex=0;ui.ReloadReport();ShowPage(Page.Warehouse);}
            else ui.stackPage=Math.Max(0,ui.stackPage+(id==416?-1:1));
            return;
        }
        if(id>=160){ui.DepotAction(id);return;}
        if(id>=100){
            switch(id){
                case Act.Warehouse:ui.details=false;ui.arsenal=false;ui.stackPage=0;ShowPage(Page.Warehouse);break;
                case Act.Shop:ui.ResetTrade();ShowPage(Page.Shop);break;
                case Act.Primary:case Act.Secondary:case Act.Outfit:ui.manual=id!=Act.Outfit;ui.arsenal=id==Act.Outfit;ui.stackPage=0;ui.fitting=false;ui.slot=id==Act.Secondary?1:0;ShowPage(Page.Outfit);break;
                case Act.Modify:ui.chosen=user.gear;ShowPage(Page.Modify);break;
                case Act.Plan:ShowPage(Page.Extraction);break;
            }
            return;
        }
        if(id>=Act.Minus){
            int sign=id>=Act.Plus?1:-1,index=id-(sign==1?Act.Plus:Act.Minus);
            int n=user.cfg[index]+sign*Profile.Step[index];
            if(n>Profile.Max[index])n=Profile.Min[index];
            if(n<Profile.Min[index])n=Profile.Max[index];
            user.cfg[index]=n;user.Save();return;
        }
        switch(id){
            case Act.Expand:EndDrag();ui.studio=!ui.studio;ui.hover=0;dirty=true;break;
            case Act.ResetPose:ui.HomePose();break;
            case Act.Training:EnterBranch(Page.Training);break;
            case Act.Extraction:EnterBranch(Page.Extraction);break;
            case Act.Leave:LeaveRound();break;
            case Act.Start:if(ui.Preparing)ui.branch=Page.Lobby;Begin();break;
            case Act.Quit:Close();break;
            case Act.Back:Return();break;
            case Act.Full:Toggle();break;
            case Act.Home:
                ui.arsenal=false;ui.stackPage=0;ui.round=null;user.Save();ShowPage(Page.Lobby);break;
            case Act.Armory:case Act.Setup:
                previous=ui.screen==Page.Pause && id==Act.Armory?Page.Game:ui.screen;
                ShowPage(id==Act.Setup?Page.Settings:Page.Gear);break;
            case Act.Help:previous=ui.screen;ShowPage(Page.Help);break;
            case Act.Archive:previous=ui.screen;ui.page=0;ShowPage(Page.History);break;
            case Act.Resume:ShowPage(Page.Game);break;
            case Act.Reset:user.cfg=Profile.Defaults();user.safeLimit=-1;user.Save();break;
            case Act.Clear:ShowPage(Page.Confirm);break;
            case Act.Erase:user.history.Clear();user.Save();ui.page=0;ShowPage(Page.History);break;
            case Act.Prev:ui.page--;break;
            case Act.Next:ui.page++;break;
        }
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==0xff && raw && locked && active && Playing)mouse.Raw(R,m.LParam);
        base.WndProc(ref m);
    }
    protected override void OnMouseMove(MouseEventArgs e){
        if(!ready || (!active && !test))return;
        if(Playing){
            if(R.MapOpen){ui.ChartMove(e.X,e.Y,ClientSize.Width,ClientSize.Height);return;}
            if(R.Panel)ui.BagMove(e.X,e.Y,ClientSize.Width,ClientSize.Height);
            else if(locked)mouse.PointerMoved();
            return;
        }
        if(ui.Preparing){ui.ReadyMove(e.X,e.Y,ClientSize.Width,ClientSize.Height);dirty=true;}
        if(dragButton!=MouseButtons.None && ui.screen==Page.Gear){
            ui.DragModel(e.X-lastModelPoint.X,e.Y-lastModelPoint.Y,ClientSize.Width,ClientSize.Height,dragButton==MouseButtons.Right);
            lastModelPoint=e.Location;dirty=true;return;
        }
        int h=ui.At(e.X,e.Y,ClientSize.Width,ClientSize.Height);
        if(h!=ui.hover){
            ui.hover=h;Cursor=h==0?Cursors.Default:h==Act.Inspect?Cursors.SizeAll:Cursors.Hand;dirty=true;
        }
    }
    protected override void OnMouseDown(MouseEventArgs e){
        if(!ready || (!active && !test))return;
        if(!Playing){
            if(dragButton!=MouseButtons.None)return;
            if(ui.Preparing&&!ui.SalePending&&e.Button==MouseButtons.Right){
                ui.ReadyMove(e.X,e.Y,ClientSize.Width,ClientSize.Height);ui.ReadySell();dirty=true;return;
            }
            if(ui.Preparing&&!ui.SalePending&&e.Button==MouseButtons.Left){
                ui.ReadyMove(e.X,e.Y,ClientSize.Width,ClientSize.Height);
                if(ui.ReadyDown()){dirty=true;if(!test)Capture=true;return;}
            }
            int action=ui.At(e.X,e.Y,ClientSize.Width,ClientSize.Height);
            if(e.Button==MouseButtons.Left){
                if(e.Clicks>1 && (pressedPage!=ui.screen || pressedAction!=action))return;
                pressedPage=ui.screen;pressedAction=action;
            }
            if(action==Act.Inspect && ui.screen==Page.Gear){
                if(e.Button==MouseButtons.Left && e.Clicks>1){ui.HomePose();dirty=true;return;}
                if(e.Button==MouseButtons.Left||e.Button==MouseButtons.Right){
                    ui.draggingModel=true;dragButton=e.Button;lastModelPoint=e.Location;Cursor=Cursors.SizeAll;if(!test)Capture=true;
                }
            }else if(e.Button==MouseButtons.Left)SelectAction(action,e.Clicks>1);
        }else{
            if(R.MapOpen){
                if(e.Button==MouseButtons.Left){
                    ui.ChartDown(e.X,e.Y,ClientSize.Width,ClientSize.Height);
                    if(ui.ChartPressed&&!test)Capture=true;
                }
                if(e.Button==MouseButtons.Right){ui.CancelChart();R.marked=false;R.pinnedRoom=null;}
                dirty=true;return;
            }
            if(R.Panel){
                ui.BagMove(e.X,e.Y,ClientSize.Width,ClientSize.Height);
                if(e.Button==MouseButtons.Left||e.Button==MouseButtons.Right)ui.BagDown(e.Button==MouseButtons.Right);
                if(ui.MovingItem&&!test)Capture=true;
                return;
            }
            if(R.Climbing||R.Busy)return;
            ReadPointer();
            if(e.Button==MouseButtons.Left){R.fire=true;R.Trigger();}
            if(e.Button==MouseButtons.Right && !R.orbit && R.ride==null)R.aim=true;
            if(e.Button==MouseButtons.Middle)R.Orbit(true);
        }
    }
    protected override void OnMouseUp(MouseEventArgs e){
        if(ui.ChartPressed&&e.Button==MouseButtons.Left){
            ui.ChartUp(e.X,e.Y,ClientSize.Width,ClientSize.Height);if(!test)Capture=false;dirty=true;return;
        }
        if(ui.DragReady&&e.Button==MouseButtons.Left){
            ui.ReadyMove(e.X,e.Y,ClientSize.Width,ClientSize.Height);ui.ReadyDrop();
            if(!test)Capture=false;dirty=true;return;
        }
        if(dragButton!=MouseButtons.None && dragButton==e.Button){EndDrag();return;}
        if(R==null)return;
        if(ui.MovingItem&&e.Button==MouseButtons.Left){
            ui.BagMove(e.X,e.Y,ClientSize.Width,ClientSize.Height);
            ui.BagUp();if(!test)Capture=false;
        }
        if(e.Button==MouseButtons.Left)R.fire=false;
        if(e.Button==MouseButtons.Right)R.aim=false;
        if(e.Button==MouseButtons.Middle && !R.keys[(int)Keys.Q]){ReadPointer();R.Orbit(false);}
    }
    protected override void OnMouseWheel(MouseEventArgs e){
        if(ui.Preparing){ui.stackPage=Math.Max(0,ui.stackPage+(e.Delta<0?1:-1));dirty=true;return;}
        if(ui.screen==Page.Gear && ui.At(e.X,e.Y,ClientSize.Width,ClientSize.Height)==Act.Inspect){ui.ZoomModel(e.Delta);dirty=true;return;}
        if(Playing&&(R.MapOpen||ui.MovingItem))return;
        if(Playing&&(R.Choosing||R.Pack)){R.ScrollItems(e.Delta<0?1:-1);return;}
        if(Playing && R.Mobile)R.Equip(R.mode==0?(R.gear==R.primary?R.secondary:R.primary):(R.gear+(e.Delta<0?1:9))%10);
        else Cycle(e.Delta<0?1:-1);
    }
    protected override bool IsInputKey(Keys keyData)=>true;
    readonly bool[] down=new bool[256];
    protected override void OnKeyUp(KeyEventArgs e){
        int k=e.KeyValue&255;down[k]=false;if(R!=null){R.keys[k]=false;if(e.KeyCode==Keys.Q && (MouseButtons&MouseButtons.Middle)==0){ReadPointer();R.Orbit(false);}}
    }
    protected override void OnKeyDown(KeyEventArgs e){
        int i=e.KeyValue&255;
        if(down[i])return;down[i]=true;
        Keys key=e.KeyCode;
        if(ui.SalePending){if(key==Keys.Escape)ui.CancelSale();dirty=true;return;}
        if(ui.screen==Page.Settings&&ui.limitText!=null){
            int n=key>=Keys.D0&&key<=Keys.D9?key-Keys.D0:key>=Keys.NumPad0&&key<=Keys.NumPad9?key-Keys.NumPad0:-1;
            if(n>=0&&ui.limitText.Length<5)ui.limitText+=n.ToString();
            if(key==Keys.Back&&ui.limitText.Length>0)ui.limitText=ui.limitText.Substring(0,ui.limitText.Length-1);
            if(key==Keys.Enter||key==Keys.Escape){
                if(key==Keys.Enter&&int.TryParse(ui.limitText,out int threshold)){user.safeLimit=threshold;user.Save();}
                ui.limitText=null;
            }
            dirty=true;return;
        }
        if(ui.DragReady){if(key==Keys.Escape)ui.ClearHold();dirty=true;return;}
        if(key==Keys.F11 || key==Keys.Enter && e.Alt){Toggle();return;}
        if(Playing&&R.Mobile&&(key==Keys.M||key==Keys.Escape&&R.MapOpen)){
            ui.CancelItem();ui.CancelChart();if(!test)Capture=false;R.ToggleMap();
            if(R.MapOpen){Unlock();Cursor=Cursors.Cross;}else{Cursor=Cursors.Default;Lock();}
            dirty=true;resetTime=true;return;
        }
        if(Playing&&R.MapOpen){
            if(key==Keys.Oemplus||key==Keys.Add)R.Magnify(1);
            else if(key==Keys.OemMinus||key==Keys.Subtract)R.Magnify(-1);
            else if(key==Keys.D1||key==Keys.NumPad1)R.Chart(1,R.pos);
            else if(key==Keys.Home)R.Chart(Math.Max(4,R.chartZoom),R.pos);
            else return;
            ui.CancelChart();dirty=true;return;
        }
        if(key==Keys.Escape){
            if(Playing&&ui.MovingItem)ui.CancelItem();
            else if(Playing&&R.Pack)R.TogglePack();
            else if(Playing&&R.Choosing)R.CloseCase();
            else Return();
            return;
        }
        if(Playing&&ui.MovingItem)return;
        if(Playing){
            if(key==Keys.W||key==Keys.S||key==Keys.C||key==Keys.ControlKey||key==Keys.E||key==Keys.F)R.autoRun=false;
            R.keys[i]=true;
            if(R.SupplyKey(key))return;
            if(key==Keys.Q){ReadPointer();R.Orbit(true);}
            if(key==Keys.Z)R.ChangeGait();
            if(key==Keys.B||key==Keys.Oemplus)R.ToggleRun();
            if(key==Keys.H && R.Mobile)R.masked=!R.masked;
            if(key==Keys.J && R.Mobile && (R.mode==1||R.Level(3)>0)){
                R.uncovered=R.masked || !R.uncovered;
                R.masked=false;
            }
            if(key==Keys.V && R.Mobile && R.ride==null)R.third=!R.third;
            if(key==Keys.R){if(R.Mobile)R.Load();else Begin();}
            if(key==Keys.F && R.mode==1)SelectAction(Act.Armory);
            if(key==Keys.E)R.Interact(false,true);
            if(key==Keys.F&&R.mode==0)R.Interact(true,false);
            if(key==Keys.Space)R.Jump();
            if(R.mode==0){if(key==Keys.D1)R.Equip(R.primary);if(key==Keys.D2)R.Equip(R.secondary);}
            else if(key>=Keys.D0 && key<=Keys.D9)R.Equip(key==Keys.D0?9:key-Keys.D1);
        }else if(ui.Preparing&&key==Keys.Enter){SelectAction(Act.Start);return;}
        else if(ui.screen==Page.Lobby || ui.screen==Page.Training || ui.screen==Page.Extraction){
            if(key==Keys.Up || key==Keys.Down){Cycle(key==Keys.Down?1:-1);return;}
            if(key==Keys.Enter){Begin();return;}
            if(ui.screen==Page.Lobby){
                if(key==Keys.D1)EnterBranch(Page.Training);
                if(key==Keys.D2)SelectAction(Act.Warehouse);
                if(key==Keys.D3)SelectAction(Act.Shop);
                if(key==Keys.F)SelectAction(Act.Armory);
            }else if(ui.screen==Page.Training){
                if(key>=Keys.D1 && key<=Keys.D6)SelectAction(Act.Mode+2+(key-Keys.D1));
                if(key==Keys.F)SelectAction(Act.Mode+1);
            }else if(key==Keys.F)SelectAction(Act.Armory);
        }else if(ui.screen==Page.Results && key==Keys.Enter)Begin();
        else if(ui.screen==Page.Gear && key>=Keys.D0 && key<=Keys.D9)SelectAction(Act.Item+(key==Keys.D0?9:key-Keys.D1));
        else if(key==Keys.Enter && (ui.screen==Page.Pause||ui.screen==Page.Gear))Return();
    }
    void Frame(){
        if(dx==null||dx.W!=ClientSize.Width||dx.H!=ClientSize.Height)Rebuild();
        double now=clock.Elapsed.TotalSeconds;
        float dt=resetTime?0:(float)Math.Min(.125,now-lastTime);lastTime=now;resetTime=false;
        if(Playing){
            if(!R.MapOpen&&!R.Panel){Lock();ReadPointer();}else Unlock();
            while(dt>0){
                float t=Math.Min(dt,.01f);R.Tick(t);dt-=t;
            }
            if(R.done)ShowPage(Page.Results);
            else if(R.Panel||R.MapOpen)Unlock();
            frames++;if(now-fpsTime>=.5){ui.fps=(int)Math.Round(frames/(now-fpsTime));frames=0;fpsTime=now;}
            dirty=true;
        }
        if(!dirty)return;
        if(ui.SceneVisible && R.mode!=7)scene.Draw(dx,R);
        ui.Paint();
        if(ui.screen==Page.Results&&R!=null&&R.mode==0&&!R.captured){
            R.captured=true;user.CaptureReport(ui.image);
        }
        dx.Composite(ui.image,true,!ui.SceneVisible,user.cfg[10]!=0);dirty=false;
    }
    void VerifyNavigation(){
        void Press(Keys key){OnKeyDown(new KeyEventArgs(key));OnKeyUp(new KeyEventArgs(key));}
        void Expect(Page p){
            if(ui.screen!=p)throw new Exception("Menu: expected "+p+", got "+ui.screen);
        }
        Expect(Page.Lobby);
        Press(Keys.D1);Expect(Page.Training);
        SelectAction(Act.Setup);SelectAction(107);Press(Keys.D6);Press(Keys.NumPad5);Press(Keys.D0);Press(Keys.Enter);
        if(user.safeLimit!=650)throw new Exception("Custom value threshold");
        SelectAction(108);if(user.safeLimit!=-1)throw new Exception("Disable custom threshold");
        SelectAction(Act.Back);Expect(Page.Training);
        Press(Keys.Up);if(ui.selected!=1)throw new Exception("Free range wrap");
        Press(Keys.Down);if(ui.selected!=2)throw new Exception("Training wrap");
        for(int i=0;i<6;i++){
            Press((Keys)((int)Keys.D1+i));Press(Keys.Enter);Expect(Page.Game);
            if(R.mode!=2+i)throw new Exception("Training index "+i);
            Press(Keys.Escape);SelectAction(Act.Leave);Expect(Page.Training);
        }
        Press(Keys.F);Press(Keys.Enter);Expect(Page.Game);
        if(R.mode!=1)throw new Exception("Free range entry");
        int rangeSky=R.Weather;Press(Keys.K);if(rangeSky!=R.Weather)throw new Exception("Range weather changed");
        Press(Keys.Escape);SelectAction(Act.Leave);Expect(Page.Results);
        Press(Keys.Escape);Expect(Page.Training);
        Press(Keys.Escape);Expect(Page.Lobby);
        SelectAction(471);if(!user.classified)throw new Exception("Classified selection");
        SelectAction(470);if(user.classified)throw new Exception("Normal selection");
        Press(Keys.D2);Expect(Page.Warehouse);Frame();Press(Keys.Escape);Expect(Page.Lobby);
        Press(Keys.D3);Expect(Page.Shop);SelectAction(425);Frame();SelectAction(453);
        if(user.Wear(3)||user.Stored!=4||!user.Claim(0,0)||!user.Wear(3))throw new Exception("Store before equipping");
        user.StoreItem(47);Frame();
        SelectAction(Act.Outfit);Expect(Page.Outfit);SelectAction(171);SelectAction(168);Frame();
        SelectAction(175);Frame();if(!ui.fitting)throw new Exception("Fitting room");
        long priceBefore=user.tokens;
        SelectAction(184);Expect(Page.Shop);Frame();
        if(ui.shopFocus!=0||user.tokens!=priceBefore)throw new Exception("Fitting shortcut");
        Press(Keys.Escape);Expect(Page.Outfit);
        if(!ui.fitting||ui.shopFocus!=-1)throw new Exception("Return to preview");
        SelectAction(179);SelectAction(178);SelectAction(183);Frame();
        if(user.Wear(3))throw new Exception("Remove helmet during preview");
        SelectAction(183);SelectAction(170);Frame();
        if(!user.Wear(3)||ui.fitting)throw new Exception("Restore helmet, exit preview");
        SelectAction(Act.Modify);Expect(Page.Modify);SelectAction(242);Frame();Press(Keys.Escape);Expect(Page.Lobby);
        SelectAction(Act.Archive);Press(Keys.Escape);Expect(Page.Lobby);
        Press(Keys.F);Expect(Page.Gear);Frame();
        int w=ClientSize.Width,h=ClientSize.Height;
        float k=Math.Min(w/1440f,h/810f);
        MouseEventArgs Pointer(MouseButtons b,int x,int y,int clicks=1,int delta=0)=>
            new MouseEventArgs(b,clicks,(int)(w/2+(x-720)*k),(int)(h/2+(y-405)*k),delta);
        void Click(int x,int y,int n=1){
            var e=Pointer(MouseButtons.Left,x,y,n);OnMouseDown(e);OnMouseUp(e);
        }
        var open=Pointer(MouseButtons.Left,565,242);
        if(ui.At(open.X,open.Y,w,h)!=Act.Expand)throw new Exception("3D studio control layout");
        Click(565,242);if(!ui.studio)throw new Exception("Open 3D studio");
        Frame();
        void Drag(MouseButtons b){
            OnMouseDown(Pointer(b,509,363));var e=Pointer(b,661,411);OnMouseMove(e);
            if(!ui.draggingModel)throw new Exception("Model drag start");
            Frame();OnMouseUp(e);
            if(dragButton!=MouseButtons.None || ui.draggingModel)throw new Exception("Capture");
        }
        Drag(MouseButtons.Left);
        OnMouseWheel(Pointer(MouseButtons.None,610,390,0,120));
        Drag(MouseButtons.Right);
        if(ui.Spin==Preview.HomeYaw || ui.Tilt==Preview.HomePitch || ui.Magnify<=1 || ui.PanX<=0)throw new Exception("Spin, zoom and pan");
        Frame();Click(510,360);Click(510,360,2);
        if(ui.Spin!=Preview.HomeYaw || ui.Tilt!=Preview.HomePitch || ui.Magnify!=1 || ui.PanX!=0)throw new Exception("Studio reset");
        Press(Keys.Escape);Expect(Page.Gear);Frame();
        Press(Keys.Escape);Expect(Page.Lobby);
        Press(Keys.Enter);Expect(Page.Game);
        if(R.mode!=0)throw new Exception("Extraction entry");
        Press(Keys.B);if(!R.autoRun)throw new Exception("Auto-run dispatch");
        Press(Keys.S);if(R.autoRun)throw new Exception("Cancel auto-run dispatch");
        Press(Keys.Z);if(R.gait!=2)throw new Exception("Gait dispatch");
        Press(Keys.Space);if(R.grounded||R.vy<=0)throw new Exception("Jump dispatch");
        for(int j=0;j<83;j++)R.Tick(.01f);
        if(!R.grounded||R.health!=100)throw new Exception("Jump return");
        Press(Keys.D2);Press(Keys.D5);if(R.gear!=8)throw new Exception("Two weapon lock");
        Press(Keys.D1);R.Harm(24);Press(Keys.G);if(!R.Busy||R.kits!=2)throw new Exception("Timed medicine");
        for(int t=0;t<250;t++)R.Tick(.01f);
        if(R.health!=100||R.kits!=1)throw new Exception("Kit dispatch");
        int fixedSky=R.Weather;Press(Keys.K);if(R.Weather!=fixedSky)throw new Exception("Raid weather changed");
        Press(Keys.H);if(!R.masked)throw new Exception("Mask toggle");Press(Keys.H);
        Press(Keys.J);if(!R.uncovered || R.masked)throw new Exception("Uncovered head");
        Press(Keys.H);Press(Keys.J);if(R.masked || !R.uncovered)throw new Exception("Remove visor and helmet");
        Press(Keys.J);if(R.uncovered || R.masked)throw new Exception("Restore player helmet");
        OnKeyDown(new KeyEventArgs(Keys.Tab));if(!R.Pack)throw new Exception("Open pack");
        var testPiece=Round.NewItem(R.pos,3,0);R.bag.Add(testPiece);R.value+=testPiece.value;R.packRow=R.bag.Count-1;
        Press(Keys.T);Frame();if(!testPiece.safe||R.LoadSize(true)!=1)throw new Exception("Secure inventory");
        Press(Keys.T);if(testPiece.safe)throw new Exception("Restore item");Frame();
        OnMouseDown(Pointer(MouseButtons.Left,462,183));
        OnMouseMove(Pointer(MouseButtons.Left,523,179));OnMouseUp(Pointer(MouseButtons.Left,523,179));
        if(testPiece.zone!=0||testPiece.cell!=1)throw new Exception("Physical drag dispatch");
        R.bag.Remove(testPiece);R.value-=testPiece.value;R.packRow=0;
        OnKeyUp(new KeyEventArgs(Keys.Tab));if(!R.Pack)throw new Exception("Persistent status");
        Press(Keys.Tab);if(R.Pack)throw new Exception("Close status");Press(Keys.V);if(R.third)throw new Exception("Switch camera");Press(Keys.V);
        var atFeet=R.pos+new V(0,-1.554f,.34f);
        var pickup=Round.NewItem(atFeet,8,35);
        pickup.contents=new System.Collections.Generic.List<Find>{Round.NewItem(atFeet,8,35)};
        R.loot.Add(pickup);
        Press(Keys.F);if(!pickup.empty||R.Choosing||R.bag.Count!=1)throw new Exception("Direct pickup hotkey");
        R.loot.Remove(pickup);R.bag.Clear();R.value=0;
        float previousYaw=R.yaw;OnKeyDown(new KeyEventArgs(Keys.Q));R.Look(570,0);
        if(!R.orbit||R.BodyYaw!=previousYaw||R.yaw==previousYaw)throw new Exception("Independent orbit");
        OnKeyUp(new KeyEventArgs(Keys.Q));if(R.orbit||R.yaw!=previousYaw)throw new Exception("Reset orbit");
        float before=R.follow;OnMouseWheel(new MouseEventArgs(MouseButtons.None,0,0,0,120));
        if(R.follow!=before||R.gear!=R.secondary)throw new Exception("Wheel swap");
        Press(Keys.M);if(!R.MapOpen)throw new Exception("Tactical map");Frame();
        float age=R.age,angle=R.yaw;V hold=R.pos;R.Tick(.07f);R.Look(130,150);Click(802,420);Frame();
        if(!R.marked||R.age<=age||angle!=R.yaw||Round.Range(hold,R.pos)>.001f)throw new Exception("Live map placement");
        OnMouseDown(Pointer(MouseButtons.Right,800,410));if(R.marked)throw new Exception("Clear marker");
        Click(854,477);
        V marker=R.waypoint;
        Press(Keys.Add);Press(Keys.Oemplus);if(R.chartZoom!=4)throw new Exception("Map keyboard zoom");
        Press(Keys.Subtract);if(R.chartZoom!=2)throw new Exception("Map keyboard zoom out");
        Click(1290,152);if(R.chartZoom!=8)throw new Exception("Map click zoom");
        V anchor=R.chartCentre;
        int moveX=anchor.x>0?831:609,moveY=anchor.z>-146?303:517;
        OnMouseDown(Pointer(MouseButtons.Left,720,410));OnMouseMove(Pointer(MouseButtons.Left,moveX,moveY));OnMouseUp(Pointer(MouseButtons.Left,moveX,moveY));
        if((R.waypoint-marker).Length>.001f||Round.Range(R.chartCentre,anchor)<5)throw new Exception("Map drag keeps pin");
        int selectedGear=R.gear;OnMouseWheel(Pointer(MouseButtons.None,730,410,1,120));
        if(R.gear!=selectedGear||R.chartZoom!=8||R.follow!=before)throw new Exception("No wheel zoom in chart");
        Press(Keys.D1);if(R.chartZoom!=1)throw new Exception("Map reset");
        Press(Keys.M);if(R.MapOpen||!R.marked)throw new Exception("Close map and keep pin");
        Press(Keys.Escape);SelectAction(Act.Leave);Expect(Page.Results);Frame();Press(Keys.Escape);Expect(Page.Lobby);
        Press(Keys.Escape);Press(Keys.D1);Expect(Page.Training);
        if(ui.selected!=1)throw new Exception("Stored training selection");
        Press(Keys.Escape);Expect(Page.Lobby);
        SelectAction(Act.Start);
    }
    public void Run(){
        Show();timeBeginPeriod(1);
        try{
            int checks=0;
            while(!IsDisposed){
                Application.DoEvents();if(IsDisposed)break;
                if(!ready || dragResize || WindowState==FormWindowState.Minimized){Thread.Sleep(32);continue;}
                Frame();
                if(test && ++checks>=3){
                    if(checks==3){
                        if(!raw)throw new Exception("Raw input registration failed");
                        VerifyNavigation();continue;
                    }
                    if(checks==4){
                        V start=R.pos;OnKeyDown(new KeyEventArgs(Keys.W));
                        R.Tick(.06f);OnKeyUp(new KeyEventArgs(Keys.W));
                        if(Round.Range(start,R.pos)<.01f)throw new Exception("Keyboard dispatch");
                    }
                    if(checks==5){OnKeyDown(new KeyEventArgs(Keys.Escape));OnKeyUp(new KeyEventArgs(Keys.Escape));}
                    if(checks==6){
                        if(ui.screen!=Page.Pause)throw new Exception("Pause transition");
                        ClientSize=new Size(992,620);dirty=true;
                    }
                    if(checks==7){SelectAction(Act.Resume);}
                    if(checks==8){PauseGame();}
                    if(checks==9){Close();break;}
                }
                if(!Playing||R.MapOpen)Thread.Sleep(active?12:60);
                else if(user.cfg[10]==0){
                    double ms=1000*(lastTime+1.0/165-clock.Elapsed.TotalSeconds);
                    if(ms>=1)Thread.Sleep((int)ms);
                }
            }
        }finally{Unlock();timeEndPeriod(1);}
    }
    protected override void Dispose(bool disposing){
        if(disposing && !disposed){disposed=true;Unlock();dx?.Dispose();ui.Dispose();audio.Dispose();}
        base.Dispose(disposing);
    }
}
static class Program {
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [STAThread]static int Main(string[] args){
        bool test=args.Length>0 && args[0]=="--check";
        bool window=args.Length>0 && args[0]=="--window-check";
        try{
            SetProcessDPIAware();Application.EnableVisualStyles();
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            if(test||window)Directory.CreateDirectory("checks");
            if(test){Checks.Run();return 0;}
            using(var w=new GameWindow(window))w.Run();
            if(window)File.WriteAllText("checks/window.txt","PASS: window creation, raw input registration, simulated menu input for 3D preview, expand, rotate, pan, zoom, release and reset, direct raid lobby, shop, warehouse, outfit preview, rotation, helmet toggle, workshop, six drills, free range, locked random weather, return and selection, H mask, J removable helmet, Tab inventory, secure transfers and drag to pocket, V camera, Q orbit and reset, wheel swap with fixed camera, M live map, 1-8x zoom, pan, reset and pointer markers, gait, jump and medicine, gameplay, keyboard movement, pause, resize, resume, close.");
            return 0;
        }catch(Exception ex){
            if(test||window)File.WriteAllText("checks/"+(test?"log":"window")+".txt",ex.ToString());
            else MessageBox.Show("程序运行遇到问题。\n"+ex.Message+"\n\n"+ex.StackTrace,"AimForge",MessageBoxButtons.OK,MessageBoxIcon.Error);
            return 1;
        }
    }
}
}
