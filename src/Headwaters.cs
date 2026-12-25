using System;
namespace Forge {
partial class Port {
    // Profile samples wrap so the eastern edge has neither a seam nor a repeated peak.
    static float ProfileAt(float[] values,float t){
        float index=(t-(float)Math.Floor(t))*values.Length;
        int first=(int)index;
        float w=index-first;w*=w*(3-2*w);
        return values[first%values.Length]*(1-w)+values[(first+1)%values.Length]*w;
    }
    void Islet(float x,float z,float width,float length,float height,int seed){
        var r=new Random(seed);
        float R()=>(float)r.NextDouble();
        V centre=new V(x,BasinLevel,z);
        const int bands=8,sectors=47;
        float Elevation(float u,float theta)=>height*(.89f-u*u+.089f*u*(float)Math.Sin(3*theta)+.057f*u*(float)Math.Cos(7*theta+u))-.7f*u;
        V Point(float u,float theta){
            V axis=Polar(theta);
            return centre+new V(axis.x*u*width,Elevation(u,theta),axis.z*u*length);
        }
        for(int j=0;j<sectors;j++){
            float a=j*6.2831853f/sectors,b=(j+1)*6.2831853f/sectors;
            for(int k=0;k<bands;k++){
                float lo=k/(float)bands,hi=(k+1)/(float)bands;
                V p=Point(lo,a),q=Point(lo,b),s=Point(hi,a),t=Point(hi,b);
                int tint=k>=bands-2?0x736e5e:0x6b713f;
                float material=k>=bands-2?23:12;
                if(k>0)map.Tri(p,q,s,V.Cross(q-p,s-p).Unit,tint,material);
                map.Tri(q,t,s,V.Cross(t-q,s-q).Unit,tint,material);
            }
            float angle=a+.096f*R();
            V pt=Point(.87f+.12f*R(),angle);
            float size=.53f+1.54f*R();
            V edge=Polar(angle+.24f)*size;
            map.Block(pt,edge,V.Y*size*.48f,V.Cross(edge,V.Y)*.79f,0x78766d,23);
            if(j%3!=1)continue;
            float u=.16f+R()*.55f;
            V root=Point(u,angle);
            if(j%4==1)Aspen(root.x,root.z,6+R()*6,root.y-.36f,r);
            else Pine(root.x,root.z,7+R()*10,r,true,root.y-.57f);
        }
    }
    public int distantPines;
    void ValleyRim(){
        var random=new Random(23687);
        float R()=>(float)random.NextDouble();
        float[] Noise(int n){
            var values=new float[n];
            for(int j=0;j<n;j++)values[j]=R()*2-1;
            return values;
        }
        float Sin(float a)=>(float)Math.Sin(a);
        const int sectors=672,rows=13;
        for(int layer=0;layer<3;layer++){
            float[] mass=Noise(11+layer*2),fold=Noise(26+layer*5),spur=Noise(57),crack=Noise(139),scree=Noise(359);
            float[] coast=Noise(18),shelf=Noise(41);
            V[,] spine=new V[sectors,rows+1];
            float width=362+layer*67,depth=422+layer*55;
            for(int j=0;j<sectors;j++){
                float turn=j/(float)sectors;
                V axis=Polar(turn*6.2831853f);
                float dx=Math.Abs(axis.x)/width,dz=Math.Abs(axis.z)/(axis.z>0?depth:width);
                float ratio=Math.Min(dx,dz)/Math.Max(dx,dz);
                float radius=(1.014f-.061f*(float)Math.Pow(ratio,7))/Math.Max(dx,dz);
                float shoreline=ProfileAt(coast,turn)*15+ProfileAt(shelf,turn)*9;
                float region=ProfileAt(mass,turn);
                float saddle=(float)Math.Pow(.5f+.5f*Sin(18.84956f*turn+.74f+layer*.43f),3);
                float summit=layer==0?28+19*region:layer==1?68+33*region-27*saddle:122+54*region-41*saddle;
                if(layer==2){
                    // A distinct snow massif seen behind the reservoir and a lower western pass.
                    float delta=(turn-.223f)/.039f;
                    summit+=55*(float)Math.Exp(-delta*delta)-22*Sin(6.2831853f*(turn-.281f));
                }
                for(int k=0;k<=rows;k++){
                    float u=k/(float)rows;
                    float bend=turn+(1-u)*(.008f*Sin(turn*52)+.0037f*Sin(turn*136+u*3));
                    float ridge=.59f*ProfileAt(fold,bend)+.32f*ProfileAt(spur,bend)+.136f*ProfileAt(crack,bend)+.075f*ProfileAt(scree,bend);
                    float height=Math.Max(15,summit+(25+layer*14)*ridge);
                    float wear=ProfileAt(spur,bend+.0015f*u)*3+ProfileAt(crack,bend)*2;
                    float d=radius+shoreline+u*(83+layer*17)+2*wear+3*Sin(11*u+turn*69);
                    float slope=.71f*u+.29f*u*u*(3-2*u);
                    float y=-12+(12+height)*slope+u*(1-u)*13*ridge+wear;
                    spine[j,k]=new V(0,y,-160)+axis*d;
                }
            }
            V Normal(int j,int k){
                V tangent=spine[(j+1)%sectors,k]-spine[(j+sectors-1)%sectors,k];
                V slope=spine[j,Math.Min(k+1,rows)]-spine[j,Math.Max(k-1,0)];
                return V.Cross(tangent,slope).Unit;
            }
            for(int j=0;j<sectors;j++){
                int next=(j+1)%sectors;
                for(int k=0;k<rows;k++){
                    V a=spine[j,k],b=spine[next,k],c=spine[j,k+1],d=spine[next,k+1];
                    V na=Normal(j,k),nb=Normal(next,k),nc=Normal(j,k+1),nd=Normal(next,k+1);
                    map.Tri(a,b,c,na,0x767065,14);
                    map.v[map.count-2].n=nb;map.v[map.count-1].n=nc;
                    map.Tri(b,d,c,nb,0x767065,14);
                    map.v[map.count-2].n=nd;map.v[map.count-1].n=nc;
                    if(layer>0||a.y<1||a.y>45||na.y<.56f)continue;
                    // Root each silhouette on the corresponding triangle, leaving clearings.
                    float density=.59f+.23f*Sin(a.z*.071f)+.29f*Sin(a.x*.13f+a.z*.12f);
                    for(int tree=0;tree<3;tree++){
                        if(R()>density)continue;
                        float x=R(),z=R(),h=3.1f+R()*7.8f;
                        V basePt=x+z<1?a+(b-a)*x+(c-a)*z:d+(c-d)*(1-x)+(b-d)*(1-z);
                        if(basePt.z>192&&basePt.y<BasinLevel-.24f)continue;
                        distantPines++;
                        int tint=0x1a3023+random.Next(26)*0x010101;
                        float twist=R()*3.14f;
                        for(int side=0;side<2;side++){
                            V radial=Polar(twist+side*1.5708f)*h*(.184f+.061f*R());
                            V start=basePt-V.Y*.37f,tip=basePt+V.Y*h;
                            map.Tri(start-radial,start+radial,tip,V.Y,tint,34);
                            int v=map.count-3;
                            map.v[v].u=-1;map.v[v+1].u=1;map.v[v+2].u=0;
                            map.v[v].v=map.v[v+1].v=0;map.v[v+2].v=1;
                        }
                    }
                }
            }
        }
    }
}
}
