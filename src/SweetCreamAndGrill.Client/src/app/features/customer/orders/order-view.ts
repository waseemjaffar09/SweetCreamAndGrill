import {Component,computed,inject,input} from '@angular/core';
import {LucideCalendar,LucideCheck,LucideChefHat,LucideClock,LucideMapPin,LucidePhone,LucideReceipt,LucideShoppingBag,LucideTruck} from '@lucide/angular';
import {Price} from '../../../shared/components/feedback';
import {RestaurantContext} from '../../../core/services/restaurant';
import {Order,OrderState,stages,terminal} from './order-models';
import {OrderTrackingStore} from './tracking-store';
import {displayTime,orderTone,statusCopy} from './tracking-presentation';

@Component({selector:'scg-order-timeline',imports:[LucideCheck,LucideClock,LucideChefHat,LucideShoppingBag,LucideTruck,LucideReceipt],styleUrl:'./tracking.scss',templateUrl:'./order-timeline.html'})
export class OrderTimeline {
  state=input.required<OrderState>();readonly tracking=inject(OrderTrackingStore);readonly ctx=inject(RestaurantContext);readonly labels=stages;readonly copy=statusCopy;readonly tone=orderTone;readonly ended=terminal;readonly time=displayTime;
  readonly connectionText={stopped:'Live updates unavailable',connecting:'Connecting to live updates',connected:'Live updates connected',reconnecting:'Reconnecting'};
  readonly steps=computed(()=>{const s=this.state();if(![2,3,4,5,6,7].includes(s.orderStatus))return [];const delivery=s.orderType===2;return [{code:2,title:'Order received',detail:'Submitted to the restaurant.'},{code:3,title:'Order accepted',detail:'Confirmed by the restaurant.'},{code:4,title:'Preparing your food',detail:'Preparation in the kitchen.'},{code:delivery?6:5,title:delivery?'Out for delivery':'Ready for collection',detail:delivery?'On the way to your address.':'Ready at the restaurant.'},{code:7,title:delivery?'Delivered':'Collected',detail:delivery?'Delivery complete.':'Collection complete.'}];});
  readonly index=computed(()=>this.steps().findIndex(s=>s.code===this.state().orderStatus));
}
@Component({selector:'scg-order-receipt',imports:[Price,LucideReceipt],styleUrl:'./tracking.scss',templateUrl:'./order-receipt.html'})
export class OrderReceipt {order=input.required<Order>();readonly count=computed(()=>this.order().items.reduce((sum,line)=>sum+line.quantity,0));}
@Component({selector:'scg-order-fulfillment',imports:[LucideCalendar,LucideClock,LucideShoppingBag,LucideTruck],styleUrl:'./tracking.scss',templateUrl:'./order-fulfillment.html'})
export class OrderFulfillment {order=input.required<Order>();private ctx=inject(RestaurantContext);readonly zone=computed(()=>this.ctx.availability()?.timeZoneId||'UTC');readonly time=displayTime;}
@Component({selector:'scg-order-location',imports:[LucideMapPin,LucidePhone],styleUrl:'./tracking.scss',template:`@let o=order();<section class="card panel"><h2><svg lucideMapPin aria-hidden="true"></svg>{{o.summary.orderType===2?'Delivery address':'Collection location'}}</h2>@if(o.restaurant?.name;as name){<strong>{{name}}</strong>}@if(address();as a){<address>{{a}}</address>}@if(o.restaurant;as r){@if(r.phone){<a class="contact-link" [href]="'tel:'+r.phone"><svg lucidePhone aria-hidden="true"></svg>{{r.phone}}</a>}@if(r.email){<a [href]="'mailto:'+r.email">{{r.email}}</a>}}</section>`})
export class OrderLocation {order=input.required<Order>();readonly address=computed(()=>{const o=this.order(),a=o.summary.orderType===2?o.deliveryAddress:o.restaurant?.collectionAddress;return a?[a.addressLine1,a.addressLine2,a.city,a.county,a.postcode,a.countryCode].filter(Boolean).join(', '):'';});}
