using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace Forge {
// Raw input and WM_MOUSEMOVE describe the same movement on a regular mouse.
// Use the unaccelerated relative counts immediately, with one cursor fallback per frame.
sealed class MouseLook {
    [StructLayout(LayoutKind.Sequential)]
    internal struct Header {
        public uint type,bytes;
        public IntPtr device,parameter;
    }
    [StructLayout(LayoutKind.Sequential)]
    internal struct Packet {
        public Header header;
        public ushort flags,reserved;
        public uint buttons,rawButtons;
        public int x,y;
        public uint extra;
    }
    [DllImport("user32.dll")]
    static extern unsafe uint GetRawInputData(IntPtr raw,uint command,void* data,ref uint size,uint header);
    const uint ReadInput=0x10000003,Absolute=1;
    internal const int Capacity=64;
    bool relative,pointer;
    public bool Pending=>relative||pointer;

    public unsafe void Raw(Round round,IntPtr handle){
        byte* buffer=stackalloc byte[Capacity];
        uint size=Capacity;
        uint copied=GetRawInputData(handle,ReadInput,buffer,ref size,(uint)sizeof(Header));
        Accept(round,buffer,copied);
    }
    internal unsafe void Accept(Round round,byte* buffer,uint copied){
        // The return value is the byte count. The in/out buffer size can stay at 64.
        if(copied<sizeof(Packet) || copied>Capacity)return;
        Packet* p=(Packet*)buffer;
        if(p->header.type!=0 || p->header.bytes<sizeof(Packet) || p->header.bytes>copied)return;
        if((p->flags&Absolute)!=0 || (p->x==0 && p->y==0))return;
        relative=true;
        round.Look(p->x,p->y);
    }
    public void PointerMoved(){pointer=true;}
    public void FinishFrame(Round round,Point position,Point center){
        if(pointer && !relative && position!=center)
            round.Look(position.X-center.X,position.Y-center.Y);
        Reset();
    }
    public void Reset(){relative=pointer=false;}
}
}
