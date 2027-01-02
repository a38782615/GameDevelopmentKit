// 地图和行囊共用同一套原创篝火图形。原点是石圈中心，向上为负。
'use strict'
const { Path2D } = require('@napi-rs/canvas')
const ink = '#412731'
function brush(g) {
  return (path,fill,line=ink,size=1.3)=>{
    const p = new Path2D(path)
    if(fill){g.fillStyle=fill;g.fill(p)}
    if(line){g.strokeStyle=line;g.lineWidth=size;g.stroke(p)}
  }
}
function pit(g) {
  const draw = brush(g)
  function rock(i) {
    const a = i*Math.PI/6
    g.save()
    g.translate(19.5*Math.cos(a),9*Math.sin(a))
    g.rotate(.19*Math.sin(i*4))
    draw('M-5 1 L-4 -2 L0 -4 L4 -3 L5 1 L3 3 L-3 3 Z',i%2?'#73636a':'#8e7872')
    draw('M-4 0 L-3 -2 L1 -3 L4 -2 L1 0 L-3 1 Z',i%2?'#bea693':'#d5b292',null)
    draw('M-3 -1 L0 -2',null,'#f7deb8',.9)
    g.restore()
  }
  g.beginPath();g.ellipse(0,3,26,11,0,0,Math.PI*2);g.fillStyle='#301c2a55';g.fill()
  draw('M-21 -1 Q-18 -12 1 -10 Q22 -10 21 2 Q16 11 -1 10 Q-20 9 -21 -1Z','#483133')
  for(let i=6;i<12;i++)rock(i)
  for(let i=0;i<6;i++){
    g.save()
    const a=i*Math.PI/3+.12
    g.translate(13*Math.cos(a),6*Math.sin(a)-2)
    g.rotate(Math.atan2(Math.sin(a)*.55,Math.cos(a)))
    draw('M-15 -4 L2 -4 Q6 0 2 4 L-15 3Z','#a25332')
    draw('M-12 -2 L1 -2 M-8 1 L-2 1',null,'#df8d49',1)
    draw('M1 -4 C6 -5 6 4 1 4 Q-3 1 1 -4Z','#ffcb74','#492a22',1.1)
    draw('M2 -2 Q0 0 2 2',null,'#a85535',1)
    g.restore()
  }
  for(let i=0;i<6;i++)rock(i)
}
function flame(g,n) {
  const draw=brush(g),phase=n*Math.PI/4
  const a=Math.sin(phase)*4.5,b=Math.cos(phase*2+.5)*4,c=Math.sin(phase*3)*3
  const glow=g.createRadialGradient(0,-10,0,0,-10,21)
  glow.addColorStop(0,'#fff268ec');glow.addColorStop(.56,'#ff831698');glow.addColorStop(1,'#ff591800')
  g.fillStyle=glow;g.fillRect(-22,-32,44,33)
  const heat=g.createLinearGradient(0,-51,0,1)
  heat.addColorStop(0,'#f34523');heat.addColorStop(.42,'#ff721d');heat.addColorStop(1,'#ffce34')
  draw(`M-1 0 C-14 0 -19 -9 -15 -19 Q-14 -23 ${-16+a} ${-30+c} Q-9 -24 -9 -17
        C-1 -22 -12 -31 ${a+2} ${-48+b} C${a-2} -37 12 -32 8 -21 Q14 -24 ${14-c} ${-34-b}
        C19 -23 13 -19 16 -14 Q18 -1 -1 0Z`,heat,'#c3441a',1.4)
  draw(`M-2 0 Q-12 -3 -10 -15 L-6 -10 Q-7 -18 ${a+1} ${-33-c} Q2 -24 8 -13 L12 -18 Q13 -1 -2 0Z`,'#ffdf41',null)
  draw(`M0 -1 Q-7 -2 -5 -10 Q-1 -7 ${1-a*.5} ${-19+b*.5} C1 -14 11 -6 0 -1Z`,'#fffbd6',null)
  draw('M-15 -1 L-9 -2 M10 -2 L15 -1 M-5 1 H2',null,'#ff9d24',1.7)
}
module.exports={pit,flame}
