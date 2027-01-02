// Optional developer tool. The Unity player never starts a browser.
'use strict';
const fs = require('node:fs');
const path = require('node:path');
const { pathToFileURL } = require('node:url');
const { chromium } = require('playwright');

async function bake() {
  const browser = await chromium.launch({ channel: 'chrome', headless: true });
  try {
    const page = await browser.newPage({ viewport: { width: 1440, height: 900 } });
    await page.goto(pathToFileURL(path.join(__dirname, 'index.html')).href);
    await page.waitForSelector('#loading', {state: 'hidden'});
    const data = await page.evaluate(() => {
      paused = true;
      const config = {
        Zones: biome.map(([Name, Color, Description], i) => ({
          Name, Color, Description, Palette: palettes[i], Tint: colors[i],
          Step: rules[i][0], Probability: rules[i][1],
          Weights: Object.entries(rules[i][2]).map(([Id, Weight]) => ({Id, Weight}))
        })),
        Recipes: recipes.map(Types => ({Types})),
        Species: Object.entries(catalog).map(([Id, [Name, Radius, Height, Width, Description]]) =>
          ({Id, Name, Radius, Height, Width, Description})),
        Frames: []
      };
      const parts = [];
      function part(Id, Frame, draw, scale = 2) {
        const el = surface(800, 800);
        g = context(el);
        g.translate(400, 400);
        g.scale(scale, scale);
        draw();
        const pixels = el.getContext('2d').getImageData(0, 0, 800, 800).data;
        let l=800, r=0, t=800, b=0;
        for(let p=3;p<pixels.length;p+=4) {
          if (!pixels[p]) continue;
          const x=(p>>2)%800, y=floor(p/3200);
          l=min(l,x);r=max(r,x);t=min(t,y);b=max(b,y);
        }
        if (l>r || t>b || l===0 || r===799 || t===0 || b===799) throw Error('Empty or clipped: '+Id);
        const W=r-l+1, H=b-t+1, img=surface(W,H);
        context(img).drawImage(el,l,t,W,H,0,0,W,H);
        parts.push({img, frame:{ Id, Frame, W, H, Left:(l-400)/scale, Top:(t-400)/scale, Scale:scale }});
      }
      for (const id of [...Object.keys(catalog), 'top','trunk','crown']) {
        if(id==='palm'||swim.includes(id)) continue;
        const variants = [...plantTypes,'top','crown','tree','mangrove','kelp','reef'].includes(id) ? 5 : 1;
        for(let v=0;v<variants;v++) part(id,v,()=>{
          sprite(id,v);
          if(['boat','wreck','barrel'].includes(id))
            path(id==='boat'?'M-62 -3Q-29 7 0 1T61 -4 M45 1l20 -1':'M-28 0Q-7 4 26 -2',null,'#fff8cfcb',2.5);
        },['boat','crown','top','trunk'].includes(id)?2:1.5);
      }
      for (let i=0;i<16;i++) {
        const t=TAU*i/16;
        for(const id of swim)part(id,i,()=>id==='crab'?crab(t):aquatic(id,t),id==='shoal'?1.25:2);
        part('ripple',i,()=>ripple(40,i/(16*.35)),1.25);
      }
      for(const [i,t,k] of [[0,0,1],[1,0,0],[2,6,9],[3,6,18],[4,7,0]])
        part('grain',i,()=>grain({x:0,y:0,t,k,s:1}));
      for(let i=0;i<9;i++)part('grain',i+5,()=>grain({x:0,y:0,t:6,k:i,s:1}));
      for (const [i,name,t,flip] of [[0,'rock',6,1],[1,'reef',2,1],[2,'palm',6,1],[3,'palm',6,-1],[4,'tree',7,1],[5,'mangrove',5,1]]) {
        part('foot',i,()=>foot({name,rad:catalog[name][1],size:1,t,flip},0,0),1);
      }
      // Render the source wave at its crest. Movement and fading happen in Unity.
      const keepSwells=swells.slice(),keepGlints=glints.slice(),oldView=[tw,th];
      glints.length=swells.length=0;
      tw=th=20000;
      const x=-4900,y=-3500,p=.5;
      swells.push({x,y,phase:p,size:1});
      part('swell',0,()=>{g.rotate(.1-sin(p)*.22);g.translate(-x,-y);offshore(0)});
      swells.length=glints.length=0;
      glints.push(...keepGlints);swells.push(...keepSwells);
      [tw,th]=oldView;
      for(let i=0;i<2;i++) part('glint',i,()=>{
        path('M-27 1Q-4 -4 27 1Q4 3 -27 1','#fff5bf',null);
        if(i)path('M-6 6l15 -1M-34 -4l11 -1',null,'#faf0bb',1.7);
      });
      part('butterfly',0,()=>{
        oval(-4,-3,4,6,'#ffc84a',ink,1.3,-.6);oval(4,-3,4,6,'#eb7a38',ink,1.3,.6);line(0,-4,0,3,ink,2);
      });
      part('compass',0,()=>compass(g,0,0,1),1);
      part('white',0,()=>{g.fillStyle='#fff';g.fillRect(-4,-4,8,8)});
      part('halo',0,()=>oval(0,0,55,21,'#ffffbc5e','#fff0ae',2.5));
      part('dot',0,()=>oval(0,0,10,10,'#b23821','#fff4be',2.4));
      part('paper',0,()=>{
        const edge=new Path2D('M3 9L19 6L22 10L67 3L189 6L218 0L310 3L317 13L316 61L320 74L317 202L320 272L315 310L266 314L253 310L218 317L144 314L115 320L16 314L3 317L4 269L0 253L3 160L1 125L3 112Z');
        g.translate(-160,-160);g.fillStyle='#30261b';g.fill(edge);
        g.translate(4,5);g.scale(.975,.968);g.clip(edge);
        const grad=g.createRadialGradient(160,160,35,160,160,212);
        grad.addColorStop(0,'#fff1c8');grad.addColorStop(.8,'#eed69c');grad.addColorStop(1,'#ba884d');
        g.fillStyle=grad;g.fillRect(0,0,320,320);
        g.globalCompositeOperation='soft-light';g.globalAlpha=.48;g.drawImage(texture,0,0,320,320);
      },1);
      for(const symbol of document.querySelectorAll('symbol')) part(symbol.id,0,()=>{
        g.translate(-12,-12);g.fillStyle=g.strokeStyle='white';
        for(const el of symbol.querySelectorAll('path,circle')) {
          const shape=new Path2D(el.getAttribute('d')||'');
          if(el.localName==='circle')shape.arc(+el.getAttribute('cx'),+el.getAttribute('cy'),+el.getAttribute('r'),0,TAU);
          g.lineWidth=+(el.getAttribute('stroke-width')||1.9);
          if(el.hasAttribute('fill'))g.fill(shape);
          g.stroke(shape);
        }
      },2);
      for(const [id,w] of [['disc',46],['pill',132]])for(let i=0;i<2;i++)part(id,i,()=>{
        const shape=new Path2D();shape.roundRect(-w/2+1,-22,w-2,44,22);
        const grad=g.createLinearGradient(0,-23,0,23);
        grad.addColorStop(0,i?'#c86b3a':'#465749');grad.addColorStop(1,i?'#81321d':'#162924');
        g.save();g.translate(0,2);g.fillStyle='#20190fbb';g.fill(shape);g.restore();
        g.fillStyle=grad;g.fill(shape);g.lineWidth=2.3;g.strokeStyle='#251e17';g.stroke(shape);
        const gold=new Path2D();gold.roundRect(-w/2+3,-20,w-6,40,20);
        g.strokeStyle='#e4c283';g.lineWidth=1.6;g.stroke(gold);
      },2);
      const sheet=surface(2048,2048), c=context(sheet);
      let left=4,top=4,row=0;
      for(const {frame:f,img} of parts.sort((a,b)=>b.frame.H-a.frame.H)) {
        if(left+f.W+4>sheet.width){left=4;top+=row+8;row=0}
        if(top+f.H+4>sheet.height)throw Error('Atlas overflow, y='+top);
        f.X=left;f.Y=top;c.drawImage(img,left,top);
        config.Frames.push(f);left+=f.W+8;row=max(row,f.H);
      }
      const tile=surface(texture.width,texture.height);context(tile).drawImage(texture,0,0);
      const checks=[];
      for(const n of [731952,0,1,999999999,90091,123456,650248]){
        if(seed!==n)build(n);
        let hash=2166136261;
        function mix(v){hash=Math.imul(hash^v,16777619)>>>0}
        for(const t of area)mix(t);
        const grid=hash;
        hash=2166136261;
        for(const o of objects){
          mix(Object.keys(catalog).indexOf(o.name));mix(o.t);
          mix(round(o.x*1000));mix(round(o.y*1000));mix(round(o.size*1e6));
          mix(round(o.phase*1e6));mix(o.variant);mix(o.flip);
        }
        checks.push({ Seed:n, Grid:grid, Items:hash, Count:objects.length, Islands:islands.length,
          Breakers:breakers.length, Swells:swells.length, Glints:glints.length, Details:details.length });
      }
      return {sheet:sheet.toDataURL(),tile:tile.toDataURL(),config,checks};
    });
    const dir=path.resolve(__dirname,'../../Unity/Assets/Res/Texture/TidalIsles');
    fs.mkdirSync(dir,{recursive:true});
    function write(file,content) {
      const bytes=Buffer.from(content);
      if(!fs.existsSync(file)||!fs.readFileSync(file).equals(bytes))fs.writeFileSync(file,bytes);
    }
    write(path.join(dir,'Illustrations.png'),Buffer.from(data.sheet.split(',')[1],'base64'));
    write(path.join(dir,'Grain.png'),Buffer.from(data.tile.split(',')[1],'base64'));
    write(path.join(dir,'Atlas.json'),JSON.stringify(data.config,null,2)+'\n');
    require('./bake-housing.cjs')();
    write(path.join(__dirname,'unity-reference.json'),JSON.stringify({Cases:data.checks},null,2)+'\n');
    console.log(data.config.Frames.length,'frames');console.table(data.checks);
  } finally {
    await browser.close();
  }
}
bake().catch(error=>{console.error(error);process.exitCode=1;});
