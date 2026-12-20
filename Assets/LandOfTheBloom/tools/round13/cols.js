const fs=require('fs'); const vm=require('vm');
const ctx={console, Math, window:{}, document:{}, Audio_:{sfx(){}}, Parts:{add(){}}, FX:{add(){}}};
vm.createContext(ctx);
try { vm.runInContext(fs.readFileSync('levels.js','utf8')+'\n;this.STAGES=STAGES;', ctx); } catch(e){ console.log('ERR',e.message); }
for (const [i,s] of ctx.STAGES.entries()) {
  if (![1,2,3,5].includes(i)) continue;
  const B=s.build(); let line='';
  for (let x=0;x<B.cols;x++){ let t=B.rows; for(let y=0;y<B.rows;y++) if(B.grid[y][x]==='#'||B.grid[y][x]==='~'||B.grid[y][x]==='w'){t=y;break;} line+= t===13?'_':t<13?String.fromCharCode(97+ (13-t)):'.'; }
  console.log(i,s.id,B.cols); for(let k=0;k<B.cols;k+=100) console.log(String(k).padStart(4), line.slice(k,k+100));
  console.log(' ents', B.ents.map(e=>e.x).join(','));
}
