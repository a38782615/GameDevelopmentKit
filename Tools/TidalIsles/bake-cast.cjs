// 原创纸偶部件、挂点装备与道具图集。运行说明见 README。
const { createCanvas, Path2D } = require('@napi-rs/canvas')
const fs = require('node:fs')
const path = require('node:path')
const output = path.resolve(__dirname, '../../Unity/Assets/Res/Texture/TidalIsles')
const ink = '#342933', cream = '#fff2c4', light = '#ffe197', sea = '#318991', dark = '#194c52'
let g
let seed = 197797
function rng() { seed = (Math.imul(seed,1664525)+1013904223)>>>0; return seed/4294967296 }
function shape(d, c, w = 2.7, edge = ink) {
  const p = new Path2D(d)
  if (c) { g.fillStyle=c; g.fill(p) }
  if (w) { g.strokeStyle=edge; g.lineWidth=w; g.stroke(p) }
}
const line = (d, c = ink, w = 1.9) => shape(d,null,w,c)
function ell(x,y,rx,ry,c,w=0,edge=ink,angle=0) {
  g.beginPath(); g.ellipse(x,y,rx,ry,angle,0,2*Math.PI)
  if(c){g.fillStyle=c;g.fill()}
  if(w){g.lineWidth=w;g.strokeStyle=edge;g.stroke()}
}
function grad(y,h,...c) {
  const p = g.createLinearGradient(0,y,0,y+h)
  c.forEach((col,i)=>p.addColorStop(i/(c.length-1),col))
  return p
}
function at(x,y,a,s,fn) {g.save();g.translate(x,y);g.rotate(a);g.scale(s,s);fn();g.restore()}
const parts = []
const images = {}
function part(id,left,top,w,h,paint,scale=2) {
  const bmp=createCanvas(Math.ceil(w*scale),Math.ceil(h*scale))
  g=bmp.getContext('2d');g.scale(scale,scale);g.translate(-left,-top)
  g.lineJoin='round';g.lineCap='round'
  paint()
  images[id]=bmp
  parts.push({Id:id,Left:left,Top:top,W:bmp.width,H:bmp.height,Scale:scale,Frame:0})
}
function leaf(x,y,a,s,c='#93bb57') {
  at(x,y,a,s,()=>{
    shape('M0 0 Q-11 -13 1 -28 Q11 -9 0 0Z',c,2.2)
    line('M0 -2 L1 -20 M0 -9 L-4 -14','#345944',1.45)
  })
}
function flower(x,y,r,c='#fa6342') {
  at(x,y,0,r/12,()=>{
    for(let i=0;i<5;i++)at(0,0,i*Math.PI*.4,1,()=>ell(0,-6,4.8,6.6,c,1.6))
    ell(0,0,3.6,3.6,light,1.2)
  })
}
function gem(x,y,s=1,c='#4bdac3') {
  at(x,y,0,s,()=>{shape('M-8 -2 L-3 -8 L4 -7 L8 -1 L0 9Z',c,1.8);line('M-5 -2 L-1 -5 L2 -5',cream,1.65);line('M0 5 L4 0','#376a68',1.3)})
}
function face(id,skin,shade,hair,shine,coat,coatDark,cloth,trim) {
  const main = id+'.'
  part(main+'head',-68,-75,132,140,()=>{
    const hairGrad = grad(-56,85,shine,hair,hair)
    if(id==='lin'){
      shape('M-34 -26 Q-58 -58 -64 -27 L-55 -24 Q-69 -15 -54 -3 Q-60 9 -41 17 L21 24 Q48 21 45 -11Z',hairGrad,3)
      shape('M-47 -17 Q-65 0 -50 32 L-54 40 Q-35 48 -30 36 Q-27 28 -32 13Z',hairGrad)
      line('M-52 -8 Q-52 10 -38 15 M-50 7 L-41 30',shine,2)
      shape('M-53 27 L-33 23 L-31 34 L-51 36Z',trim,2)
    } else if(id==='lan'){
      shape('M-35 -25 Q-68 -5 -50 21 L-61 28 Q-31 57 9 41 L46 31 Q55 18 44 4Z',hairGrad,3)
      line('M-47 -6 Q-63 29 -27 36 M-42 21 Q-51 26 -49 27',shine,2.6)
    } else if(id==='su'){
      ell(-22,-47,30,23,hairGrad,3)
      line('M-47 -43 Q-35 -66 -11 -63 M-40 -42 Q-32 -59 -27 -60',shine,2.7)
      shape('M-45 -46 Q-27 -54 -10 -44 L-10 -34 L-39 -29Z',trim)
    }
    shape('M-42 -15 Q-35 -46 3 -48 Q43 -45 45 -15 L47 5 Q49 28 30 36 Q7 48 -20 36 Q-44 28 -42 -15Z',grad(-25,64,shade,skin,skin),3.2)
    shape('M-37 1 Q-51 -12 -53 4 Q-54 18 -36 18',skin,2.6)
    line('M-47 4 Q-42 1 -40 10',shade,2.4)
    ell(-41,18,3.3,4.1,light,1.6)
    shape('M-37 13 Q-27 37 15 37 L25 36 Q-13 53 -32 25Z',shade,0)
    ell(-17,18,8,4,'#dc5c454e');ell(37,16,6,3.5,'#dc5c454e')
    for(const x of [-21,-16,-12,34,39])ell(x,14+rng()*3,1,1,'#934a3a')
    line('M12 7 L16 11 L12 12','#a8543c',1.65)
    line('M3 22 Q11 28 20 20',ink,2.25)
    if(id==='yan') {
      shape('M-34 3 Q-27 15 -18 17 Q-2 5 7 15 Q22 10 32 19 Q42 22 46 8 Q46 34 35 40 L31 39 L24 49 L15 46 L1 55 L-5 49 L-19 50 L-24 43 L-33 42 Q-45 28 -34 3Z',hairGrad,3)
      shape('M0 26 Q13 31 23 24 Q11 39 0 26Z',cream,1.5)
      line('M-25 21 L-23 30 M-10 36 L-7 43 M3 41 L2 47 M26 35 L23 41',shine,2.6)
      shape('M-40 4 Q-53 -29 -38 -41 Q-37 -56 -25 -50 Q-14 -65 -1 -56 Q16 -67 23 -52 Q44 -58 44 -37 Q56 -31 45 -16 Q30 -25 17 -24 L5 -19 L2 -26 Q-23 -16 -26 -2 L-31 13Z',hairGrad,3)
      line('M-33 -32 L-22 -39 M-25 -29 L-8 -42 M-14 -27 L1 -39 M6 -29 L14 -42',shine,2.6)
    } else if(id==='lin'){
      shape('M-38 8 Q-59 -9 -47 -36 Q-36 -63 -4 -56 Q23 -65 44 -38 Q53 -30 45 -13 L39 -23 Q38 -12 30 -8 L23 -24 Q9 -14 -6 -12 L0 -24 Q-9 -15 -23 -12 L-27 7 L-30 16Z',hairGrad,3.3)
      line('M-42 -28 Q-34 -45 -17 -46 M-31 -31 Q-28 -37 -16 -39 M3 -30 Q22 -38 30 -29',shine,3)
      shape('M-47 -27 Q-12 -53 37 -33 L42 -24 Q5 -39 -43 -16Z',trim,2.2)
      line('M-35 -26 Q-19 -37 -1 -36',cream,1.6)
      leaf(-38,-19,-.85,1.06);leaf(-35,-18,-.24,.84,'#d1cd53');flower(-37,-15,10)
    } else if(id==='lan'){
      shape('M-38 9 Q-60 -21 -36 -46 Q-17 -66 16 -53 Q50 -53 48 -24 L45 -12 Q40 -23 26 -27 Q13 -5 -11 -11 L-3 -17 Q-29 -10 -31 15Z',hairGrad,3)
      line('M-35 -30 Q-24 -47 -9 -47 M-38 -18 Q-30 -29 -24 -32 M-12 -20 Q6 -21 18 -38',shine,2.9)
      shape('M-49 -19 Q-21 -31 -7 -52 L-2 -48 Q-17 -22 -43 -12Z',trim,1.9)
      gem(-40,-11,1.3,light);gem(-32,-20,.52)
    } else {
      shape('M-39 8 Q-54 -12 -44 -34 Q-42 -50 -13 -53 Q4 -63 26 -51 Q51 -48 48 -25 L44 -11 Q37 -16 33 -27 Q28 -14 12 -12 L16 -24 Q4 -12 -14 -12 L-12 -20 L-29 -9 L-29 8Z',hairGrad,3)
      shape('M-46 -29 Q-15 -51 43 -31 L46 -23 Q-1 -38 -44 -17Z',trim,2)
      line('M-36 -29 L-29 -31 M-23 -32 L-16 -34 M2 -34 L11 -33 M21 -31 L27 -29',cream,2.1)
      flower(-39,-14,11,cream)
    }
  })
  part(main+'eyes',-28,-16,72,34,()=>{
    for(const x of [-10,28]){
      line(x<0?'M-21 -8 Q-14 -13 -5 -9':'M22 -9 Q29 -13 36 -8',hair,id==='yan'?4.8:2.7)
      ell(x,3,5.45,8.1,ink,1.2)
      ell(x,6,3.2,3.3,shine);ell(x+1,0,2.35,2.5,'#fff9d6')
      if(id!=='yan')line('M'+(x-3)+' 0 l-5 -4',ink,2.2)
    }
    if(id==='su') {for(const x of [-11,29])ell(x,3,13,12,'#d0ebd324',2.3);line('M2 1 Q8 -3 16 1 M-24 0 L-35 -3',ink,2.3)}
  })
  part(main+'body',-46,-82,92,98,()=>{
    shape('M-19 -66 Q-42 -53 -30 -31 L-35 -1 L-25 7 L-10 4 L4 10 L32 6 L34 -19 L27 -50 Q19 -70 12 -70Z',grad(-61,60,coat,coat,coatDark),3)
    shape('M-9 -67 L12 -62 L21 -9 L-4 2 L-9 -8Z',cloth,2.2)
    shape('M-28 -50 L-12 -55 L-6 -23 L-17 -31Z M16 -54 L26 -46 L20 -23 L13 -32Z',coatDark,1.8)
    for(let y of [-32,-23,-13])ell(6,y,2.1,2.1,light,1.25)
    line('M-24 -21 L-21 -9 M-18 -18 L-17 -12 M24 -22 L25 -15 M-28 1 L-22 2 M21 1 L26 0',cloth,1.5)
    shape('M-33 -10 Q-8 -5 30 -13 L32 -4 Q2 4 -32 -2Z','#85523a',2.4)
    shape('M0 -10 L13 -12 L14 -2 L2 -1Z',light,1.8);line('M6 -6 L11 -7')
    shape('M-24 -63 L-40 -40 L-31 -43 L-33 -30 L-14 -44Z',trim,2.1)
    shape('M-24 -68 Q-6 -59 23 -69 L28 -54 L3 -39 L-24 -55Z',trim,2.8)
    line('M-16 -57 L4 -47 L21 -58',cream,1.55);gem(-2,-49,.63)
    if(id==='su')shape('M-19 -32 Q-2 -27 24 -34 L26 -14 Q5 -8 -17 -13Z',cream,2)
    if(id==='yan')line('M-19 -45 L-15 -16 M25 -42 L17 -15','#70422f',6)
    if(id==='lan')gem(5,-23,.76,light)
  })
  part(main+'arm',-18,-14,36,49,()=>{
    shape('M-11 -4 Q-5 -16 9 -8 Q15 1 11 19 L14 23 Q5 34 -12 26 L-10 18Z',grad(-3,30,coat,coatDark),2.9)
    shape('M-12 17 Q0 22 13 17 L14 25 Q0 31 -12 26Z',cloth,2.05)
    line('M-6 0 L-4 11 M-1 9 L0 13',trim,1.8)
  })
  part(main+'fore',-13,-8,28,44,()=>{
    shape('M-8 0 Q0 -8 9 0 L8 24 L-7 24Z',skin,2.7)
    shape('M-9 10 L10 8 L11 19 L-9 21Z',trim,2.1)
    line('M-7 14 L7 13',cream,1.35)
  })
  part(main+'palm',-15,-12,32,28,()=>{
    shape('M-10 0 Q-9 -9 -3 -8 L6 -8 Q13 -8 12 -1 L10 7 Q5 15 -5 10 Q-10 8 -10 0Z',skin,2.7)
    line('M0 -6 Q-7 0 2 2 L7 1 M5 6 L9 5',ink,1.5)
  })
  part(main+'leg',-17,-12,38,44,()=>{
    shape('M-12 -3 Q-2 -13 12 -4 L10 20 Q4 29 -11 25 L-14 10Z',grad(-3,30,coatDark,'#393548'),2.8)
    line('M-9 7 L-8 18 M4 17 L7 13',coat,1.9)
  })
  part(main+'boot',-16,-9,46,39,()=>{
    shape('M-11 -4 L10 -4 L11 10 Q26 10 25 21 L18 25 L-10 24Z',grad(1,25,'#b56e42','#704337'),2.8)
    shape('M-12 -4 L11 -4 L12 4 L-11 6Z',trim,2.4)
    line('M-8 19 L22 19 M-3 8 L6 7 M-2 12 L6 11',ink,1.6)
    line('M13 13 L19 15',light,1.7)
  })
}
face('lin','#ffd19d','#d78054','#553338','#a55235','#70a74f','#316859','#ffe2a2','#f58338')
face('yan','#d68b54','#a5553a','#413336','#8a6050','#ba5030','#71353a','#fbcd71','#369994')
face('lan','#efb48e','#b55f53','#292d4b','#686897','#467eb0','#414268','#efe3b1','#edaa44')
face('su','#ffdbac','#d8956c','#672f34','#ca6644','#35a199','#226567','#f7edc9','#e86345')
part('eyeShut',-22,-1,64,15,()=>line('M-18 6 Q-11 11 -3 6 M21 6 Q28 11 35 6',ink,2.9))
part('shade',-67,-16,134,32,()=>{ell(0,0,64,13,'#45281835');ell(-2,0,44,8,'#45281855')})
part('white',0,0,6,6,()=>{g.fillStyle='#ffffff';g.fillRect(0,0,6,6)})

// 所有可穿戴物件共享局部坐标原点，分别相对头部、骨盆和握持点绘制。
part('garland',-67,-69,134,70,()=>{
  shape('M-53 -31 Q0 -63 51 -32 L48 -18 Q-2 -41 -49 -14Z','#709049')
  for(let i=0;i<8;i++) {
    let x=-46+i*13,y=-30+x*x/180
    leaf(x,y,i%2?-.45:.35,.64,i%2?'#95ad37':'#50a272')
    flower(x,y,9+i%3,i%3===0?'#ff7b49':i%3===1?cream:'#f5b534')
  }
})
part('cap',-80,-78,160,74,()=>{
  shape('M-48 -32 Q-46 -71 -22 -70 Q6 -76 34 -62 Q44 -53 46 -31Z',grad(-76,42,cream,'#efb34c','#b05b35'),3.1)
  line('M-33 -50 Q-11 -64 22 -55 M-25 -57 L-15 -61 M10 -63 L24 -59','#965d36',1.6)
  shape('M-45 -45 Q1 -52 43 -41 L48 -25 L-47 -25Z',dark,2.6)
  shape('M-74 -22 Q-66 -38 -13 -39 Q44 -42 75 -22 Q73 -14 55 -14 L53 -19 L48 -13 Q0 -27 -52 -12 L-57 -15 L-59 -10 Q-73 -8 -74 -22Z',grad(-39,30,cream,'#f4c361','#ce8342'),3.2)
  line('M-66 -19 Q-21 -34 65 -22 M-62 -25 L-54 -29 M-47 -25 L-43 -32 M18 -26 L16 -34 M35 -24 L31 -30','#a8693d',1.6)
  leaf(-35,-34,-.88,.94);flower(-40,-32,11)
})
part('helm',-64,-84,130,95,()=>{
  shape('M-33 -41 Q-40 -79 -17 -79 Q-2 -78 2 -45 L-12 -25Z','#df6042',3)
  shape('M-52 -20 Q-54 -67 -4 -70 Q41 -73 51 -21 L51 -5 L41 -8 L35 -23 L-29 -19 L-33 2 L-54 6Z',grad(-70,70,'#cfdfc4','#6fa8a6','#44737e'),3.2)
  line('M-40 -39 Q-39 -55 -17 -60 M-37 -48 L-32 -52',cream,3)
  shape('M-8 -68 Q4 -72 12 -68 L16 -27 L3 -23Z M-51 -29 Q5 -46 51 -31 L56 -19 Q25 -27 -48 -16Z','#eda955',2.4)
  gem(9,-32,1.5)
  for(let x of [-37,-22,31,44])ell(x,-30+x*x/290,2.5,2.5,cream,1.5)
})
part('coat',-50,-71,100,88,()=>{
  shape('M-29 -52 L-42 -1 L-21 -12 L-19 6 L2 -5 L25 7 L22 -13 L40 -4 L28 -52Z',grad(-61,64,'#2e7484','#194d6b','#45969c'),3)
  for(let i=-3;i<=3;i++)at(i*9,-55,-i*.115,1,()=>shape('M-9 0 L-7 17 L-3 14 L-6 20 L0 31 L8 17 L5 14 L10 13 L9 1Z',i%2?'#3aa5a9':'#99d0b3',1.65))
  gem(2,-46,1.22,light)
})
part('vest',-39,-66,80,80,()=>{
  shape('M-32 -55 L30 -58 L34 0 L-28 6Z','#714837',3)
  for(let i=-2;i<3;i++)at(i*12,-53+Math.abs(i)*1.6,-i*.033,1,()=>{
    shape('M-5 -2 L0 1 L7 -2 L7 51 L-5 54Z',i%2?'#cb8143':'#e2a85c',1.85)
    line('M-2 6 L-2 18 M2 24 L2 35 M0 43 L0 49','#835134',1.1)
  })
  shape('M-33 -41 L32 -45 L32 -38 L-33 -34Z M-32 -15 L34 -18 L35 -10 L-32 -8Z','#845236',2.3)
  line('M-19 -44 L20 -10 M-14 -11 L15 -42',ink,3)
  gem(1,-26,1.11)
})
part('pack',-76,-82,60,97,()=>{
  shape('M-22 -49 Q-25 -74 -49 -66 Q-62 -63 -64 -44 L-65 -8 L-55 5 L-23 2Z',grad(-60,65,'#e6ab5c','#9d542e'),3.1)
  shape('M-64 -40 L-37 -35 L-36 -6 L-63 -8 L-69 -15Z','#c98147',2.4)
  shape('M-64 -34 L-39 -29 L-53 -20Z','#f1b858',2)
  shape('M-61 -61 L-39 -62 L-37 2 L-47 4 L-51 -52 L-61 -49Z','#824638',2)
  at(-43,-64,-.16,1,()=>{
    shape('M-20 -11 L16 -11 Q30 -3 17 11 L-21 11Z',sea,2.8)
    ell(-20,0,8,11,'#75caba',2.3)
    line('M-23 4 Q-26 -9 -19 -6 Q-15 -4 -19 3 L-21 0 M1 -10 L2 11',ink,2)
  })
  ell(-51,-25,3,3,light,1.8)
})
function handle(y) {
  shape('M-4 '+y+' L4 '+y+' L5 24 L-4 25Z',grad(-50,85,'#de994e','#996038','#bc733c'),2.6)
  line('M-1 -46 L-1 -24 M-1 15 L0 21',light,1.6)
  shape('M-6 -13 L6 -15 L6 10 L-6 12Z','#7c4538',2)
  line('M-5 -8 L4 -10 M-5 -1 L4 -4 M-4 5 L4 2','#e7bc78',1.5)
}
part('axe',-20,-100,71,131,()=>{
  handle(-90)
  shape('M-12 -82 L11 -83 L36 -94 Q47 -82 40 -54 L25 -56 L13 -64 L-12 -65Z',grad(-91,40,'#c8d4bb','#8da5aa','#657786'),3.2)
  shape('M30 -90 L36 -94 Q47 -82 40 -54 L30 -57 L33 -69Z','#fcf4cc',2)
  line('M-5 -85 L7 -62 M7 -85 L-5 -63 M18 -70 L23 -74','#6c4630',3.4)
  line('M-5 -86 L7 -64 M7 -86 L-5 -64',light,1.65)
})
part('pick',-44,-98,91,128,()=>{
  handle(-91)
  shape('M-39 -53 Q-24 -90 2 -86 Q32 -86 43 -49 L17 -66 L-16 -66Z',grad(-87,35,'#c3d9dc','#859195','#384157'),3.2)
  line('M-25 -68 Q5 -98 33 -62',cream,2.4)
  shape('M-10 -84 L10 -85 L8 -64 L-7 -64Z','#bd7840',2.6)
  line('M-6 -82 L6 -68 M5 -83 L-5 -70',light,2.4)
})
part('spear',-18,-146,38,177,()=>{
  handle(-110)
  shape('M1 -140 L14 -107 L2 -94 L-12 -107Z',grad(-138,39,cream,'#72b1ac','#274d62'),2.8)
  line('M1 -139 L1 -98 L8 -108')
  shape('M-8 -99 L8 -101 L9 -87 L-6 -86Z','#f5b442',2.1)
  shape('M-7 -93 Q-17 -91 -13 -62 L-6 -78 L-4 -71 L0 -91Z','#d94f39',1.9)
  line('M-6 -97 L6 -93 M-6 -91 L5 -88')
})
part('torch',-24,-119,50,151,()=>{
  handle(-72)
  shape('M-13 -70 Q-26 -80 -13 -100 L-9 -91 L2 -115 Q23 -99 13 -82 L20 -87 Q26 -70 7 -64Z',grad(-114,51,'#fff5bc','#ffac2c','#dd451f'),2.6)
  shape('M-6 -70 L-9 -82 L-4 -79 L2 -97 Q17 -78 5 -68Z','#fff8ad',0)
  shape('M-15 -72 L14 -71 L9 -47 L-10 -47Z','#7e4635',2.4)
  line('M-12 -67 L11 -61 M-12 -62 L9 -56 M-9 -56 L8 -52',light,2.6)
})
part('lamp',-30,-22,62,94,()=>{
  ell(0,5,17,20,null,3.3)
  shape('M-21 25 L-15 9 L15 9 L21 25 L26 53 L19 62 L-19 62 L-26 53Z','#996034',3)
  shape('M-17 26 L16 26 L20 52 L-20 52Z',grad(26,27,'#fcb834','#fffbc0','#ffd154'),2.3)
  shape('M-26 24 L-19 15 L19 15 L27 24Z M-25 53 L25 53 L20 62 L-22 62Z',light,2.4)
  line('M-12 26 L13 52 M12 26 L-13 52','#845234',1.7)
  gem(0,39,.66,'#fffad6')
})
part('glow',-74,-74,148,148,()=>{
  let p=g.createRadialGradient(0,0,2,0,0,72);p.addColorStop(0,'#fff5a4db');p.addColorStop(.36,'#ffbc425a');p.addColorStop(1,'#ee8e3800')
  ell(0,0,73,73,p)
})
function icon(id,paint){part(id,-40,-40,80,80,paint,1.55)}
icon('twig',()=>{
  shape('M-28 24 L-10 -6 L-11 -26 L-4 -23 L-3 -12 L13 -31 L20 -26 L7 -8 L27 -17 L28 -10 L5 0 L-19 31Z','#bc7c42',3.5)
  line('M-19 19 L-1 -7 M5 -16 L13 -26',light,2.4);leaf(12,-9,1.35,.74)
})
icon('fiber',()=>{
  shape('M-10 30 L-30 -20 L-12 -9 L-17 -32 L2 -12 L12 -33 L12 -8 L28 -26 L16 8 L9 28Z',grad(-24,58,'#cfdb54','#699535','#486337'),3.3)
  line('M-11 -5 L-3 21 L3 -15 M8 12 L17 -7','#e7d96b',2)
  shape('M-17 5 L16 1 L14 12 L-14 16Z','#d29041',2.5)
})
function stone(color,lit){
 shape('M-31 12 L-17 -18 L6 -29 L24 -16 L31 15 L14 26 L-20 24Z',color,3.2)
 shape('M-31 12 L-15 9 L-1 -11 L6 -29 L-17 -18Z M-1 -11 L24 -16 L6 -29Z',lit,2)
 line('M-1 -11 L13 14 L31 15 M13 14 L14 26 M-15 9 L-20 24')
 line('M-17 -13 L-7 -20',cream,2.1)
}
icon('rock',()=>stone('#b08f78','#e3cfac'))
icon('flint',()=>{
  shape('M-31 20 L-11 -8 L-3 -16 L11 -32 L23 -15 L14 23 L-3 31Z','#577481',3.5)
  shape('M-31 20 L-11 -8 L11 -32 L3 -4 L9 2 L-3 31Z','#a4bec0',2.2)
  line('M-17 13 L0 2 M-9 -2 L3 -4 M6 17 L14 12 M13 -6 L22 -14')
  line('M-11 2 L0 -13',cream,3)
})
icon('wood',()=>{
  for(let t of [[-6,-6,.48],[7,7,.62]])at(...t,1,()=>{
    shape('M-29 -12 L23 -12 Q38 1 23 13 L-29 13Z','#ad6133',3)
    line('M-25 -5 L12 -6 M-16 1 L4 2 M-20 8 L20 8','#663b29',2);ell(22,.5,10,13,light,2.8);ell(22,1,5,7,null,2,'#a8683e')
  })
})
icon('shell',()=>{
  shape('M-15 25 L-31 -6 Q-32 -22 -18 -20 Q-13 -35 1 -27 Q12 -35 20 -20 Q35 -20 29 -3 L13 24 L17 29 L-17 29Z',grad(-28,55,cream,'#ffa781','#cd634a'),3)
  line('M-11 20 L-18 -17 M-4 20 L0 -23 M6 20 L18 -18 M-14 23 L15 23','#954436',2)
  line('M-18 0 L-22 -11 M-8 -3 L-10 -17 M10 -4 L14 -15',cream,2.4)
})
icon('bloom',()=>{leaf(0,28,-1,.93);leaf(0,29,.9,1.13);flower(0,-8,25)})
icon('rope',()=>{
 for(let i=0;i<3;i++){
   ell(0,9-i*9,25,14,null,12,ink);ell(0,9-i*9,25,14,null,7.2,'#df9a4b')
   for(let j=0;j<7;j++)at(0,9-i*9,0,1,()=>line('M'+(-22+j*7)+' '+(12-Math.abs(j-3)*1.6)+'l5 5','#73462d',1.7))
 }
 line('M-21 8 Q-3 13 -11 32',ink,10);line('M-21 8 Q-3 13 -11 32','#efb759',5.5)
})
icon('berry',()=>{
 leaf(-3,-6,-1,.95);leaf(0,-7,.55,1.12)
 for(const [x,y] of [[-12,5],[15,3],[2,18]]){ell(x,y,13,13,'#db4343',3);ell(x-3,y-5,4,3,'#ffaf7b');line('M'+x+' '+(y+7)+'l4 -2')}
})
icon('coconut',()=>{
 ell(0,0,27,30,grad(-28,59,'#f3bd62','#a85a2e','#613a2b'),3)
 for(let i=-2;i<=2;i++)line('M'+(i*9)+' 15 l-3 -18','#7f4625',1.8)
 for(let [x,y] of [[-3,-16],[10,-12],[0,-4]])ell(x,y,3.3,4,ink)
 line('M-16 -12 L-20 -3',light,2.9)
})
icon('kelp',()=>{
 for(let i=-1;i<=1;i++)at(i*3,29,.34*i,i===0?1:.86,()=>{
   shape('M-5 0 C-25 -18 2 -25 -9 -43 Q-12 -58 0 -61 Q12 -59 11 -46 C19 -20 -1 -21 6 0Z',i===0?'#89b64d':'#349178',2.6)
   line('M0 -5 C-11 -27 10 -29 1 -50','#d0d875',1.9)
 })
})
icon('meat',()=>{
 shape('M-27 -14 Q-4 -34 7 -16 L26 -22 L30 -13 L16 -3 L23 6 Q12 30 -9 25 Q-29 17 -27 -14Z','#e77d52',3)
 ell(-10,4,17,20,'#ffbc90',2.4,ink,-.34);ell(-11,5,8,10,cream,2,ink,-.34)
 line('M8 -12 L16 -6 M12 -16 L18 -13',cream,2)
})
icon('mussel',()=>{
  shape('M-26 23 Q-29 -20 5 -28 Q32 -31 28 -4 Q13 27 -26 23Z',grad(-27,54,'#9379b5','#394d72','#254a59'),3.5)
  line('M-20 12 Q-19 -20 6 -22 M-15 12 Q7 -5 19 -6','#a8ccde',3.4)
  line('M-15 17 Q1 16 14 4',cream,2)
})
function bowl(soup) {
 shape('M-33 -5 Q-25 31 0 29 Q29 30 33 -5Z',sea,3.6)
 ell(0,-6,33,12,cream,3)
 ell(0,-4,27,7,soup?'#d05c2d':'#dfac42',2)
 for(let i=0;i<5;i++)ell(-18+i*9,-5+i%2*3,5,3,i%2?'#87ac45':cream,1.3)
 line('M-17 9 Q0 19 19 10',light,2.7);gem(0,16,.62,cream)
 line('M-13 -19 Q-22 -23 -12 -33 M3 -19 Q-5 -25 3 -30 M17 -18 Q11 -21 16 -28','#9b6a43',2.1)
}
icon('soup',()=>bowl(true));icon('stew',()=>bowl(false))
for(const i of ['jam','salve'])icon(i,()=>{
 shape('M-20 -19 L18 -19 L20 -12 Q32 -4 20 26 Q3 34 -20 26 Q-30 3 -20 -12Z',i==='jam'?'#bb3743':'#62a87d',3.5)
 shape('M-28 -9 L-18 -29 L19 -30 L28 -10 L13 -14 L3 -7 L-7 -12 L-15 -6Z',cream,2.8)
 line('M-19 -21 L19 -21','#93552d',3)
 ell(0,10,14,12,'#f2d892',2.5)
 if(i==='jam')ell(0,10,7,7,'#ce4045',1.7)
 else line('M0 3 L0 17 M-7 10 L7 10','#a33d2c',4)
})

// 海岛动物。身体、鳍、脚掌和翅膀分别绕关节转动。
part('turtle',-92,-49,171,93,()=>{
 shape('M-65 8 L-86 -2 L-58 -11 Q-38 -52 10 -41 Q51 -37 60 4 L72 12 Q57 32 -5 34 Q-58 35 -65 8Z','#ffd585',3.2)
 shape('M-72 9 Q-63 -35 -13 -42 Q37 -51 62 7 Q15 26 -72 9Z',grad(-45,63,'#aac881','#498570','#225868'),3.6)
 line('M-71 8 L-45 -4 L-26 -26 L-30 -38 M-45 -4 L-37 11 M-26 -26 L6 -22 L19 -39 M6 -22 L18 0 L10 15 M18 0 L44 -12 L58 6',ink,2.6)
 line('M-53 -17 L-40 -28 M-18 -34 L2 -31 M-23 -20 L2 -15 M-42 2 L-39 7 M-65 15 Q-10 30 54 13',light,2.6)
})
part('turtleHead',-10,-38,70,67,()=>{
 shape('M-8 -9 Q14 -43 43 -29 Q63 -16 54 7 Q42 26 4 20 L-8 11Z',grad(-32,55,'#c8d473','#69af77','#fecc70'),3)
 ell(32,-8,6.4,9,ink);ell(34,-11,2.3,3,cream)
 ell(11,-9,3,4,'#437f5e');ell(8,0,3,3,'#437f5e')
 line('M32 8 Q43 14 54 2 M51 -7 L52 -6',ink,2.3)
})
part('flipper',-20,-15,53,66,()=>{
 shape('M-12 1 Q-19 30 15 45 L12 38 L26 41 Q33 23 9 -8Z','#66a577',3.1)
 line('M-6 5 L-5 17 M2 24 L7 28 M12 6 L15 13','#396547',3)
})
part('bird',-97,-49,157,96,()=>{
 shape('M-92 4 L-42 9 Q-23 -23 2 -12 Q12 -44 34 -38 Q61 -33 53 -7 L40 14 Q6 60 -45 13 L-80 26 L-73 13Z',grad(-42,77,'#ffffde','#fff6db','#9ac6c5'),3.2)
 shape('M-86 7 L-60 8 L-72 18 L-77 12Z','#364660',1.8)
 ell(33,-16,5,6.4,ink);ell(34,-18,1.8,2.3,cream)
 line('M13 -20 L17 -27 M18 -9 L24 -6','#bb7744',2.3)
})
part('beak',-4,-10,35,24,()=>{shape('M0 -6 Q19 -10 28 4 L0 10Z','#eca137',3);line('M1 3 L20 3')})
part('wing',-102,-59,119,86,()=>{
 shape('M8 -6 Q-32 -7 -69 -44 L-96 -53 L-87 -35 L-95 -37 L-80 -21 L-89 -19 Q-50 18 -8 21 Q21 14 8 -6Z',grad(-57,76,'#425e70','#639da4','#e8f2ce'),3.2)
 line('M-74 -28 L-45 -9 M-67 -14 L-42 -2 M-46 3 L-32 7 M-30 -4 L-11 3 M-16 8 L-6 10','#243c50',2.8)
 line('M-80 -41 Q-42 -14 -30 -14',cream,2)
})
part('foot',-7,-4,34,37,()=>shape('M-3 0 L-3 24 L21 29 L16 22 L22 20 L4 18 L3 -1Z','#f5a83c',2.5))
part('otter',-53,-64,107,123,()=>{
 shape('M-43 -2 Q-36 -52 1 -58 Q42 -48 46 -4 L42 36 Q21 59 -20 49 Q-59 39 -43 -2Z',grad(-37,80,'#bc7341','#754330'),3.6)
 shape('M-14 -32 Q23 -37 35 1 L31 36 Q4 49 -18 34 Q-37 -4 -14 -32Z',grad(-33,63,'#fff2c5','#dda462'),2.6)
 line('M-8 12 L-5 16 M6 10 L10 15 M21 21 L24 24','#b06b3a',2)
})
part('otterHead',-66,-56,132,106,()=>{
 for(let x of [-40,36]){ell(x,-26,16,16,'#975237',3.4);ell(x,-26,10,9,'#572f2c')}
 shape('M-48 -4 Q-43 -49 4 -44 Q54 -42 53 -5 Q72 39 6 41 Q-66 34 -48 -4Z',grad(-45,83,'#e49852','#a35834','#754733'),3.4)
 shape('M-39 12 Q-19 -10 6 2 Q37 -11 48 12 Q51 33 9 36 Q-27 34 -39 12Z','#ffe3b5',2)
 for(let x of [-16,31]){ell(x,-7,6,7,ink);ell(x+1,-9,2.1,2.3,cream)}
 ell(9,6,10,6,ink);ell(11,4,3,1.5,'#b1795a')
 line('M9 9 L9 16 Q1 24 -6 15 M9 16 Q19 22 24 15 M-17 12 L-53 5 M-20 16 L-55 19 M36 11 L62 7 M36 15 L59 20',ink,1.9)
})
part('paw',-17,-14,36,63,()=>{
 shape('M-13 0 Q-10 -12 6 -9 Q13 -6 14 27 Q15 48 -9 42 L-15 35Z',grad(-8,48,'#c77845','#643a2e'),2.8)
 line('M-6 38 L-6 33 M2 39 L3 32 M9 36 L9 33','#452929',2)
})
part('tail',-93,-30,108,63,()=>{
 shape('M0 -19 Q-30 12 -84 -20 Q-64 25 -8 27 Q22 16 0 -19Z',grad(-20,50,'#bf7346','#704336'),3.4)
 line('M-67 -4 Q-59 3 -38 6 M-33 9 L-26 8','#e49c57',2.1)
})
part('crab',-62,-52,124,94,()=>{
 for(const i of [-1,1]){
   line('M'+(i*19)+' -17 l'+(i*5)+' -18',ink,7)
   ell(i*24,-36,9,11,cream,2.7);ell(i*25+2,-36,4.2,6,ink);ell(i*25+3,-38,1.7,2,cream)
 }
 shape('M-55 5 Q-51 -22 -17 -21 L-6 -18 L4 -20 Q48 -28 54 3 L59 14 L50 14 Q33 39 0 34 Q-35 39 -52 13 L-60 14Z',grad(-15,49,'#ff9b48','#e55532','#b43531'),3.2)
 shape('M-33 17 Q0 28 36 15 Q20 38 -9 31 Q-19 30 -33 17Z','#ffc677',1.8)
 line('M-10 -1 Q0 10 11 -1 M-36 -7 L-37 -4 M-29 -10 L-30 -7 M32 -8 L34 -5',ink,2.6)
 line('M-39 -9 L-31 -13 M-23 -13 L-17 -15',light,2.3)
})
part('claw',-7,-54,65,70,()=>{
 shape('M-3 2 L11 -22 Q5 -38 21 -50 L24 -31 L31 -23 L40 -46 Q60 -34 49 -13 Q40 4 21 0 L6 12Z',grad(-44,50,'#ffb55b','#dd482e','#a13327'),3.3)
 line('M17 -38 Q14 -29 21 -24 M35 -9 L41 -15',light,2.4)
})
part('crabLeg',-5,-11,49,36,()=>{
 shape('M-3 0 Q13 -10 29 -5 L39 21 L23 5 L0 9Z','#cf4e2a',2.3)
})
part('jelly',-62,-69,124,102,()=>{
 shape('M-56 8 Q-53 -58 -6 -62 Q51 -68 56 9 Q41 35 0 27 Q-55 32 -56 8Z',grad(-59,92,'#ffcfe5','#b78ddd','#6265aa'),3,'#42325b')
 shape('M-55 8 Q-34 -2 -12 7 Q-4 13 6 7 Q26 -6 56 7 Q54 22 44 16 Q32 30 22 18 Q14 31 2 22 Q-17 32 -29 17 Q-46 25 -55 8Z','#f4b4d0',2.7,'#553d68')
 line('M-42 -21 Q-34 -43 -19 -45 M-11 -51 L-4 -52','#fff5dc',4)
 for(let i of [-1,1]){ell(i*18,-11,4.5,6,'#362749');ell(i*18+1,-13,1.4,1.7,'#fff8e2')}
 line('M-6 -8 Q0 -1 6 -8','#54334e',2)
})
part('ribbon',-23,-5,48,95,()=>{
 shape('M-6 -1 Q-15 21 1 34 Q13 48 -3 62 Q-9 73 3 82 Q21 71 12 62 Q25 42 10 28 Q-1 16 8 1Z',grad(0,86,'#e89cce','#9567be','#693b85'),2.7,'#55305c')
 line('M1 3 Q-6 15 8 34 M9 57 L4 63','#fccbda',1.8)
})
part('reefFish',-45,-31,99,64,()=>{
 shape('M-29 -6 L-19 -24 L-8 -20 L6 -27 L17 -15 Q43 -11 49 4 Q26 27 -8 19 L-20 27 L-37 6Z',grad(-22,46,'#2e7181','#3abca4','#ffda79'),3)
 shape('M16 -14 Q19 0 9 19 L19 18 Q32 4 26 -11Z M-13 -17 Q-10 -1 -20 13 L-8 18 Q4 2 -2 -17Z',cream,1.8)
 ell(34,-1,5.1,5.8,ink);ell(35,-3,1.6,2,cream)
 line('M-2 5 L-13 8 M-1 7 L-7 12 M42 6 L45 6',ink,2.2)
})
part('fin',-34,-24,44,49,()=>shape('M5 1 L-27 -21 L-23 -3 L-29 20Z','#f8a948',2.6))
part('lagoon',0,0,600,460,()=>{
 g.fillStyle=grad(0,460,'#b4e5cf','#339daf','#14667f','#164957')
 g.fillRect(0,0,600,460)
 for(let i=0;i<14;i++){
   const x=rng()*720
   shape('M'+x+' 0 l-180 435 l-140 0 L'+(x-40)+' 0Z','#bafaf319',0)
 }
 for(let i=0;i<85;i++)ell(rng()*610,rng()*44,rng()*40,1.2+rng()*2,'#e2ffe29a')
 for(let i=0;i<67;i++){
   const x=rng()*594,y=62+rng()*328,r=1+rng()*7
   ell(x,y,r,r,'#ccfaff0d',1.3,'#b7f4ea6b');ell(x-r*.28,y-r*.25,r*.27,r*.27,'#dcfff68d')
 }
 shape('M0 365 Q100 343 175 397 Q328 403 450 394 Q539 383 600 363 L600 460 L0 460Z',grad(370,97,'#5ba9a3','#267775','#225766'),2.7,'#a6d7ba')
 for(let i=0;i<100;i++)ell(rng()*600,410+rng()*51,rng()*14,rng()*1.6,'#efdca755')
 for(let k=0;k<2;k++) {
   g.save();if(k){g.translate(600,0);g.scale(-1,1)}
   for(let j=0;j<11;j++){
     at(j*9,407+(j%3)*13,.4-rng()*.95,.42+rng()*.8,()=>{
       shape('M0 0 Q-46 -64 -14 -101 Q8 -115 -7 -160 Q34 -139 10 -91 Q-10 -46 16 -8Z',j%2?'#27795d':'#418e69',3,'#185051')
       line('M0 -12 Q-25 -52 -7 -84','#93bf75',2.1)
     })
   }
   for(let j=0;j<3;j++)at(j*42,439,0,.8+rng()*.45,()=>{
      const p='M0 0 L4 -27 L-3 -55 L12 -72 M3 -24 L-15 -32 L-26 -49 M-18 -36 L-23 -31 M3 -23 L24 -37 L22 -52 M23 -39 L38 -38 M-4 -48 L-11 -59'
      line(p,'#6f393a',10);line(p,'#ed7759',6.3)
   })
   ell(30,458,68,20,'#204f5a',3);ell(102,452,48,24,'#245465',3)
   g.restore()
 }
},1)
part('stage',0,0,600,460,()=>{
 const rect=(y,h,c)=>{g.fillStyle=c;g.fillRect(0,y,600,h)}
 rect(0,285,grad(0,285,'#68aeb1','#c4d7ac','#ffdf9e','#fff0c4'))
 const sun=g.createRadialGradient(330,222,45,330,222,195)
 sun.addColorStop(0,'#fff0a2a0');sun.addColorStop(1,'#ffdf9900')
 ell(330,222,195,195,sun);ell(330,222,66,66,'#fff9ce')
 ell(330,222,74,74,null,1.7,'#fffbda96')
 for(let i=0;i<54;i++)ell(rng()*610,30+220*rng(),9+rng()*68,1.3*rng(),'#ffefbd77')
 for(let i=0;i<3;i++) {
   g.save()
   if(i===1){g.translate(600,0);g.scale(-1,1)}
   g.translate(-28-i*41,243+i*8)
   shape('M0 -89 Q35 -106 91 -54 L116 -69 L160 -30 L178 -40 L212 -21 L243 -23 L282 5 L0 24Z',['#80b1a1','#559895','#52887f'][i],0)
   for(let n=0;n<28;n++){const x=rng()*211;ell(x,-61+x*.22,8+8*rng(),5+11*rng(),['#80b1a1','#559895','#52887f'][i])}
   g.restore()
 }
 rect(253,140,grad(253,108,'#68bfb0','#248d98','#7acbb6','#c4e0b1'))
 for(let i=0;i<190;i++){
   const x=i%2?300+(rng()-.5)*105:rng()*600,y=252+rng()*107
   ell(x,y,rng()*32,rng()*1.5, i%2?'#ffe5ad8c':'#ecffeb70')
 }
 shape('M-10 317 Q59 328 124 352 Q251 391 473 345 L607 303 L606 466 L-5 465Z',grad(324,132,'#e1b574','#fae1a7','#f2c887','#ca965f'),4,'#fff5cb')
 for(let i=0;i<460;i++){
   let x=rng()*600,y=373+rng()*98
   ell(x,y,1+rng()*5,.4+rng(),rng()>.4?'#8c54302e':'#fff1c56b')
 }
 for(let i=0;i<6;i++)at(i<3?81+i*30:341+i*36,106+rng()*65,rng()*.3,.5+rng()*.56,()=>line('M-17 -5 Q-7 -6 0 1 Q7 -7 16 -6','#365e5e',2.3))
 for(let side=0;side<2;side++) {
   g.save()
   if(side){g.translate(600,5);g.scale(-1,1)}
   shape('M-16 348 Q51 261 39 137 L58 128 Q70 228 18 354Z',grad(96,260,'#6c4936','#c68956','#8d4b2f'),3)
   for(let y=170;y<322;y+=20){
     const x=42-((y-155)/24)**2
     at(x,y,.25,1,()=>line('M-1 0 Q10 4 21 -4 M2 5 L10 7','#614131',1.6))
   }
   for(let j=0;j<7;j++)at(45,136,-1.3+j*.65,.68+rng()*.41,()=>{
     shape('M0 0 Q40 -85 146 -10 L117 -14 L107 -32 L110 -16 L82 -19 L63 -32 L66 -15 L55 -12 L41 -26 L42 -10Z',j%2?'#658f54':'#44785a',2.8,'#284a3c')
     line('M4 -3 Q46 -42 103 -24','#cdd068',2.5)
   })
   for(let j=0;j<3;j++)ell(36+j*10,143+(j%2)*11,10,13,'#a46531',2.3)
   for(let j=0;j<7;j++)leaf(12,422,j*.35-.5,1.9+rng()*2,j%2?'#46866c':'#87a242')
   for(let j=0;j<4;j++)leaf(49,459,j*.43,1.3+rng()*1.8,j%2?'#39635a':'#83a458')
   flower(54,404,13);flower(24,415,18,'#ffc452')
   g.restore()
 }
 // 纸面纤维
 const img=g.getImageData(0,0,g.canvas.width,g.canvas.height)
 for(let i=0;i<img.data.length;i+=4){
   const n=(rng()-.5)*16
   for(let k=0;k<3;k++)img.data[i+k]+=n
 }
 g.resetTransform()
 g.putImageData(img,0,0)
},1.5)
part('panel',0,0,376,565,()=>{
  g.fillStyle=grad(0,565,'#fff2cd','#f3d59a','#f7daa4')
  g.fillRect(0,0,376,565)
  for(let n=0;n<3600;n++)ell(rng()*376,rng()*565,rng()*3,rng()*.75,'#8b683418')
  for(let n=0;n<130;n++)ell(rng()*376,rng()*565,rng()*36,rng()*7,'#fff1bc21')
},1)
part('heart',-24,-24,48,48,()=>{
 shape('M0 18 Q-28 -3 -16 -15 Q-8 -22 0 -10 Q11 -23 18 -12 Q25 1 0 18Z','#dc5741',2.8)
 line('M-12 -6 Q-13 -11 -8 -11',cream,2.6)
})
part('meal',-24,-24,48,48,()=>{
 shape('M-17 11 L-18 17 L-12 17 L-2 7 L-7 2 L-14 9 L-20 7 L-21 12Z',cream,2)
 at(4,-3,.75,1,()=>{ell(0,0,12,17,'#cf8537',2.6);line('M-7 -4 Q-8 -9 -2 -11 M0 5 L5 1',light,2.1)})
})
part('spirit',-24,-24,48,48,()=>{
 shape('M0 19 L-9 9 L-14 11 Q-23 -4 -12 -14 Q-6 -20 0 -12 Q8 -21 16 -10 Q25 2 12 13 L9 9Z','#a57abb',2.5)
 line('M0 -11 L0 11 M-13 -8 Q-5 -11 -7 -1 M15 0 Q5 4 8 -5 M-7 4 L-11 0',cream,2)
})
part('spark',-15,-15,30,30,()=>shape('M0 -13 L3 -3 L12 0 L3 3 L0 13 L-3 3 L-12 0 L-3 -3Z',light,1.2,'#9e653c'))
part('brick',-29,-25,58,50,()=>{
  function block(x,y) {
    at(x,y,0,1,()=>{
      shape('M-16 1L-5 -6L16 -4L16 6L5 13L-16 11Z','#a04d37',2)
      shape('M-16 1L5 3L5 13L-16 11Z','#d67448',1.7)
      shape('M-16 1L-5 -6L16 -4L5 3Z','#f5a960',1.9)
      line('M-13 0L-5 -4L5 -3 M-13 4L1 5',cream,1)
      for(let i=0;i<3;i++)ell(-6+i*5,-1.5+i*.35,1.6,1,'#8c4936')
    })
  }
  block(9,1);block(-10,8);block(-3,-6)
})
part('door',-23,-29,46,58,()=>{
  shape('M-18 -24H18V25H-18Z','#b36d3d',2.5)
  shape('M-13 -18H13V25H-13Z',grad(-18,42,'#69c0a6','#226662'),2)
  line('M-6 -17V24 M1 -17V24 M8 -17V24','#224645',1.2)
  for(let y of [-12,15])at(0,y,0,1,()=>shape('M-13 -2H13V2H-13Z','#a2663e',1.7))
  shape('M0 -9 L5 -4 L0 1 L-5 -4Z',light,1.5)
  ell(7,7,2.6,2.6,light,1.5)
  line('M-16 -22 H15',cream,1.5)
})
part('stick.base',-60,-60,120,120,()=>{
  ell(0,0,58,58,'#1239398c',2,'#142e2dbb')
  ell(0,0,55,55,null,1.4,'#ffe7adaa')
  ell(0,0,39,39,null,1.1,'#ffe7ad77')
  for(let i=0;i<4;i++)at(0,0,i*Math.PI*.5,1,()=>shape('M-6 -44 L0 -51 L6 -44Z','#ffedc8ce',0))
},1.5)
part('stick.knob',-26,-26,52,52,()=>{
  ell(0,1,23.5,23.5,'#10282bb3',1.4)
  ell(0,-1,22,22,grad(-24,48,'#639783','#255254','#193f3a'),1.65,'#ffe3a0')
  shape('M-11 0L-3 -3L0 -13L3 -3L11 0L3 3L0 12L-3 3Z',cream,1.2)
})
// 按行装箱，独立留出双线性采样的透明边缘。
parts.sort((a,b)=>b.H-a.H)
// 追加在排序后，避免重排现有 93 个部件。
part('campfire',-28,-54,56,70,()=>{
  const fire=require('./paint-campfire.cjs')
  fire.pit(g)
  fire.flame(g,0)
})
// 背包沿用静态图标。手中的火把分别挂接木杆、焰芯与火星。
part('torch.shaft',-18,-78,36,108,()=>{
  handle(-72)
  shape('M-15 -72 L14 -71 L9 -47 L-10 -47Z',grad(-71,24,'#441c27','#9d4932','#693125'),2.4)
  line('M-12 -67 L11 -61 M-12 -62 L9 -56 M-9 -56 L8 -52',light,2.6)
  line('M-12 -69 L11 -69','#ff8c1d',3)
},1.25)
for(let n=0;n<8;n++)part('torch.f'+n,-23,-55,46,60,()=>require('./paint-campfire.cjs').flame(g,n),1.7)
part('torch.ember',-4,-6,8,12,()=>{
  shape('M0 -5 L2 0 L0 5 L-2 0Z','#ff9d26',0)
  shape('M0 -3 L1 0 L0 3 L-1 0Z','#fff99b',0)
})
require('./paint-nightlife.cjs')((id,w,h,paint)=>part(id,-w/2,-h/2,w,h,()=>paint(g),1))
const atlas=createCanvas(2048,2048),ctx=atlas.getContext('2d')
let x=3, y=3, row=0
for(const f of parts){
 if(x+f.W+3>atlas.width){ x=3;y+=row+6;row=0 }
 if(y+f.H+3>atlas.height)throw Error('图集空间不足 '+f.Id+' '+(y+f.H))
 f.X=x;f.Y=y
 ctx.drawImage(images[f.Id],x,y);x+=f.W+6;row=Math.max(row,f.H)
}
fs.writeFileSync(path.join(output,'Cast.png'),atlas.toBuffer('image/png'))
fs.writeFileSync(path.join(output,'Cast.json'),JSON.stringify({Frames:parts},null,2)+'\n')
console.log(parts.length,'frames, height',y+row)
