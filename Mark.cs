using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
class Mark {
 static void Main(){
 int[] sizes={16,20,24,32,40,48,64,96,128,256};
 using(var writer=new BinaryWriter(File.Create("src/mark.ico"))){
 writer.Write((short)0);writer.Write((short)1);writer.Write((short)sizes.Length);
 int offset=6+sizes.Length*16;
 foreach(int n in sizes){
 using(var bmp=new Bitmap(n,n,PixelFormat.Format32bppArgb))
 using(var g=Graphics.FromImage(bmp))
 using(var ms=new MemoryStream()){
 g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;g.ScaleTransform(n/256f,n/256f);
 var tile=new GraphicsPath();
 tile.AddArc(6,6,104,104,180,90);tile.AddArc(146,6,104,104,270,90);tile.AddArc(146,146,104,104,0,90);tile.AddArc(6,146,104,104,90,90);tile.CloseFigure();
 g.FillPath(new LinearGradientBrush(new Point(18,6),new Point(228,254),Color.FromArgb(11,145,137),Color.FromArgb(11,43,73)),tile);
 var white=Brushes.White;var gold=new SolidBrush(Color.FromArgb(255,209,111));
 var pen=new Pen(Color.White,15){StartCap=LineCap.Round,EndCap=LineCap.Round};
 g.DrawLine(pen,128,61,128,193);g.DrawLine(pen,83,199,173,199);
 g.DrawLine(pen,50,86,206,66);
 foreach(int x in new[]{66,190}){
 int y=x==66?84:68;var edge=new Pen(Color.White,n<32?11:8){LineJoin=LineJoin.Round};
 g.DrawLines(edge,new[]{new Point(x-30,y+59),new Point(x,y),new Point(x+30,y+59)});
 g.FillPie(gold,x-37,y+25,74,64,0,180);
 }
 g.FillEllipse(gold,112,37,32,32);
 bmp.Save(ms,ImageFormat.Png);var bytes=ms.ToArray();
 if(n==256)File.WriteAllBytes("mark.png",bytes);
 writer.Write((byte)n);writer.Write((byte)n);writer.Write((short)0);writer.Write((short)1);writer.Write((short)32);writer.Write(bytes.Length);writer.Write(offset);
 var pos=writer.BaseStream.Position;writer.BaseStream.Position=offset;writer.Write(bytes);offset+=bytes.Length;writer.BaseStream.Position=pos;
 }
 }
 }
 }
}
