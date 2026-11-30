// Executed inside the registered isolated Playwright session after private operator sign-in.
module.exports = async function catalogueRun(evaluate, dir, output) {
  const fs = require('node:fs');
  const path = require('node:path');
  const origin = 'https://localhost:4200';
  const stamp = Date.now();
  const name = `QA-E2E-Menu-${stamp}`;
  const evidence = { stamp, name, modules: [] };
  const store = () => fs.writeFileSync(output, JSON.stringify(evidence, null, 2));
  const run = (fn, arg) => evaluate(`async page=>(${fn.toString()})(page,${JSON.stringify(arg)})`);
  for (const module of ['menus','categories','products','modifiers','allergens','promotions']) {
    try {
      const entry = await run(async (page, { module, url, image }) => {
        const link = page.locator(`a[href="/admin/${module}"]:visible`).first();
        if (await link.count()) await link.click(); else await page.goto(url);
        const table = page.locator('scg-catalogue-list table').first();
        await table.waitFor({ timeout: 10000 });
        if (page.url().split('?')[0] !== url) throw Error('Wrong route');
        const list = page.locator('scg-catalogue-list').first();
        await list.screenshot({path:image});
        return { module, heading:await page.locator('h1').first().innerText(), rows:await table.locator('tbody th[scope=row]').count(), search:await list.locator('input[type=search]').count(), statusFilter:await list.locator('select[formcontrolname=isActive]').count(), edits:await list.getByRole('button',{name:/^Edit /}).count() };
      }, {module,url:origin+'/admin/'+module,image:path.join(dir,`${stamp}-${module}.png`)});
      evidence.modules.push(entry);
    } catch { evidence.modules.push({module, observed:false}); }
    store();
  }
  if (!evidence.modules.some(x => x.module==='menus' && x.search)) return;
  const record = (key,value) => { evidence[key]=value;store(); };
  try {
    await run(async page=>{await page.locator('a[href="/admin/menus"]:visible').first().click();await page.getByRole('button',{name:'Add Menu',exact:true}).click();await page.getByRole('button',{name:'Save changes'}).click();return true;});
    record('requiredFeedback',await run(async page=>await page.getByText('Check name.',{exact:true}).isVisible()));
    const created = await run(async (page,name)=>{
      const form=page.locator('#catalogue-fields');for(const [field,value] of Object.entries({name,slug:name.toLowerCase(),description:'Temporary phase 05 menu',displayOrder:'9500'}))await form.locator(`[formcontrolname=${field}]`).fill(value);
      const [resp]=await Promise.all([page.waitForResponse(r=>r.request().method()==='POST'&&new URL(r.url()).pathname==='/api/v1/admin/menus'),page.getByRole('button',{name:'Save changes'}).click()]);
      const body=resp.ok()?await resp.json().catch(()=>null):null;const id=typeof body==='string'?body:body?.id;return {status:resp.status(),id:typeof id==='string'&&/^[\da-f-]{36}$/i.test(id)?id:null};
    },name);record('create',created);if(created.status>=300)return;
    await run(async(page,name)=>{await page.getByRole('button',{name:'Edit '+name,exact:true}).click();const form=page.locator('#catalogue-fields');await form.locator('[formcontrolname=name]').fill(name+' Edited');await form.locator('[formcontrolname=description]').fill('Edited phase 05 menu');await form.locator('[formcontrolname=displayOrder]').fill('9501');await page.getByRole('button',{name:'Save changes'}).click();await page.getByRole('button',{name:'Edit '+name+' Edited',exact:true}).waitFor();return true;},name);
    record('persistedEdit',await run(async(page,name)=>{await page.reload();await page.getByRole('button',{name:'Edit '+name+' Edited',exact:true}).waitFor();const rows=page.locator('tbody tr').filter({hasText:name});return {count:await rows.count(),description:await rows.getByText('Edited phase 05 menu',{exact:true}).count(),position:await rows.getByText('Position 9501',{exact:true}).count()};},name));
  } catch {record('menuObservation','Menu workflow interrupted; inspect the saved create status and the unique name before retrying.');}
  finally {
    try {record('cleanup',await run(async(page,name)=>{const row=page.locator('tbody tr').filter({hasText:name});if(await row.count()!==1)return 'No unique row verified';if(await row.getByText('Inactive',{exact:true}).count())return 'Already inactive';await row.getByRole('button',{name:/^More actions/}).click();await page.getByRole('menuitem',{name:'Deactivate',exact:true}).click();await page.getByRole('dialog').getByRole('button',{name:'Deactivate Menu',exact:true}).click();await row.getByText('Inactive',{exact:true}).waitFor();return 'Inactive in portal';},name));}catch{record('cleanup','Not verified; inspect the uniquely named QA menu in the portal.');}
  }
};
