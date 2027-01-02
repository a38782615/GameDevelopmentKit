// 地图、图鉴和演练场共用一套可分层驱动的原创部件。各自烘焙进原图集，运行时无需切换纹理。
'use strict'
const { Path2D }=require('@napi-rs/canvas')
const ink='#193349',mint='#caffee'
function shape(g,path,fill,edge=ink,w=2) {
  const p=new Path2D(path)
  if(fill){g.fillStyle=fill;g.fill(p)}
  if(edge){g.strokeStyle=edge;g.lineWidth=w;g.stroke(p)}
}
function oval(g,x,y,rx,ry,fill,edge=null,w=1) {
  g.beginPath();g.ellipse(x,y,rx,ry,0,0,Math.PI*2)
  if(fill){g.fillStyle=fill;g.fill()}
  if(edge){g.strokeStyle=edge;g.lineWidth=w;g.stroke()}
}
function wash(g,top,bottom,colors){
  const p=g.createLinearGradient(0,top,0,bottom)
  colors.forEach((c,i)=>p.addColorStop(i/(colors.length-1),c))
  return p
}
function wing(g) {
  shape(g,'M0 0 Q-22 -2 -44 -19 C-62 -35 -59 -53 -39 -49 Q-22 -46 -13 -28Z',
    wash(g,-50,0,['#fffedccb','#baf6c2ba','#87d8b7bd']),'#e4ffd4',2)
  shape(g,'M-3 -3 L-33 -31 M-21 -20 L-38 -24 M-27 -26 L-31 -37',null,'#4c976d',1.6)
  shape(g,'M-51 -35 Q-51 -49 -40 -46',null,'#fffde2',2.5)
}
function beetle(g) {
  const paint=(p,c,e=ink,w=2.7)=>shape(g,p,c,e,w)
  paint('M17 -9 Q13 -25 7 -26 M24 -10 Q29 -24 37 -21',null,'#5c7154',2.2)
  for(const [x,y] of [[7,-26],[37,-21]])oval(g,x,y,2.3,2.3,'#fdf4ad','#4a5b3b',1.5)
  paint('M-8 7 L-1 19 L-6 25 M3 3 L12 16 L16 15 M7 0 L19 9 L23 6',null,'#48433d',2.4)
  paint('M9 -11 Q-15 -13 -32 5 Q-49 25 -27 26 Q-11 25 9 5Z',
    wash(g,-8,19,['#4a4a42','#245154','#143f4c']))
  paint('M-27 1 Q-25 10 -16 14 L-14 20 Q-41 36 -40 18 Q-39 10 -27 1Z',
    wash(g,1,23,['#d9f84f','#fffe9c','#fdc852']),'#887831',1.8)
  paint('M-20 -1 Q-19 10 -9 12 M-10 -5 Q-10 5 1 8',null,'#b9ce6a',2)
  oval(g,4,-3,12,12,'#ee7841',ink,2.7)
  oval(g,17,-6,13,13,'#2f414a',ink,2.5)
  oval(g,22,-7,4.7,6.3,'#f4f5bc')
  oval(g,23,-6,2.9,4,ink);oval(g,24,-8,1.3,1.5,'#fff')
  paint('M-1 -9 L2 -11 M11 -13 L15 -15',null,'#ffc385',2.2)
  oval(g,-32,13,3,4,'#ffffe3')
}
module.exports=function bake(part) {
  part('aura',96,96,g=>{
    const p=g.createRadialGradient(0,0,0,0,0,47)
    for(const [stop,a] of [[0,1],[.09,.84],[.23,.53],[.48,.21],[.77,.045],[1,0]])
      p.addColorStop(stop,'rgba(255,255,255,'+a+')')
    oval(g,0,0,47,47,p)
  })
  part('fly-wing',66,60,g=>{g.translate(28,25);wing(g)})
  part('firefly',90,66,beetle)
  part('fly-icon',108,94,g=>{
    g.translate(14,10);g.save();g.scale(-.68,.86);wing(g);g.restore();wing(g);beetle(g)
  })
  part('bell',126,96,g=>{
    const paint=(p,c,e=ink,w=2.6)=>shape(g,p,c,e,w)
    paint('M-55 18 C-54 -16 -31 -45 0 -44 C27 -45 53 -27 56 18 Q46 39 0 35 Q-42 40 -55 18Z',
      wash(g,-44,33,['#a3fbf4ef','#5bcddbd0','#6675c6d4','#4565adb5']),'#204968')
    paint('M-51 13 C-51 -15 -26 -40 0 -41 Q45 -40 53 11',null,'#bbfff6',2.8)
    for(let i=-2;i<=2;i++){
      const s=i*19
      paint('M'+(i*3)+' -37 Q'+(i*18)+' -28 '+s+' 14',null,'#acfffb7d',1.9)
      oval(g,s,6+Math.abs(i),2.6,2.6,'#dcfff5')
      oval(g,s+6,2+Math.abs(i),1.3,1.3,'#ffffeb')
    }
    paint('M-52 15 Q-43 9 -30 15 Q-23 21 -14 14 Q-6 9 1 15 Q9 20 17 14 Q25 9 33 15 Q43 19 54 12 Q58 31 42 29 Q34 45 20 32 Q13 45 0 35 Q-15 45 -21 32 Q-38 45 -42 29 Q-56 33 -52 15Z',
      wash(g,12,42,['#edfff7','#66f7e4','#509ecb']),'#26577b',2)
    paint('M-47 21 Q-37 31 -25 24 Q-17 22 -11 27 Q-3 31 2 26 Q12 21 20 26 Q28 30 36 24 L46 21',null,'#f2ffff',2)
    paint('M-37 -17 Q-31 -29 -19 -30 M-10 -36 L-6 -37',null,'#f4fff0',3.9)
    for(const i of [-1,1]){
      oval(g,18*i,-6,4.2,5.5,ink)
      oval(g,18*i+1,-8,1.6,1.7,'#fff')
    }
    paint('M-5 -3 Q0 3 5 -3',null,'#25456c',2)
  })
  part('tendril',38,96,g=>{
    const curl='M-5 -44 C-23 -13 15 -13 2 10 Q-12 34 1 41 Q10 43 8 33 C2 17 27 2 7 -19 Q-1 -29 7 -43Z'
    shape(g,curl,wash(g,-41,42,['#6cc9e6ce','#83ffeedc','#6fa4f3c9']),'#235d82',1.9)
    shape(g,'M0 -41 Q-5 -30 4 -18 Q16 -4 8 10 Q-1 23 2 31',null,mint,2)
    oval(g,4,39,3.4,3.7,'#d7fffe')
  })
}
