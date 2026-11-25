import math, html
def draw(cls, C, E, out_path, W=240, FW=1620, FH=1080, frame='pkg', widths=None, fs_attr=15, prefix=''):
    RH=24; HH=38; PAD=12
    def h(n): return HH+max(n,1)*RH+PAD
    box={}
    for n,(cx,cy) in C.items():
        w=(widths or {}).get(n,W); hh=h(len(cls[n]))
        box[n]=(cx-w/2,cy-hh/2,w,hh)
    def clip(n,px,py,tx,ty):
        x,y,w,hh=box[n]; dx,dy=tx-px,ty-py; ts=[]
        if dx: ts+=[(x-px)/dx,(x+w-px)/dx]
        if dy: ts+=[(y-py)/dy,(y+hh-py)/dy]
        best=min(t for t in ts if t>0 and y-0.01<=py+t*dy<=y+hh+0.01 and x-0.01<=px+t*dx<=x+w+0.01)
        return px+best*dx, py+best*dy
    out=[f'<svg xmlns="http://www.w3.org/2000/svg" width="{FW}" height="{FH}" viewBox="0 0 {FW} {FH}" font-family="Arial, Helvetica, sans-serif">',
         f'<rect width="{FW}" height="{FH}" fill="#fff"/>',
         f'<rect x="8" y="8" width="{FW-16}" height="{FH-16}" fill="none" stroke="#000" stroke-width="1.4"/>',
         f'<path d="M8 8 H58 V22 L48 32 H8 Z" fill="#fff" stroke="#000" stroke-width="1.4"/><text x="16" y="25" font-size="14" font-weight="bold">{frame}</text>']
    lines=[]; texts=[]
    for e in E:
        a,b,name,ma,mb = e[:5]; opt = e[5] if len(e)>5 else {}
        ax,ay=C[a]; bx,by=C[b]
        ax+=opt.get("ao",[0,0])[0]; ay+=opt.get("ao",[0,0])[1]
        bx+=opt.get("bo",[0,0])[0]; by+=opt.get("bo",[0,0])[1]
        p1=clip(a,ax,ay,bx,by); p2=clip(b,bx,by,ax,ay)
        dash=' stroke-dasharray="7 5"' if opt.get("dash") else ''
        lines.append(f'<line x1="{p1[0]:.1f}" y1="{p1[1]:.1f}" x2="{p2[0]:.1f}" y2="{p2[1]:.1f}" stroke="#000" stroke-width="1.5"{dash}/>')
        if opt.get("gen"):   # generalization: hollow triangle at b
            L=math.hypot(p2[0]-p1[0],p2[1]-p1[1]); ux,uy=(p2[0]-p1[0])/L,(p2[1]-p1[1])/L
            ang=math.degrees(math.atan2(uy,ux))
            lines.append(f'<polygon points="0,0 -16,-9 -16,9" fill="#fff" stroke="#000" stroke-width="1.5" transform="translate({p2[0]:.1f},{p2[1]:.1f}) rotate({ang:.1f})"/>')
            continue
        L=math.hypot(p2[0]-p1[0],p2[1]-p1[1]); ux,uy=(p2[0]-p1[0])/L,(p2[1]-p1[1])/L; nx,ny=-uy,ux
        if opt.get("comp"):   # filled diamond at a (the whole)
            ang=math.degrees(math.atan2(uy,ux))
            lines.append(f'<polygon points="0,0 13,-7 26,0 13,7" fill="#000" transform="translate({p1[0]:.1f},{p1[1]:.1f}) rotate({ang:.1f})"/>')
        if name:
            adx,ady=bx-ax,by-ay
            if abs(adx)>=abs(ady): tri='▶' if adx>0 else '◀'
            else: tri='▼' if ady>0 else '▲'
            label=(tri+' '+name) if tri in ('◀','▲') else (name+' '+tri)
            side=opt.get("side",1); t=opt.get("t",0.5)
            lx=p1[0]+(p2[0]-p1[0])*t+nx*13*side; ly=p1[1]+(p2[1]-p1[1])*t+ny*13*side
            texts.append((lx,ly+5,label,14))
        for (px,py,d,m,key) in ((p1[0],p1[1],1,ma,"msa"),(p2[0],p2[1],-1,mb,"msb")):
            if not m: continue
            ms=opt.get(key,opt.get("ms",1)); dist=opt.get("md",34 if (opt.get("comp") and key=="msa") else 22)
            mx=px+ux*d*dist+nx*14*ms; my=py+uy*d*dist+ny*14*ms
            texts.append((mx,my+5,m,14))
    out+=lines
    for n,(x,y,w,hh) in box.items():
        out.append(f'<rect x="{x}" y="{y}" width="{w}" height="{hh}" fill="#FFFFCC" stroke="#000" stroke-width="1.6"/>')
        out.append(f'<text x="{x+w/2}" y="{y+25}" font-size="16" font-weight="bold" text-anchor="middle">{html.escape(n)}</text>')
        out.append(f'<line x1="{x}" y1="{y+HH}" x2="{x+w}" y2="{y+HH}" stroke="#000" stroke-width="1.3"/>')
        for i,at in enumerate(cls[n]):
            out.append(f'<text x="{x+10}" y="{y+HH+RH*i+19}" font-size="{fs_attr}">{prefix}{html.escape(at)}</text>')
    for (x,y,s,fs) in texts:
        out.append(f'<text x="{x:.1f}" y="{y:.1f}" font-size="{fs}" text-anchor="middle" paint-order="stroke" stroke="#fff" stroke-width="5" stroke-linejoin="round">{html.escape(s)}</text>')
    out.append('</svg>')
    open(out_path,'w').write("\n".join(out))
