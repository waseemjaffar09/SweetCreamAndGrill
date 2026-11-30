// Isolated browser prerequisite check. No credentials, account names, cookies or API bodies are recorded.
const fs=require('node:fs'),path=require('node:path'),{spawn}=require('node:child_process'),rl=require('node:readline');
const role=process.argv[2];if(!['admin','customer'].includes(role))throw Error('Choose an isolated browser role');
const dir=path.resolve('artifacts/e2e/screenshots/phase-05');fs.mkdirSync(dir,{recursive:true});
const spec=JSON.parse(fs.readFileSync('.mcp.json','utf8')).servers.playwright;if(!spec.args.includes('--isolated'))throw Error('Isolated context required');
const proc=spawn(process.env.ComSpec,['/d','/c',[spec.command,...spec.args,'--ignore-https-errors','--allowed-origins','https://localhost:4200'].join(' ')],{stdio:['pipe','pipe','ignore']});let id=0;const awaiting=new Map();rl.createInterface({input:proc.stdout}).on('line',line=>{try{const m=JSON.parse(line);awaiting.get(m.id)?.(m);awaiting.delete(m.id)}catch{}});function send(m){proc.stdin.write(JSON.stringify({jsonrpc:'2.0',...m})+'\n')}async function rpc(method,params){const i=++id,p=new Promise(r=>awaiting.set(i,r));send({id:i,method,params});const m=await p;if(m.error)throw Error('MCP request failed');return m.result}async function tool(name,args){const r=await rpc('tools/call',{name,arguments:args});if(r.isError)throw Error('Browser prerequisite check unavailable');return r.content[0]?.text.split('### Ran')[0]}
(async()=>{
  await rpc('initialize',{protocolVersion:'2025-03-26',capabilities:{},clientInfo:{name:'phase-05',version:'1'}});
  send({method:'notifications/initialized'});
  const names=(await rpc('tools/list',{})).tools.map(t=>t.name);
  const run=names.includes('browser_run_code')?'browser_run_code':'browser_run_code_unsafe';
  const evaluate=async code=>JSON.parse((await tool(run,{code})).replace(/^### Result\s*/,''));
  const origin='https://localhost:4200';
  await tool('browser_navigate',{url:origin+(role==='admin'?'/admin/dashboard':'/menu')});
  if(process.argv[3]==='visual'){
    if(role==='admin'){
      console.log('Waiting for private operator sign-in if required.');
      let ok=false;for(let i=0;i<150&&!ok;i++){ok=await evaluate(`async page=>new URL(page.url()).pathname==='/admin/dashboard' && await page.locator('scg-admin-heading').first().isVisible()`);if(!ok)await new Promise(r=>setTimeout(r,2000));}
      if(!ok)throw Error('Operator dashboard not reached');
    }
    await require('../phase-09/audit.cjs')(evaluate,role);return;
  }
  let evidence;
  if(role==='admin'){
    await evaluate(`async page=>{await page.locator('input[type=password], scg-admin-heading').first().waitFor({timeout:15000});return true}`);
    const status=()=>evaluate(`async page=>({path:new URL(page.url()).pathname,login:await page.locator('input[type=password]').count()!==0})`);
    let state=await status();
    if(state.login){
      await evaluate(`async page=>{await page.screenshot({path:${JSON.stringify(path.join(dir,'admin-sign-in-required.png'))},mask:[page.locator('input')]});return true}`);
      console.log('Isolated admin browser awaiting owner sign-in.');
      const until=Date.now()+Number(process.env.SCG_QA_WAIT_MS||120000);
      while(Date.now()<until&&(state.login||state.path!=='/admin/dashboard')){await new Promise(r=>setTimeout(r,2000));state=await status()}
    }
    evidence={role,...state}; console.log(JSON.stringify(evidence));
    if(!state.login&&state.path==='/admin/dashboard'){
      if(process.argv[3]==='full' && process.env.SCG_QA_LOCALDB_VERIFIED==='1'){
        await require('./full-run.cjs')(evaluate,dir,path.join(__dirname,`full-${Date.now()}.json`));
        return;
      }
      if(process.argv[3]==='catalogue' && process.env.SCG_QA_LOCALDB_VERIFIED==='1'){
        await require('./catalogue-run.cjs')(evaluate,dir,path.join(__dirname,`catalogue-${Date.now()}.json`));
        return;
      }
      evidence.modules=[];
      for(const module of ['menus','categories','products','modifiers','allergens','promotions']){
        const url=origin+'/admin/'+module;
        try {
          const observation=await evaluate(`async page=>{const statuses=[];const record=r=>{const u=new URL(r.url());if(u.origin===${JSON.stringify(origin)}&&u.pathname.startsWith('/api/'))statuses.push(r.status())};page.on('response',record);try{const inspect=async()=>{await page.locator('h1').first().waitFor({timeout:15000});return {path:new URL(page.url()).pathname,heading:await page.locator('h1').first().innerText(),rows:await page.locator('tbody tr').count(),placeholder:await page.getByText('Coming Soon',{exact:true}).isVisible()}};await page.goto(${JSON.stringify(url)});const direct=await inspect();await page.reload();const refreshed=await inspect();return {direct,refreshed,statuses}}finally{page.off('response',record)}}`);
          evidence.modules.push({module,...observation});
        }catch{evidence.modules.push({module,error:'Navigation observation unavailable'})}
        fs.writeFileSync(path.join(__dirname,'admin-navigation.json'),JSON.stringify(evidence,null,2));
      }
    }
  }else{
    const prefix=process.env.SCG_QA_PUBLIC_PREFIX;
    if(prefix && /^QA-E2E-\d+$/.test(prefix)){
      const sample=await evaluate(`async page=>{const p=${JSON.stringify(prefix)},menu=page.getByRole('button',{name:p+'-Menu',exact:true});await page.locator('scg-product-card').first().waitFor();if(!await menu.count())return {menuButton:false,menuText:await page.getByText(p+'-Menu',{exact:true}).count()};await menu.click();const card=page.locator('scg-product-card').filter({hasText:p+'-Burger'});await card.first().waitFor({timeout:8000});await card.first().screenshot({path:${JSON.stringify(path.join(dir,prefix+'-public-product.png'))}});return {menuButton:true,productCards:await card.count(),price899:await card.getByText(/£8\\.99/).count(),price699:await card.getByText(/£6\\.99/).count(),soldOut:await card.getByText(/sold out/i).count()}}`);
      fs.writeFileSync(path.join(__dirname,prefix+'-public.json'),JSON.stringify(sample,null,2));return;
    }
    evidence=await evaluate(`async page=>{await page.locator('scg-product-card').first().waitFor();await page.screenshot({path:${JSON.stringify(path.join(dir,'public-menu-baseline.png'))}});return {role:'public customer website',path:new URL(page.url()).pathname,visibleCards:await page.locator('scg-product-card').count(),status:await page.locator('.service-status').innerText(),managedPhotos:await page.locator('img[src*="/api/media/"]').evaluateAll(es=>es.filter(e=>e.complete&&e.naturalWidth).length)}}`);
  }
  fs.writeFileSync(path.join(__dirname,role+'-preflight.json'),JSON.stringify(evidence,null,2));
})().catch(e=>{console.error('No usable browser evidence: '+e.message);process.exitCode=1}).finally(async()=>{try{await tool('browser_close',{})}finally{proc.stdin.end()}});
