// ride-smoke.js /abs/slice.html [shotDir] : board Q166, the late model ride offer. A kart career that finishes outside the top
// 14 gets no late model offer after its first season, but from the second kart season on the smallest late model team
// offers a ride (no signing bonus), the offers screen says so, it survives a reload, and signing it moves the save into
// late models. Late models get no such fallback, and a kart career that earns a regular offer gets no extra ride offer.
const {chromium}=require('playwright');
const html=process.argv[2],shots=process.argv[3]||null;
(async()=>{const b=await chromium.launch();const errs=[];
 const fail=m=>{console.log('FAIL',m);process.exitCode=1;};
 for(const [W,H] of [[1280,900],[390,844]]){
  const p=await b.newPage({viewport:{width:W,height:H}});await p.addInitScript(()=>{window.__gfdClassicUI=1;});
  p.on('pageerror',e=>errs.push(e.message));
  const shot=async n=>{if(shots)await p.screenshot({path:`${shots}/${n}-${W}.png`,fullPage:false});};
  const load=async()=>{await p.goto('file://'+html);await p.waitForTimeout(350);};
  const click=async sel=>{await p.click(sel);await p.waitForTimeout(80);};
  const endSeason=async rk=>p.evaluate(rk=>{const g=window.__gfd,G=g.G;if(G.offers)window.__gfdLate.signOffer(0);const len=g.seasonLen();G.results=Array.from({length:len},()=>({start:12,finish:rk,expected:12,dnf:false,tier:'solid',track:'x',objs:[]}));G.raceIdx=len-1;
   const st=g.standings();G.pts={};st.forEach((s,i)=>{G.pts[s.c.id]=400-i*10;});const mi=G.cars.find(c=>c.isMe).id,o=st[rk-1].c.id;G.pts[o]=G.pts[mi];G.pts[mi]=400-(rk-1)*10;if(o!==mi)G.pts[o]=400-st.findIndex(s=>s.c.isMe)*10;
   g.showEnd();return {rk:G.offers&&G.offers.rk,offers:G.offers&&G.offers.list.map(o=>o.kind+':'+o.series+':'+o.r+(o.ride?':ride':'')+':'+o.sign)};},rk);
  await load();await p.evaluate(()=>localStorage.clear());await load();
  await click('[data-series="kart"]');await click('[data-arch="packrat"]');await click('#t-go');
  // first kart season at P17: no late model offer yet
  const e1=await endSeason(17);
  if(e1.rk!==17||e1.offers.some(o=>o.startsWith('promote')))fail('season 1 P17 offers '+JSON.stringify(e1));
  // second kart season at P17: the ride offer (smallest late model team, rated 3, no signing bonus)
  const e2=await endSeason(17);
  const ride=e2.offers.filter(o=>o.includes(':ride'));
  if(ride.length!==1||!/^promote:late:3:ride:0$/.test(ride[0]))fail('season 2 P17 offers '+JSON.stringify(e2));
  await click('#e-next');
  const ui=await p.evaluate(()=>({txt:document.getElementById('reward').innerText}));
  if(!/Ride offer/i.test(ui.txt)||!/spare seat/.test(ui.txt)||!/spare seat for you/.test(ui.txt))fail('offers screen '+ui.txt.slice(0,400));
  // a reload with offers pending keeps the ride offer
  await load();await click('#t-cont');
  const rl=await p.evaluate(()=>{const G=window.__gfd.G;return {ride:!!(G&&G.offers&&G.offers.list.some(o=>o.ride)),screen:/Ride offer/i.test(document.getElementById("reward").innerText)};});
  if(!rl.ride||!rl.screen)fail('ride offer lost on reload '+JSON.stringify(rl));
  const ri=await p.evaluate(()=>window.__gfd.G.offers.list.findIndex(o=>o.ride));
  await click(`[data-pick="${ri}"]`);await shot('ride-offer');await click('#o-sign');if(await p.isVisible('#o-sign'))await click('#o-sign');
  const s=await p.evaluate(()=>{const g=window.__gfd,G=g.G;return {series:G.series,ladder:G.ladder.join(),tn:g.TEAMS[G.team].name};});
  if(s.series!=='late'||s.ladder!=='kart,late'||s.tn!=='Backstretch Garage')fail('signed ride '+JSON.stringify(s));
  // late models: two low seasons bring no fallback stock offer
  await endSeason(18);const l2=await endSeason(18);
  if(l2.offers.some(o=>o.startsWith('promote')))fail('late fallback '+JSON.stringify(l2));
  // a new kart career that finishes P8 in season 2 gets its regular offers and no ride offer
  await p.evaluate(()=>localStorage.clear());await load();
  await click('[data-series="kart"]');await click('[data-arch="packrat"]');await click('#t-go');
  await endSeason(17);const k2=await endSeason(8);
  if(k2.offers.some(o=>o.includes(':ride'))||k2.offers.filter(o=>o.startsWith('promote:late')).length!==2)fail('P8 offers '+JSON.stringify(k2));
  await p.close();
 }
 if(errs.length)fail('page errors: '+errs.slice(0,3).join(' | '));
 console.log(process.exitCode?'ride smoke FAILED':'ride smoke ok');await b.close();})();
