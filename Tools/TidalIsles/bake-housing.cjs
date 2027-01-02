// 在现有地图图集的空白行追加建筑图块，保留原有像素与 UV。可单独运行，也由 bake-unity 调用。
'use strict'
const fs = require('node:fs')
const path = require('node:path')
const { createCanvas, Path2D } = require('@napi-rs/canvas')
const { PNG } = require('pngjs')
const dir = path.resolve(__dirname, '../../Unity/Assets/Res/Texture/TidalIsles')
const ink = '#38232a', ochre = '#9b5735', cream = '#ffde93'
const prefix = 'house-'
function frame(canvas, top, paint) {
  const g = canvas.getContext('2d')
  g.scale(2,2)
  g.translate(24,-top)
  g.lineJoin='round'
  g.lineCap='round'
  function draw(d,c,e=ink,w=1.4) {
    const poly=new Path2D(d)
    if(c){g.fillStyle=c;g.fill(poly)}
    if(e){g.lineWidth=w;g.strokeStyle=e;g.stroke(poly)}
  }
  function rect(x,y,w,h,c){g.fillStyle=c;g.fillRect(x,y,w,h)}
  function line(d,e=ink,w=1.2){draw(d,null,e,w)}
  function ellipse(x,y,w,h,c,e=null,b=.9){
    g.beginPath();g.ellipse(x,y,w,h,0,0,2*Math.PI)
    if(c){g.fillStyle=c;g.fill()}
    if(e){g.strokeStyle=e;g.lineWidth=b;g.stroke()}
  }
  function grad(y,y2,...colors) {
    const l=g.createLinearGradient(0,y,0,y2)
    colors.forEach((v,i)=>l.addColorStop(i/(colors.length-1),v))
    return l
  }
  paint({g,draw,rect,line,ellipse,grad})
}

function wall(k) {
  return ({rect,draw,line,ellipse,grad})=>{
    const mortars=['#b15e41','#c76d4c','#a6543b','#d78454','#b97153','#d1704b']
    rect(-20,-26,40,45,ink)
    for(let y=0;y<4;y++){
      const row=-24+y*10.6
      const split=[-20,...(y%2?[0]:[-10,10]),20]
      for(let j=1;j<split.length;j++) {
        const x=split[j-1]+.6, w=split[j]-x-.6, seed=(k*5+j*29+y*23)%6
        const c=mortars[seed]
        rect(x,row,w,9.5,grad(row,row+9.5,c,c,'#834331'))
        rect(x+.8,row+.6,w-1.6,.95,'#ffcf887e')
        rect(x+.2,row+.9,.9,6.2,'#efb77461')
        line('M'+(x+w-2)+' '+(row+6)+' l-2 1.1','#542e3153',1.1)
        ellipse(x+w*.35,row+3.6,1,.72,'#fff6ac35')
      }
    }
    rect(-20,-25,40,7,grad(-25,-18,'#371d2bbf','#46152400'))
    line('M-20 18.8 L20 18.8',ink,2.2)
    line('M-20 16.4 L20 16.4','#6c3d32',1.2)
    // 厚烧砖压顶，纵向连续拼接时前一排的立面被下一排覆盖。
    draw('M-20 -62 L20 -62 L20 -22 L-20 -22Z',grad(-62,-22,'#ffd493','#dc935d','#b85d41'))
    for(let j=0;j<2;j++){
      for(let i=0;i<2;i++){
        const x=-19.6+i*20,y=-61.6+j*20
        const light=(k+j+2*i)%3
        rect(x,y,19,18.8,['#edac6d','#ed9a57','#e19762'][light])
        rect(x,y,19,2.2,'#ffe3a6')
        rect(x,y+2,1.3,13,'#ffda8c')
        rect(x+1,y+16.7,18,2.2,'#b65537')
        rect(x+17,y+1.4,2.1,16.6,'#a64b34a0')
        line('M'+(x+3)+' '+(y+4)+' l5 -.3','#fff3b78a',1.3)
        ellipse(x+10+light*2,y+10-light*1.5,.9,.8,'#8f492680')
        ellipse(x+6+light*2,y+13-light*1.5,1.5,.65,'#a15d385b')
      }
    }
    line('M-20 -42 H20 M0 -62 V-22','#69372d',1.35)
    line('M-20 -22 H20',ink,2)
    if(k===1)line('M-11 -61 l-2 6 4 2 -2 5 M-13 -55 l-3 1','#9d5132',1)
    if(k===2)line('M7 -23 l3 -4 -2 -3 4 -5 M8 -30 l-2 -1','#9d5132',.87)
  }
}

function door(open,side=false) {
  return ({draw,rect,line,ellipse,grad})=>{
    if(side) {
      draw('M-19 -23 L19 -23 L20 18 L-20 18Z','#a8704a')
      for(let x=-18;x<20;x+=9)rect(x,-21,1.5,38,'#653e32')
      if(!open){
        draw('M-6 -68 L8 -68 L8 12 L-6 12Z',grad(-60,2,'#437c72','#245e60','#193e44'),ink,1.8)
        line('M-3 -63 V10','#68bdb0',1.2)
        for(let y=-54;y<4;y+=19)rect(-5,y,12,2,'#472c2b')
        ellipse(2,-6,2.7,3,'#ffce5b',ink,1.3)
      }else{
        draw('M-4 -67 L17 -64 L17 -21 L-4 -25Z',grad(-67,-25,'#509886','#296060','#1c4149'),ink,1.5)
        line('M3 -64 V-27 M11 -63 V-25 M-2 -55 L15 -52 M-2 -34 L15 -31','#2b3336')
        ellipse(13,-40,2,1.8,'#ffd46b',ink,1)
      }
      for(let y of [-24,15]){
        draw('M-6 '+y+' h12 v-40 h-12 Z',grad(y-40,y,'#c98444','#804332'))
        rect(-4,y-39,1.4,37,'#efae65')
        rect(-7,y-36,14,2,ink)
        rect(-6,y-9,12,2,ink)
        draw('M-7 '+(y-45)+' h14 v10 h-14 Z',cream,ink,1.7)
      }
      return
    }
    draw('M-20 -21 H20 V19 H-20Z',grad(-21,19,'#542f30','#b07649','#dfa257'))
    line('M-17 15 H17 M-17 9 H17 M-17 3 H17 M-17 -3 H17 M-17 -9 H17','#5f3a31',1.1)
    if(!open){
      draw('M-17 -45 H17 V15 H-17Z',grad(-45,15,'#23595a','#47a28b','#226160','#204146'),ink,2)
      for(let i=-12;i<15;i+=7){
        line('M'+i+' -42 V12','#1c4344',1.25)
        line('M'+(i+1.35)+' -41 V9','#69c6a878',1)
      }
      for(let y of [-36,5]) {
        rect(-16,y,32,5,ink)
        rect(-15,y+.7,30,2.9,'#955638')
        rect(-15,y+.7,30,.9,'#e1ac5a')
        for(let x of [-11,11])ellipse(x,y+2.4,1,1,'#f5cf79')
      }
      draw('M0 -30 L7 -23 L0 -16 L-7 -23Z','#ffcb58',ink,1.6)
      line('M-5 -23 H5 M0 -29 V-18','#77422d',1.1)
      ellipse(8,-6,3,3.4,cream,ink,1.4)
      ellipse(9,-6,1,1,'#bf7b36')
    }else{
      draw('M-16 -41 L-7 -51 L-7 -9 L-16 12Z',grad(-50,12,'#397e72','#1e4949'),ink,1.7)
      line('M-13 -40 L-13 3 M-10 -43 L-10 -7','#6caa89',1)
      ellipse(-9,-19,1.5,2,'#fbd46f',ink,1)
    }
    for(let x of [-19,14]){
      rect(x,-44,5.6,61,ink)
      rect(x+1,-43,3.7,58,grad(-42,17,'#a15e39','#ffce74','#ae653e'))
      for(let y of [-34,9])rect(x,y,5.8,2.4,ink)
    }
    draw('M-21 -47 L-19 -55 L19 -55 L21 -47 L21 -39 L-21 -39Z','#885037',ink,2)
    draw('M-21 -47 L-19 -55 L19 -55 L21 -47Z',cream,ink,1.25)
    line('M-18 -45 H17','#d5904d',1.5)
    draw('M-5 -52 L0 -57 L5 -52 L4 -45 L0 -43 L-4 -45Z','#eaaf4c',ink,1.3)
    ellipse(0,-50,2.5,2.5,open?'#86f5bd':'#ee7b43',ink,1)
  }
}

function boards(k) {
  return ({line,rect,ellipse})=>{
    rect(-20,-20,40,40,'#573630')
    for(let j=0;j<4;j++){
      let y=-20+j*10, joint=4+((k*13+18*j)%32)
      rect(-20,y,40,9.3,['#cd9057','#db9e62','#c88551','#d9995d'][(k+j)%4])
      rect(-20,y,40,1,'#f6c77c')
      rect(-20,y+8.25,40,1,'#97573a')
      line('M'+(-20+joint)+' '+y+' v9.4','#76432b',.9)
      ellipse(-18+joint,y+4.5,.8,.8,'#633e34')
      line('M-16 '+(y+3)+' q7 1.3 20 .3 l12 .5 M-10 '+(y+6)+' q6 -.9 15 .2','#93513280',.8)
    }
  }
}
function bake() {
  const jsonPath=path.join(dir,'Atlas.json'), pngPath=path.join(dir,'Illustrations.png')
  const config=JSON.parse(fs.readFileSync(jsonPath,'utf8'))
  const atlas=PNG.sync.read(fs.readFileSync(pngPath))
  for(const f of config.Frames.filter(f=>f.Id.startsWith('climate-')))
    for(let row=f.Y;row<f.Y+f.H;row++)atlas.data.fill(0,(row*atlas.width+f.X)*4,(row*atlas.width+f.X+f.W)*4)
  config.Frames=config.Frames.filter(f=>!f.Id.startsWith(prefix)&&!f.Id.startsWith('climate-'))
  const y=Math.max(...config.Frames.map(f=>f.Y+f.H))+8
  atlas.data.fill(0,(y-2)*atlas.width*4)
  let x=4
  function add(id,i,paint,top=-72,height=96){
    const bmp=createCanvas(96,height*2)
    frame(bmp,top,paint)
    const {width:W,height:H}=bmp
    if(x+W+4>atlas.width||y+H+4>atlas.height)throw Error('地图图集已满')
    PNG.bitblt(PNG.sync.read(bmp.toBuffer('image/png')),atlas,0,0,W,H,x,y)
    config.Frames.push({Id:prefix+id,Frame:i,W,H,Left:-24,Top:top,Scale:2,X:x,Y:y})
    x+=W+8
  }
  for(let n=0;n<3;n++)add('wall',n,wall(n))
  for(let n=0;n<4;n++)add('door',n,door(!!(n%2),n>=2))
  for(let n=0;n<3;n++)add('boards',n,boards(n),-24,48)
  fs.writeFileSync(jsonPath,JSON.stringify(config,null,2)+'\n')
  fs.writeFileSync(pngPath,PNG.sync.write(atlas))
  console.log('建筑图集',x,y)
  require('./bake-weather.cjs')()
}
if (require.main===module) bake()
module.exports=bake
