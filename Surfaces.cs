// Build-time generation of seamless grayscale albedo maps with a full BC1 mip chain.
using System;
using System.IO;
public static class Surfaces {
 static int Noise(int x,int y,int cells){
  unchecked{
   uint seed=(uint)((x&(cells-1))*73856093 ^ (y&(cells-1))*19349663 ^ cells*83492791);
   seed^=seed>>16;seed*=0x7feb352d;seed^=seed>>15;seed*=0x846ca68b;seed^=seed>>16;
   return (int)(seed&255)-128;
  }
 }
 static float Grain(int x,int y,int period){
  int a=x/period,b=y/period,n=4096/period;
  float u=(x%period)/(float)period,v=(y%period)/(float)period;
  return ((1-u)*Noise(a,b,n)+u*Noise(a+1,b,n))*(1-v)+v*((1-u)*Noise(a,b+1,n)+u*Noise(a+1,b+1,n));
 }
 static int Pack(int v){int c=(v*31+127)/255;return (c<<11)|(((v*63+127)/255)<<5)|c;}
 public static void Bake(string path,bool roof){
  byte[] gray=new byte[4096*4096];
  for(int y=0;y<4096;y++)for(int x=0;x<4096;x++){
   float speck=Noise(x,y,4096),cloud=Grain(x,y,256),grain=Grain(x,y,32);
   int u=x%512,v=y%1024;
   float lum;
   if(roof){
    lum=223+cloud*.065f+grain*.04f+speck*.045f+Noise(x/512,0,8)*.049f;
    lum-=Math.Max(0,Grain(x,y/16,16))*.15f;
    if(u<5)lum-=90;else if(u<10)lum+=21;else if(u<18)lum-=22;
    if(v<3)lum-=45;
    int dx=Math.Min(Math.Abs(u-34),Math.Abs(u-478)),dy=Math.Min(Math.Abs(v-36),Math.Abs(v-988));
    int d=dx*dx+dy*dy;
    if(d<90)lum=d<42?235:118;
    if(dx<6&&dy<132)lum-=Math.Max(0,22-dy*.18f);
   }else{
    lum=210+cloud*.14f+grain*.11f+speck*.17f+Grain(x,y,4)*.16f;
    if(Grain(x,y,8)>99)lum-=48;
    if(x%2048<6||y%2048<5)lum-=50;
    int dx=x%1024-512,dy=y%1024-512,d=dx*dx+dy*dy;
    if(d<550)lum-=d<350?62:24;
   }
   gray[y*4096+x]=(byte)Math.Max(0,Math.Min(255,lum));
  }
  using(var w=new BinaryWriter(File.Create(path))){
   var block=new int[16];
   for(int n=4096;n>0;n/=2){
    for(int y=0;y<n;y+=4)for(int x=0;x<n;x+=4){
     int min=255,max=0;
     for(int i=0;i<16;i++){
      int p=gray[Math.Min(n-1,y+i/4)*n+Math.Min(n-1,x+i%4)];
      block[i]=p;min=Math.Min(min,p);max=Math.Max(max,p);
     }
     w.Write((ushort)Pack(max));w.Write((ushort)Pack(min));uint code=0;
     if(Pack(max)>Pack(min))for(int i=0;i<16;i++){
      int k=((block[i]-min)*3+(max-min)/2)/(max-min);
      code|=(uint)(k==0?1:k==1?3:k==2?2:0)<<(2*i);
     }
     w.Write(code);
    }
    for(int y=0;y<n/2;y++)for(int x=0;x<n/2;x++){
     int i=2*y*n+2*x;gray[y*(n/2)+x]=(byte)((gray[i]+gray[i+1]+gray[i+n]+gray[i+n+1]+2)/4);
    }
   }
  }
 }
 public static Func<Stream> Reader(string path){return ()=>File.OpenRead(path);}
}