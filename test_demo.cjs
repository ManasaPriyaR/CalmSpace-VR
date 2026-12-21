const fs=require('node:fs'),vm=require('node:vm'),assert=require('node:assert');
const html=fs.readFileSync(__dirname+'/index.html','utf8');
const elements={},canvas=new Proxy({},{get:()=>()=>canvas});
function el(id){return elements[id]??={value:2,children:[],style:{},classList:{toggle(){}},getContext:t=>t==='webgl'?null:canvas,click(){this.onclick()},insertAdjacentHTML(){},showModal(){},close(){},querySelectorAll(){return []}}}
const env={console,assert,DataView,Uint8Array,location:{hostname:''},document:{getElementById:el,addEventListener(){}},confirm:()=>true,setInterval(){},setTimeout(){}};
for(let [,id] of html.matchAll(/ id=(\w+)/g))env[id]=el(id);
env.levels.children=[1,2,3,4].map(el);
env.scenes.children=['a','b','c'].map(el);
env.duration.value=90;
vm.runInNewContext(html.split('<script>')[1].split('</script>')[0]+`
assert.equal(decode(new DataView(Uint8Array.of(1,80,0).buffer)),80);
play.click();for(let i=0;i<12;i++)tick();
assert(run&&stable>=10);
levels.children[2].click();assert.equal(level,3);
suds.value=6;suds.oninput();tick();assert.equal(level,2);
suds.value=8;suds.oninput();assert(!run);
$('stop').click();assert.equal(historyData.length,1);
landscape();assert(garden.length>1000&&city.length>1000&&garden.every(Number.isFinite)&&city.every(Number.isFinite));for(let i=0;i<3;i++){scenes.children[i].click();assert.equal(scene,i);for(depth=1;depth<=4;depth++){tm=depth;assert(deck().every(Number.isFinite))}}
suds.value=2;let k=reset('Polar H10');baseline={distress:2};for(let i=0;i<10;i++)reading(70,k);
play.click();assert(run);reading(99,k);for(let i=0;i<5;i++)tick();assert(!run);
reading(72,k);play.click();assert(run);last-=6000;tick();assert(!run&&hr===0&&base.length===0);
console.log('PASS: timing, levels, SUDS, review, geometry, simulated sensor spike and dropout');
`,env)

