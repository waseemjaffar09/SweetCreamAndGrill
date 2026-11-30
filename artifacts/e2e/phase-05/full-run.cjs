const fs=require('node:fs'),path=require('node:path');
module.exports=async function(evaluate,dir,out){
  const prefix=`QA-E2E-${Date.now()}`, n=k=>`${prefix}-${k}`;
  const cases={}, resources=[], report={prefix,cases,resources,cleanup:[]};
  const save=()=>fs.writeFileSync(out,JSON.stringify(report,null,2));
  for(let id=58;id<=85;id++)cases[id]={status:'Not Executed',observations:[]}; save();
  let current;
  const obs=v=>{current.observations.push(v);save()};
  async function action(op,a={}){
    const v=await evaluate(`async page=>(${browser.toString()})(page,${JSON.stringify({op,...a})})`);
    obs({op,...v});if(!v.ok)throw Error(v.stage);return v;
  }
  async function tc(id,fn){current=cases[id];try{await fn();current.status='Blocked';current.remaining='Partial evidence only; not all acceptance assertions verified.'}catch(e){current.status='Blocked';current.remaining=e.message}save()}
  const need=(r)=>{if(!resources.some(x=>x.key===r&&x.created))throw Error(`Requires confirmed QA ${r}`)};
  const go=module=>action('go',{module});
  async function create(module,key,button,fields,extra={}){await go(module);const name=fields.name||fields.code;const res={module,key,name,button,...extra,created:false};resources.push(res);save();await action('add',{button});const v=await action('save',{fields,method:'POST'});res.created=true;res.id=v.id;save();return res}
  const row=(name,verb)=>action('row',{name,verb});
  const edit=(name,fields)=>row(name,'edit').then(()=>action('save',{fields,method:'PUT'}));
  const menu=n('Menu'),cat=n('Category'),sub=n('Sub'),product=n('Burger'),group=n('Group'),offer=n('Offer'),code=n('Coupon');
  const standard=name=>({name,slug:name.toLowerCase(),displayOrder:'9500',description:'Temporary QA fixture'});
  async function productPage(){need('product');await go('products');await action('search',{value:product});await row(product,'edit');}
  async function groupOptions(){need('group');await go('modifiers');await action('search',{value:group});await row(group,'Manage options')}
  try{
    await tc(58,async()=>{for(const module of ['menus','categories','products','modifiers','allergens','promotions'])try{await go(module);await action('screen',{file:path.join(dir,`${prefix}-${module}.png`)})}catch{} });
    await tc(59,async()=>{await go('menus');await action('add',{button:'Add Menu'});await action('invalid');const r={key:'menu',module:'menus',name:menu,created:false};resources.push(r);save();const v=await action('save',{fields:standard(menu),method:'POST'});r.created=true;r.id=v.id;save();await action('visible',{name:menu})});
    await tc(60,async()=>{need('menu');await go('menus');await edit(menu,{description:'Verified QA menu edit',displayOrder:'9501'});await action('reload',{name:menu,text:'Verified QA menu edit'})});
    await tc(61,async()=>{need('menu');await go('menus');await row(menu,'Deactivate');await row(menu,'Activate')});
    await tc(62,async()=>{need('menu');await create('categories','category','Add Category',{...standard(cat),menuId:{label:menu}});await edit(cat,{description:'Edited QA category'})});
    await tc(63,async()=>{need('category');await create('categories','sub','Add Category',{...standard(sub),menuId:{label:menu},parentCategoryId:{label:cat}});await action('visible',{name:sub,text:cat})});
    await tc(64,async()=>{need('category');await go('products');await action('add',{button:'Add Product'});await action('add',{button:'Enter product details'});const r={key:'product',module:'products',name:product,created:false};resources.push(r);save();const v=await action('save',{fields:{...standard(product),categoryId:{label:cat},basePrice:'6.99'},method:'POST'});r.created=true;r.id=v.id;save()});
    await tc(65,async()=>{await productPage();await action('add',{button:'Edit product information and price'});await action('save',{fields:{description:'Edited QA burger',displayOrder:'9502'},method:'PUT'});await action('text',{text:'Edited QA burger'})});
    await tc(66,async()=>{await productPage();await action('add',{button:'Edit product information and price'});await action('save',{fields:{basePrice:'8.99'},method:'PUT'});await action('text',{text:'Stored base price: £8.99'})});
    for(const [id,key] of [[67,'first approved QA photo'],[68,'second approved QA photo'],[69,'multiple QA photos'],[70,'removable QA photo']])await tc(id,async()=>{await productPage();await action('tab',{label:'Images'});throw Error(`Requires ${key}; no approved local demo photo identified`)});
    await tc(71,async()=>{await productPage();await action('tab',{label:'Variants'});for(const [i,price] of ['6.99','9.99','12.99'].entries()){await action('add',{button:'Add Variant'});await action('save',{fields:{name:n('Size'+i),price,displayOrder:String(i),isDefault:i===0},method:'POST'})}});
    await tc(72,async()=>{await create('modifiers','group','Add Modifier Group',{name:group,selectionType:'1',minimumSelections:'1',maximumSelections:'1',displayOrder:'9500'});await action('search',{value:group});await edit(group,{description:'Edited QA group'})});
    await tc(73,async()=>{await groupOptions();for(const [i,price] of ['0','0.50'].entries()){await action('add',{button:'Add Option'});await action('save',{fields:{name:n('Option'+i),additionalPrice:price,displayOrder:String(i),isDefault:i===0},method:'POST'})}});
    await tc(74,async()=>{need('group');await productPage();await action('tab',{label:'Modifier assignments'});await action('add',{button:'Assign Group'});await action('save',{fields:{modifierGroupId:{label:group},displayOrder:'1'},method:'POST'})});
    await tc(75,async()=>{need('group');await go('modifiers');await action('search',{value:group});await row(group,'edit');await action('inspectBounds');});
    await tc(76,async()=>{need('product');await go('products');await action('search',{value:product});await row(product,'Mark sold out');await action('visible',{name:product,text:'Sold out'});await row(product,'Mark available')});
    await tc(77,async()=>{need('product');await go('products');await action('search',{value:product});await row(product,'Feature');await action('visible',{name:product,text:'Featured'});await row(product,'Unfeature')});
    await tc(78,async()=>{await go('allergens');await productPage();await action('tab',{label:'Allergens'});await action('add',{button:'Manage contains / may contain'});await action('text',{text:'No assignment means not supplied'});await action('cancel')});
    await tc(79,async()=>{const d=new Date();d.setUTCHours(0,0,0,0);await create('promotions','offer','Add Promotion',{name:offer,offerType:'1',discountType:'1',discountValue:'5',minimumOrderAmount:'10',startsAtUtc:d.toISOString().slice(0,19),isAutomatic:false,isPublic:false});await create('promotions','coupon','Add Coupon',{offerId:{label:offer},code,maximumUsageCount:'2'})});
    await tc(80,async()=>{need('coupon');throw Error('Requires independent populated QA customer basket with confirmed pricing and fulfillment')});
    await tc(81,async()=>{need('category');need('sub');await go('categories');await action('visible',{name:cat});await action('visible',{name:sub});throw Error('Need QA siblings rather than changing the order of business records')});
    await tc(82,async()=>{for(const module of ['menus','categories','products','modifiers','allergens','promotions'])try{await go(module);await action('filters',{value:n('Absent')})}catch{} });
    await tc(84,async()=>{need('product');need('group');throw Error('Requires confirmed QA image, customer customization and basket; admin data alone is insufficient')});
    await tc(85,async()=>{for(const module of ['menus','categories','products','modifiers','allergens','promotions'])try{await go(module);await action('sizes',{files:dir,stem:prefix+'-'+module});}catch{} });
  }finally{
    await tc(83,async()=>{for(const r of resources.slice().reverse()){try{await go(r.module);await action('cleanup',{name:r.name,product:r.key==='product',coupon:r.key==='coupon'});report.cleanup.push({name:r.name,verified:true})}catch{report.cleanup.push({name:r.name,verified:false})}save()}});
  }
};

async function browser(page,a){
  let stage=a.op;const net=[];const log=r=>{const url=r.url().split('?')[0];if(url.startsWith('https://localhost:4200/api/v1/admin/'))net.push({method:r.request().method(),path:url.slice('https://localhost:4200'.length),status:r.status()})};page.on('response',log);
  try{
    const opts={timeout:5000},list=page.locator('scg-catalogue-list').first(),dialog=page.getByRole('dialog').last(),btn=(scope,name)=>scope.getByRole('button',{name,exact:true});
    const row=name=>page.locator('tbody tr').filter({has:page.getByRole('button',{name:'Edit '+name,exact:true})});
    const search=async(scope,value)=>{await scope.locator('input[formcontrolname=search]').fill(value,opts);await page.waitForTimeout(500);await scope.locator('table').first().waitFor(opts)};
    if(a.op==='go'){if(!/^https:\/\/localhost:4200\/admin\//.test(page.url()))throw Error();if(await dialog.isVisible()){const cancel=btn(dialog,'Cancel');if(await cancel.isVisible())await cancel.click(opts);const discard=page.getByRole('button',{name:/^discard changes$/i});if(await discard.isVisible())await discard.click(opts)}
      const target='/admin/'+a.module;if(page.url().split('?')[0]!=='https://localhost:4200'+target){const link=page.locator(`a[href="${target}"]:visible`).first();if(await link.count())await link.click(opts);else await page.goto('https://localhost:4200'+target);}
      await page.waitForURL('https://localhost:4200'+target,opts);const headings={menus:'Menus',categories:'Categories',products:'Products',modifiers:'Modifier groups',allergens:'Allergen references',promotions:'Promotions'};await page.getByRole('heading',{name:headings[a.module],exact:true,level:1}).waitFor(opts);await list.locator('table').waitFor(opts);return {ok:true,rows:await list.locator('tbody th[scope=row]').count(),net};}
    if(a.op==='screen'){await list.screenshot({path:a.file});return {ok:true,file:a.file}}
    if(a.op==='search')await search(list,a.value);
    if(a.op==='add')await btn(page,a.button).click(opts);
    if(a.op==='cancel')await btn(dialog,'Cancel').click(opts);
    if(a.op==='tab')await page.getByRole('tab',{name:a.label,exact:true}).click(opts);
    if(a.op==='invalid'){await btn(dialog,'Save changes').click(opts);await dialog.getByText('Check name.',{exact:true}).waitFor(opts)}
    if(a.op==='save'){const labels={name:'Name',slug:'Slug',displayOrder:'Display order',description:'Description',menuId:'Menu',parentCategoryId:'Parent',categoryId:'Category',basePrice:'Base price',price:'Complete selling price',isDefault:'Default selection',selectionType:'Selection type',minimumSelections:'Minimum selections',maximumSelections:'Maximum selections',additionalPrice:'Supplement per unit',modifierGroupId:'Shared modifier group',offerType:'Scope',discountType:'Discount type',discountValue:'Discount value',minimumOrderAmount:'Minimum order',startsAtUtc:'Starts',isAutomatic:'Automatic',isPublic:'Public',offerId:'Offer',code:'Coupon code',maximumUsageCount:'Maximum uses'};for(const [key,value] of Object.entries(a.fields)){stage='field:'+key;const el=dialog.getByLabel(new RegExp('^'+labels[key]+'(?:\\s|$|\\()','i'));await el.waitFor(opts);if(typeof value==='boolean')await el.setChecked(value,opts);else if(await el.evaluate(e=>e.tagName)==='SELECT')await el.selectOption(value,opts);else await el.fill(value,opts)}stage='submit';const response=page.waitForResponse(r=>r.request().method()===a.method&&r.url().startsWith('https://localhost:4200/api/v1/admin/'),{timeout:8000}).catch(()=>null);await btn(dialog,'Save changes').click(opts);const r=await response;if(!r||!r.ok())return {ok:false,stage:r?'write rejected':'no matching write response',net};const b=await r.json().catch(()=>null),id=typeof b==='string'?b:b?.id;await dialog.waitFor({state:'hidden',timeout:5000});return {ok:true,status:r.status(),id:typeof id==='string'&&/^[\da-f-]{36}$/i.test(id)?id:null,net}}
    if(a.op==='row'||a.op==='cleanup'){if(!a.name.startsWith('QA-E2E-'))throw Error();const scope=a.coupon?page.locator('scg-catalogue-list').last():list;if(a.op==='cleanup')await search(scope,a.name);const rr=row(a.name);await rr.waitFor(opts);if(a.op==='cleanup'&&await rr.getByText('Inactive',{exact:true}).count())return {ok:true,inactive:true};if(a.verb==='edit')await btn(rr,'Edit '+a.name).click(opts);else{await btn(rr,'More actions for '+a.name).click(opts);const verb=a.verb||(a.product?'Archive':'Deactivate');await page.getByRole('menuitem',{name:verb,exact:true}).click(opts);if(verb!=='Manage options'){await dialog.waitFor(opts);const buttons=dialog.getByRole('button');await buttons.last().click(opts);await dialog.waitFor({state:'hidden',timeout:5000});if(a.op==='cleanup'){if(a.product)await rr.waitFor({state:'hidden',timeout:5000});else await rr.getByText('Inactive',{exact:true}).waitFor(opts)}}}}
    if(a.op==='text')await page.getByText(a.text,{exact:false}).first().waitFor(opts);
    if(a.op==='visible'||a.op==='reload'){if(a.op==='reload')await page.reload();await row(a.name).waitFor(opts);if(a.text)await row(a.name).getByText(a.text,{exact:false}).first().waitFor(opts)}
    if(a.op==='inspectBounds'){const min=dialog.locator('[formcontrolname=minimumSelections]'),max=dialog.locator('[formcontrolname=maximumSelections]');const values=[await min.inputValue(),await max.inputValue()];await btn(dialog,'Cancel').click(opts);return {ok:true,values}}
    if(a.op==='filters'){const pager=list.locator('.pager');let paged=false;if(await pager.count()){const next=btn(pager,'Next');if(await next.isEnabled()){await next.click(opts);await list.locator('.pager').getByText(/Page 2 of/).waitFor(opts);paged=true;await btn(pager,'Previous').click(opts)}}await search(list,a.value);await list.getByText('No matching records.',{exact:false}).waitFor(opts);await list.locator('[formcontrolname=isActive]').selectOption('false');await btn(list,'Reset filters').click(opts);await btn(list,'Refresh').click(opts);await list.locator('table').waitFor(opts);return {ok:true,noMatch:true,paged,net}}
    if(a.op==='sizes'){const sizes=[];try{for(const [w,h] of [[1920,1080],[1440,900],[1024,768],[768,1024],[390,844],[375,812]]){await page.setViewportSize({width:w,height:h});const overflow=await page.evaluate(()=>document.documentElement.scrollWidth>window.innerWidth);sizes.push({w,h,overflow});if(w===390)await list.screenshot({path:a.files+'/'+a.stem+'-mobile.png'})}}finally{await page.setViewportSize({width:1440,height:900})}return {ok:true,sizes}}
    return {ok:true,net};
  }catch{return {ok:false,stage,net}}finally{page.off('response',log)}
}
