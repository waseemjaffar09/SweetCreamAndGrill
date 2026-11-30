import {Component,afterNextRender,computed,signal} from '@angular/core';
import {FormControl,ReactiveFormsModule} from '@angular/forms';
import {MatMenuModule} from '@angular/material/menu';
import {LucideMapPin,LucideLayers,LucideTruck,LucideRefreshCw,LucidePlus,LucideEllipsis} from '@lucide/angular';
import {firstValueFrom} from 'rxjs';
import {Ops} from './shared';
import {AdminPageHeader,AdminStatusIndicator} from '../presentation';
import {ZoneEditor,Zone} from './zone-editor';
import {problem} from '../catalogue/api';
interface Pattern {id:string;postcodePattern:string;matchType:number;isActive:boolean}
interface Charge {id:string;chargeAmount:number;freeDeliveryThreshold:number|null;isActive:boolean}
interface Coverage {customerMessage:string;normalizedPostcode:string|null;isWithinDeliveryArea:boolean;isDeliveryCurrentlyAvailable:boolean;configuredDeliveryCharge:number|null;minimumOrderAmount:number;freeDeliveryThreshold:number|null;estimatedDeliveryMinutes:number|null}
interface Detail {z:Zone;patterns:Pattern[];charges:Charge[]}
@Component({imports:[ReactiveFormsModule,AdminPageHeader,AdminStatusIndicator,MatMenuModule,LucideMapPin,LucideLayers,LucideTruck,LucideRefreshCw,LucidePlus,LucideEllipsis],styleUrl:'./management.scss',templateUrl:'./zones.html'})
export class ZonesPage extends Ops {
 private path='admin/delivery-zones';readonly types=['Select type','Area','District','Sector','Full postcode'];readonly rows=signal<Zone[]>([]);readonly loaded=signal(false);readonly details=signal<Record<string,Detail|null>>({});readonly selected=signal<Detail|null>(null);readonly postcode=new FormControl('',{nonNullable:true});readonly result=signal<Coverage|null>(null);readonly checkError=signal('');readonly checking=signal(false);
 readonly activeCount=computed(()=>this.rows().filter(z=>z.isActive).length);readonly coverageCount=computed(()=>{const details=this.details();return this.loaded()&&this.rows().every(z=>details[z.id])?this.rows().reduce((n,z)=>n+details[z.id]!.patterns.length,0):null;});
 money(n:number|null|undefined){return n==null?'Not supplied':new Intl.NumberFormat('en-GB',{style:'currency',currency:'GBP'}).format(n);}current(d:Detail){return d.charges.find(c=>c.isActive);}
 constructor(){super();afterNextRender(()=>this.refresh());}refresh(){void this.run(()=>this.read());}
 private async read(){this.loaded.set(false);this.selected.set(null);this.result.set(null);this.details.set({});const rows=await this.get<Zone[]>(this.path);this.rows.set(rows);this.loaded.set(true);for(let i=0;i<rows.length&&this.active();i+=3){await Promise.all(rows.slice(i,i+3).map(async z=>{try{await this.detail(z);}catch{this.details.update(v=>({...v,[z.id]:null}));}}));}}
 private async detail(z:Zone){const base=this.path+'/'+z.id;const [patterns,charges]=await Promise.all([this.get<Pattern[]>(base+'/postcodes'),this.get<Charge[]>(base+'/charges')]);const d={z,patterns,charges};this.details.update(v=>({...v,[z.id]:d}));return d;}
 select(z:Zone){void this.run(()=>this.open(z));}async open(z:Zone){this.selected.set(null);this.selected.set(await this.detail(z));this.result.set(null);}
 zone(z?:Zone){void this.run(async()=>{if(await firstValueFrom(this.dialog.open(ZoneEditor,{width:'36rem',maxWidth:'95vw',disableClose:true,data:{zone:z,save:(v:unknown)=>this.write(z?'PUT':'POST',this.path+(z?'/'+z.id+'?revision='+encodeURIComponent(z.updatedAtUtc):''),v)}}).afterClosed()))await this.read();});}
 status(z:Zone){void this.run(async()=>{if(await this.confirm((z.isActive?'Deactivate':'Activate')+' zone?',z.name,{confirmLabel:z.isActive?'Deactivate Zone':'Activate Zone',severity:z.isActive?'warning':'normal',icon:z.isActive?'warning':'check'})){await this.guardSnapshot(this.path+'/'+z.id,z);await this.write('PATCH',this.path+'/'+z.id+'/status',{isActive:!z.isActive});await this.read();}});}
 pattern(p?:Pattern){const d=this.selected();if(!d)return;void this.run(async()=>{const path=this.path+'/'+d.z.id+'/postcodes';if(await this.edit({title:'Postcode coverage',fields:[{key:'matchType',label:'Match type',type:'select',choices:this.types,min:1,required:true},{key:'postcodePattern',label:'UK postcode or prefix',required:true,length:32},{key:'isActive',label:'Active',type:'checkbox'}],values:p?{...p}:{matchType:0,isActive:true},save:async v=>{await this.guardSnapshot(path,d.patterns);await this.write(p?'PUT':'POST',path+(p?'/'+p.id:''),v);}}))await this.open(d.z);});}
 drop(p:Pattern){const d=this.selected();if(d)void this.run(async()=>{if(await this.confirm('Remove coverage?',p.postcodePattern,{icon:'trash',severity:'danger'})){const path=this.path+'/'+d.z.id+'/postcodes';await this.guardSnapshot(path,d.patterns);await this.write('DELETE',path+'/'+p.id,null);await this.open(d.z);}});}
 charge(){const d=this.selected();if(!d)return;void this.run(async()=>{const path=this.path+'/'+d.z.id+'/charges';const c=this.current(d);if(await this.edit({title:'Save zone pricing',fields:[{key:'chargeAmount',label:'£ Delivery fee',required:true,type:'number',min:0,step:.01},{key:'freeDeliveryThreshold',label:'£ Free delivery threshold (optional)',type:'number',min:0,step:.01},{key:'isActive',label:'Active charge',type:'checkbox'}],values:c?{...c}:{isActive:true},save:async v=>{await this.guardSnapshot(path,d.charges);await this.write('PUT',path,v);}}))await this.open(d.z);});}
 preview(){void this.run(async()=>{this.result.set(null);this.checkError.set('');if(!this.postcode.value.trim()){this.checkError.set('Enter a UK postcode.');return;}this.checking.set(true);try{this.result.set(await this.write<Coverage>('POST','delivery/check-postcode',{postcode:this.postcode.value.trim()}));}catch(e){this.checkError.set(problem(e));}finally{this.checking.set(false);}});}
}
