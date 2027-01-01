// Original axonometric illustration, drawn from the restaurant layout.
export function room(){
let s='',wood='#c09265',dark='#4a392b',green='#225e50',tile='#e8e2d6',line='#574635',paper='#fffdf3',lit='#ffe5a2'
const xy=(x,y,z)=>[+((x-y)*.89).toFixed(2),+((x+y)*.394-z).toFixed(2)]
const q=(a)=>a.map(p=>xy(...p).join(',')).join(' ')
function poly(a,f,c=line,w=.8){s+='<polygon points="'+q(a)+'" fill="'+f+'" stroke="'+c+'" stroke-width="'+w+'" stroke-linejoin="round"/>'}
function l(a,c=line,w=.7){s+='<polyline points="'+q(a)+'" fill="none" stroke="'+c+'" stroke-width="'+w+'" stroke-linecap="round"/>'}
function floor(x,y,z,a,b,f,c,w){poly([[x,y,z],[x+a,y,z],[x+a,y+b,z],[x,y+b,z]],f,c,w)}
function X(x,y,z,d,h,f,c,w){poly([[x,y,z],[x+d,y,z],[x+d,y,z+h],[x,y,z+h]],f,c,w)}
function Y(x,y,z,d,h,f,c,w){poly([[x,y,z],[x,y+d,z],[x,y+d,z+h],[x,y,z+h]],f,c,w)}
function box(x,y,z,a,b,h,t,f=t,g=f,c=line,w=.7){X(x,y+b,z,a,h,f,c,w);Y(x+a,y,z,b,h,g,c,w);floor(x,y,z+h,a,b,t,c,w)}
function circ(x,y,z,r,f,c=line,w=.6){let [a,b]=xy(x,y,z);s+='<ellipse cx="'+a+'" cy="'+b+'" rx="'+r+'" ry="'+(r*.44)+'" fill="'+f+'" stroke="'+c+'" stroke-width="'+w+'"/>'}
function tub(x,y,z,r,h,f){let [a,b]=xy(x,y,z);s+='<path d="M '+(a-r)+' '+(b-h)+'v'+h+'a'+r+' '+r*.44+' 0 0 0 '+2*r+' 0v-'+h+'" fill="'+f+'" stroke="'+line+'" stroke-width=".7"/>';circ(x,y,z+h,r,f)}
function bowl(x,y,z){for(let i=1;i<=5;i++) circ(x,y,z+i,4+i*.91,i===5?'#9f4320':paper,line,.5);circ(x,y,z+5.5,6,'#e5a944');circ(x+3,y,z+6,2.8,green);circ(x-1,y+2,z+6,2.5,'#b9512c')}
function lettering(x,y,z,t,sz,col=paper,right=false){s+='<text transform="matrix('+(right?'.89 -.394':'.89 .394')+' 0 1 '+xy(x,y,z).join(' ')+')" font-size="'+sz+'" font-weight="700" text-anchor="middle" fill="'+col+'">'+t+'</text>'}
function food(x,y,z,k,flip=false){s+='<g transform="matrix('+(flip?'.89 -.394':'.89 .394')+' 0 1 '+xy(x,y,z).join(' ')+') scale('+k+')" stroke-width=".7" stroke="'+line+'"><path d="M-24 0Q0 34 24 0" fill="#f9e9c9"/><ellipse rx="24" ry="13" fill="#fff9e0"/><ellipse cy="1" rx="21" ry="10.6" fill="#ce6535"/><ellipse cx="-3" cy="1" rx="14" ry="8" fill="#f1b751"/><path d="M-13 -1Q-1 -9 4 -1T-9 3T0 0T-6 5" fill="none" stroke="#fff2cf" stroke-width="1.6"/><g fill="#658241"><ellipse rx="6" ry="3.6" cx="10" cy="2"/><ellipse rx="5" ry="3" cx="7" cy="-3"/></g><circle r="4" cx="-9" cy="2" fill="#fbf4d7"/><circle r="1.9" cx="-9" cy="2" fill="#d37626"/></g>'}
function plant(x,y,h){circ(x,y,0,16,'#45393022','none');tub(x,y,1,10,17,'#c27b54');tub(x,y,15,11,4,'#e39e6b');circ(x,y,19,9,dark);for(let i=0;i<17;i++){let [a,b]=xy(x,y,18),dx=Math.sin(i*3.3)*24,dy=h*(.38+.62*((i*7)%17)/17);s+='<path d="M'+a+' '+b+' q'+dx*.23+' '+(-dy*.95)+' '+dx+' '+(-dy)+' q-2 9 '+(-dx)+' '+dy+'" fill="'+['#608257','#2c5746','#7a954d','#36593d'][i%4]+'" stroke="#344833" stroke-width=".6"/>'}}
function stool(x,y){floor(x-1,y-4,1,19,20,'#49332a30','none');for(let i of [0,14]){for(let j of [0,14]) box(x+i,y+j,1,2,2,20,wood,'#ae7649','#845534');box(x+i,y,7,1.6,16,2,wood,'#ae7649','#845534');box(x,y+i,7,16,1.6,2,wood,'#ae7649','#845534')}box(x-1,y-1,20,18,18,4,'#74503a',dark)}
function table(x,y){floor(x+3,y-5,1,48,55,'#49332a18','none');box(x+7,y+10,1,26,30,2,'#574b3d',dark);box(x+18,y+22,3,5,6,32,dark,'#453c33','#302920');box(x,y,35,42,50,4,'#eed09a',wood,'#a4794e');for(let k of [8,23,36]) l([[x+k,y,39],[x+k,y+50,39]],'#bc925d',.36);floor(x+15,y+31,39.2,12,10,green);floor(x+17,y+33,39.5,6,6,paper);box(x+4,y+2,39,9,6,6,paper,tile)}
box(-1,-1,-10,363,281,10,'#e8e0cf','#c4b69e','#ad9e88')
for(let i=0;i<=360;i+=30)l([[i,0,.1],[i,280,.1]],'#b7ae9e',.55)
for(let i=0;i<=270;i+=30)l([[0,i,.1],[360,i,.1]],'#b7ae9e',.55)
floor(0,0,.3,355,47,'#72573920','none')
poly([[20,220,1],[90,105,1],[360,15,1],[360,78,1],[70,241,1]],'#fff9db80','none')
box(-4,-5,0,365,7,158,'#fff6df','#f7edd6','#ae8b6e')
box(-4,-4,0,7,284,158,'#fff6df','#eee1c6','#c9af8b')
for(let i=3;i<360;i+=43)l([[i,2,1],[i,2,156]],'#b5a486',.55)
for(let i=3;i<280;i+=37)l([[3,i,1],[3,i,154]],'#b5a486',.55)
box(2,0,144,359,6,5,'#f9efcf',wood); X(2,6,141,359,2,lit,'none')
box(1,2,144,6,276,5,'#f9efcf',wood);Y(7,2,141,276,2,lit,'none')
box(4,2,1,356,5,53,wood,'#a3754f')
for(let i=9;i<359;i+=8)l([[i,7,2],[i,7,53]],'#755234',.45)
box(3,7,1,6,272,53,wood,wood,'#976743')
for(let x of [35,108,181,254]){box(x,3,74,56,3,45,'#967656','#553d2c');X(x+2,6.1,76,52,41,'#284c3f');food(x+28,7,98,.87)}
Y(6,55,60,198,43,'#e8e4d7');for(let i=0;i<20;i++)l([[6,55+i*10,60],[6,55+i*10,103]],'#988a74',.5)
for(let i=0;i<4;i++)l([[6,55,60+i*10],[6,253,60+i*10]],'#988a74',.5)
box(6,53,0,40,194,49,'#c1c5b9','#a7a99f','#a7aba7')
for(let y=63;y<240;y+=31){box(47,y,38,1,28,7,dark);circ(30,y+11,49,13,'#6c6a58');tub(30,y+10,49,10,10,'#e5e2d7')}
box(7,74,81,14,142,2,paper,'#b5ad97')
for(let y=79;y<218;y+=10)tub(15,y,83,4,7+(y%3)*1.8,'#a8b3a0')
box(56,8,0,278,21,23,wood,'#8b5d3c')
box(56,8,23,278,21,5,'#63412b',dark)
box(56,8,28,278,3,21,wood,'#79523b')
for(let i=60;i<330;i+=40)l([[i,11,28],[i,11,49]],'#58402d')
for(let i=0;i<4;i++){let x=93+i*66; stool(x+12,85);table(x,28);if(i===3)bowl(x+24,43,39)}
plant(343,21,65)
floor(75,81,1,61,188,'#54422e33','none')
box(71,5,0,16,54,148,'#af7346',wood,dark)
for(let j=0;j<2;j++){Y(87,9+24*j,12,23,102,j?'#347453':'#256347');for(let i=0;i<4;i++)Y(87.1,10+24*j+i*5.5,12,1.4,100,'#143e3138','none')}
lettering(87.2,32,78,'平 哥',10,paper,true)
box(79,62,0,46,207,50,'#faefd8','#9e6a46','#995f39')
for(let i=64;i<268;i+=6)l([[125,i,1],[125,i,50]],'#704326',.55)
X(79,269.1,0,46,4,dark);Y(125.1,62,0,207,4,dark)
box(75,60,49,56,212,4,'#fff9e9','#eadabe','#d5c6ab')
box(77,63,53,2,204,52,'#887961',dark,'#99c4ba73')
for(let y of [64,134,203,266])box(78,y,53,3,2,55,paper,dark,'#6e6957')
for(let y of [136,161,187,220]){tub(91,y,53,6,10,'#f6ecd9');circ(91,y,63,5,'#a8532a');l([[91,y,63],[89,y-5,72]],dark,1.5)}
for(let y of [113,124]){for(let j=0;j<6;j++){circ(88,y,54+j*2,6,paper)}}
for(let y of [245,260]){tub(92,y,53,6,11,green);for(let i=0;i<6;i++) l([[92,y,63],[90+i%2*4,y-4+i*1.4,75+i%3]],dark,1.4)}
bowl(113,192,53);bowl(113,169,53);floor(107,195,53.1,14,9,paper)
box(105,83,53,12,18,2,dark);box(109,89,55,4,8,9,dark);box(109,79,60,3,27,17,dark,'#433d35','#313936');Y(112.1,81,62,23,13,'#e9f3e5')
for(let i=0;i<4;i++)Y(112.2,83+i*5,64,4,8,i%2?green:wood)
box(106,108,53,10,11,7,'#526056',dark);Y(113,110,60,7,4,paper)
box(77,62,92,16,206,12,wood,green,green);lettering(93.1,164,95,'现 蒸 鸡 汤   ·   每 日 现 熬',7.4,'#fff0cc',true)
box(71,60,104,25,211,45,'#93633e','#885232','#503722')
for(let i=0;i<4;i++){let y=61+52.5*i;Y(96.2,y,106,51,41,'#c18b52');food(97,y+26,121,.87,true);lettering(96.4,y+26,139,['双椒肥牛米线','老昆明小锅米线','三鲜米线','番茄肥牛米线'][i],5.8,paper,true)}
X(72,271,106,23,41,'#ac7343');food(83,272,125,.43);lettering(84,272,138,'土鸡米线',4)
for(let x of [211,283]){stool(x+11,176);stool(x+11,256);table(x,201);if(x===211)bowl(x+22,218,39)}
plant(140,255,54)
return '<svg viewBox="-269 -167 616 446" class="room" xmlns="http://www.w3.org/2000/svg">'+s+'</svg>'
}

export const mark='<svg class="mark" viewBox="0 0 48 48" fill="currentColor"><path d="M3 23h42c-1 9-9 16-17 16h-8C12 39 5 32 3 23M16 41h16v3H16z"/><path d="M4 19h34M29 19 42 4M23 19 34 3M11 15C6 10 14 9 11 4m7 11c-5-5 3-6 0-11" fill="none" stroke="currentColor" stroke-width="2.6" stroke-linecap="round"/><path d="M10 27q3 6 10 7" stroke="white" stroke-opacity=".7" stroke-width="1.5" stroke-linecap="round" fill="none"/></svg>'
export function motif(n){return '<svg viewBox="0 0 72 72" class="motif" fill="#fcf9ed" stroke="#164b3c" stroke-width="1.9" stroke-linejoin="round" stroke-linecap="round">'+[
'<path fill="#e1e9db" d="M6 22l24-6 34 7v35l-28-2-30 4z"/><path d="M36 21Q24 11 9 15v38q14-3 27 4 12-7 27-4V15q-17-3-27 6v36M15 24q8-1 15 3m-15 4q8-1 15 3m-15 4q8-1 15 3M43 25l14-3m-14 10 14-3m-14 10 14-3"/><path fill="#cd633d" stroke="none" d="M49 12h6v15l-3-3-3 4z"/>',
'<path fill="#e1e9db" d="M4 22 35 9l32 13-31 14z"/><path d="M4 22v27l32 15 31-15V22M36 36v28M4 22l32 14 31-14M35 9v12"/><path fill="#105542" d="M10 32l20 9v7l-20-9z"/><path d="M11 46l19 9M43 39l16-7m-16 14 16-7"/><path stroke="#be532f" stroke-width="2.6" d="m24 21 10 4 12-6"/>',
'<path fill="#e1e9db" d="M13 15h40v46H13z"/><path d="M20 10h40v45H20zM28 20h22M28 27h14M28 47v-7m7 7V36m7 11v-9"/><circle cx="54" cy="46" r="12" fill="#f8e1bf"/><path d="m48 46 4 4 8-9" stroke="#ac492e" stroke-width="2.8"/>'
][n]+'</svg>'}
