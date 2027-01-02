// 原创天候图形。追加到地图图集的空白区域，保留已有图块的坐标与像素。
'use strict'
const fs = require('node:fs'), path = require('node:path')
const { createCanvas, Path2D } = require('@napi-rs/canvas')
const { PNG } = require('pngjs')
const dir = path.resolve(__dirname, '../../Unity/Assets/Res/Texture/TidalIsles')
const prefix = 'climate-'
const ink = '#314a52', paper = '#fff6d2', white = '#f3fbff'
function bake() {
  const json = path.join(dir, 'Atlas.json'), png = path.join(dir, 'Illustrations.png')
  const cfg = JSON.parse(fs.readFileSync(json, 'utf8'))
  const atlas = PNG.sync.read(fs.readFileSync(png))
  for (const f of cfg.Frames.filter(f => f.Id.startsWith(prefix)))
    for (let y = f.Y; y < f.Y + f.H; y++) atlas.data.fill(0, (y * atlas.width + f.X) * 4, (y * atlas.width + f.X + f.W) * 4)
  cfg.Frames = cfg.Frames.filter(f => !f.Id.startsWith(prefix))
  function place(id, frame, bitmap, left, top, scale) {
    const W=bitmap.width,H=bitmap.height
    const xs = [...new Set([3, ...cfg.Frames.map(f=>f.X+f.W+4)])].sort((a,b)=>a-b)
    const ys = [...new Set([3, ...cfg.Frames.map(f=>f.Y+f.H+4)])].sort((a,b)=>a-b)
    let slot
    for(const y of ys) {
      if(y+H+3>atlas.height)continue
      for(const x of xs) {
        if(x+W+3>atlas.width)continue
        if(cfg.Frames.some(f=>x<f.X+f.W+3 && x+W+3>f.X && y<f.Y+f.H+3 && y+H+3>f.Y))continue
        slot={X:x,Y:y};break
      }
      if(slot)break
    }
    if(!slot)throw Error('天候图集空间不足 '+id)
    PNG.bitblt(bitmap,atlas,0,0,W,H,slot.X,slot.Y)
    cfg.Frames.push({Id:prefix+id,Frame:frame,W,H,Left:left,Top:top,Scale:scale,...slot})
  }
  function add(id, frame, w, h, paint, scale = 2) {
    const bmp = createCanvas(Math.ceil(w * scale), Math.ceil(h * scale)), g = bmp.getContext('2d')
    g.scale(scale, scale); g.translate(w/2, h/2); g.lineCap = 'round'; g.lineJoin = 'round'
    const draw = (d,c,e=ink,b=1.5) => {
      const p = new Path2D(d)
      if(c){g.fillStyle=c;g.fill(p)}
      if(e){g.lineWidth=b;g.strokeStyle=e;g.stroke(p)}
    }
    const ell = (x,y,rx,ry,c,e=null,b=1) => {
      g.beginPath();g.ellipse(x,y,rx,ry,0,0,Math.PI*2)
      if(c){g.fillStyle=c;g.fill()}
      if(e){g.lineWidth=b;g.strokeStyle=e;g.stroke()}
    }
    paint(g,draw,ell)
    place(id,frame,PNG.sync.read(bmp.toBuffer('image/png')),-w/2,-h/2,scale)
  }
  for(let n=0;n<4;n++)add('cap',n,92,32,(g,draw,ell)=>{
    g.globalAlpha=.94
    draw('M-44 4 Q-41 -2 -30 -2 Q-27 -12 -15 -7 Q-3 -15 9 -8 Q20 -14 29 -5 Q40 -7 44 2 Q46 8 33 9 Q16 14 7 9 Q-10 15 -23 8 Q-40 13 -44 4Z','#afcfdb','#668f9a88',.8)
    draw(n===1?'M-43 2 Q-31 -6 -22 -4 Q-8 -14 2 -8 Q15 -16 28 -7 Q39 -8 44 1 Q28 8 9 4 Q-10 10 -24 4 Q-37 9 -43 2Z':
      n===2?'M-44 1 Q-35 -4 -26 -3 Q-19 -9 -8 -5 Q-1 -11 11 -6 Q24 -11 29 -4 Q42 -6 44 1 L43 6 Q29 8 21 4 Q6 9 -6 5 Q-24 10 -32 5 Q-42 9 -44 1Z':
      'M-43 1 Q-38 -4 -28 -4 Q-26 -11 -15 -7 Q-4 -15 8 -8 Q18 -13 28 -4 Q40 -6 44 0 Q37 7 26 4 Q13 9 2 4 Q-16 9 -24 3 Q-36 8 -43 1Z',white,null)
    draw('M-31 0 Q-24 -4 -16 -3 M-4 -5 Q3 -8 10 -5 M21 0 Q29 -4 34 -1',null,'#ffffffcc',1.4)
    if(n===0)for(let i=0;i<5;i++)ell(-28+i*14,9+Math.sin(i+n)*2,2.1,2.8,'#e6f6fc')
  })
  add('rain',0,8,38,(g,draw)=>{
    const c=g.createLinearGradient(0,-18,0,18)
    c.addColorStop(0,'#b9e5f900');c.addColorStop(.38,'#c2effcad');c.addColorStop(1,'#e3f7ffed')
    draw('M0 -17 Q-1 -2 -1 14 Q0 19 1 14 L1 -17Z',c,null)
  })
  for(let n=0;n<3;n++)add('snow',n,14,14,(g,draw,ell)=>{
    if(n===0){ell(0,0,2.5,2.5,'#c7e7f0');ell(-.4,-.5,1.7,1.7,white);return}
    for(let k=0;k<6;k++){
      g.save();g.rotate(k*Math.PI/3+n*.23)
      draw('M0 0 V-5.3 M0 -2.6 L-1.6 -3.6 M0 -2.6 L1.6 -3.6',null,n===1?'#eefaff':'#c9eaf6',n===1?1.15:1.45)
      g.restore()
    }
  })
  for(let n=0;n<4;n++)add('splash',n,36,18,(g,draw,ell)=>{
    const r=4+3*n
    ell(0,3,r,r*.27,null,'#daeff6c9',1)
    if(n<3)draw('M-5 0 L-7 -3 M1 -1 L0 -5 M5 1 L7 -2',null,'#e5faffb5',1.1)
  })
  function sun(g,draw,ell) {
    for(let i=0;i<8;i++){g.save();g.rotate(i*Math.PI/4);draw('M0 -10 V-13',null,'#ffe394',1.7);g.restore()}
    ell(0,0,7.5,7.5,'#fbc96c',ink,1.4);ell(-1,-1,5.6,5.6,'#ffe9ac')
  }
  function flake(g,draw,ell) {
    for(let k=0;k<6;k++){g.save();g.rotate(k*Math.PI/3);draw('M0 0 V-12 M0 -6 L-3 -9 M0 -6 L3 -9',null,'#9ecfe0',2.4);g.restore()}
    ell(0,0,2,2,white)
  }
  function cloud(g,draw,ell) {
    draw('M-11 6 Q-17 5 -13 -2 Q-10 -6 -5 -4 Q-3 -12 6 -8 Q11 -6 10 -1 Q17 0 13 7Z','#d3e6df',ink,1.3)
    draw('M-10 0 Q-8 -4 -4 -1 M1 -5 Q6 -8 8 -2',null,white,1.6)
  }
  add('weather',0,32,32,sun)
  add('weather',1,32,32,cloud)
  add('weather',2,32,32,(g,draw,ell)=>{g.translate(0,-4);cloud(g,draw,ell);draw('M-7 10 L-9 14 M0 11 L-2 15 M7 10 L5 14',null,'#80b9d0',2)})
  add('weather',3,32,32,flake)
  add('season',0,32,32,(g,draw)=>{draw('M-9 12 Q-18 -7 10 -13 Q12 10 -9 12Z','#dfa04e',ink,1.5);draw('M-10 13 L6 -8 M-5 7 L-10 -1 M0 1 L7 1',null,'#805c37',1.3)})
  add('season',1,32,32,flake)
  add('season',2,32,32,(g,draw,ell)=>{draw('M0 12 Q1 4 0 -7 M0 9 Q-13 10 -10 1 Q-4 0 0 9 M0 5 Q10 2 12 -5 Q4 -5 0 5',null,'#74ad6a',2);for(let i=0;i<5;i++){g.save();g.translate(0,-6);g.rotate(i*2*Math.PI/5);ell(0,-4,3.3,4.5,'#f3c2a4',ink,.8);g.restore()}ell(0,-6,2,2,'#ffdc77')})
  add('season',3,32,32,sun)
  // 积雪沿已有原创图块的上表面分布。各变体保留原锚点，可与树冠共用摆动变换。
  const surfaces = cfg.Frames.filter(f=>['top','crown','bamboo','berry','rock','ore','chest'].includes(f.Id))
  for(const f of surfaces) {
    const W=f.W,H=f.H, skyline=new Int32Array(W).fill(H)
    for(let x=0;x<W;x++)for(let y=0;y<H;y++) {
      if(atlas.data[((f.Y+y)*atlas.width+f.X+x)*4+3]>160) {skyline[x]=y;break}
    }
    const mask=createCanvas(W,H),ctx=mask.getContext('2d'),pixels=ctx.createImageData(W,H)
    for(let x=1;x<W-1;x++) {
      const y=skyline[x]
      if(y>H*.74)continue
      const slope=Math.abs(skyline[Math.min(W-1,x+4)]-skyline[Math.max(0,x-4)])/8
      const depth=f.Scale*(3.7+1.5*Math.sin(x*.087+f.Frame)) / (1+Math.max(0,slope-.3)*1.6)
      if(depth<f.Scale*.8)continue
      for(let py=y;py<Math.min(H,y+depth+1);py++) {
        const source=((f.Y+py)*atlas.width+f.X+x)*4
        if(atlas.data[source+3]<80)continue
        const t=(py-y)/depth,index=(py*W+x)*4
        pixels.data[index]=Math.round(244-38*t)
        pixels.data[index+1]=Math.round(251-23*t)
        pixels.data[index+2]=Math.round(255-15*t)
        pixels.data[index+3]=Math.round(atlas.data[source+3]*Math.min(1,(1-t)*4)*.97)
      }
    }
    ctx.putImageData(pixels,0,0)
    const small=createCanvas(Math.ceil(W/2),Math.ceil(H/2))
    small.getContext('2d').drawImage(mask,0,0,small.width,small.height)
    const image=PNG.sync.read(small.toBuffer('image/png'))
    let l=image.width,r=-1,t=image.height,b=-1
    for(let y=0;y<image.height;y++)for(let x=0;x<image.width;x++)
      if(image.data[(y*image.width+x)*4+3]) {l=Math.min(l,x);r=Math.max(r,x);t=Math.min(t,y);b=Math.max(b,y)}
    if(r<l)throw Error('空积雪表面 '+f.Id+'/'+f.Frame)
    const crop=new PNG({width:r-l+1,height:b-t+1})
    PNG.bitblt(image,crop,l,t,crop.width,crop.height,0,0)
    const scale=f.Scale/2
    place('cover-'+f.Id,f.Frame,crop,f.Left+l/scale,f.Top+t/scale,scale)
  }
  // 保持旧图块顺序，在剩余空位单独烘焙底座与可循环的焰芯。
  const fire=require('./paint-campfire.cjs')
  add('fire-pit',0,56,34,g=>fire.pit(g))
  for(let n=0;n<8;n++)add('fire-flame',n,46,60,g=>{
    g.translate(0,25)
    fire.flame(g,n)
  })
  add('fire-spark',0,8,12,(g,draw)=>{
    draw('M0 -5 L2 0 L0 5 L-2 0Z','#ff9824',null)
    draw('M0 -3 L1 0 L0 3 L-1 0Z','#fffd99',null)
  })
  require('./paint-nightlife.cjs')((id,w,h,paint)=>add(id,0,w,h,paint,1))
  const jelly=cfg.Species.find(s=>s.Id==='jelly')
  jelly.Name='发光水母'
  jelly.Description='伞盖一张一合，细长的触手随波摇曳。入夜后，青蓝色的微光在海面荡开。'
  fs.writeFileSync(json,JSON.stringify(cfg,null,2)+'\n')
  fs.writeFileSync(png,PNG.sync.write(atlas))
  console.log('天候图集',cfg.Frames.filter(f=>f.Id.startsWith(prefix)).length,'frames')
}
if(require.main===module)bake()
module.exports=bake
