import {Component,effect,inject,signal} from '@angular/core';
import {toSignal} from '@angular/core/rxjs-interop';
import {FormControl,ReactiveFormsModule} from '@angular/forms';
import {MatDialog} from '@angular/material/dialog';
import {LucideStore,LucideTruck} from '@lucide/angular';
import {CartStore} from '../../../core/services/cart';
import {RestaurantContext} from '../../../core/services/restaurant';
import {FulfillmentIntent,PostcodeDialog} from '../menu/restaurant-info';

// Match wall-clock minutes on both sides of a clock change, independent of the browser zone.
function localTime(value:string,zone:string){const nominal=Date.parse(value+'Z');if(!Number.isFinite(nominal))return null;const format=new Intl.DateTimeFormat('sv-SE',{timeZone:zone,year:'numeric',month:'2-digit',day:'2-digit',hour:'2-digit',minute:'2-digit',hourCycle:'h23'});const stamp=(ms:number)=>format.format(ms).replace(' ','T');const offsets=new Set([-86400000,0,86400000].map(d=>Date.parse(stamp(nominal+d)+'Z')-(nominal+d)));const valid=[...offsets].map(o=>nominal-o).filter(t=>stamp(t)===value);return valid.length===1&&valid[0]>Date.now()?new Date(valid[0]).toISOString():null;}
@Component({selector:'scg-fulfillment',imports:[ReactiveFormsModule,LucideStore,LucideTruck],styleUrl:'./fulfillment.scss',templateUrl:'./fulfillment.html'})
export class FulfillmentEditor {
 readonly cart=inject(CartStore);readonly ctx=inject(RestaurantContext);readonly intent=inject(FulfillmentIntent);private dialog=inject(MatDialog);
 readonly method=new FormControl('1',{nonNullable:true});readonly when=new FormControl('now',{nonNullable:true});readonly time=new FormControl('',{nonNullable:true});readonly busy=signal(false);readonly message=signal('');private key='';private checkedForDelivery=false;
 private readonly draftMethod=toSignal(this.method.valueChanges,{initialValue:this.method.value});
 private readonly draftWhen=toSignal(this.when.valueChanges,{initialValue:this.when.value});
 private readonly draftTime=toSignal(this.time.valueChanges,{initialValue:this.time.value});
 private wall(utc:string|null|undefined){const zone=this.ctx.availability()?.timeZoneId;return utc&&zone?new Intl.DateTimeFormat('sv-SE',{timeZone:zone,year:'numeric',month:'2-digit',day:'2-digit',hour:'2-digit',minute:'2-digit',hourCycle:'h23'}).format(new Date(utc)).replace(' ','T'):'';}
 constructor(){this.ctx.load();effect(()=>{const b=this.cart.current(),a=this.ctx.availability();const key=JSON.stringify([b?.cartId,b?.orderType,b?.normalizedPostcode,b?.requestedFulfillmentAtUtc,a?.timeZoneId]);if(key===this.key)return;this.key=key;this.checkedForDelivery=false;this.method.setValue(String(b?.orderType??(this.intent.preferred()==='delivery'?2:1)));this.when.setValue(b?.requestedFulfillmentAtUtc||!a?.canOrderNow&&a?.isScheduledOrderingAvailable?'later':'now');this.time.setValue(this.wall(b?.requestedFulfillmentAtUtc));});}
 choose(method:string){this.method.setValue(method);this.message.set('');}
 postcode(){const before=this.intent.coverage();this.dialog.open(PostcodeDialog,{ariaLabel:'Check delivery postcode'}).afterClosed().subscribe(()=>{if(before!==this.intent.coverage()){this.checkedForDelivery=true;this.message.set('');}});}
 coverage(){return this.cart.current()?.orderType===2&&!this.checkedForDelivery?null:this.intent.coverage();}
 private postcodeDraft(){const c=this.coverage();return c?(c.isWithinDeliveryArea?c.normalizedPostcode:null):this.cart.current()?.normalizedPostcode??null;}
 pendingDraft(){const b=this.cart.current();return !b?.orderType||Number(this.draftMethod())!==b.orderType||(this.draftWhen()==='later')!==!!b.requestedFulfillmentAtUtc||(this.draftWhen()==='later'&&this.draftTime()!==this.wall(b.requestedFulfillmentAtUtc))||(this.draftMethod()==='2'&&this.postcodeDraft()!==b.normalizedPostcode);}
 async save(){
   if(this.busy()||this.cart.busy())return;
   const a=this.ctx.availability();if(!a)return;
   const type=this.method.value==='2'?2:1,later=this.when.value==='later',utc=later?localTime(this.time.value,a.timeZoneId):null,p=type===2?this.postcodeDraft():null;
   if(later?(!utc||!a.isScheduledOrderingAvailable):!(type===2?a.isDeliveryAvailable:a.isCollectionAvailable)){this.message.set('Choose an available method and a future, unambiguous restaurant-local time.');return;}
   if(type===2&&!p){this.message.set('Check a postcode within the delivery area first.');return;}
   this.busy.set(true);this.message.set('');
   try{const b=this.cart.current()??await this.cart.ensure();if(!b){this.message.set('Could not start a basket. Please retry.');return;}
     if(type===2&&p){const quote=await this.cart.deliveryQuote(p,utc);if(!quote.isWithinDeliveryArea||quote.deliveryCharge===null){this.message.set(quote.validationIssues.map(i=>i.message).join(' ')||'Delivery could not be priced.');return;}}
     if(this.cart.current()!==b){this.message.set('Basket changed. Review your selection and confirm again.');return;}
     const saved=await this.cart.fulfillment(type,p,utc);this.message.set(saved?'Fulfillment saved.':'Fulfillment was not confirmed.');
   }catch{this.message.set('Could not confirm time or delivery pricing.');}finally{this.busy.set(false);}
 }
}
