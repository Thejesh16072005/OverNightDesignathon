import React, { useEffect, useState } from 'react';
import { createRoot } from 'react-dom/client';
import { Activity, Accessibility, AlertTriangle, ArrowLeft, ArrowRight, CheckCircle2, ChevronDown, CircleGauge, FileBarChart, History, LayoutDashboard, Play, RefreshCw, Settings, ShieldCheck, Sparkles, Users, X, MessageCircle, Send, Bot } from 'lucide-react';
import './styles.css';

type Finding={id:string;title:string;severity:'Critical'|'High'|'Medium';category:string;page:string;description:string;fix:string;status:string};
const findings:Finding[]=[
{id:'UX-101',title:'Checkout form stalls on email entry',severity:'Critical',category:'Behavior',page:'Checkout',description:'3 of 5 assistive personas hesitated for over 22 seconds after reaching the email field. The label and placeholder compete for attention, and validation feedback appears only after submission.',fix:'Use persistent labels, inline format guidance, and immediate but non-blocking validation.',status:'New'},
{id:'A11Y-044',title:'Low-contrast bag counter',severity:'High',category:'Accessibility',page:'Global header',description:'The bag counter text is 2.9:1 against its orange background, below the 4.5:1 WCAG AA threshold.',fix:'Change the badge to a darker orange or reverse the text/background colors.',status:'Review'},
{id:'UX-087',title:'Ambiguous add-to-bag outcome',severity:'Medium',category:'Behavior',page:'Product grid',description:'Users on the neurodivergent profile repeatedly looked for confirmation. Cart feedback is only visible in a fixed footer.',fix:'Announce updates and show a clear “View bag” action beside the product.',status:'Accepted'},
{id:'A11Y-051',title:'Icon-only heart has no text context',severity:'Medium',category:'Accessibility',page:'Product grid',description:'The favorite control is announced inconsistently because its visual symbol changes without a stable accessible name.',fix:'Pair the icon with a stable aria-label and visible focus state.',status:'New'}
];

type TestRunApi={id:string;journeyName:string;version:string;status:string;personaCount:number;score:number;completion:number;startedAt:string;completedAt?:string};
type ReplayEvent={id:string;sequence:number;personaName:string;type:string;detail:string;offsetMs:number;screenshotUrl:string};
type ComparisonApi={before:{name:string;score:number;completion:number;findingsCount:number};after:{name:string;score:number;completion:number;findingsCount:number};delta:{score:number;completion:number;findings:number};changes:Array<{externalId:string;state:string;title:string}>};
type ChatMessage={role:'agent'|'user';text:string};

function App(){
 const [tab,setTab]=useState('Overview'); const [modal,setModal]=useState(false); const [running,setRunning]=useState(false); const [selected,setSelected]=useState<Finding>(findings[0]); const [backend,setBackend]=useState<'Live'|'Demo'>('Demo');
 const [items,setItems]=useState<TestRunApi[]>([]); const [apiFindings,setApiFindings]=useState<Finding[]>([]); const [personas,setPersonas]=useState<Array<{id:string;name:string;role:string;traits:string;emoji:string}>>([]); const [replay,setReplay]=useState<ReplayEvent[]>([]); const [comparison,setComparison]=useState<ComparisonApi|null>(null); const [loading,setLoading]=useState(false); const [error,setError]=useState('');
 const [replayIndex,setReplayIndex]=useState(0); const [replayPlaying,setReplayPlaying]=useState(false); const [replaySpeed,setReplaySpeed]=useState(1); const [personaFilter,setPersonaFilter]=useState('All');
 const [heatmap,setHeatmap]=useState<Array<{persona:string;abandonmentRisk:string;frictionEvents:number;timeline:any[]}>>([]);
 const [activeRunId,setActiveRunId]=useState<string>('');
 const [chatOpen,setChatOpen]=useState(false); const [chatDraft,setChatDraft]=useState(''); const [chatLoading,setChatLoading]=useState(false);
 const [chatMessages,setChatMessages]=useState<ChatMessage[]>([{role:'agent',text:'Hi, I’m the PersonaUX agent. Ask me about findings, personas, replay events, version changes, or how to run a test.'}]);
 const shownFindings=apiFindings.length?apiFindings:findings;

 useEffect(()=>{
  const load=async()=>{
   setLoading(true);setError('');
   try{
    const health=await fetch('http://localhost:5200/api/health');setBackend(health.ok?'Live':'Demo');
    if(!health.ok)return;
    const [runsRes,findingsRes,personasRes,compareRes]=await Promise.all([fetch('http://localhost:5200/api/runs'),fetch('http://localhost:5200/api/runs/6c4d9e0a-2f5b-4d30-9a2a-100000000001/findings'),fetch('http://localhost:5200/api/personas'),fetch('http://localhost:5200/api/compare')]);
    if(runsRes.ok)setItems(await runsRes.json());
    if(findingsRes.ok){const raw=await findingsRes.json();setApiFindings(raw.map((f:any)=>({id:f.id,title:f.title,severity:f.severity as Finding['severity'],category:f.category,page:f.page,description:f.description,fix:f.suggestedFix,status:f.status})))}
    if(personasRes.ok)setPersonas(await personasRes.json());
    if(compareRes.ok)setComparison(await compareRes.json());
    const replayRes=await fetch('http://localhost:5200/api/runs/6c4d9e0a-2f5b-4d30-9a2a-100000000001/replay');if(replayRes.ok)setReplay(await replayRes.json());
    const heatmapRes=await fetch('http://localhost:5200/api/runs/6c4d9e0a-2f5b-4d30-9a2a-100000000001/heatmap');if(heatmapRes.ok){const raw=await heatmapRes.json();setHeatmap(raw.heatmap||[])}
   }catch(e){setBackend('Demo');setError('API unavailable — showing demo-safe cached experience.')}
   finally{setLoading(false)}
  };load();
 },[]);

 const start=async()=>{
  setRunning(true);setModal(false);setError('');
  try{
   const res=await fetch('http://localhost:5200/api/runs',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({journey:'Purchase a running shoe',version:'3.2',personaCount:3})});
   if(!res.ok){setError('The test run could not be started.');return}
   const created=await res.json();const runId=created.id;setActiveRunId(runId);setItems(v=>[created,...v]);setTab('Test runs');
   let polls=0;
   const timer=window.setInterval(async()=>{
    polls+=1;
    try{
     const detailRes=await fetch(`http://localhost:5200/api/runs/${runId}`);
     if(detailRes.ok){const detail=await detailRes.json();setItems(v=>v.map(r=>r.id===runId?{...r,status:detail.status,score:detail.score,completion:detail.completion}:r));if(detail.status==='Completed'||detail.status==='Failed'||detail.status==='Cancelled'||polls>=40){window.clearInterval(timer);setRunning(false);}
     }
     const replayRes=await fetch(`http://localhost:5200/api/runs/${runId}/replay`);if(replayRes.ok)setReplay(await replayRes.json());
     const findingsRes=await fetch(`http://localhost:5200/api/runs/${runId}/findings`);if(findingsRes.ok){const raw=await findingsRes.json();setApiFindings(raw.map((f:any)=>({id:f.id,title:f.title,severity:f.severity as Finding['severity'],category:f.category,page:f.page,description:f.description,fix:f.suggestedFix,status:f.status})))}
     const heatmapRes=await fetch(`http://localhost:5200/api/runs/${runId}/heatmap`);if(heatmapRes.ok){const raw=await heatmapRes.json();setHeatmap(raw.heatmap||[])}
    }catch{setError('The agent status could not be refreshed.')}
   },1500);
  }catch{setError('API unavailable. No run was started.')}
 };
 const sendChat=async()=>{
  const question=chatDraft.trim();if(!question)return;
  setChatMessages(v=>[...v,{role:'user',text:question}]);setChatDraft('');setChatLoading(true);
  try{
   const res=await fetch('http://localhost:5200/api/chat',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({question,runId:activeRunId||null})});
   if(res.ok){const data=await res.json();setChatMessages(v=>[...v,{role:'agent',text:data.answer}])}
   else setChatMessages(v=>[...v,{role:'agent',text:'The chat endpoint is unavailable. I can still answer workspace questions from demo context.'}])
  }catch{
   const lower=question.toLowerCase();let answer='The highest-priority finding is UX-101: checkout email entry stalls assistive personas.';
   if(lower.includes('persona'))answer='Alex tests low-vision keyboard access, Sam tests ambiguity, and Priya tests first-time non-native English guidance.';
   if(lower.includes('replay'))answer='Replay includes persona events, elapsed time, screenshots, and timeline controls.';
   if(lower.includes('version')||lower.includes('compare'))answer='Version 3.2 improved the UX score from 64 to 72 and completion from 57% to 68%.';
   if(lower.includes('heatmap')||lower.includes('abandon'))answer='The heatmap highlights persona-specific hesitation and abandonment risk.';
   if(lower.includes('fix')||lower.includes('finding'))answer='Prioritize persistent checkout labels, inline validation, high contrast, and clear add-to-bag confirmation.';
   setChatMessages(v=>[...v,{role:'agent',text:answer}])
  }finally{setChatLoading(false)}
 };
 useEffect(()=>{
  if(!replayPlaying||replay.length===0)return;
  const timer=window.setInterval(()=>setReplayIndex(index=>{
   if(index>=replay.length-1){setReplayPlaying(false);return index}
   return index+1
  }),1200/replaySpeed);
  return ()=>window.clearInterval(timer);
 },[replayPlaying,replaySpeed,replay.length]);
 const filteredReplay=personaFilter==='All'?replay:replay.filter(event=>event.personaName===personaFilter);
 return <div className="app-shell"><aside><div className="logo"><div className="logo-mark"><Sparkles size={18}/></div><span>PersonaUX</span></div><nav><p>WORKSPACE</p>{[[LayoutDashboard,'Overview'],[Play,'Test runs'],[AlertTriangle,'Findings'],[Users,'Personas'],[Activity,'Replay'],[History,'Versions'],[CircleGauge,'Heatmap']].map(([Icon,label]:any)=><button key={label} className={tab===label?'active':''} onClick={()=>setTab(label as string)}><Icon size={17}/>{label}{label==='Findings'?<b>12</b>:null}</button>)}</nav><div className="sidebar-bottom"><button onClick={()=>setTab('Reports')}><FileBarChart size={17}/>Reports</button><button onClick={()=>setTab('Settings')}><Settings size={17}/>Settings</button><div className="user"><div>MO</div><span><b>Maya Ortiz</b><small>UX Lead</small></span></div></div></aside>
 <main><header className="topbar"><div><button className="back-btn" aria-label="Go back"><ArrowLeft size={16}/></button><span>Luma Market</span><ChevronDown size={14}/><b className="env">Production <i></i></b></div><div><span className={`api ${backend==='Live'?'live':''}`}><i></i>{backend==='Live'?'API connected':'Demo mode'}</span><button className="icon-btn" aria-label="View activity"><Activity size={18}/></button><button className="run-btn" onClick={()=>setModal(true)}>{running?<><RefreshCw className="spin" size={16}/> Running…</>:<><Play size={16}/> New test run</>}</button></div></header>
 <div className="content"><div className="title-row"><div><p className="breadcrumb">DASHBOARD / OVERVIEW</p><h1>Experience health</h1></div><div className="range">Last 30 days <ChevronDown size={14}/></div></div>
 {loading&&<div className="api-state" role="status">Loading live workspace data…</div>}
 {error&&<div className="api-state error" role="alert">{error}</div>}
 {running&&activeRunId&&<div className="api-state" role="status">AI UX Agent running · {activeRunId} · launching three isolated Playwright personas…</div>}
 {tab==='Findings'?<div className="findings-page"><div className="section-title"><h2>Prioritized findings</h2><button onClick={()=>window.open('http://localhost:5200/api/runs/6c4d9e0a-2f5b-4d30-9a2a-100000000001/export','_blank')}>Export JSON</button></div><div className="finding-layout">{shownFindings.map(f=><article key={f.id} onClick={()=>setSelected(f)} className={selected.id===f.id?'selected':''}><div><span className={`severity ${f.severity.toLowerCase()}`}>{f.severity}</span><small>{f.category}</small></div><h3>{f.title}</h3><p>{f.page}</p><button className="add" onClick={async(e)=>{e.stopPropagation();try{await fetch(`http://localhost:5200/api/findings/${f.id}/status`,{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({status:'In Review'})});setApiFindings(v=>v.map(x=>x.id===f.id?{...x,status:'In Review'}:x))}catch{setError('Could not update the finding review state.')}}}>Move to In Review</button></article>)}</div></div>:tab==='Test runs'?<div className="findings-page"><div className="section-title"><h2>Test runs</h2><button onClick={()=>setModal(true)}>New run</button></div>{loading?<p role="status">Loading runs…</p>:items.length?items.map(r=><div className="finding-row" key={r.id}><span className="severity medium">{r.status}</span><div><b>{r.journeyName}</b><p>Version {r.version} · {r.personaCount} personas · {r.completion}% completion</p></div><strong>{r.score}/100</strong></div>):<p role="status">No test runs yet.</p>}</div>:tab==='Replay'?<div className="findings-page"><div className="section-title"><h2>Journey replay</h2><select aria-label="Filter replay persona" value={personaFilter} onChange={e=>{setPersonaFilter(e.target.value);setReplayIndex(0)}}><option>All</option>{Array.from(new Set(replay.map(e=>e.personaName))).map(name=><option key={name}>{name}</option>)}</select></div><section className="panel replay-panel"><div className="replay-stage" aria-live="polite">{replay[replayIndex]?.screenshotUrl&&<img className="replay-image" src={`http://localhost:5200${replay[replayIndex].screenshotUrl}`} alt={`${replay[replayIndex].personaName} journey screenshot: ${replay[replayIndex].detail}`}/>}<p>{replay[replayIndex]?.personaName||'Persona'} · {replay[replayIndex]?.type||'Waiting'}</p><h3>{replay[replayIndex]?.detail||'No replay events available'}</h3><small>{replay[replayIndex]?`${Math.round(replay[replayIndex].offsetMs/1000)} seconds elapsed`:'Start a test run to generate evidence'}</small></div><div className="replay-controls"><button aria-label={replayPlaying?'Pause replay':'Play replay'} onClick={()=>setReplayPlaying(v=>!v)}>{replayPlaying?'Pause':'Play'}</button><button aria-label="Previous replay event" onClick={()=>setReplayIndex(v=>Math.max(0,v-1))}>Previous</button><input aria-label="Replay timeline position" type="range" min="0" max={Math.max(0,replay.length-1)} value={replayIndex} onChange={e=>setReplayIndex(Number(e.target.value))}/><button aria-label="Next replay event" onClick={()=>setReplayIndex(v=>Math.min(replay.length-1,v+1))}>Next</button><select aria-label="Replay speed" value={replaySpeed} onChange={e=>setReplaySpeed(Number(e.target.value))}><option value="1">1×</option><option value="2">2×</option><option value="0.5">0.5×</option></select></div></section></div>
 :tab==='Heatmap'?<div className="findings-page"><div className="section-title"><h2>Journey abandonment heatmap</h2></div><div className="persona-grid">{heatmap.length?heatmap.map(item=><section className="persona-card" key={item.persona}><div>{item.persona==='Alex'?'♿':item.persona==='Sam'?'🧠':'🌍'}</div><h3>{item.persona}</h3><b>{item.abandonmentRisk} friction risk</b><p>{item.frictionEvents} high-friction events</p><div className={`heat heat-${item.abandonmentRisk.toLowerCase()}`} aria-label={`${item.persona} abandonment risk: ${item.abandonmentRisk}`}></div></section>):<p role="status">No heatmap evidence available yet.</p>}</div></div>:tab==='Versions'?<div className="findings-page"><div className="section-title"><h2>Version comparison</h2></div>{comparison?<div className="grid-row"><section className="panel"><div className="panel-head"><h2>{comparison.before.name} → {comparison.after.name}</h2></div><div className="score-body"><Health label="UX score" value={comparison.after.score}/><Health label="Completion" value={comparison.after.completion}/></div></section><section className="panel"><div className="panel-head"><h2>Changes</h2></div>{comparison.changes.map(c=><div className="finding-row" key={c.externalId}><span className="severity medium">{c.state}</span><div><b>{c.title}</b></div></div>)}</section></div>:<p role="status">Loading comparison…</p>}</div>:tab==='Reports'?<div className="findings-page"><div className="section-title"><h2>Executive reports</h2></div><section className="panel finding-row"><div><b>UX Executive Report — v3.2</b><p>UX health, accessibility, findings, remediation, and provenance.</p></div><button onClick={()=>window.open('http://localhost:5200/api/runs/6c4d9e0a-2f5b-4d30-9a2a-100000000001/report','_blank')}>Open report</button><button onClick={()=>window.open('http://localhost:5200/api/runs/6c4d9e0a-2f5b-4d30-9a2a-100000000001/jira','_blank')}>Export Jira payload</button></section></div>:tab==='Personas'?<div className="personas-page"><h2>Persona intelligence</h2><div className="persona-grid">{(personas.length?personas.map(p=>({emoji:p.emoji,name:p.name,role:p.role,traits:p.traits})):[{emoji:'♿',name:'Alex',role:'Keyboard + screen reader',traits:'Low vision · Patient'}]).map(p=><Persona key={p.name} emoji={p.emoji} name={p.name} role={p.role} traits={p.traits}/>)}</div></div>:<>
 <section className="metrics"><Metric icon={<AlertTriangle/>} label="Open findings" value="12" change="−4 this week" tone="amber"/><Metric icon={<CircleGauge/>} label="UX health score" value="72" change="+8 vs v3.1" tone="purple"/><Metric icon={<Accessibility/>} label="Accessibility" value="3 issues" change="2 WCAG A violations" tone="blue"/><Metric icon={<ShieldCheck/>} label="Journey completion" value="68%" change="+11% with fast lane" tone="green"/></section>
 <section className="grid-row"><div className="panel score-panel"><div className="panel-head"><div><p>UX HEALTH SCORE</p><h2>Version 3.2 <span>Live</span></h2></div><button><History size={15}/>Compare</button></div><div className="score-body"><div className="radial"><div><strong>72</strong><small>/100</small></div></div><div className="bars"><Health label="Behavioral confidence" value={78} /><Health label="Accessibility" value={64} /><Health label="Journey success" value={68} /><Health label="Trust & clarity" value={81} /></div></div></div>
 <div className="panel run-panel"><div className="panel-head"><div><p>LATEST TEST RUN</p><h2>{running?'Running…':'Completed 18 min ago'}</h2></div><span className="status"><i></i>{running?'In progress':'Complete'}</span></div><div className="journey"><div className="journey-icon">S</div><div><b>Purchase a running shoe</b><p>5 personas · 11 steps</p></div><strong>68%</strong></div><div className="journey-progress"><i style={{width:running?'42%':'68%'}}></i></div><div className="run-stats"><span><b>5</b><small>Personas</small></span><span><b>4m 12s</b><small>Duration</small></span><span><b>12</b><small>Findings</small></span></div></div></section>
 <section className="panel findings-panel"><div className="panel-head"><div><p>AI-PRIORITIZED</p><h2>Top findings</h2></div><button onClick={()=>setTab('Findings')}>View all <ArrowRight size={14}/></button></div>{shownFindings.slice(0,3).map(f=><div className="finding-row" key={f.id} onClick={()=>{setTab('Findings');setSelected(f)}}><span className={`severity ${f.severity.toLowerCase()}`}>{f.severity}</span><div><b>{f.title}</b><p>{f.category} · {f.page}</p></div><span className="finding-id">{f.id}</span><ArrowRight size={15}/></div>)}</section>
 </>}</div></main>
 {modal&&<div className="overlay"><div className="modal"><button className="close" onClick={()=>setModal(false)}><X size={18}/></button><p className="breadcrumb">CONFIGURE TEST</p><h2>Start a new UX run</h2><label>Target journey<select><option>Purchase a running shoe</option><option>Create an account</option><option>Update delivery address</option></select></label><label>Personas<div className="persona-options"><button className="chosen">♿ Alex</button><button className="chosen">🧠 Sam</button><button>🌍 Priya</button><button>⚡ Jordan</button></div></label><label>Environment<select><option>Production — v3.2</option><option>Staging — v3.3</option></select></label><button className="start" onClick={start}><Sparkles size={16}/>Generate & run with AI</button></div></div>}
 {chatOpen&&<section className="chat-panel" role="dialog" aria-label="PersonaUX AI chat agent" aria-modal="false"><header className="chat-header"><div className="chat-agent-icon"><Bot size={18}/></div><div><b>PersonaUX Agent</b><small><i></i> Demo AI assistant</small></div><button aria-label="Close chat" onClick={()=>setChatOpen(false)}><X size={16}/></button></header><div className="chat-messages" aria-live="polite">{chatMessages.map((message,index)=><div key={index} className={`chat-message ${message.role}`}><b>{message.role==='agent'?'Agent':'You'}</b><p>{message.text}</p></div>)}{chatLoading&&<div className="chat-message agent"><b>Agent</b><p>Analyzing workspace context…</p></div>}</div><div className="chat-suggestions"><button onClick={()=>setChatDraft('What is the top finding?')}>Top finding</button><button onClick={()=>setChatDraft('Which personas were tested?')}>Personas</button><button onClick={()=>setChatDraft('Compare the app versions')}>Version comparison</button></div><form className="chat-compose" onSubmit={e=>{e.preventDefault();sendChat()}}><label className="sr-only" htmlFor="persona-chat-input">Ask the PersonaUX agent</label><input id="persona-chat-input" value={chatDraft} onChange={e=>setChatDraft(e.target.value)} placeholder="Ask about findings, replay, personas…"/><button type="submit" aria-label="Send message" disabled={!chatDraft.trim()||chatLoading}><Send size={16}/></button></form></section>}
 <button className="chat-launcher" aria-label={chatOpen?'Close PersonaUX chat agent':'Open PersonaUX chat agent'} onClick={()=>setChatOpen(v=>!v)}><MessageCircle size={21}/>{!chatOpen&&<span>Ask Agent</span>}</button>
 </div>
}
function Metric({icon,label,value,change,tone}:{icon:React.ReactNode,label:string,value:string,change:string,tone:string}){return <div className="metric"><div className={`metric-icon ${tone}`}>{icon}</div><div><p>{label}</p><h3>{value}</h3><small>{change}</small></div></div>}
export function Health({label,value}:{label:string,value:number}){return <div className="health"><div><span>{label}</span><b>{value}</b></div><div className="health-track"><i style={{width:`${value}%`}}></i></div></div>}
export function Persona({emoji,name,role,traits}:{emoji:string,name:string,role:string,traits:string}){return <div className="persona-card"><div>{emoji}</div><h3>{name}</h3><b>{role}</b><p>{traits}</p><button>Configure</button></div>}
const rootElement=document.getElementById('root');
if(rootElement) createRoot(rootElement).render(<React.StrictMode><App/></React.StrictMode>)
