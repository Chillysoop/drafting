// port-smoke.js /abs/slice.html [shotDir] : board Q193, Q197, Q201, Q205, Q214, Q215, the Unity-only features ported to the browser.
// Tracks: 3 new stock tracks + 6 variants race to the flag, track rules text, the 3 rotating stock calendars.
// Card pool: the 60 new cards are registered, a signature card sets a race-long stance (one a race).
// Events: the random plan per series (counts, contract nearest mid-season, dinner earlier), series-only events,
// a three-part story runs part 1 -> part 2 (due 2-3 races later) with the +/-1 carry-over line, money scales by series.
// Playoff: a 10-race stock season cuts to 8 after race 7, 4 after race 9, crowns the best of the 4 in race 10, pays the purse.
// Skip: in a stock race the skip starts only with nobody within 1.0 s, ends at a battle/caution/90 s, never in karts.
// Fast weekend: one Go racing signs, builds the deck, sims a tidy qualifying lap and starts the race; events still block.
// Quali skip (Q215): "Skip qualifying" runs the tidy avg lap (not the car-rating grid).
const {chromium}=require('playwright');
const html=process.argv[2],shots=process.argv[3]||null;
(async()=>{const b=await chromium.launch();const errs=[];const fail=m=>{console.log('FAIL',m);process.exitCode=1;};const ok=m=>console.log('ok',m);
 const p=await b.newPage({viewport:{width:1280,height:900}});p.on('pageerror',e=>errs.push(e.message));
 const shot=async n=>{if(shots)await p.screenshot({path:`${shots}/${n}.png`});};
 const load=async()=>{await p.goto('file://'+html);await p.waitForTimeout(350);};
 await load();await p.evaluate(()=>localStorage.clear());await load();
 // ---- tracks (Q193)
 const tr=await p.evaluate(()=>{const g=window.__gfd,T=window.__gfdTracks,ids=['harbor','iron','copper','talonn','carvern','milln','harborl','ridgew','copperr'];
  const miss=ids.filter(id=>!g.TRACKS.find(t=>t.id===id));const out={miss,fin:{},rules:{}};
  const S=window.__gfdHeadless;window.__gfdHeadless=true;window.__gfdPitPolicy='chief';
  const T0=g.titleSel;T0.sched='mixed';T0.arch='drafter';T0.diff='normal';T0.info='full';T0.stakes='standard';T0.name='Bot';g.newCareer();
  out.cal=[0,1,2].map(k=>{g.G.past=Array.from({length:k},(_,i)=>({season:i+1,series:'stock'}));g.G.cal=null;return T.stockCal(g.G).join(',');});
  out.cals=T.STOCK_CALS.map(c=>c.join(','));g.G.past=[];g.G.cal=null;
  for(const id of ids){const ti=g.TRACKS.findIndex(t=>t.id===id);if(ti<0)continue;out.rules[id]=T.rulesText?String(T.rulesText(g.TRACKS[ti])||'').length:0;
   g.G._pti=ti;g.G.deck=g.autoDeck(g.TRACKS[ti]);
   try{g.startRace();}catch(e){out.fin[id]='err '+e.message;continue;}
   const r=g.race;let k=0;while(g.race===r&&k++<40000){if(r.paused){r.paused=false;r._beatPaused=false;}g.update(0.05);}out.fin[id]=r.track.id===id&&g.race!==r?'ok':r.track.id+':'+r.phase;}
  g.G._pti=null;g.G.results=[];g.G.pts={};g.G.raceIdx=0;window.__gfdHeadless=S;return out;});
 if(tr.miss.length)fail('tracks missing '+tr.miss);else ok('9 new stock venues registered');
 if(tr.cal.join('|')!==tr.cals.join('|'))fail('stock calendars do not rotate '+JSON.stringify(tr.cal));else ok('3 stock calendars rotate by stock season');
 if(Object.values(tr.fin).some(v=>v!=='ok'))fail('new venues did not finish '+JSON.stringify(tr.fin));else ok('all 9 new venues race to the flag');
 if(Object.values(tr.rules).some(n=>!n))fail('track rules text missing '+JSON.stringify(tr.rules));else ok('track rules text on every new venue');
 // ---- card pool (Q197)
 const pool=await p.evaluate(()=>{const g=window.__gfd,P=window.__gfdPool;const ids=Object.keys(P.POOL_CARDS);const reg=ids.filter(id=>g.CARDS[id]).length;
  const sig=ids.filter(id=>P.POOL_CARDS[id].sig||P.STANCES[id]).length;return {n:ids.length,reg,stances:Object.keys(P.STANCES).length,sig};});
 if(pool.n<60||pool.reg!==pool.n)fail('card pool '+JSON.stringify(pool));else ok(`card pool: ${pool.n} new cards, ${pool.stances} stances`);
 // ---- events (Q201)
 const ev=await p.evaluate(()=>{const g=window.__gfd,E=window.__gfdEvents,G=g.G,out={plans:{},only:[],story:{}};G.drv||g.ensureDrv();
  const lens={kart:6,late:8,stock:10};
  for(const s of ['kart','late','stock']){G.series=s;G.sched=s==='stock'?'mixed':s;const L=[];for(let i=0;i<40;i++){G.offPlan=null;G.season=100+i;const P=E.evPlan();const n=P.slots.length,len=g.seasonLen();
   const ci=P.slots.findIndex(x=>x.id==='contract'),di=P.slots.findIndex(x=>x.id==='dinner');
   const best=Math.min(...P.slots.map(x=>Math.abs(x.after-len/2)));L.push({n,len,midOk:ci<0||Math.abs(P.slots[ci].after-len/2)===best,dinOk:di<0||di<ci||ci===0,max:Math.max(...P.slots.map(x=>x.after))});}
   out.plans[s]={min:Math.min(...L.map(x=>x.n)),max:Math.max(...L.map(x=>x.n)),mid:L.every(x=>x.midOk),din:L.every(x=>x.dinOk),last:Math.max(...L.map(x=>x.max)),len:L[0].len};
   // series-only events
   const x={fin:5,exp:8,start:10,dnf:false,dmg:50,top3:false,big:true,rival:'X',beatRival:false};const seen=new Set();for(let i=0;i<400;i++){const id=E.evPick(x,[],true);if(id)seen.add(id);}
   out.only.push({s,parents:seen.has('parents'),promoter:seen.has('promoter'),tech:seen.has('tech'),n:seen.size});}
  G.series='stock';G.sched='mixed';G.season=1;G.offPlan=null;
  // money at series pay: the hearing's walk is −$1,000 in stock cars, −$400 in late models (0.3/0.4), −$350 in karts (0.15/0.4, to $50)
  const wk={};for(const s of ['stock','late','kart']){G.series=s;wk[s]=g.EVENTS.hearing.walk.fx.money;}G.series='stock';out.walk=wk;
  // a story: part 1, then part 2 is due 2-3 races later and carries the score
  G.results=[{finish:3,start:9,expected:8,dnf:false,track:'Talon',rival:'Rex',beatRival:false}];G.stories=[];G.evSeen={};
  const ev1=g.makeEvent('feud1');G.event=ev1;G.stories.push({id:'feud',season:1,due:E.careerN(),part:0,scores:[],done:false,walked:false,who:'Rex'});
  const r1=g.evRound(ev1);g.evChoose(r1.opts[0].id);g.evNext();const st=G.stories[0];out.story.after1={part:st.part,due:st.due-E.careerN(),score:st.scores[0],done:ev1.done};
  for(let i=0;i<4;i++)G.results.push({finish:5,start:5,expected:8,dnf:false,track:'Talon'});
  G.offPlan={key:`${G.season||1}|stock|${g.seasonLen()}`,slots:[{after:G.results.length,id:null}],held:[]};
  const ev2=g.offTrackNext();out.story.part2=ev2&&ev2.id;G.event=ev2;
  if(ev2){const o=g.evRound(ev2).opts[0],bb=g.chkBuild(o,ev2,false);out.story.carry=bb.L.filter(l=>/Bad blood/.test(l.src)).map(l=>l.v);}
  G.event=null;G.results=[];return out;});
 const P=ev.plans;
 if(P.kart.min<4||P.kart.max>6||P.late.min<5||P.late.max>7||P.stock.min<5||P.stock.max>7||P.kart.len!==8||P.late.len!==10)fail('event counts '+JSON.stringify(P));else ok('seasons karts 8 / late 10 races; event counts: karts 4-6, late 5-7, stock 5-7 (Q209)');
 if(!P.kart.mid||!P.late.mid||!P.stock.mid||!P.stock.din)fail('contract/dinner slots '+JSON.stringify(P));else ok('contract nearest mid-season, dinner earlier');
 if(Object.values(P).some(x=>x.last>=x.len))fail('event after the last race '+JSON.stringify(P));
 const on=Object.fromEntries(ev.only.map(o=>[o.s,o]));
 if(!on.kart.parents||on.stock.parents||on.late.parents||!on.late.promoter||on.stock.promoter||on.kart.tech||!on.stock.tech)fail('series-only events '+JSON.stringify(ev.only));else ok(`series-only events (draws from ${on.stock.n} events in stock)`);
 if(ev.walk.stock!==-1000||ev.walk.late!==-750||ev.walk.kart!==-350)fail('money by series '+JSON.stringify(ev.walk));else ok('off-track money scales with the series');
 if(ev.story.after1.part!==1||!(ev.story.after1.due>=2&&ev.story.after1.due<=3)||ev.story.part2!=='feud2')fail('story '+JSON.stringify(ev.story));else ok('story part 2 comes 2-3 races later');
 const sc=ev.story.after1.score;if(sc!==0&&JSON.stringify(ev.story.carry)!==JSON.stringify([sc>0?1:-1]))fail('story carry-over '+JSON.stringify(ev.story));else ok('story carry-over line');
 // ---- playoff (Q205)
 const po=await p.evaluate(()=>{const g=window.__gfd,G=g.G,PO=window.__gfdPO;G.series='stock';G.results=[];G.pts={};G.po=null;G.season=1;const len=g.seasonLen(),mi=G.cars.find(c=>c.isMe).id,log=[];
  for(const c of G.cars)c.career.swins=0;
  for(let i=0;i<len;i++){const fo=[...G.cars].sort(()=>Math.random()-0.5);if(i===0||i===7||i===8){const m=fo.findIndex(c=>c.isMe);const [x]=fo.splice(m,1);fo.unshift(x);}
   if(i===9&&G.po&&G.po.final){const m=fo.findIndex(c=>c.isMe);const [x]=fo.splice(m,1);fo.unshift(x);}
   fo[0].career.swins=(fo[0].career.swins||0)+1;
   const res={finish:fo.findIndex(c=>c.isMe)+1,dnf:false};G.results.push(res);g.scoreRace(res,fo);
   log.push({i:i+1,po:res.po||null,chase:G.po?G.po.chase.length:0,final:G.po&&G.po.final?G.po.final.length:0,champ:G.po?G.po.champ:-1,rank:g.myRank()});}
  const m0=G.money,W=window.seasonWrap(g.myRank());return {len,log,mi,purse:G.money-m0-((W&&W.bonus)||0),notice:G.notice,line:PO.playoffLine()};});
 const L7=po.log[6],L9=po.log[8],L10=po.log[9];
 if(po.len!==10||L7.chase!==8||!L7.po||po.log[5].chase!==0)fail('cut after race 7 '+JSON.stringify(L7));else ok('Chase of 8 set after race 7');
 if(L9.final!==4)fail('Championship 4 '+JSON.stringify(L9));else ok('Championship 4 set after race 9 (you won race 8: locked in)');
 if(L10.champ!==po.mi||L10.rank!==1||!/Champion/.test(L10.po))fail('finale '+JSON.stringify(L10));else ok('winning the finale makes you champion and P1');
 if(po.purse!==16000)fail('purse '+po.purse+' '+po.notice);else ok('title purse $16,000 (40,000 x 0.4)');
 // ---- Q209 three late seasons, Q186 late -> stock ride, Q181 test day
 const lr=await p.evaluate(()=>{const g=window.__gfd,G=g.G,L=window.__gfdLadder2,out={};
  G.series='late';G.past=[{season:1,series:'late'},{season:2,series:'late'}];out.ride2=!!L.rideOffer(20);out.open2=window.ladderOpen?window.ladderOpen('late'):null;
  G.past.push({season:3,series:'late'});const o=L.rideOffer(20);out.ride3=o&&{series:o.series,r:g.TEAMS?null:null,sign:o.sign,ride:o.ride};out.open3=window.ladderOpen?window.ladderOpen('late'):null;
  G.series='stock';G.past=[];
  const keep={...G.stats};out.cant=L.cantTestDay();for(const k of Object.keys(G.stats))if(typeof G.stats[k]==='number')G.stats[k]=10;G.money=20000;out.price=L.testDayPrice();out.book=L.bookTestDay();out.money=G.money;
  window.__gfdHeadless=true;G._pti=g.TRACKS.findIndex(t=>t.id==='talon');G.deck=g.autoDeck(g.TRACKS[G._pti]);window.startRace();const c=g.ctxFor(g.meCar()),id=G.deck[0];
  const R=[];const RB={a:(v,t)=>R.push([v,t]),b:()=>{}};window.driverOdds(g.CARDS[id],c,RB);out.line=R.find(x=>x[1]==='Test day');
  const r=g.race;let k=0;while(g.race===r&&k++<40000){if(r.paused){r.paused=false;r._beatPaused=false;}g.update(0.05);}out.after=G.testDay;
  G._pti=null;Object.assign(G.stats,keep);window.__gfdHeadless=false;return out;});
 if(lr.ride2||!lr.ride3||lr.ride3.series!=='stock'||lr.ride3.sign!==0||lr.open2!==false||lr.open3!==true)fail('late ladder '+JSON.stringify(lr));else ok('late models: offers open after season 3, fallback ride to stock (Q209, Q186)');
 if(!/at 10/.test(lr.cant||'')||lr.price!==10000||!lr.book||lr.money!==10000||!lr.line||lr.line[0]!==4||lr.after!==false)fail('test day '+JSON.stringify(lr));else ok('test day: opens at all 10s, $10,000, +4 read for one race (Q181)');
 // ---- skip (Q214)
 const sk=await p.evaluate(()=>{const g=window.__gfd,F=window.__gfdFast,G=g.G;window.__gfdHeadless=true;window.__gfdPitPolicy='chief';const out={};
  G.raceIdx=0;G.results=[];G.deck=g.autoDeck(g.TRACKS[g.arcTi(0)]);g.startRace();const r=g.race;let k=0,starts=0,ends=[],skipT=0;
  while(g.race===r&&k++<40000){if(r.paused){r.paused=false;r._beatPaused=false;}
   if(!r.skip&&(r.phase==='green'||r.phase==='caution')&&!F.skipBlock()){F.skipStart();if(r.skip)starts++;}
   const was=!!r.skip,t0=r.t;window.update(0.05);if(was&&!r.skip&&r.skipLast!==r.skipSecs){ends.push(r.skipSecs);r.skipLast=r.skipSecs;}if(r.skip)skipT=Math.max(skipT,r.t-r.skip.at);}
  out.starts=starts;out.secs=r.skipSecs||0;out.maxRun=skipT;out.phase=r.phase;
  // karts never skip
  const kt=g.TRACKS.findIndex(t=>t.kart);G._pti=kt;G.deck=g.autoDeck(g.TRACKS[kt]);g.startRace();const rk=g.race;k=0;while(rk.phase!=='green'&&k++<400)g.update(0.05);
  out.kart=F.skipBlock();F.skipStart();out.kartSkip=!!rk.skip;G._pti=null;
  window.__gfdHeadless=false;return out;});
 if(sk.kartSkip||!/kart/i.test(sk.kart||''))fail('karts skipped '+JSON.stringify(sk));else ok('karts never skip');
 if(!sk.starts||sk.secs<=0||sk.maxRun>90.05+0.05)fail('skip '+JSON.stringify(sk));else ok(`skip: ${sk.starts} skips, ${Math.round(sk.secs)} s of race skipped, longest ${sk.maxRun.toFixed(1)} s`);
 // ---- fast weekend through the screens (Q214) and the quali skip (Q215)
 await load();await p.evaluate(()=>localStorage.clear());await load();
 if(await p.$('#t-more')){await p.evaluate(()=>{document.getElementById('t-more').open=true;});const f=await p.$('[data-fast="1"]');if(!f)fail('no Race weekends choice on the title');else{await f.click();await p.waitForTimeout(80);}}
 else fail('no More options on the title');
 await p.click('[data-series="mixed"]').catch(()=>{});await p.waitForTimeout(80);await p.click('#t-go');await p.waitForTimeout(200);
 const fw=await p.evaluate(()=>({fast:window.__gfd.G.fast,go:!!document.getElementById('g-go'),dis:document.getElementById('g-go')&&document.getElementById('g-go').disabled,tog:!!document.getElementById('g-fast'),sp:!!window.__gfd.G.sponsor}));
 if(!fw.fast||!fw.tog||fw.dis)fail('fast weekend garage '+JSON.stringify(fw));else ok('fast weekends on from the title; Go racing open before a sponsor');
 await shot('fast-garage');
 await p.click('#g-go');await p.waitForTimeout(300);
 const fr=await p.evaluate(()=>{const G=window.__gfd.G;return {race:!!window.__gfd.race,scr:[...document.querySelectorAll('.screen')].filter(s=>!s.hidden).map(s=>s.id).join(),sp:!!G.sponsor,deck:G.deck.length,q:G.qual&&{skip:G.qual.skip,pos:G.qual.pos,avg:G.qual.avg}};});
 if(!fr.race||fr.scr!=='race'||!fr.sp||!fr.deck||!fr.q||fr.q.skip||fr.q.avg==null)fail('fast Go racing '+JSON.stringify(fr));else ok(`one Go racing: sponsor signed, ${fr.deck}-card deck, tidy quali P${fr.q.pos}, racing`);
 await p.waitForTimeout(1500);await shot('fast-race');
 // the skip key shows in a stock race once nobody is close (or not at all before the green)
 const kv=await p.evaluate(()=>{const b=document.getElementById('skipkey');return b?{hidden:b.hidden,txt:b.textContent}:null;});console.log('skip key',JSON.stringify(kv));
 // Q215: the garage quali skip is a tidy lap
 const q=await p.evaluate(()=>{const g=window.__gfd,G=g.G;window.__gfdHeadless=true;const r=g.race;let k=0;while(g.race===r&&k++<40000){if(r.paused){r.paused=false;r._beatPaused=false;}g.update(0.05);}window.__gfdHeadless=false;
  G.reward=null;G.raceIdx++;G.event=null;G.fast=false;g.showGarage();return true;});
 await p.click('#g-go');await p.waitForTimeout(200);
 const qs=await p.evaluate(()=>{const b=document.getElementById('q-skip');return b?b.textContent:null;});
 if(!qs){fail('no quali skip button');}else{await p.click('#q-skip');await p.waitForTimeout(200);
  const qq=await p.evaluate(()=>{const Q=window.__gfd.G.qual;return Q&&{skip:Q.skip,avg:Q.avg};});
  if(!/tidy/i.test(qs)||!qq||qq.skip||qq.avg==null)fail('quali skip '+qs+' '+JSON.stringify(qq));else ok('Skip qualifying sims a tidy lap');}
 console.log('pageerrors',errs.length,errs.slice(0,3));if(errs.length)process.exitCode=1;
 await b.close();})();
