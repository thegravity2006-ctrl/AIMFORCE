cbuffer View : register(b0) {
    float4 eye, rightAxis, upAxis, forwardAxis, props, leftFoot, rightFoot;
    float4 wetEye, wetRight, wetUp, wetDir, treadL, treadR;
};
Texture2D ui : register(t0);
Texture2D<float> shadow : register(t1);
Texture2D<float> grain : register(t2);
Texture2D<float> closeShadow : register(t3);
Texture2D branchAtlas : register(t4);
Texture2D signs : register(t5);
Texture2D illumination : register(t6);
Texture2D waterMirror : register(t7);
Texture2D<float> cover : register(t8);
Texture2D routeBoards : register(t9);
Texture2D<float4> levelLights : register(t10);
SamplerState linearWrap : register(s0);

// Labels store pixel positions in legacy 2048-unit coordinates.
float3 labelAt(float2 at){
    uint w,h;
    signs.GetDimensions(w,h);
    return signs.SampleLevel(linearWrap,at*(2048.0/float2(w,h)),0).rgb;
}
static const float3 sun = float3(.55709,.74278,.37139);
static const float3 east = float3(.5547,0,-.83205);
static const float3 north = float3(-.618,.66953,-.412);
float3 LightPos(float3 p) {
    if(props.w>.5){p-=float3(0,4,-160);return float3(dot(p,east)/508,dot(p,north)/410,.5-dot(p,sun)/1090);}
    p-=float3(0,0,19);
    return float3(dot(p,east)/45,dot(p,north)/45,.5-dot(p,sun)/130);
}
float3 NearLight(float3 p){
    p-=eye.xyz+forwardAxis.xyz*2.8;
    return float3(dot(p,east)/6.6,dot(p,north)/6.6,.5-dot(p,sun)/27);
}
struct Pixel {
    float4 pos:SV_Position;
    float3 wp:TEXCOORD0;
    float3 n:TEXCOORD1;
    float4 col:TEXCOORD2;
    float2 local:TEXCOORD3;
    float visible:SV_ClipDistance0;
};
struct Quad {float4 pos:SV_Position;float2 uv:TEXCOORD0;};
Quad Screen(uint id:SV_VertexID) {
    Quad o;
    o.uv=float2((id<<1)&2,id&2);
    o.pos=float4(o.uv*float2(2,-2)+float2(-1,1),.999999,1);
    return o;
}
float4 Overlay(Quad q):SV_Target {return ui.Sample(linearWrap,q.uv);}
bool plant(float m){return abs(m-11)<.1 || (m>18.5 && m<21.5);}
float4 foliage(Pixel i,float lod){
    float m=i.col.w;
    float2 tile=float2(abs(m-19)<.5||abs(m-21)<.5?1:0,m>19.5?1:0);
    lod=clamp(lod,0,7);
    float pad=.00068*exp2(lod);
    float2 coord=clamp(i.n.xy,pad,1-pad);
    float4 layer=branchAtlas.SampleLevel(linearWrap,(tile+coord)*.5,lod);
    // Keep the same surviving silhouette in the shadow and colour passes.
    float threshold=lerp(.35,m>19.5?.21:(m<12?.145:.29),smoothstep(1,6,lod));
    float2 edge=abs(i.n.xy-.5);
    float taper=smoothstep(.42,.5,max(edge.x,edge.y));
    clip(layer.a-threshold-.65*taper);
    return layer;
}
Pixel World(float3 p:TEXCOORD0,float3 n:TEXCOORD1,float4 c:TEXCOORD2,float2 uv:TEXCOORD3) {
    Pixel o;
    if(abs(c.w-209)<.5){
        p.x+=.037*(1-uv.y)*sin(forwardAxis.w*13.1+uv.x*.74);
    }
    if(abs(c.w-38)<.5){
        float u=uv.x;
        float3 flow=float3(.881,0,.473);
        float3 side=float3(-.473,0,.881);
        float strength=props.w>3.5?1:(props.w>2.5?.28:.588);
        float phase=forwardAxis.w*(3+3.2*strength)-u*7.83;
        float wave=sin(phase)*.139+sin(phase*1.813)*.039;
        float sway=u*(.079+strength*.43)*sin(phase*.678);
        float droop=(1-strength)*1.66*u*u;
        p+=side*sway-flow*(.22*droop+.076*u);
        p.y-=droop+.27*u-wave*u;
        n=normalize(n+flow*(n.y*(.19+.63*droop)+.113*cos(phase)*u));
    }
    if(abs(c.w-39)<.5){
        float angle=forwardAxis.w*(props.w>3.5?8.44:props.w>2.5?2.28:4.2)+uv.x+.57*sin(forwardAxis.w*2.14);
        float s=sin(angle),co=cos(angle);
        float2x2 turn=float2x2(co,-s,s,co);
        p.xz=uv+mul(turn,p.xz-uv);
        n.xz=mul(turn,n.xz);
    }
    if(c.w>40.5 && c.w<44.5){
        c.w-=40;
        float wave=forwardAxis.w*2.03+uv.x*.894+.4*uv.y;
        float2 a=float2(.069*cos(wave),.054*sin(wave*1.235));
        float2 offset=p.xz-uv;
        float h=p.y-(uv.y>188?9.01:-1.385);
        p.y+=sin(wave)*.061-dot(offset,a);
        p.xz+=a*h;
        n=normalize(n+float3(a.x*n.y,-dot(n.xz,a),a.y*n.y));
        if(c.w>3.5)c.rgb*=.67+.56*smoothstep(.69,.84,sin(wave*.91));
    }
    if(abs(c.w-202)<.5 && eye.w!=1){
        float wind=forwardAxis.w*2.17+dot(p.xz,float2(.43,.62));
        float flick=.65*sin(wind)+.35*sin(2.14*wind+uv.y*2);
        p.xz+=float2(.0028,.0013)*flick*uv.y*uv.y;
        p.y+=.0017*sin(wind*1.82+uv.y)*uv.y*uv.y;
    }
    if(abs(c.w-35)<.5 && eye.w!=1){
        float flow=forwardAxis.w*4.57+uv.x*44;
        float pulse=(.21*sin(flow+uv.y*4.2)+.169*sin(1.51*flow))*sin(uv.y*3.14159);
        p.y+=pulse;
        p.z+=.168*cos(flow*.67+uv.y*3);
    }
    if(abs(c.w-17)<.5 && eye.w!=1){
        p.z+=uv.y*.115*sin(uv.x*102+forwardAxis.w*7.4-uv.y*12);
        p.y+=uv.y*.071*cos(uv.x*43-forwardAxis.w*6+uv.y*22);
    }
    if(plant(c.w) && eye.w!=1){
        float gust=sin(dot(p.xz,float2(.48,.27))+forwardAxis.w*1.84);
        float oscillate=.63*gust+.37*sin(p.y*2.42+forwardAxis.w*3.01+p.z);
        float sway=(1-n.y)*(1-n.y)*(c.w>19.5?.076:.111)*(props.w>3.5?1.79:1);
        p.xz+=float2(.76,.34)*sway*oscillate;
    }
    o.wp=p;o.n=n;o.col=c;o.local=uv;
    // Clip the submerged part of a pier before rasterization and never
    // feed the reflection target back into itself.
    o.visible=eye.w==4?(abs(c.w-6)<.5?-1:p.y-leftFoot.w-.004):1;
    if(eye.w==5){
        // Depth measures the first surface struck from above. Small foliage
        // cards are deliberately porous and do not keep the ground dry.
        o.pos=float4(p.x/384,-(p.z+160)/384,(56-p.y)/64,1);
        if(plant(c.w)||abs(c.w-34)<.5)o.visible=-1;
    }
    else if(eye.w==3)o.pos=float4(NearLight(p),1);
    else if(eye.w==1) o.pos=float4(LightPos(p),1);
    else {
        float3 v=p-eye.xyz;
        float3 view=eye.w==2?p:float3(dot(v,rightAxis.xyz),dot(v,upAxis.xyz),dot(v,forwardAxis.xyz));
        float scale=eye.w==2?.56:upAxis.w;
        o.pos=float4(view.x*upAxis.w/(rightAxis.w*scale),view.y/scale,1.000018*view.z-.031,view.z);
    }
    if(abs(c.w-209)<.5 && (props.w<3.5 || eye.w==1 || eye.w==3 || eye.w==5))o.visible=-1;
    return o;
}
float Depth(Pixel i):SV_Target {
    if(plant(i.col.w))foliage(i,log2(max(.1,i.n.z*(eye.w==1?props.x*(props.w>.5?920:90):.0128))));
    return i.pos.z;
}
float noise(float2 uv){return grain.SampleLevel(linearWrap,uv/256,0);}
float fBm(float2 p){return noise(p)*.54+noise(p*2.15)*.26+noise(p*4.2)*.13+noise(p*8.5)*.07;}
// Depth-tested, back-to-front wisps use premultiplied alpha, independently of rain.
float4 Plume(Pixel i):SV_Target{
    float t=forwardAxis.w, layer=i.col.w-42;
    float h=i.local.y, s=h/24, d=distance(eye.xyz,i.wp);
    float crosswind=dot(float2(.72,.31),float2(i.n.z,-i.n.x));
    float drift=(props.w>3.5?5.2:3.2)*crosswind*s*s;
    float a=i.local.x-drift-.052*h*sin(h*.46-t*.88+.34*layer);
    float w=.29+min(d*.005,1.2)+.196*h;
    clip(w*1.55-abs(a));
    float2 q=float2(a,h-t*(1.52+.21*layer))*(1.1/(1+.068*h))+layer*16;
    float curl=fBm(q*.86+float2(-.34*t,.38*t))-.5;
    float detail=fBm(q*1.64+curl*2.73);
    float fume=1-smoothstep(.1,1.22,abs(a)/w-.95*curl-.48*(detail-.5));
    float alpha=saturate(fume*(.44+.74*(detail-.35))*(1-smoothstep(.4,1,s)))*smoothstep(.5,3,d);
    clip(alpha-.016);
    float3 tint=lerp(float3(.018,.47,.174),float3(.37,1,.489),saturate(detail+curl*.85+.14-a*.034));
    return float4(tint*alpha,alpha);
}
// Rain is a world-space volume that follows the camera only when a drop
// exits the volume. The roof map handles occlusion through open windows.
float stopHeight(float2 pos){
    float2 uv=(pos+float2(384,544))/768;
    return 56-64*cover.Load(int3(clamp(uv,0,.99999)*2048,0));
}
struct Drop {
    float4 pos:SV_Position;
    float3 pointInWorld:TEXCOORD0;
    float3 data:TEXCOORD1;
};
float hashDrop(uint a){
    a^=a>>16;a*=0x7feb352du;a^=a>>15;a*=0x846ca68bu;a^=a>>16;
    return (a&0x00FFFFFFu)*(1.0/16777216.0);
}
Drop Raindrops(uint id:SV_VertexID){
    uint drop=id/6,vertex=id%6;
    float3 seed=float3(hashDrop(drop*7+3),hashDrop(drop*7+4),hashDrop(drop*7+5));
    float t=forwardAxis.w;
    float wind=sin(t*.83)+.42*cos(t*1.79);
    float size=hashDrop(drop*7+6);
    float3 speed=float3(3.19+.83*wind,-13.61-5.01*size,1.71+.32*wind);
    float3 drift=float3(t*3.19+sin(t)*.88,speed.y*t,t*1.71+sin(t*.83)*.33);
    float3 volume=float3(25,19,25);
    float3 v=(frac(seed+(drift-eye.xyz)/volume+.5)-.5)*volume;
    float depth=dot(v,forwardAxis.xyz);
    float side=vertex==0||vertex==3||vertex==5?-1:1;
    float along=vertex==0||vertex==1||vertex==3?0:1;
    float width=clamp(depth*upAxis.w*1.23/props.z,.0013,.015);
    v+=speed*(along-.5)*(.011+.012*size)+rightAxis.xyz*width*side;
    float3 pc=float3(dot(v,rightAxis.xyz),dot(v,upAxis.xyz),dot(v,forwardAxis.xyz));
    Drop o;
    o.pos=float4(pc.x/rightAxis.w,pc.y/upAxis.w,1.000018*pc.z-.031,pc.z);
    o.pointInWorld=eye.xyz+v;
    float fade=smoothstep(.71,1.9,depth)*(1-smoothstep(7.41,9.46,length(v)));
    o.data=float3(side,along,fade*(.14+.34*size*size));
    return o;
}
float4 Precipitation(Drop d):SV_Target{
    clip(d.data.z-.003);
    clip(d.pointInWorld.y-stopHeight(d.pointInWorld.xz)-.025);
    float opacity=d.data.z*(1-d.data.x*d.data.x)*sin(3.14159*d.data.y);
    return float4(float3(.714,.857,.93)*opacity,opacity);
}
// Moving ring fronts on wet surfaces. Two cellular scales break up the grid.
float ring(float2 p,float t){
    float2 cell=floor(p);
    float2 centre=.23+.54*float2(noise(cell+.5),noise(cell.yx+32.5));
    float cycle=frac(t+noise(cell+93.5));
    float radius=length(frac(p)-centre);
    float crest=radius-.207*cycle;
    float edge=1-smoothstep(.007,.032,abs(crest));
    float secondary=1-smoothstep(.004,.025,abs(crest+.048));
    return (edge+.341*secondary)*(1-cycle)*smoothstep(.0,.156,cycle);
}
float rings(float2 p){
    float t=forwardAxis.w;
    return ring(p*2.11,t*1.91)+.69*ring(p.yx*3.36+1.55,t*2.52);
}
// Beads stay fixed in the local material coordinates when the wearer turns.
float3 beads(float2 p,float frequency,float travel){
    float2 uv=p*frequency;
    float2 tile=floor(uv);
    float bias=noise(tile+.5);
    float2 centre=.217+.561*float2(noise(tile+78.5),noise(tile.yx+31.5));
    float2 delta=frac(uv)-centre;
    delta.y+=(.18*travel)*sin(forwardAxis.w*(1.71+bias)+6.283*bias);
    float size=.052+.137*bias;
    float2 q=delta*float2(1,.927)/size;
    float shape=saturate((1-dot(q,q))*4.9)*smoothstep(.25,.85,bias);
    float sparkle=pow(saturate(1-length(q+float2(.24,-.446))),3.28);
    return float3(q*shape,sparkle*shape);
}
float3 skyColor(float3 d) {
    float mu=saturate(dot(d,sun));
    float3 sky=lerp(float3(.99,.882,.726),float3(.235,.494,.661),pow(saturate(d.y*1.65),.61));
    // Curved cloud layer keeps distant markings from stretching into rays.
    float h=saturate(d.y);
    float2 p=d.xz*(5.8/(.29+sqrt(.11+h*h)))+float2(.009,-.0027)*forwardAxis.w;
    float shape=fBm(p*.78);
    float2 warp=float2(shape,noise(p*1.3));
    float2 q=p*2.13+1.36*warp;
    float detail=fBm(q)+.11*(fBm(q*3.04)-.5);
    float thickness=.66*shape+.34*detail;
    float cloud=smoothstep(.446,.642,thickness)*smoothstep(.01,.16,h);
    float sunlight=saturate(.54+2.4*(thickness-fBm(p*.78+float2(.18,.11))));
    float3 cloudColor=lerp(float3(.631,.708,.766),float3(.999,.959,.864),sunlight+.28*detail);
    sky=lerp(sky,cloudColor,cloud*.89);
    if(abs(props.w-2)<.25){
        float3 evening=lerp(float3(1,.657,.373),float3(.226,.324,.527),pow(saturate(d.y*1.36),.66));
        sky=lerp(evening,lerp(float3(.496,.382,.395),float3(1,.76,.50),sunlight),cloud*.79)+float3(.36,.146,.034)*pow(mu,3);
    }
    if(props.w>3.5){
        float2 layer=p*.774+float2(-.016,.009)*forwardAxis.w;
        float cell=fBm(layer+shape*.35);
        float cirrus=fBm(layer*3.1+cell*.82);
        float bank=smoothstep(.09,.47,h);
        float wall=smoothstep(.317,.736,.56*cell+.27*thickness+.17*cirrus);
        float3 lightSky=lerp(float3(.526,.623,.669),float3(.255,.352,.427),saturate(h*.91));
        float3 rainSky=lerp(lightSky,float3(.154,.208,.282),(.16+.77*wall)*bank+.128*wall);
        float lightShaft=smoothstep(.24,.59,.661-cell+.25*shape)*pow(mu,4.72);
        return rainSky+float3(.269,.264,.238)*lightShaft+(.055*detail+.057*cirrus-.057)*bank;
    }
    if(props.w>2.5)return lerp(float3(.67,.728,.761),float3(.349,.44,.498),saturate(h*.97+cloud*(.48-.19*sunlight)))+.115*pow(mu,8);
    return sky+float3(1,.829,.53)*(.43*pow(mu,10)+.57*pow(mu,96)+1.3*pow(mu,2400));
}
float4 Sky(Quad q):SV_Target {
    float2 xy=q.uv*float2(2,-2)+float2(-1,1);
    float3 d=normalize(forwardAxis.xyz+rightAxis.xyz*xy.x*rightAxis.w+upAxis.xyz*xy.y*upAxis.w);
    return float4(skyColor(d),1);
}
float Light(float3 p,float3 n){
    float3 ls=LightPos(p+n*(props.w>.5?.062:.035));
    float2 uv=ls.xy*float2(.5,-.5)+.5;
    if(any(abs(ls.xy)>.995))return 1;
    // Compare the actual depth samples before filtering. Interpolating depth
    // across a roof edge creates a moving staircase on sunlit concrete.
    float2 pixels=uv/props.x;
    int2 texel=(int2)floor(pixels);
    float2 rel=frac(pixels)-.5;
    float2 wa=.5*(.5-rel)*(.5-rel),wb=.5*(.5+rel)*(.5+rel);
    float3 wx=float3(wa.x,1-wa.x-wb.x,wb.x);
    float3 wy=float3(wa.y,1-wa.y-wb.y,wb.y);
    float s=0;
    [unroll]for(int j=0;j<3;j++){
        float row=0;
        [unroll]for(int k=0;k<3;k++){
            float z=shadow.Load(int3(texel+int2(k-1,j-1),0));
            row+=wx[k]*saturate((z-ls.z+.00019)*3600+.45);
        }
        s+=wy[j]*row;
    }

    float3 nearP=NearLight(p+n*.011);
    float strength=saturate((.995-max(abs(nearP.x),abs(nearP.y)))*8);
    if(eye.w!=4 && strength>0 && nearP.z>0 && nearP.z<1){
        float cast=0;
        float2 nearUV=nearP.xy*float2(.5,-.5)+.5;
        [unroll]for(int u=-1;u<=1;u++)[unroll]for(int v=-1;v<=1;v++)
            cast+=saturate((closeShadow.SampleLevel(linearWrap,nearUV+float2(u,v)*.00097,0)-nearP.z+.00047)*2200+.55);
        s=lerp(s,min(s,cast/9),strength);
    }
    return s;
}
// A short capsule follows the tread in three dimensions. Lifted heels
// quickly lose their narrow contact shadow, retaining softer occlusion.
float soleContact(float3 p, float3 axis){
    // Match the two contact lobes of the boot. The toe and heel remain
    // separate so the shadow shrinks onto the loaded edge on push-off.
    float along=dot(p,axis);
    float3 fore=p-axis*clamp(along,.009,.148);
    float3 heel=p-axis*clamp(along,-.145,-.078);
    float a=dot(fore,fore),b=dot(heel,heel);
    float3 mid=p-axis*clamp(along,-.096,.097);
    return .59*exp(-min(a*186,b*222))+.29*exp(-dot(mid,mid)*61)+.12*exp(-dot(p,p)*15);
}
float4 Shade(Pixel i):SV_Target {
    float mat=i.col.w;
    float3 n=normalize(i.n);
    float4 needles=float4(0,0,0,0);
    if(plant(mat)){
        float footprint=i.n.z*length(eye.xyz-i.wp)*upAxis.w*1.62/props.z;
        needles=foliage(i,log2(max(footprint,.1)));
        n=float3(.05,.97,-.24);
    }
    bool hand=eye.w==2;
    float3 p=i.wp;
    float3 v=hand?-p:eye.xyz-p;
    float dist=length(v);
    float3 dir=normalize(v);
    float3 c=i.col.rgb;
    float2 uv=abs(n.y)>.69?p.xz:(abs(n.z)>.6?p.xy:p.zy);
    float shade=hand?1:Light(p,n);
    float diffuse=saturate(dot(n,sun));
    float3 sky=float3(.476,.568,.664)*(.85+.32*n.y);
    float3 warm=float3(1,.853,.66)*(.19+.63*diffuse);
    if(abs(props.w-2)<.25){sky*=float3(.76,.69,.78);warm*=float3(1.19,.87,.62);}
    if(props.w>2.5){sky*=float3(1.01,1.07,1.12);warm*=.33;}
    if(props.w>3.5){sky*=float3(.756,.84,.889);warm*=.42;}
    float3 light=sky+warm*shade;
    float4 field=0;
    float level=p.z>=154?10.8:0;
    float height=abs(p.y-level);
    if(props.w>.5 && !hand && abs(p.x)<354 && p.z>-514 && p.z<194){
        field=illumination.SampleLevel(linearWrap,(p.xz+float2(360,520))/720,0);
        float lift=1-smoothstep(5.88,6.36,height);
        field.gba*=lift;
        // Last rows of the light atlas give the relevant building, storey range
        // and tile-relative offset of the two-metre cell, without searching 36 bounds.
        float interior=0;
        [branch] if(dist<96 && p.y>=level-.03 && height<13.29){
            float2 grid=(p.xz+float2(360,520))*.5;
            float4 cell=round(levelLights.Load(int3(int2(grid)+int2(0,1536),0))*255);
            float firstLevel=floor(cell.a*.01+.0001);
            float tier=floor(max(0,p.y-level+.006)/3.32);
            [branch] if(cell.b>0 && tier>=firstLevel && tier<cell.a-firstLevel*100){
                float tileID=cell.b-1+tier;
                float row=floor(tileID/12);
                float2 loc=clamp(cell.rg+frac(grid)*8,.5,127.5);
                float2 addr=(128*float2(tileID-row*12,row)+loc)/float2(1536,1896);
                float4 floorMap=levelLights.SampleLevel(linearWrap,addr,0);
                interior=floorMap.a*(1-smoothstep(63,96,dist));
                field=lerp(field,floorMap,interior);
                height=lerp(height,max(0,p.y-level-tier*3.32),interior);
            }
        }
        light*=1-float3(.43,.39,.28)*field.a*(1-shade*.96);
        float falloff=(.76+.24*saturate(n.y+1))*(1-.75*shade);
        light+=(float3(.69,.457,.213)*field.g+float3(.098,.34,.456)*field.b)*falloff;
        float3 reflected=field.g*float3(.155,.112,.093)+field.b*float3(.214,.22,.225);
        light+=reflected*interior*(.43+.41*saturate(n.y))*(1-.56*shade);
        light-=max(0,light-1.04)*.56*interior;
        float contact=field.r*(abs(mat-12)<.5?1:1-smoothstep(.045,lerp(1.09,.68,interior),height));
        float3 a=p-leftFoot.xyz,b=p-rightFoot.xyz;
        float feet=0;
        [branch] if(dist<14 && n.y>.37 && min(dot(a,a),dot(b,b))<.68)
            feet=max(soleContact(a,treadL.xyz),soleContact(b,treadR.xyz))*(1-smoothstep(10,14,dist));
        light*=(1-.59*contact)*(1-.54*feet*(1-.4*contact));
    }
    if(mat<1.5){
        float broad=fBm(uv*.72)-.5;
        float detail=(noise(uv*67)-.5)*saturate(1.15-dist*.059);
        float stain=noise(uv*float2(3,.4))-.5;
        c*=1+broad*.28+detail*.105+stain*.095;
        if(mat<.5){
            float2 tile=abs(frac(uv/4)-.5);
            float gap=max(tile.x,tile.y);
            c*=1-.31*smoothstep(.495,.499,gap)*saturate(1-dist/36);
            c*=1-.27*smoothstep(.2,.52,abs(frac((p.x+1.2)/9)-.5))*(.55+noise(uv*.5));
        }else{
            c*=.77+.23*smoothstep(-.12,1.25,p.y+.2*stain);
            if(props.w>.5 && abs(n.y)<.25){
                float2 block=abs(frac(uv/float2(3,1.5))-.5);
                float seam=smoothstep(.495,.5,max(block.x,block.y));
                float streaks=fBm(uv*float2(3.1,.23));
                c*=1-.21*seam-.14*smoothstep(.51,.76,streaks);
                c*=1-.14*smoothstep(.68,.87,noise(uv*28));
            }
        }
    }
    if(mat>=1.5 && mat<2.5){
        c*=.94+.11*noise(uv*float2(8,1));
        if(props.w>.5 && !hand){
            float fleck=noise(uv*27);
            float stain=fBm(uv*float2(2.4,.51));
            float decay=smoothstep(.62,.79,stain+.12*fleck-.05);
            c=lerp(c,c*float3(.79,.63,.49),decay);
            c*=.98+.07*(fleck-.5);
        }
        c*=.8+.2*smoothstep(.0,.74,p.y);
    }
    if(hand){
        float grit=(noise(uv*1650)-.5)*.115;
        c*=1+grit;
        light=float3(.64,.74,.83)+float3(.81,.68,.5)*saturate(dot(n,float3(-.52,.79,-.22)));
    }
    float rim=pow(saturate(1-abs(dot(n,dir))),3);
    float spec=pow(saturate(dot(n,normalize(dir+sun))),22);
    float3 outcol=c*light;
    if(mat>=1.5)outcol+=(.12*spec+.085*rim)*(.4+shade);
    // Unlit fallback must precede all specialized materials.
    if(mat>3.5)outcol=c;
    // Workbench contact maps share a 3 by 2 area of the existing sign atlas.
    // The top is addressed in bench coordinates even in mirrored buildings.
    [branch]if(abs(mat-93)<.5){
        float2 st=i.local;
        float2 tile=floor(st);
        float2 ratio=frac(st);
        float2 addr=float2(0,4480)+(tile+clamp(ratio,.003,.997))*float2(640,256);
        float2 masks=labelAt(addr/2048).rg;
        float2 d=(.5-abs(ratio-.5))*float2(3.09,1.25);
        float edge=min(d.x,d.y);
        float scale=1-smoothstep(.009,.032,max(fwidth(uv.x),fwidth(uv.y)));
        float wear=noise(uv*float2(21,89));
        float hairline=noise(uv*float2(4,274))-.5;
        float speckle=noise(uv*135)-.5;
        float ring=abs(length((ratio-float2(.644,.871))*float2(3.09,1.25))-.069);
        float print=1-smoothstep(.001,.007,ring);
        float chip=(1-smoothstep(.002,.059,edge))*smoothstep(.496,.879,wear+speckle*.26);
        float3 surface=lerp(c,float3(.51,.55,.539),.24+.76*chip);
        float grain=scale*(hairline*.119+speckle*.096-.115*print);
        float ao=(1-.606*masks.r)*(1-.365*masks.g)*(.67+.33*smoothstep(0,.37,ratio.y));
        float highlight=pow(saturate(dot(n,normalize(dir+float3(.13,1,-.42)))),24);
        float polish=.79+.198*wear+.084*speckle;
        outcol=ao*(surface*(.921+grain)*(.083+light)+(.19*highlight+.069*rim)*polish);
    }
    [branch]if(abs(mat-97)<.5){
        float veins=noise(p.xz*34);
        float band=sin(125*p.x-39*p.z+22*p.y+veins*4);
        float fleck=noise(uv*169);
        float stone=.794+.382*veins+.269*(fleck-.5)+.19*band;
        float3 quartz=lerp(c*stone,float3(.74,.676,.593),smoothstep(.837,.968,fleck+.067*band));
        outcol=quartz*(light+.065)+.044*spec;
    }
    [branch]if(mat>93.5 && mat<96.5){
        float fade=1-smoothstep(.008,.037,max(fwidth(uv.x),fwidth(uv.y)));
        float grit=noise(uv*126)-.5;
        float stroke=noise(uv*float2(13,251))-.5;
        float wipe=noise(uv*float2(5.4,9.66))-.5;
        float metal=1-step(94.5,mat);
        float soft=step(95.5,mat);
        float key=pow(saturate(dot(n,normalize(dir+float3(-.36,.81,.41)))),lerp(28,55,metal));
        float sheen=(.084+.198*metal)*(1-.83*soft);
        float3 panel=c*(.995+.076*wipe+fade*(.093*grit+.165*stroke*metal));
        float grooved=1-.26*(1-smoothstep(.005,.105,abs(p.y-1.0475)));
        outcol=panel*(light+.086)*grooved+sheen*(key+.59*rim+.435*spec);
    }
    // Painted steel cabinet, edge-crushed shipping carton and a recessed ribbed mat.
    // Normalized local coordinates keep the contact marks attached to hardware.
    [branch]if(mat>89.5 && mat<92.5){
        float2 st=i.local;
        float2 footprint=fwidth(st);
        float fine=1-smoothstep(.005,.026,max(footprint.x,footprint.y));
        float2 border=.5-abs(st);
        float edge=min(border.x,border.y);
        float grain=noise(uv*134)-.5;
        float soot=fBm(uv*float2(4.56,8.7));
        float3 finish=c*(.947+.123*soot+.13*fine*grain);
        if(mat<90.5){
            float lip=smoothstep(.014,.019,edge)*(1-smoothstep(.018,.026,edge));
            float2 grip=max(0,abs(st-float2(0,.273))-float2(.167,.03));
            float shadow=1-smoothstep(.012,.111,length(grip));
            float scuff=smoothstep(.512,.879,soot+grain*.268)*(1-smoothstep(.001,.05,edge));
            finish=lerp(finish,float3(.78,.73,.637),scuff*.786);
            finish*=1-.231*lip-.381*shadow-.23*smoothstep(.33,.5,abs(st.y));
            finish+=.067*smoothstep(.009,.012,edge)*(1-smoothstep(.013,.018,edge))*fine;
        }else if(mat<91.5){
            float seam=1-smoothstep(.003,.012,abs(st.y-.448));
            float crumple=1-smoothstep(.001,.097,edge);
            float fiber=sin(st.x*633+.79*soot);
            finish*=1-.156*seam+.038*fine*fiber+(.235*grain-.169)*crumple;
            finish*=.73+.27*smoothstep(-.5,-.34,st.y);
        }else{
            float2 q=st*float2(19,6);
            float groove=abs(frac(q.x+abs(frac(q.y)-.5)*.507)-.5);
            float ring=1-smoothstep(.023,.04,min(border.y,border.x*3.4));
            float aa=max(footprint.x*19,footprint.y*6);
            float tread=smoothstep(.094,.147,groove)-.78;
            finish*=.967+.364*tread*(1-smoothstep(.168,.47,aa))-.317*ring;
            finish*=1-.52*smoothstep(.126,.508,st.y);
        }
        outcol=finish*(light+.053)+(.063*spec+.054*rim)*(1-step(91.5,mat));
    }
    // Facade cladding and courtyard materials use metre-scaled world UVs.
    // Fade subpixel details before they become visible as moving interference.
    [branch]if(mat>51.5 && mat<55.5){
        float2 footprint=fwidth(uv);
        float fadeFine=1-smoothstep(.012,.048,max(footprint.x,footprint.y));
        float grit=noise(uv*64)-.5;
        float patch=fBm(uv*float2(.82,.57))-.5;
        float3 tone=c;
        if(mat<52.5){
            float2 joints=abs(frac(uv*float2(.743,1.11))-.5);
            float groove=smoothstep(.479,.499,max(joints.x,joints.y));
            float damp=noise(uv*float2(5.6,.31));
            float rib=abs(frac(uv.y*8.37)-.5);
            float band=saturate(.84+.24*smoothstep(-.17,1.14,p.y));
            tone*=band*(.965+.151*patch-.25*groove*fadeFine+.14*grit*fadeFine);
            tone*=1-.115*smoothstep(.49,.8,damp+grit*.097)-.106*fadeFine*smoothstep(.305,.46,rib);
            float bolt=length(joints-float2(.425,.388));
            tone+=float3(.07,.062,.052)*(1-smoothstep(.014,.026,bolt))*fadeFine;
        }else if(mat<53.5){
            float2 cell=abs(frac(uv*float2(3.01,3.613))-.5);
            float trace=smoothstep(.406,.491,max(cell.x,cell.y));
            float bus=smoothstep(.448,.481,abs(frac(uv.y*1.33)-.5));
            float3 reflected=reflect(-dir,n);
            tone*=.75+.39*noise(floor(uv*float2(3.01,3.613)))+.05*patch;
            tone+=float3(.28,.31,.318)*max(trace,bus)*saturate(1.34-dist*.027);
            tone+=float3(.049,.121,.154)*saturate(reflected.y+.52);
        }else if(mat<54.5){
            float2 grid=abs(frac(uv*float2(.73,.615))-.5);
            float edge=smoothstep(.479,.499,max(grid.x,grid.y));
            float stains=smoothstep(.591,.833,fBm(uv*1.781)+.18*grit);
            float wear=(noise(uv*18)-.5)*(1-smoothstep(.036,.087,max(footprint.x,footprint.y)));
            tone*=1+.266*patch-.323*edge*fadeFine-.24*stains+.136*wear+.176*grit*fadeFine;
            tone=lerp(tone,tone*float3(.62,.657,.556),.58*stains);
        }else{
            float board=floor(uv.x*4.36);
            float split=smoothstep(.423,.5,abs(frac(uv.x*4.36)-.5));
            float grain=noise(float2(uv.x*68+patch*11,uv.y*3.6));
            float sheen=noise(float2(board,5.17));
            tone*=.88+.223*sheen+.18*patch-.37*split*fadeFine+fadeFine*(grain-.5)*.28;
        }
        outcol=tone*light+(.071*spec+.051*rim)*(.5+.5*shade);
    }
    if(mat>2.5 && mat<3.5){
        float3 reflected=reflect(-dir,n);
        float stripe=.04*sin(floor(uv.x*2.2)*11);
        float cloud=fBm(reflected.xz*5+float2(.04,reflected.y*2));
        outcol=lerp(c*.81,float3(.65,.81,.89),saturate(.17+stripe+rim*.43+cloud*.48+reflected.y*.32))*(.75+.24*shade);
    }
    // The outer pane reflects the valley; the inside has etched safety glass.
    [branch]if(mat>44.5 && mat<46.5){
        float2 pane=i.local;
        float3 ray=reflect(-dir,n);
        float grit=noise(uv*58)-.5;
        float smear=fBm(uv*float2(5.3,.49));
        float band=1-smoothstep(.0,.092,min(abs(pane.y-.66),abs(pane.y+.66)));
        float flank=1-smoothstep(.0,.067,abs(frac(pane.x/.846+.5)-.5));
        float3 sheen=float3(.59,.765,.87);
        if(mat<45.5){
            float2 az=ray.xz*(17.6+.03*smear);
            float ridge=.022+.181*fBm(az*.53)+.044*noise(az*3.31);
            float cut=smoothstep(ridge-.013,ridge+.013,ray.y);
            float clouds=fBm(az*.46+float2(.01*forwardAxis.w,2.4*ray.y));
            float3 horizon=lerp(float3(.91,.849,.735),float3(.319,.611,.774),saturate(ray.y*2.83));
            horizon=lerp(horizon,float3(.887,.904,.892),smoothstep(.51,.67,clouds));
            if(props.w>2.5)horizon*=float3(.68,.746,.807);
            if(abs(props.w-2)<.25)horizon*=float3(1.18,.762,.645);
            float3 land=lerp(float3(.25,.283,.284),float3(.096,.197,.171),smoothstep(-.33,.065,ray.y));
            float3 mirror=lerp(land*(.785+.34*noise(az*1.87)),horizon,cut);
            float blind=.15*(1-smoothstep(.13,.32,abs(frac((pane.y+.3*ray.y)*8)-.5)));
            float3 depth=c*(.522+blind+.178*noise(float2(floor(pane.x/.846),.5)));
            outcol=lerp(depth,mirror,.448+.44*rim)*(.819+.181*shade)+spec*.31;
        }else{
            float diffuseBand=.52+.24*smoothstep(-.55,.48,pane.y);
            float3 tint=props.w>2.5?float3(.668,.802,.867):float3(.83,.91,.935);
            outcol=tint*diffuseBand+sheen*(rim*.154+.045*smear)+.047*light;
        }
        float tape=1-smoothstep(.021,.027,abs(pane.y+.233));
        outcol=lerp(outcol,float3(.707,.81,.802),tape*.765);
        outcol*=1-.37*band-.32*flank+.067*grit-.19*smoothstep(.58,.87,smear);
    }
    [branch]if(mat>55.5 && mat<60.5){
        float2 st=i.local;
        if(mat<56.5){
            // Three powered workstations with independent telemetry displays.
            float2 k=abs(st-.5);
            float band=step(k.x,.477)*step(k.y,.472);
            float index=floor(c.r*8.01);
            float2 grid=abs(frac(st*float2(9,6))-.5);
            float scan=.014*smoothstep(.401,.488,max(grid.x,grid.y));
            float3 display=float3(.023,.082,.105)+scan;
            float chart=st.y-.48-.13*sin(st.x*15+index)-.06*sin(st.x*41)-.09*noise(float2(floor(st.x*34),index));
            float signal=1-smoothstep(.008,.027,abs(chart));
            float meters=step(frac(st.x*16),.69)*step(st.y,.078+.203*noise(float2(floor(st.x*16),index)));
            float header=step(.847,st.y)*step(.674,frac(st.y*31))*step(st.x,.238+.59*noise(float2(floor(st.y*31),index)));
            display+=float3(.34,.767,.646)*signal+float3(.156,.376,.467)*meters+float3(.54,.702,.667)*header;
            display+=float3(.81,.48,.14)*step(.849,st.x)*step(.839,st.y);
            outcol=lerp(float3(.041,.058,.064),display,band)+.041*spec;
        }else if(mat<57.5){
            float2 edge=abs(st-.5);
            float baffle=smoothstep(.421,.463,abs(frac(st.x*13.0)-.5));
            float channel=smoothstep(.283,.409,abs(frac(st.y*2)-.5));
            float frame=smoothstep(.448,.478,max(edge.y,edge.x*.96));
            float glow=(.94-.19*baffle-.33*channel)*(1-.19*edge.x);
            outcol=lerp(c*glow+.073,float3(.164,.189,.189),frame);
        }else if(mat<58.5){
            float weave=(noise(uv*316)-.5)*saturate(1.2-dist*.29);
            float streak=fBm(uv*float2(12,3.7))-.5;
            outcol=c*(light*.82+.113)*(1+.152*weave+.157*streak)+.051*rim;
        }else if(mat<59.5){
            float panel=abs(frac(st.x*7)-.5);
            float edge=smoothstep(.481,.499,panel);
            float grime=noise(float2(uv.x*9.1,uv.y*1.05));
            outcol=c*(light+.035)*(.942+.16*grime-.25*edge-.132*smoothstep(.81,1,abs(st.y*2-1)));
        }else{
            float outer=smoothstep(.416,.467,max(abs(st.x-.5),abs(st.y-.5)));
            float fins=smoothstep(.32,.44,abs(frac(st.x*19)-.5));
            outcol=c*(light+.049)*lerp(.22+.73*fins,1.1,outer);
        }
    }
    [branch]if(mat>60.5 && mat<66.5){
        float2 st=i.local;
        float2 edge=min(st,1-st);
        float grain=noise(uv*109)-.5;
        float fade=1-smoothstep(3,12,dist);
        float3 paint=c;
        if(mat<61.5){
            // Bevelled rubber, relief studs and worn corner markings.
            float2 dotUV=frac(st*float2(35,12))-.5;
            float studs=1-smoothstep(.231,.372,length(dotUV));
            float seal=1-smoothstep(.029,.046,min(edge.x*2.91,edge.y));
            float border=step(.057,edge.y)*step(edge.y,.103)*step(.028,edge.x);
            float warning=step(.53,frac(st.x*23+st.y*9));
            float wear=.64+.33*noise(uv*14);
            paint*=(.73+.23*studs-.52*seal+.11*grain)*wear;
            paint=lerp(paint,float3(.86,.65,.28)*wear,border*warning);
            outcol=paint*(light+.047)+(.038+.067*studs)*spec;
        }else if(mat<62.5){
            // Powder-coated drawer face, escutcheon and inventory tab.
            float bevel=smoothstep(.0,.027,min(edge.x,edge.y*.37));
            float seam=1-smoothstep(.002,.011,min(edge.x,edge.y*.37));
            float tab=step(.043,st.x)*step(st.x,.238)*step(.127,st.y)*step(st.y,.392);
            float ruled=step(.18,frac(st.x*71+st.y*.04));
            float key=length((st-float2(.91,.684))*float2(1,.358));
            paint*=.96+.043*grain-.124*noise(uv*5)+.21*(1-bevel)-.58*seam;
            paint=lerp(paint,float3(.82,.79,.68)*(.56+.44*ruled),tab);
            paint=lerp(paint,float3(.13,.14,.16)+.49*step(.012,key),1-smoothstep(.017,.022,key));
            outcol=paint*light+spec*.19;
        }else if(mat<63.5){
            float margin=step(.068,min(edge.x,edge.y*1.24));
            float id=step(.48,noise(float2(floor(st.x*37),2.5+floor(p.y*1.74))));
            float bars=step(st.y,.57)*step(.11,st.y)*id;
            float top=step(.742,st.y)*step(st.x,.65);
            float stripe=step(.718,st.x)*step(.656,st.y);
            paint*=1-.81*saturate(bars+top)*margin*fade;
            paint=lerp(paint,float3(.16,.41,.45),stripe*margin);
            outcol=paint*(light*.645+.127);
        }else if(mat<64.5){
            float2 holes=frac(st*float2(29,7))-.5;
            float vent=1-smoothstep(.22,.398,length(holes));
            float block=step(.32,st.x)*step(st.x,.819);
            paint*=.95-.56*block*vent*fade+.087*grain;
            float2 cell=frac(st*float2(12,3));
            float pin=step(.175,cell.x)*step(cell.x,.765)*step(.37,cell.y)*step(cell.y,.661);
            float row=step(.069,st.x)*step(st.x,.272);
            float3 status=lerp(float3(.11,.87,.69),float3(1,.53,.148),step(.728,st.y));
            float busy=.43+.57*step(.39,frac(floor(forwardAxis.w*4.7)*.376+floor(st.x*12)*.31+floor(st.y*3)*.627+p.y*.36));
            outcol=paint*(light+.13)+.148*spec+status*row*pin*busy;
        }else if(mat<65.5){
            float2 hole=frac(st*float2(48,18))-.5;
            float r=length(hole);
            float bevel=.17*step(.125,r)*(1-smoothstep(.16,.216,r));
            float depth=.73*(1-smoothstep(.071,.148,r));
            outcol=paint*(light+.055)*(.89+fade*(bevel-depth+.12*grain))+.16*spec;
        }else{
            float spine=.68+.32*smoothstep(.024,.114,edge.x);
            float2 hole=(st-float2(.5,.212))*float2(1,3.16);
            float ring=length(hole);
            float label=step(.122,edge.x)*step(.52,st.y)*step(st.y,.897);
            float mark=step(.81,frac(st.y*19))*step(st.x,.726)*step(.204,st.x);
            paint=lerp(c,float3(.816,.785,.679)*(1-.56*mark*fade),label);
            paint=lerp(paint,.064+.562*step(.126,ring),1-smoothstep(.169,.201,ring));
            outcol=paint*(spine+.063*grain)*(light+.036)+.087*spec;
        }
    }
    [branch]if(abs(mat-67)<.5){
        float2 st=i.local;
        float fold=abs(frac(st.y*2)-.5);
        float grid=step(.88,frac(st.y*19))*step(.114,st.x)*step(st.x,.89);
        float dots=step(.52,noise(float2(floor(st.x*32),floor(st.y*19))));
        float notes=step(.61,frac(st.y*19))*dots*step(.182,st.x)*step(st.x,.766);
        float stripe=step(.06,st.x)*step(st.x,.944)*step(st.y,.128);
        float ring=abs(length(st-float2(.761,.783))-.116);
        float3 paper=c*(1-.156*grid-.432*notes-.18*smoothstep(.467,.5,fold));
        paper=lerp(paper,float3(.143,.27,.27),stripe);
        paper=lerp(paper,float3(.651,.22,.164),1-smoothstep(.005,.017,ring));
        outcol=paper*(.114+light*.79);
    }
    [branch]if(abs(mat-68)<.5){
        // Rolled steel nosing. The same non-slip band follows every riser
        // length, including the extended run from the lower dam concourse.
        float2 st=i.local;
        float2 cell=st*float2(46,5);
        float2 diagonal=float2(cell.x+cell.y,cell.x-cell.y);
        float2 lozenge=abs(frac(diagonal)-.5);
        float grip=1-smoothstep(.141,.28,lozenge.x+lozenge.y*.395);
        float fade=1-smoothstep(.172,.639,max(fwidth(cell.x),fwidth(cell.y)));
        float footfall=saturate(1-abs(st.x-.5)*3.56);
        float wear=noise(p.xz*7.81);
        float grain=(noise(p.xz*207)-.5)*(1-smoothstep(4,14,dist));
        float polish=footfall*(.54+.46*wear);
        float3 steel=c*(.737+.244*polish+.21*wear+.19*grain+.25*grip*fade);
        float band=smoothstep(.012,.032,st.y)*(1-smoothstep(.179,.207,st.y));
        float chipped=smoothstep(.66,.813,noise(p.xz*78)+grain*.23+polish*.161);
        float3 tint=lerp(float3(.903,.631,.228),steel,.92*chipped);
        float streak=1-.38*(1-smoothstep(0,.033,abs(st.y-.213)));
        outcol=lerp(steel,tint,band)*(.133+.917*light)*streak+spec*(.15+.22*polish)+.072*rim;
    }
    [branch]if(abs(mat-69)<.5){
        float2 st=i.local;
        float2 edge=min(st,1-st);
        float border=1-smoothstep(.009,.023,min(edge.x,edge.y*.36));
        float2 strip=frac(st*float2(36,13));
        float studs=1-smoothstep(.242,.378,length(strip-.5));
        float tick=step(edge.y,.123)*step(.49,frac(st.x*21+.47*st.y));
        float grit=noise(uv*18.7);
        float arrow=abs(frac(st.y*2.42+abs(st.x-.5)*3.66)-.5);
        float chevron=(1-smoothstep(.107,.142,arrow))*step(.34,edge.x)*step(.157,edge.y);
        float3 matting=float3(.166,.208,.224)*(.869+.188*studs+.26*grit-.518*border);
        float paint=max(tick,chevron)*(1-.58*smoothstep(.63,.78,grit));
        outcol=lerp(matting,c,paint)*(.176+.87*light)+.087*spec;
    }
    [branch]if(abs(mat-70)<.5){
        float2 st=i.local;
        float2 edge=min(st,1-st);
        float ribs=abs(frac(st.y*87)-.5);
        float channel=1-smoothstep(.187,.415,ribs);
        float rimEdge=1-smoothstep(.017,.024,min(edge.x,edge.y*3));
        float scuff=noise(p.xz*float2(7.6,2.21));
        float shine=smoothstep(.68,.803,scuff)*smoothstep(.07,.29,edge.x);
        float dirt=.105*noise(p.xz*62);
        float t=1-smoothstep(.009,.013,abs(edge.x-.069));
        float3 rubber=c*(.792-.231*channel+.133*scuff+shine*.104-dirt);
        outcol=lerp(rubber,float3(.688,.704,.605),t*.671+rimEdge*.31)*light+(.062+.206*shine)*spec;
    }
    [branch]if((mat>74.5 && mat<80.5)||(mat>83.5 && mat<89.5)){
        // Continuous, metre-scale wall finish across a storey. The bottom
        // rail hides boot scuffs, and the ceiling return catches less light.
        float2 st=i.local;
        float y=st.y;
        float2 px=max(.0002,fwidth(st));
        float granular=(noise(st*94)-.5)*saturate(1-dist*.071);
        float cloud=noise(st*float2(3.2,2.6));
        float drag=noise(st*float2(38,7.8));
        float chips=smoothstep(.64,.81,drag+.061*granular)*smoothstep(.53,.78,cloud);
        float style=mat>86.5?mat-12:mat>83.5?mat-9:mat>77.5?mat-3:mat;
        float3 paint=c;
        float gloss=.044;
        float trim=1-smoothstep(1.014,1.027,y);
        float roomDirt=(1-smoothstep(.15,1.164,y))*(.43*drag+.57*cloud);
        if(style<75.5){
            // Satin glazed tiles below the handrail. The corridor has a
            // different tile size from the square floor slabs.
            float2 coord=st*float2(2.31,4.22);
            float2 d=.5-abs(frac(coord)-.5);
            float2 w=max(.001,fwidth(coord));
            float2 joint=(1-smoothstep(float2(.002,.002),.012+w,d))*saturate(1-w*6);
            float value=.991-.227*max(joint.x,joint.y)+.064*(noise(floor(coord))-.5);
            paint=lerp(c*float3(1.06,1.037,1.018),c*float3(.591,.816,.817)*value,trim);
            gloss+=.24*trim;
        }else if(style<76.5){
            float x=abs(frac(st.x/1.163+.5)-.5)*1.163;
            float seam=(1-smoothstep(.005,.011+px.x,x))*saturate(1-px.x*14);
            float bolt=length(float2(x-.034,(frac(y*1.422+.5)-.5)*.703));
            float stud=1-smoothstep(.008,.013+px.x,bolt);
            float panel=noise(float2(floor(st.x/1.163),7));
            paint=c*lerp(float3(.864,.961,1.01),float3(.534,.611,.645),trim);
            paint*=.957+.071*panel-.47*seam-.426*stud*saturate(1-px.x*19);
            gloss+=.123;
        }else{
            float speckle=noise(st*float2(15.3,22.6));
            float groove=abs(frac(st.x*1.72)-.5);
            float seam=(1-smoothstep(.002,.013+px.x,groove))*saturate(1-px.x*18);
            paint=c*float3(1.088,1.012,.914)*(.925+.117*speckle);
            paint=lerp(paint,c*float3(.806,.668,.487)*(1-.36*seam+.13*granular),trim);
        }
        float boot=1-smoothstep(.137,.145,y);
        float cap=1-smoothstep(.008,.014+px.y,abs(y-.145));
        float3 rubber=float3(.164,.203,.209)*(.91+.17*drag);
        paint=lerp(paint,rubber,boot)+.195*cap;
        paint*=.948+.096*cloud+.089*granular-.102*roomDirt;
        paint=lerp(paint,c*.644,chips*roomDirt*.61);
        float ao=.74+.26*smoothstep(0,.23,y);
        ao*=1-.216*smoothstep(2.68,3.13,y);
        if(mat>86.5){
            // Diffuse contact behind the fire hose case and its twin pipes.
            float2 shadowSize=max(0,abs(st-float2(.191,1.158))-float2(.854,.668));
            float shadowCase=1-smoothstep(0,.282,length(shadowSize));
            float tubes=1-smoothstep(.022,.119,abs(abs(st.x+.976)-.096));
            ao*=1-.34*shadowCase-.191*tubes;
        }else if(mat>83.5){
            float2 border=max(0,abs(st-float2(0,1.689))-float2(.736,.201));
            float2 tube=max(0,abs(st-float2(0,2.036))-float2(.628,.051));
            ao*=1-.43*(1-smoothstep(.001,.168,length(border)))-.21*(1-smoothstep(.001,.088,length(tube)));
            paint+=float3(.158,.145,.121)*(1-smoothstep(.001,.389,length(tube)))*(1-smoothstep(1.98,2.09,y));
        }else if(mat>77.5){
            float2 boxDist=max(0,abs(st-float2(.024,1.604))-float2(.464,.166));
            float plaque=1-smoothstep(.002,.119,length(boxDist));
            float jamb=1-smoothstep(.024,.166,abs(abs(st.x-1.689)-1.084));
            float2 switchDist=max(0,abs(st-float2(3.05,1.26))-float2(.115,.156));
            float boxShade=1-smoothstep(.003,.087,length(switchDist));
            ao*=1-.365*plaque-.244*jamb*(1-smoothstep(2.36,2.51,y))-.231*boxShade;
            float dz=max(0,abs(st.x)-.359);
            float spill=saturate(1-length(float2(dz,(y-1.761)*.73))/.36);
            paint+=float3(.126,.135,.109)*spill*spill;
        }
        outcol=paint*light*ao+gloss*(.72*spec+.172*rim)*ao;
    }
    [branch]if(abs(mat-81)<.5){
        float2 st=i.local;
        float y=abs(st.y-1.056);
        float fx=max(fwidth(st.y),.0001);
        float bumper=1-smoothstep(.063,.071+fx,y);
        float ridge=1-smoothstep(.004,.012+fx,abs(y-.081));
        float fitting=abs(frac(.938*st.x)-.5);
        float fastener=1-smoothstep(.009,.012+fx,length(float2(fitting,y)));
        float age=noise(float2(st.x*11,st.y*97));
        float scratches=smoothstep(.602,.86,age)*smoothstep(.48,.73,noise(st*29));
        float3 enamel=lerp(c,float3(.254,.285,.261),.56*scratches);
        enamel=lerp(float3(.143,.185,.191),enamel,bumper);
        enamel+=ridge*float3(.597,.601,.564);
        enamel*=1-.6*fastener;
        outcol=enamel*(.074+light)+spec*.15+.069*rim;
    }
    [branch]if(abs(mat-83)<.5){
        float2 st=i.local;
        float stripe=st.y*5+st.x*.63;
        float visibility=1-smoothstep(.128,.637,fwidth(stripe));
        float mask=smoothstep(.036,.088,frac(stripe))*(1-smoothstep(.489,.522,frac(stripe)));
        float3 warning=lerp(float3(.121,.154,.155),c,.41+(mask-.41)*visibility);
        float chipped=smoothstep(.67,.82,noise(st*float2(16,86)))*noise(st*float2(5,14));
        float steel=.491+.076*noise(st*float2(21,164));
        outcol=lerp(warning,steel.xxx,chipped)*light+.104*spec+.049*rim;
    }
    [branch]if(abs(mat-82)<.5){
        float2 st=i.local;
        float edge=min(st.y,1-st.y);
        float2 cell=abs(frac(st*float2(8,1))-.5);
        float bolt=(1-smoothstep(.018,.042,length(cell*float2(1,.97))));
        float rib=1-smoothstep(.073,.183,abs(frac(st.y*13)-.5));
        float density=1-smoothstep(.009,.047,fwidth(st.y));
        float grain=noise(p.xz*98);
        float wear=(1-smoothstep(.14,.43,abs(st.x-.5)))*grain;
        float3 metal=c*(.92+.123*grain+.21*wear-.28*rib*density-.58*bolt);
        float seam=1-smoothstep(.009,.032,abs(edge-.086));
        outcol=metal*light*(1-.53*seam)+.113*spec+.052*rim;
    }
    [branch]if(mat>70.5 && mat<73.5){
        float2 panel=i.local*(mat<71.5?float2(1.62,1.62):mat<72.5?float2(1.64,.82):float2(.71,1.38));
        float2 st=frac(panel);
        float2 d=min(st,1-st);
        float2 fw=max(.001,fwidth(panel));
        float2 rail=(1-smoothstep(float2(.002,.002),.012+fw,d))*saturate(1-9*fw);
        float seam=max(rail.x,rail.y);
        float seed=noise(floor(panel)+float2(42,17));
        float mottling=noise(i.local*5.15);
        float wear=.915+.084*seed+.047*mottling;
        float detail=1-smoothstep(.013,.084,max(fw.x,fw.y));
        float3 base=c*wear;
        if(mat<71.5){
            float pores=smoothstep(.62,.83,noise(i.local*165))*detail;
            base*=1-.26*pores-.35*seam;
        }else if(mat<72.5){
            float hole=length((d-float2(.055,.027))*float2(1,2));
            float stud=(1-smoothstep(.008,.022+fw.x,hole))*detail;
            float slot=step(.081,d.x)*step(.069,d.y)*step(.79,seed);
            float grooves=smoothstep(.43,.58,frac(st.y*28));
            base*=1-.44*seam-.55*stud-slot*(.33+.33*(grooves-.5)*detail);
        }else{
            float ridge=smoothstep(.23,.31,frac(st.x*10))*(1-smoothstep(.41,.5,frac(st.x*10)));
            base*=.93-.29*seam-.17*ridge*detail;
        }
        float edge=min(d.x,d.y);
        float leak=(1-smoothstep(0,.135,edge))*smoothstep(.54,.83,mottling)*smoothstep(.63,.83,seed);
        outcol=base*(light*.82+.194)*(1-leak*float3(.056,.146,.18))+.032*rim+.049*spec;
    }
    [branch]if(abs(mat-74)<.5){
        float2 st=i.local;
        float2 d=min(st,1-st);
        float edge=min(d.x,d.y*.522);
        float grille=smoothstep(.026,.036,edge);
        float pitch=st.y*16;
        float fin=1-smoothstep(.07,.21,abs(frac(pitch)-.5));
        fin=lerp(fin,.29,smoothstep(.21,.94,fwidth(pitch)));
        float3 steel=lerp(float3(.137,.168,.173),float3(.521,.575,.56),fin);
        float3 body=lerp(float3(.727,.747,.707),steel,grille);
        float screw=1-smoothstep(.006,.011,length((d-float2(.024,.044))*float2(1,.522)));
        float stain=.81+.15*noise(p.xz*18)+.05*noise(p.xz*102);
        outcol=body*(light*.87+.184)*stain*(1-.71*screw)+.104*spec+.043*rim;
    }
    [branch]if(abs(mat-47)<.5){
        float2 floorUV=i.local*1.25;
        float2 d=.5-abs(frac(floorUV)-.5);
        float2 width=max(.002,fwidth(floorUV));
        float2 gap=1-smoothstep(float2(.001,.001),.006+width,d);
        float seam=max(gap.x,gap.y)*saturate(1-min(width.x,width.y)*18);
        float tile=noise(floor(floorUV)+.5);
        float grit=(noise(p.xz*91)-.5)*saturate(1-dist*.055);
        float grime=fBm(p.xz*1.7);
        float scuff=smoothstep(.53,.78,grime+.092*grit);
        outcol=c*light*(.959+.081*tile-.37*seam+.104*grit-.17*scuff);
        outcol+=(rim*.096+spec*.216)*(.49+.51*shade)*(1-scuff);
    }
    [branch]if(abs(mat-48)<.5){
        float2 fibre=uv*float2(1.25,1.65);
        float x=abs(frac(fibre.x+.5)-.5);
        float joint=(1-smoothstep(.002,.015+fwidth(fibre.x),x))*saturate(1-dist*.027);
        float fade=fBm(uv*float2(4.81,.465));
        float bolt=1-smoothstep(.009,.018,length(abs(frac(fibre+.5)-.5)-float2(.048,.076)));
        float coarse=noise(uv*27);
        outcol=c*light*(.994-.36*joint-.22*bolt+.08*(coarse-.5)-.156*smoothstep(.54,.819,fade));
        outcol+=rim*.057+spec*.138;
    }
    if(mat>4.5 && mat<5.5)outcol=c*(.7+fBm(p.xy*.099)*.33+diffuse*.27);
    if(mat>5.5 && mat<6.5 && eye.w!=4){
        float t=forwardAxis.w;
        bool lake=p.z>188;
        float2 xz=p.xz;
        float2 drift=lake?float2(-.49,.157):float2(.087,1.29);
        float2 flow=xz+drift*t;
        float2 swell=xz*float2(.79,1.47)+drift*t*.57;
        float fall=lake?0:smoothstep(131,146.28,xz.y);
        float broad=fBm(swell*.63);
        float crest=noise(float2(flow.x*.91,flow.y*2.3+1.6*broad));
        float ripple=noise(float2(xz.y*2.8+.31*t,xz.x*2.06+.57*t-broad*1.1));
        float micro=noise(flow*float2(5.51,7.28));
        float fade=1-smoothstep(14,89,dist);
        float2 slope=float2(ripple-.5,crest-.5)*float2(.136,.19)+float2(broad-.5,micro-.5)*float2(.073,.096);
        slope*=lerp(.37,1,fade)*(lake?.72:1+.79*fall);
        float3 surface=normalize(float3(slope.x,1,slope.y));
        float3 reflected=reflect(-dir,surface);
        float3 depths=lerp(float3(.019,.136,.169),float3(.104,.368,.362),broad);
        float3 reflectedSky=lerp(float3(.228,.369,.434),float3(.57,.759,.878),smoothstep(-.1,.28,reflected.y));
        if(abs(props.w-2)<.25){
            depths*=float3(1.16,.82,.69);
            reflectedSky=lerp(float3(.795,.481,.272),float3(.375,.362,.48),saturate(reflected.y*1.41));
        }
        if(props.w>2.5)reflectedSky=float3(.495,.582,.643);
        if(props.w>3.5){depths*=float3(.54,.74,.859);reflectedSky=float3(.224,.316,.389);}
        float3 viewColor=reflectedSky;
        [branch]if(rightFoot.w>0 && abs(p.y-leftFoot.w)<.032){
            float2 screen=i.pos.xy/props.yz;
            float2 delta=float2(dot(surface.xz,rightAxis.xz),-dot(surface.xz,forwardAxis.xz));
            delta*=float2(.056,.134)*clamp(.53/upAxis.w,.78,1.87);
            float2 samplePoint=clamp(screen+delta,.002,.998);
            float blur=.0019+.0012*(1-fade);
            float3 bounce=waterMirror.SampleLevel(linearWrap,samplePoint,0).rgb*.5;
            bounce+=waterMirror.SampleLevel(linearWrap,samplePoint+float2(0,blur),0).rgb*.25;
            bounce+=waterMirror.SampleLevel(linearWrap,samplePoint-float2(0,blur),0).rgb*.25;
            viewColor=lerp(viewColor,bounce*float3(.906,.972,.988),rightFoot.w);
        }
        float fresnel=pow(1-saturate(dot(dir,surface)),3.4);
        float reflectance=.24+.673*fresnel;
        outcol=lerp(depths*(.41+.73*shade),viewColor,reflectance);
        float glint=pow(saturate(dot(reflected,sun)),211);
        outcol+=float3(1,.86,.622)*glint*shade*(props.w>2.5?.18:1);
        outcol+=float3(.041,.076,.081)*saturate(.27+2*slope.y+.8*crest+.4*micro-.6)*fade;
        float edge=lake?xz.y-192:min(11-abs(xz.x),xz.y-22);
        float fringe=1-smoothstep(.084,.753,edge+.57*(broad-.5)+.43*(micro-.5));
        float2 run=float2(flow.x*2.33+1.41*broad,flow.y*.779-3.14*broad);
        float froth=fBm(run)+.114*(micro-.5);
        float head=length(float2(abs(xz.x)-6.63,146.33-xz.y));
        head=min(head,length(float2(xz.x,146.33-xz.y)));
        float wavefront=.099*sin(7*head-9*t+4.32*broad);
        float trail=smoothstep(.46,.72,froth+fall*.103+wavefront)*fall;
        float foam=fringe*smoothstep(.36,.8,froth)*.91;
        if(!lake){
            foam=max(foam,trail);
            foam=max(foam,smoothstep(140.9,146.61,xz.y+(froth-.5)*5.4)*smoothstep(.121,.54,froth));
        }
        outcol=lerp(outcol,lerp(float3(.44,.69,.708),float3(.92,.964,.921),micro)*(.79+.23*shade),foam);
    }
    if(abs(mat-17)<.5){
        float2 fluid=i.local;
        float stream=fluid.y-forwardAxis.w*.952;
        float crossFlow=fluid.x+.009*sin(fluid.y*28+fluid.x*53-forwardAxis.w*8.8);
        float rapids=fBm(float2(crossFlow*64,stream*6));
        float spray=fBm(float2(crossFlow*94,stream*24));
        float crest=smoothstep(.39,.76,rapids*.76+spray*.24+.17*fluid.y);
        float impact=smoothstep(.72,1.025,fluid.y+.139*spray);
        float3 tint=lerp(float3(.077,.32,.378),float3(.412,.674,.689),rapids);
        float aeration=noise(float2(crossFlow*221,stream*59));
        float bright=saturate(.23*spray+.76*crest+.579*impact+.3*aeration-.166);
        outcol=lerp(tint,float3(.895,.959,.941),bright)*(.83+shade*.21)*(.81+.31*spray);
    }
    if(abs(mat-35)<.5){
        float2 flow=float2(i.local.x*37,i.local.y*6-forwardAxis.w*5.19);
        float bubbles=fBm(flow);
        float sparkle=noise(flow*2.5);
        clip(bubbles+.213*sparkle-.297);
        float cloud=saturate(.55*bubbles+.73*sparkle+.17*n.y);
        outcol=lerp(float3(.358,.637,.693),float3(.95,.989,.94),cloud);
    }
    if(mat>6.5 && mat<7.5)outcol=c*(.55+.44*diffuse+.29*noise(uv*2))*(.68+.32*shade);
    if(mat>7.5 && mat<9.5){
        // The local coordinate interpolates with the limb; stitches do not swim as the player turns.
        float2 fabric=i.local;
        float grainValue=noise(fabric*430)-.5;
        float3 base=c;
        if(mat>8.5){
            float2 cell=lerp(fabric,floor(fabric*204)/204,.43);
            float printValue=fBm(cell*23+float2(31,4))+.091*noise(cell*126);
            float3 pigment=lerp(float3(.51,.56,.59),float3(1.06,1.03,.951),smoothstep(.413,.463,printValue));
            pigment=lerp(pigment,float3(1.39,1.273,1.116),smoothstep(.593,.651,printValue));
            float2 d=fwidth(fabric);
            float filterWidth=max(d.x,d.y);
            float weave=sin(fabric.x*1534)*sin(fabric.y*1534);
            float2 ripstop=smoothstep(.391,.495,abs(frac(fabric*105)-.5));
            float thread=weave*.059*(1-smoothstep(.00067,.0021,filterWidth));
            thread+=.057*max(ripstop.x,ripstop.y)*(1-smoothstep(.0015,.0043,filterWidth));
            base*=pigment*(.979+thread+grainValue*.138);
        
}else base*=1+grainValue*.105;
        float3 woven=lerp(light,dot(light,float3(.25,.61,.14)).xxx,field.a*.28);
        float nap=pow(1-saturate(abs(dot(dir,n))),2)*saturate(.6+n.y*.4);
        outcol=base*(woven*1.01+.128)+rim*float3(.086,.095,.098)+spec*(mat>8.5?.035:.104);
        outcol+=nap*float3(.047,.058,.064)*(mat>8.5?1:.47);
    }
    if(mat>9.5 && mat<10.5){
        float3 mirror=reflect(-dir,n);
        float ridge=.035+fBm(mirror.xz*6)*.23;
        float skyline=smoothstep(ridge-.015,ridge+.016,mirror.y);
        float3 cloud=min(1,skyColor(mirror));
        float3 ground=lerp(float3(.114,.071,.045),float3(.54,.209,.048),saturate(.48+mirror.y*.94));
        outcol=lerp(ground,float3(.69,.283,.029)+cloud*float3(.227,.302,.152),skyline);
        outcol+=pow(saturate(dot(mirror,sun)),32)*float3(.95,.87,.62)+rim*float3(.36,.51,.56);
        outcol*=.69+.31*shade;
        outcol+=.21*exp(-abs(mirror.y-.51)*43);
    }
    if(abs(mat-24)<.5){
        float3 pixel=labelAt(i.local);
        float2 panel=frac((i.local-float2(0,.46875))*float2(4,8));
        float sweep=frac(panel.x-forwardAxis.w*.147);
        float scan=(1-smoothstep(.001,.075,sweep))*smoothstep(.38,.45,panel.x)*smoothstep(.39,.44,panel.y);
        float rows=sin(panel.y*800)*.027*saturate(1-dist*.33);
        outcol=pixel*(.976+rows)+float3(.025,.119,.136)*scan+float3(.017,.028,.036)*rim;
    }
    if(abs(mat-37)<.5){
        float3 board=routeBoards.SampleLevel(linearWrap,i.local,0).rgb;
        float scan=frac(i.local.x*2-forwardAxis.w*.18);
        outcol=board*(1.021+.09*smoothstep(.94,.996,scan))+.021*rim;
    }
    if(abs(mat-38)<.5){
        float pleat=.036*sin(i.local.y*69.11+i.local.x*3.1);
        float thread=(noise(i.local*float2(272,166))-.5)*.104;
        float glow=saturate(abs(dot(n,sun)))*shade;
        outcol=c*(.67+.35*glow+pleat+thread)+float3(.074,.046,.018)*rim;
    }
    if(abs(mat-39)<.5)outcol=c*(light*.86+.185)+.224*spec+.059*rim;
    if(abs(mat-16)<.5){
        float3 label=labelAt(i.local);
        outcol=label*(.51+light*.73);
    }
    if(abs(mat-11)<.1){
        outcol=needles.rgb*c*(.61+.69*shade)*float3(.88,1,.93);
    }
    if(mat>18.5 && mat<21.5){
        float backlit=pow(saturate(dot(-dir,sun)),3);
        float3 glow=float3(.29,.215,.038)*backlit;
        float occlusion=lerp(1.12,.72,i.n.y*i.n.y);
        float3 pigment=needles.rgb*c*occlusion*(props.w>3.5?float3(.725,.829,.888):float3(1,1,1));
        outcol=pigment*(.57+.67*shade+glow+.18*diffuse);
        if(mat>19.5)outcol*=lerp(1,.87,saturate(dist*.029));
    }
    if(abs(mat-22)<.5){
        float2 bark=float2(p.x*8+p.z*10,p.y*33);
        float knot=smoothstep(.72,.89,noise(bark+noise(p.xz*17)));
        float peel=lerp(.86,1.24,noise(bark*float2(6,.27)));
        outcol=c*(.18+.83*light)*lerp(1,peel*(1-.69*knot),saturate(1-dist/54));
    }
    if(abs(mat-23)<.5){
        float2 stone=float2(p.x+p.z*.69,p.y+.12*p.z-.14*p.x);
        float grain=fBm(stone*float2(2.1,5.4));
        float patina=fBm(p.xz*.84+p.y*.6);
        float seams=noise(float2(stone.x*1.45,stone.y*44+2.5*grain));
        float vein=smoothstep(.71,.92,seams)*saturate(1-dist/58);
        float moss=smoothstep(.53,.76,patina+.13*grain)*saturate(n.y*2);
        outcol=lerp(c*(.62+.68*grain+.22*vein),float3(.279,.323,.167),moss)*(.09+.9*light);
    }
    if(mat>11.5 && mat<12.5){
        float broad=fBm(uv*.067);
        float dither=noise(uv*6.1);
        float detail=saturate(1-dist/48);
        float variation=fBm(uv*.24)+.54*(broad-.5);
        float stubble=noise(uv*57);
        float dirt=smoothstep(.49,.66,variation+.15*(dither-.5)-p.y*.013);
        float3 meadow=lerp(float3(.215,.285,.102),float3(.581,.529,.259),saturate(.75*fBm(uv*2.2)+.5*broad-.139));
        float3 soil=lerp(float3(.321,.254,.175),float3(.624,.56,.406),lerp(noise(uv*11),variation,saturate(dist*.026)));
        float3 base=lerp(meadow,soil,dirt);
        float greenery=smoothstep(1.1,4.6,p.y+(broad-.5)*9);
        base*=lerp(1,float3(.69,.87,.82),greenery);
        // Break up steep shoulders with sediment seams and worn gravel.
        [branch]if(p.y>.36 || n.y<.97){
            float exposed=smoothstep(.045,.195,1-n.y+.16*(broad-.43)+.052*(variation-.48));
            float jointNoise=fBm(p.xz*.82+float2(32,71));
            float fold=p.y*.48+p.x*.063+p.z*.052+.92*variation+.276*dither+jointNoise*1.27;
            float beds=abs(frac(fold)-.5);
            float seam=smoothstep(.385,.492,beds);
            float shale=noise(float2(p.x*.71+p.z*.59,fold*3.91));
            float3 stone=lerp(float3(.257,.252,.221),float3(.572,.523,.424),saturate(.64*shale+.39*broad));
            stone*=1-.134*seam+.36*(jointNoise-.5)+.184*(stubble-.5)*detail;
            float dust=smoothstep(5.6,10.7,p.y+3.2*(broad-.48));
            base=lerp(base,stone,saturate(.89*exposed+.27*dust)*smoothstep(.19,.61,jointNoise+.29*variation));
            base*=1+.056*(dither-.5);
        }
        outcol=base*(light*.83+.153)*(1+.23*(stubble-.5)*detail);
    }

    if(abs(mat-13)<.5 || abs(mat-15)<.5){
        float2 road=p.xz;
        float wear=fBm(road*.48), grit=(noise(road*83)-.5)*saturate(1-dist*.025);
        float2 recess=abs(frac(road/7+.007*fBm(road*2.4))-.5);
        float joint=smoothstep(.497,.5,max(recess.x,recess.y));
        float damp=smoothstep(.58,.77,wear+grit*.056);
        float axis=i.local.x;
        float tracks=abs(abs(frac((axis+2.5+.06*wear)*.2)-.5)-.175);
        float tire=(1-smoothstep(.017,.044,tracks))*(.084+.12*noise(road*float2(6,.3)));
        float through=1-smoothstep(5.25,7.37,i.local.y);
        outcol=c*(.68+.61*wear+.21*grit-(.38*joint+tire)*through)*light;
        outcol=lerp(outcol,outcol*.58+float3(.165,.236,.29)*(rim+.14),damp);
        if(p.z<-19 && props.w>.5){
            float edge=smoothstep(.05,.93,1-i.local.y+abs(i.local.x)+(wear-.5)*.9+grit*.39);
            outcol=lerp(outcol,float3(.51,.445,.352)*(.9+.23*wear+grit*.28)*light,edge);
        }
    }
    // Paved turnouts interpolate the gravel distance independently on each
    // outer triangle, so no dirt band runs across the far side of a through lane.
    [branch]if(abs(mat-49)<.5){
        float wear=fBm(p.xz*.48);
        float grit=(noise(p.xz*83)-.5)*saturate(1-dist*.025);
        float verge=smoothstep(.05,.93,i.local.x*1.66-.05+(wear-.5)*.9+grit*.39);
        float3 rolled=c*(.68+.61*wear+.21*grit);
        float3 earth=float3(.51,.445,.352)*(.9+.23*wear+grit*.28);
        float3 asphalt=rolled*light;
        float damp=smoothstep(.58,.77,wear+grit*.056);
        asphalt=lerp(asphalt,asphalt*.58+float3(.165,.236,.29)*(rim+.14),damp);
        outcol=lerp(asphalt,earth*light,verge);
    }
    // Cut-cell photovoltaic panels. World-space spacing is fixed to each bank.
    [branch]if(abs(mat-51)<.5){
        float2 cell=i.local*float2(5.5,5.86);
        float2 delta=abs(frac(cell)-.5);
        float2 px=max(fwidth(cell),.002);
        float2 border=smoothstep(.466-px*.36,.487+px*.37,delta);
        float frame=max(max(border.x,border.y),smoothstep(.865,.931,delta.x+delta.y));
        float pick=noise(floor(cell)*.97);
        float3 glass=float3(.068,.148,.215)+float3(.041,.063,.087)*pick;
        float fine=1-smoothstep(.022,.065,abs(frac(cell.x*3)-.5));
        float3 surf=lerp(glass,float3(.516,.613,.635),frame*.719+fine*.29);
        surf=lerp(surf,float3(.142,.223,.281),smoothstep(.21,.84,max(px.x,px.y)));
        outcol=surf*(light*.718+.34)+float3(.205,.314,.437)*rim+.39*spec;
    }
    [branch]if(abs(mat-50)<.5){
        float wear=fBm(p.xz*2.04);
        float grit=noise(p.xz*76);
        float flake=smoothstep(.701,.836,wear*.77+grit*.37);
        float fade=1-smoothstep(12,46,dist);
        outcol=lerp(c*(.872+wear*.184+.082*(grit-.5)),float3(.321,.34,.346),flake*fade)*light;
        outcol+=c*.084*(rim+spec);
    }
    if(abs(mat-36)<.5){
        float2 path=i.local;
        float soil=fBm(p.xz*.48);
        float chip=noise(p.xz*12.3);
        float patches=fBm(p.xz*float2(.09,.56));
        float fine=(noise(p.xz*64)-.5)*saturate(1-dist*.026);
        float wheel=abs(abs(path.y+.133*sin(.38*path.x)+.26*(soil-.5))-1.13);
        float bend=abs(path.y);
        float press=1-smoothstep(.179,.447,wheel+.11*(chip-.5));
        float serration=saturate(.87+sin(path.x*40+path.y*22)*.23);
        float grit=.62+.49*soil+.21*chip+.28*fine;
        float edge=smoothstep(1.81,3.17,bend+.97*(patches-.5));
        float mid=(1-smoothstep(.04,.61,bend))*smoothstep(.32,.69,patches);
        float3 dirt=lerp(float3(.434,.338,.221),float3(.651,.58,.443),soil)*grit;
        float3 track=lerp(dirt,float3(.349,.388,.182)*grit,.79*max(edge,mid));
        track*=1-(.184+.14*serration)*press;
        float throat=1-smoothstep(1.32,6.46,path.x+soil*.82);
        track=lerp(track,float3(.42,.389,.318)*grit,throat*(.79-.12*press));
        clip(3.052-bend+.737*(patches-.5)+.581*(chip-.5));
        outcol=track*light;
    }
    if(abs(mat-14)<.5){
        float2 massif=float2(p.x+.64*p.z,p.y-.23*p.z+.1*p.x);
        float warp=fBm(massif*float2(.045,.024));
        float strata=fBm(massif*float2(.108,.242)+warp*2);
        float gullies=fBm(p.xz*.089+float2(p.y*.031,warp*2.44));
        float granite=fBm(p.xz*.24+float2(.21*p.y,warp*2));
        float bedding=noise(float2((p.x-p.z)*.57,p.y*.38+4*granite));
        float crest=1-abs(2*granite-1);
        float snowLine=128+51*(warp-.5)+69*(gullies-.5)+32*(bedding-.5)+25*(strata-.5);
        float gain=saturate(1.04*n.y+.51*(strata-.5)+.18*bedding);
        float snow=smoothstep(snowLine-6,snowLine+6,p.y)*smoothstep(.28,.88,gain);
        float wet=smoothstep(.34,.68,warp-.64*(gullies-.5));
        float cover=(1-smoothstep(24,77,p.y+41*(.56-warp)))*smoothstep(.15,.81,n.y+.28*strata);
        float ledge=lerp(gullies,strata,.39)+.33*(granite-.5)+.155*(bedding-.5);
        float3 rock=lerp(float3(.132,.147,.169),float3(.484,.431,.369),saturate(ledge*1.43-.23));
        float3 pine=lerp(float3(.071,.118,.103),float3(.246,.288,.172),saturate(ledge*1.88-.36));
        float3 hillside=lerp(rock,pine,cover)*(.984-.24*wet);
        float3 ice=lerp(float3(.482,.573,.695),float3(1,.961,.876),diffuse);
        outcol=lerp(hillside*(float3(.61,.653,.715)+diffuse*float3(.89,.761,.609)),ice,snow);
        outcol*=(.71+.56*ledge)*(.83+.21*crest);
        if(abs(props.w-2)<.25)outcol*=lerp(float3(.747,.638,.788),float3(1.33,.823,.537),diffuse);
    }
    if(abs(mat-34)<.5){
        float y=i.local.y;
        float silhouette=abs(i.local.x);
        float level=frac(y*6.16+noise(p.xz*1.23)*.32);
        clip((1-y)*(.85-.43*level)+.21*noise(p.xy*3.7)-.11-silhouette);
        float shadeLow=noise(p.xz*.54);
        outcol=c*(.304+.47*y+.22*level+.23*shadeLow+.29*noise(p.xz*2.3));
        if(abs(props.w-2)<.25)outcol*=float3(.848,.605,.563);
    }
    if(mat>200.5 && mat<202.5){
        // Local U crosses the hair clump and V follows the shaft. Use the
        // screen derivatives to recover its 3D tangent even on a tilted head.
        float2 st=i.local;
        float3 tangent=ddy(p)*ddx(st.x)-ddx(p)*ddy(st.x);
        tangent*=rsqrt(max(dot(tangent,tangent),1e-20));
        float3 halfway=normalize(dir+float3(-.544,.77,-.31));
        float longitudinal=saturate(1-abs(dot(tangent,halfway)));
        float glint=pow(longitudinal,8)*saturate(dot(n,halfway));
        float weave=st.x+.018*sin(st.y*10+st.x*4);
        float shafts=(noise(float2(weave*28,st.y*3))-.5)*saturate(1-fwidth(weave)*6);
        float sideLight=saturate(dot(n,float3(-.64,.64,-.38)));
        float lobe=.026*sideLight+.076*glint+.062*rim;
        float root=.79+.29*smoothstep(0,.55,st.y);
        outcol=c*(light*.87+.31)*(root+.48*shafts)+float3(.97,.92,.84)*lobe*(.55+.54*shade);
    }
    [branch]if(abs(mat-216)<.5){
        // Root direction and density follow the clipped sides of the head.
        // Fade fine grain once neighbouring pixels span several follicles.
        float2 st=i.local;
        float x=st.x*438+st.y*27+1.56*sin(st.y*17+st.x*49);
        float2 fibre=float2(x,st.y*39);
        float2 uvRoot=st*float2(176,41);
        float tufts=noise(uvRoot)-.5;
        float detail=1-smoothstep(.66,2.08,fwidth(x));
        float shortHair=noise(fibre)-.5;
        float coat=smoothstep(.0,.27,st.y);
        float band=(.46+.22*coat)*detail*shortHair+.242*tufts;
        float3 tint=c*(1+band);
        float3 base=light*.696+float3(.337,.351,.367);
        outcol=tint*lerp(base,.85*light+.252,coat)+.032*rim+.014*spec*shade;
    }
    bool skinSurface=mat>202.5 && mat<206.5;
    if(abs(mat-18)<.5 || skinSurface){
        float detail=1-smoothstep(.69,2.95,dist);
        if(skinSurface){
            float2 uvFace=float2(abs(i.local.x),i.local.y);
            float jaw=.042+.069*smoothstep(.031,.144,uvFace.x);
            float growth=1-smoothstep(jaw-.012,jaw+.009,uvFace.y);
            growth*=(1-smoothstep(.139,.177,uvFace.x))*smoothstep(-.002,.024,i.local.y);
            float lip=(1-smoothstep(.002,.008,abs(uvFace.y-.076+uvFace.x*.17)))*(1-smoothstep(.02,.036,uvFace.x));
            float steel=mat>205.5?.72:0;
            float coverage=saturate(.533*lip+.861*growth);
            // Vary follicle density over the cheek instead of a continuous band.
            coverage*=.76+.36*noise(i.local*float2(98,156));
            float strength=.101*coverage;
            if(detail>.01){
                float2 st=i.local*float2(908,694);
                float follicles=noise(st);
                float spot=noise(i.local*float2(227,122));
                float fidelity=1-smoothstep(.42,1.43,max(fwidth(st).x,fwidth(st).y));
                strength+=detail*coverage*lerp(.061,.32*smoothstep(.58,.88,follicles),fidelity)*(.67+.66*spot);
                float2 zone=(uvFace-float2(.036,.115))*float2(24,58);
                float fineSpeckle=noise(i.local*621.07);
                float freckle=smoothstep(.69,.878,.66*noise(i.local*379.68)+.34*fineSpeckle);
                float flush=noise(i.local*float2(57,72))-.5;
                float faceMask=saturate(1-dot(zone,zone)*.71);
                c+=float3(.04,-.024,-.019)*(spot-.5)*detail;
                c+=float3(.039,-.014,-.03)*flush*(.5+faceMask)*detail;
                c*=1-detail*faceMask*.116*freckle*fidelity;
            }
            c=lerp(c,lerp(float3(.107,.084,.074),float3(.372,.363,.35),steel),strength);
        }
        
        float texel=max(fwidth(i.local.x),fwidth(i.local.y));
        float pores=(noise(i.local*873)-.5)*detail*(1-smoothstep(.0007,.00184,texel));
        float pigment=(noise(i.local*127)-.5)*detail;
        float3 soft=light*.591+float3(.406,.427,.453);
        float3 balanced=lerp(soft,dot(soft,float3(.25,.61,.14)).xxx,field.a*.37);
        float wrap=saturate((dot(n,sun)+.43)/1.43);
        float3 skylight=float3(.038,.053,.074)*saturate(n.y+.36);
        float3 transmission=float3(.103,.034,.018)*wrap*(.27+.73*shade);
        float gloss=pow(saturate(dot(n,normalize(dir+float3(-.37,.69,-.36)))),19);
        // Soften hot cheek highlights. Slight oil sheen along the nasal bridge
        // and upper forehead, with a drier finish along the jaw.
        float2 st=abs(i.local);
        float bridge=(1-smoothstep(.006,.024,st.x))*smoothstep(.092,.118,st.y);
        float forehead=smoothstep(.155,.18,st.y)*(1-smoothstep(.061,.098,st.x));
        float oil=skinSurface?max(bridge,forehead):0;
        float3 bounce=balanced+skylight+transmission;
        bounce-=max(0,bounce-1.094)*.36;
        outcol=c*bounce*(1+.062*pores+.046*pigment);
        outcol+=float3(.045,.041,.046)*rim+(.018+.03*oil)*spec*shade+(.028+.042*oil)*gloss*(.74+pores);
        if(!skinSurface && abs(i.local.x)>.192 && abs(i.local.x)<.264 && i.local.y>.075 && i.local.y<.16){
            float transmitted=pow(saturate(dot(-sun,dir)*.65+.35),2);
            float cartilage=.36+.64*saturate(1-abs(dot(dir,n)));
            outcol*=float3(.934,.974,.997);
            outcol+=float3(.086,.026,.011)*shade*cartilage*(.15+.85*transmitted);
        }
    }
    if(abs(mat-25)<.5){
        // Satin enamel. Grain uses local coordinates so it stays fixed as the device moves.
        float3 refl=reflect(-dir,n);
        float3 softbox=normalize(float3(-.45,.82,-.35));
        float3 grainColor=lerp(float3(.61,.73,.83),float3(1,.91,.78),saturate(refl.y*.5+.5));
        float facing=saturate(dot(n,normalize(softbox+dir)));
        float polish=.28*pow(facing,34)+.09*pow(facing,6);
        float threads=(noise(i.local*float2(580,1950))-.5)*.105;
        float strip=.085*pow(saturate(1-abs(refl.y-.38)),12);
        float3 base=i.col.rgb*(.97+threads);
        outcol=base*(.88*light+.073)+grainColor*(.19*rim+strip+polish+.044*spec)*(.3+.7*shade);
    }
    if(mat>25.5 && mat<32.5){
        float pulse=.5+.5*sin(forwardAxis.w*2.75+i.local.x*12-i.local.y*7);
        float hot=saturate((max(i.col.r,max(i.col.g,i.col.b))-.42)*2);
        float3 enamel=i.col.rgb;
        outcol=enamel*(.91+.14*pulse)+hot*(.042+.13*rim+.054*pulse);
    }
    if(abs(mat-209)<.5){
        float spray=noise(float2(i.local.x*87,i.local.y*12+forwardAxis.w*21));
        clip(spray-.43-.17*(1-i.local.y));
        outcol=lerp(float3(.254,.359,.381),float3(.698,.831,.846),spray)*(.77+.18*shade);
    }
    // The vermilion border fades into the same illumination as the cheeks.
    // Short vertical folds are fixed to the arc coordinate, not world space.
    [branch]if(mat>216.5 && mat<219.5){
        float2 st=i.local;
        float center=1-smoothstep(.31,.494,abs(st.x-.5));
        float rimSkin=smoothstep(.57,.998,st.y);
        float roll=saturate(1-abs(st.y-.395)*1.79);
        float width=abs(ddx(st.x))+abs(ddy(st.x));
        float close=(1-smoothstep(.006,.031,width))*center;
        float flutes=noise(float2(st.x*106+st.y*.851,st.y*2.07));
        float groove=smoothstep(.635,.911,flutes)*close;
        float3 response=.696*light+float3(.35,.36,.37);
        float3 lip=c*response*(1-.074*groove+.059*close*(noise(st*float2(311,42))-.5));
        if(mat>218.5){
            float depth=abs(st.y-.5);
            float speech=saturate((mat-219)*4);
            float3 cavity=lerp(float3(.179,.088,.067),float3(.086,.036,.032),speech);
            lip=lerp(cavity,c*response,smoothstep(.085,.498,depth));
            // A small band of the upper teeth shows behind the rolled rim
            // only while speaking. Use the shared width and a curved edge.
            float x=st.x-.5;
            float incisors=1-smoothstep(.107,.272,abs(x));
            float lineY=.91-.287*speech+.128*abs(x);
            float tooth=abs(frac(x*8)-.5);
            float enamel=1-.313*smoothstep(.393,.49,tooth);
            float visible=smoothstep(lineY,lineY+.075,st.y)*(1-smoothstep(.811,.998,st.y));
            float3 dentin=float3(.594,.534,.463)*(.33+.42*light)*enamel;
            lip=lerp(lip,dentin,incisors*visible*smoothstep(.51,.887,speech)*.81);
        }else{
            float shine=pow(saturate(dot(n,normalize(dir+float3(-.19,.736,-.42)))),18);
            float moist=mat<217.5?.014:.052;
            lip+=roll*(1-groove)*(.014+moist*shine)*float3(1,.844,.779);
            lip+=float3(.031,.014,.009)*rimSkin;
            lip*=.921+.079*smoothstep(.02,.197,st.y);
        }
        outcol=lip;
    }
    [branch] if(mat>=211.5 && mat<215.5){
        float2 q=i.local;
        float radius=length(q);
        float pixel=clamp(fwidth(radius),.027,.41);
        float2 radial=q/max(.0001,radius);
        float grain=(noise(radial*22+radius*2)-.5)*.27+(noise(radial*49)-.5)*.15;
        float ring=smoothstep(.68,1.02,radius);
        float3 iris=c*(.91+grain+.092*sin(radius*18))*(1-.55*ring);
        iris+=float3(.067,.043,.018)*(1-smoothstep(.41,.68,radius));
        iris=lerp(float3(.042,.032,.028),iris,smoothstep(.427-pixel,.427+pixel,radius));
        float canthus=smoothstep(1.395,2.638,abs(q.x));
        float3 white=lerp(float3(.678,.636,.571),float3(.511,.367,.32),canthus);
        white-=float3(.008,.025,.023)*smoothstep(.68,.91,noise(q*float2(3.51,24)))*canthus;
        float3 globe=lerp(iris,white,smoothstep(1-pixel,1+pixel,radius));
        float lidShade=.995-.348*smoothstep(-.109,.621,q.y)-.148*smoothstep(.211,.797,-q.y);
        float2 star=q-float2(-.282,.184);
        float halo=exp(-dot(star,star)*69);
        float2 low=q-float2(.38,-.25);
        float glint=halo+.23*exp(-dot(low,low)*110);
        float waterline=exp(-abs(q.y+.437)*25)*saturate(1-abs(q.x)*.426);
        globe+=float3(.048,.058,.064)*waterline;
        float3 reflection=reflect(-dir,n);
        float fresnel=1-saturate(dot(n,dir));
        float softLight=saturate(reflection.y*.52+.46);
        globe+=float3(.061,.079,.094)*(.124+.37*fresnel+.59*softLight)*smoothstep(-.4,.14,q.y);
        outcol=globe*lidShade*(light*.52+.389)+float3(.86,.94,1)*glint*(.67+.28*shade);
    }
    if(abs(mat-207)<.5){
        float weave=(noise(i.local*674)-.5)*.095;
        float3 coat=c*(.31+.836*light)*(1+weave);
        float sheen=pow(saturate(dot(n,normalize(dir+float3(.214,.913,-.27)))),16);
        outcol=coat+float3(.111,.157,.209)*(.64*rim+.81*sheen)+.028*spec;
    }
    if(abs(mat-208)<.5){
        float thread=noise(i.local*730);
        outcol=c*(.82+.151*thread)+float3(.103,.177,.157)*(1-rim);
    }
    [branch]if(props.w>3.5 && eye.w==0 && dist<100 && abs(p.x)<381 && abs(p.z+160)<381){
        float roof=stopHeight(p.xz);
        float wet=smoothstep(-.26,-.032,p.y-roof);
        float rainFade=1-smoothstep(55,100,dist);
        wet*=rainFade;
        bool paved=mat<2.5||abs(mat-54)<.5||abs(mat-13)<.5||abs(mat-15)<.5||abs(mat-49.5)<1;
        bool lane=abs(mat-36)<.5;
        bool pond=abs(mat-6)<.5;
        [branch]if((paved||lane||pond) && n.y>.79 && dir.y>0 && wet>.01){
            float2 ground=p.xz;
            float sparkle=rings(ground)*(.48+.52*noise(ground*23+forwardAxis.w))*(1-smoothstep(3.72,13.8,dist));
            if(pond){
                outcol+=float3(.231,.268,.31)*sparkle*wet;
            }else{
                float patches=fBm(ground*.484)+.213*(noise(ground*1.29)-.5);
                float smoothness=smoothstep(.447,.586,patches);
                float pool=smoothness*(lane?.63:1);
                float facing=saturate(1-dot(dir,n));
                float share=(.088+.76*pool)*(.32+.61*pow(facing,2.32));
                float2 wobble=float2(noise(ground*float2(4.2,16)+forwardAxis.w*1.4),noise(ground.yx*float2(11.5,5.28)-forwardAxis.w*1.15))-.5;
                float3 glimmer=lerp(float3(.207,.309,.354),float3(.53,.684,.74),facing);
                [branch]if(abs(p.y-leftFoot.w)<.097 && rightFoot.w>.001){
                    float3 offset=float3(p.x,leftFoot.w,p.z)-wetEye.xyz;
                    float forward=max(.02,dot(offset,wetDir.xyz));
                    float2 screen=.5+.5*float2(dot(offset,wetRight.xyz)/wetRight.w,-dot(offset,wetUp.xyz)/wetUp.w)/forward;
                    float2 location=screen+wobble*float2(.006,.014)+sparkle*float2(.0047,.018);
                    location=clamp(location,.007,.993);
                    float3 mirror=waterMirror.SampleLevel(linearWrap,location,0).rgb*.48;
                    mirror+=.26*waterMirror.SampleLevel(linearWrap,location+float2(.001,.004),0).rgb;
                    mirror+=.26*waterMirror.SampleLevel(linearWrap,location-float2(.001,.004),0).rgb;
                    glimmer=lerp(glimmer,mirror*float3(.88,.968,1.03),rightFoot.w);
                }
                float grit=(noise(ground*63)-.5)*(1-smoothstep(3.76,16,dist));
                float3 slab=outcol*(.763+.19*grit-.13*pool);
                float3 weathered=lerp(slab,glimmer,share);
                weathered+=float3(.193,.243,.281)*sparkle*(.03+.93*pool);
                outcol=lerp(outcol,weathered,wet);
            }
        }
        if(abs(mat-12)<.5){
            float damp=smoothstep(.37,.642,fBm(p.xz*.437));
            outcol*=1-wet*(.07+.25*damp);
        }
        if((mat<3.5 && n.y<.75)||abs(mat-23)<.5){
            float drip=fBm(float2((p.x+p.z)*9.42,p.y*.87+forwardAxis.w*.6));
            outcol=lerp(outcol,outcol*(.73+drip*.21)+rim*.081,wet);
        }
        if(mat>200.5 && mat<202.5){
            float curl=smoothstep(.48,.963,noise(i.local*float2(42,2.3)));
            float highlight=pow(saturate(dot(n,normalize(dir+float3(.25,.923,-.33)))),9);
            outcol=lerp(outcol,outcol*(.7+.157*curl)+float3(.105,.128,.189)*highlight*(.56+curl),wet);
        }
        if(wet>.01 && dist<2.87 && (skinSurface || abs(mat-10)<.5 || abs(mat-207)<.5)){
            bool visor=abs(mat-10)<.5;
            float3 fleck=beads(i.local,visor?84:skinSurface?143:127,visor?1:.21);
            float dampness=(1-smoothstep(.88,2.87,dist))*wet;
            float radius=length(fleck.xy);
            float strength=visor?1:skinSurface?.21:.49;
            outcol*=1-dampness*radius*.283*strength;
            outcol+=float3(.772,.886,.935)*(fleck.z+.159*max(0,-fleck.y))*strength*dampness;
            if(skinSurface){
                float gloss=pow(saturate(dot(n,normalize(dir+float3(-.58,.713,-.33)))),31);
                outcol+=float3(.089,.096,.103)*gloss*dampness;
            }
        }
        if((mat>7.5&&mat<9.5) || abs(mat-25)<.5){
            float glaze=pow(saturate(dot(n,normalize(dir+float3(.174,.924,-.34)))),15);
            float thread=noise(i.local*361);
            outcol=lerp(outcol,outcol*(.809+.115*thread)+float3(.105,.164,.194)*(glaze+rim*.39),wet);
        }
    }
    if(!hand){
        float fog=1-exp(-.004*dist-.000085*dist*dist);
        if(props.w>.5)fog=1-exp(-.00119*dist-.0000047*dist*dist);
        bool hill=abs(mat-14)<.5 || abs(mat-34)<.5;
        if(hill){
            float mist=.00234-.00082*smoothstep(14,112,p.y);
            float bank=fBm(p.xz*.013);
            fog=1-exp(-dist*mist*(.88+.28*bank));
        }
        float mu=saturate(dot(-dir,sun));
        float3 haze=props.w>.5?float3(.751,.802,.827):float3(.952,.871,.736);
        if(hill)haze=lerp(float3(.768,.818,.834),float3(.59,.711,.786),smoothstep(21,131,p.y));
        if(abs(props.w-2)<.25){haze=float3(.851,.593,.445);fog*=1.08;}
        if(props.w>2.5){haze=float3(.595,.667,.735);fog=1-exp(-.00423*dist-.000011*dist*dist);}
        if(props.w>2.5 && props.w<3.5 && hill){
            float altitude=smoothstep(3,124,p.y);
            float vapour=fBm(p.xz*.014+forwardAxis.w*.013);
            float cloudDrift=smoothstep(.35,.729,vapour)*smoothstep(21,67,p.y);
            haze=lerp(haze,float3(.427,.523,.592),altitude*.824);
            fog=1-exp(-(.00473-.00154*altitude+.002*cloudDrift)*dist);
        }
        if(props.w>3.5){
            float elevated=smoothstep(14,139,p.y);
            haze=lerp(float3(.473,.583,.643),float3(.358,.449,.535),elevated);
            fog=1-exp(-dist*.0066-dist*dist*.0000057);
            if(hill){
                float bank=fBm(p.xz*.014+forwardAxis.w*.013);
                float cloud=smoothstep(.38,.66,bank+.1*elevated);
                float shroud=lerp(.00365,.0058,cloud);
                fog=1-exp(-dist*shroud);
                outcol*=float3(.551,.636,.725);
            }
        }
        if(hill && abs(mat-34)<.5)fog*=.896;
        float glow=props.w>2.5?.16:1;
        outcol=lerp(outcol,haze+float3(.36,.25,.13)*pow(mu,5)*glow,saturate(fog));
    }
    if(props.w>.5){
        float spill=(skinSurface || abs(mat-18)<.5 || abs(mat-8.5)<1)?.37:1;
        outcol+=spill*(float3(.11,.055,.015)*field.g*field.a+.038*field.b*float3(.12,.77,1));
        outcol=saturate((outcol-.35)*1.065+.35);
    }
    float2 xy=(i.pos.xy/props.yz-.5);
    if(eye.w!=4)outcol*=1.035-dot(xy,xy)*.28;
    return float4(outcol,1);
}
