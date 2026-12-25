using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using PowerFlow;
class MakeIcon {
    static void Main(string[] args){
        int[] sizes={16,20,24,32,40,48,64,128,256};
        var frames=new byte[sizes.Length][];
        using(var file=new BinaryWriter(File.Create(args[0]))){
            file.Write((short)0);file.Write((short)1);file.Write((short)sizes.Length);
            int pos=6+sizes.Length*16;
            for(int i=0;i<sizes.Length;i++){
                int d=sizes[i];
                using(var b=new Bitmap(d,d))using(var g=Graphics.FromImage(b))using(var mem=new MemoryStream()){
                    g.SmoothingMode=SmoothingMode.AntiAlias;Art.Logo(g,0,0,d);b.Save(mem,ImageFormat.Png);
                    frames[i]=mem.ToArray();
                }
                file.Write((byte)d);file.Write((byte)d);file.Write((short)0);file.Write((short)1);file.Write((short)32);
                file.Write(frames[i].Length);file.Write(pos);pos+=frames[i].Length;
            }
            foreach(byte[] frame in frames)file.Write(frame);
        }
    }
}
