// fixes-smoke.js /abs/slice.html : Nov 28 playtest fixes (board Q153-Q159). Checks the kart tutorial (practice lap, Hold Space
// really runs slow-mo, never touches the save), Pinewood off the stock calendar, difficulty on the cards, expected finish
// following form, car upgrades moving to a new team, first-time tips, the short title and the garage tabs.
const {chromium}=require('playwright');
const html=process.argv[2];let bad=0;const fail=m=>{console.log('FAIL',m);bad=1;};
(async()=>{const b=await chromium.launch();const p=await b.newPage({viewport:{width:1600,height:900}});p.setDefaultTimeout(5000);
 const errs=[];p.on('pageerror',e=>errs.push(e.message));
 await p.goto('file://'+html);await p.evaluate(()=>{localStorage.clear();localStorage.setItem('gfd-season','{"keep":1}');});await p.reload();await p.waitForTimeout(400);
 // title: Start and the tutorial sit right under the personas; the rest folds into More options
 const t=await p.evaluate(()=>({more:!!document.getElementById('t-more'),open:document.getElementById('t-more').open,goBeforeMore:!!(document.getElementById('t-go').compareDocumentPosition(document.getElementById('t-more'))&4)}));
 if(!t.more||t.open||!t.goBeforeMore)fail('title '+JSON.stringify(t));
 // tutorial: a kart practice lap
 await p.click('#t-tut');await p.waitForTimeout(700);
 const s0=await p.evaluate(()=>({pr:!!window.__gfd.PRACT,kart:!!window.__gfd.race.track.kart,n:window.__gfd.TUT.steps.length}));
 if(!s0.pr||!s0.kart||s0.n>16)fail('tutorial start '+JSON.stringify(s0));
 let held=null,last='';const t0=Date.now();
 while(Date.now()-t0<150000){const st=await p.evaluate(()=>{const T=document.getElementById('tut');if(T.hidden)return null;return {h:T.querySelector('h3').innerText,next:!!document.getElementById('tut-next')};});
  if(!st)break;if(st.next){await p.click('#tut-next');await p.waitForTimeout(300);continue;}
  if(/Pick a card/i.test(st.h))await p.keyboard.press('1');
  else if(/Slow-mo/i.test(st.h)&&held===null){await p.keyboard.down(' ');await p.waitForTimeout(600);held=await p.evaluate(()=>!window.__gfd.race.paused);await p.waitForTimeout(800);await p.keyboard.up(' ');}
  else if(/Combos|Play it/i.test(st.h))await p.evaluate(()=>{const g=window.__gfd,r=g.race,c=g.ctxFor(g.meCar());const h=r.hand.find(h=>!g.cardBlock(g.CARDS[h.id],c));if(h&&!r.attempt)g.playCard(h.uid);});
  else if(/Crew call/i.test(st.h))await p.keyboard.press('a');
  await p.waitForTimeout(250);}
 if(held!==true)fail('Hold Space did not run the race: '+held);
 if(await p.evaluate(()=>!document.getElementById('tut').hidden))fail('tutorial did not finish');
 if(await p.evaluate(()=>localStorage.getItem('gfd-season'))!=='{"keep":1}')fail('tutorial touched the save');
 // rules: calendar, difficulty, form, car upgrades
 const r=await p.evaluate(()=>{const g=window.__gfd;const out={};
  out.pine=g.SCHED.mixed.ids.includes('pine');
  g.titleSel.sched='kart';g.titleSel.arch='packrat';g.newCareer();const G=g.G;
  out.issued=!!G.carIssued&&G.carIssued.power===G.stats.power;
  G.stats.power+=2;
  const base=g.expFinish();G.results=[{finish:2},{finish:3},{finish:1},{finish:2},{finish:4}];out.formMoved=g.expFinish()<base;
  G.diff='hard';g.startRace();const c=g.ctxFor(g.meCar());const id=g.race.hand[0]&&g.race.hand[0].id;out.diffTag=id?g.computeOdds(id,c).tags.some(x=>/Hard field/.test(x[1])):false;
  window.__gfd.race=null;
  G.offers={list:[{kind:'promote',series:'late',team:0,name:'Test Team',per:1000,sign:0,r:5}]};g.signOffer(0);
  out.carried=/upgrades came with you: Power \+2/.test(G.notice);return out;});
 if(r.pine)fail('Pinewood still on the stock calendar');
 if(!r.issued)fail('carIssued not set at a new career');
 if(!r.formMoved)fail('expected finish ignores form');
 if(!r.diffTag)fail('Hard does not read on the cards');
 if(!r.carried)fail('car upgrades did not move with you');
 // garage tabs and a first-time tip
 await p.evaluate(()=>{localStorage.clear();});await p.reload();await p.waitForTimeout(300);
 await p.click('#t-go');await p.waitForTimeout(300);
 const tabs=await p.evaluate(()=>({n:document.querySelectorAll('#g-tabs [data-gtab]').length,shopHidden:!document.querySelector('#garage [data-buy]').offsetParent}));
 if(tabs.n!==4||!tabs.shopHidden)fail('garage tabs '+JSON.stringify(tabs));
 await p.click('[data-gtab="team"]');if(!(await p.evaluate(()=>!!document.querySelector('#garage [data-buy]').offsetParent)))fail('team tab shows no shop');
 await p.click('[data-gtab="race"]');await p.evaluate(()=>document.querySelector('#g-spons [data-sign]').click());await p.waitForTimeout(200);
 await p.click('#g-go');await p.waitForTimeout(400);await p.evaluate(()=>{const s=document.getElementById('q-skip');if(s)s.click();});await p.waitForTimeout(300);await p.keyboard.press('Enter');
 let tip=null;for(let i=0;i<40&&!tip;i++){await p.waitForTimeout(500);tip=await p.evaluate(()=>window.__gfd.TIP&&window.__gfd.TIP.k);}
 if(tip!=='hand')fail('first-time tip '+tip);else{await p.click('#tip-ok');if(await p.evaluate(()=>!!window.__gfd.TIP))fail('tip did not close');}
 if(errs.length)fail('page errors '+JSON.stringify(errs.slice(0,3)));
 console.log(bad?'fixes smoke FAILED':'fixes smoke ok','pageerrors',errs.length);process.exitCode=bad;await b.close();})();
