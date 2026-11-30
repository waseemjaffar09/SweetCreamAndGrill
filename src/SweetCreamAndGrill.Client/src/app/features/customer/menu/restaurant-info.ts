import { LucideCalendar, LucideClock, LucideMapPin, LucideStore, LucideTruck, LucideUtensils } from '@lucide/angular';
import {RouterLink} from '@angular/router';
import { Component, computed, inject, Injectable, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subject, switchMap, catchError, of } from 'rxjs';
import { CONFIG } from '../../../core/config';
import { RestaurantContext } from '../../../core/services/restaurant';
import { Price } from '../../../shared/components/feedback';
import { Coverage, MenuApi } from './menu-api';

@Injectable({providedIn:'root'})
export class FulfillmentIntent {
  private context=inject(RestaurantContext); readonly preferred=signal<'delivery'|'collection'|null>(null);
  readonly method=computed(()=>{const a=this.context.availability();return a?.isScheduledOrderingAvailable&&this.preferred()?this.preferred():this.preferred()==='delivery'&&a?.isDeliveryAvailable?'delivery':a?.isCollectionAvailable?'collection':a?.isDeliveryAvailable?'delivery':null;});
  readonly coverage=signal<Coverage|null>(null);
}
@Component({imports:[MatDialogModule,ReactiveFormsModule,Price],template:`
<h2 mat-dialog-title>Check delivery</h2><mat-dialog-content class="stack"><form class="stack" (submit)="$event.preventDefault();check()">
<label for="postcode">UK postcode</label><input id="postcode" autocomplete="postal-code" maxlength="32" [formControl]="postcode" required>
<p class="muted">Checks delivery coverage, not your street address.</p><button class="btn" [disabled]="busy() || postcode.invalid">Check postcode</button></form>
<div aria-live="polite">@if(busy()){Checking coverage…} @else if(error()){<p class="error">Could not check delivery. Please try again.</p>} @else if(result();as r){
<p>{{r.customerMessage}}</p>@if(r.isValidPostcodeFormat && r.isWithinDeliveryArea){<p>Configured charge: @if(r.configuredDeliveryCharge!==null){<scg-price [amount]="r.configuredDeliveryCharge"/>} @else {Not supplied}</p>
<p>Minimum order: <scg-price [amount]="r.minimumOrderAmount"/></p>@if(r.freeDeliveryThreshold!==null){<p>Free delivery from <scg-price [amount]="r.freeDeliveryThreshold"/></p>}@if(r.estimatedDeliveryMinutes!==null){<p>Estimated delivery: {{r.estimatedDeliveryMinutes}} minutes</p>}<small>Final charges depend on your basket.</small>}}</div>
</mat-dialog-content><mat-dialog-actions><button class="btn outline" mat-dialog-close>Close</button></mat-dialog-actions>`})
export class PostcodeDialog {
  private api=inject(MenuApi);private intent=inject(FulfillmentIntent);readonly result=signal<Coverage|null>(this.intent.coverage()); readonly busy=signal(false);readonly error=signal(false);
  readonly postcode=new FormControl(this.result()?.normalizedPostcode??'',{nonNullable:true,validators:[Validators.required,Validators.pattern(/\S/),Validators.maxLength(32)]});private requests=new Subject<string>();
  constructor(){this.requests.pipe(switchMap(p=>this.api.coverage(p).pipe(catchError(()=>of(null)))),takeUntilDestroyed()).subscribe(r=>{this.busy.set(false);this.error.set(!r);this.result.set(r);this.intent.coverage.set(r);});}
  check(){if(this.postcode.invalid||this.busy())return;this.busy.set(true);this.error.set(false);this.result.set(null);this.requests.next(this.postcode.value.trim());}
}
@Component({selector:'scg-restaurant-info',imports:[RouterLink,LucideCalendar,LucideClock,LucideMapPin,LucideStore,LucideTruck,LucideUtensils],templateUrl:'./restaurant-info.html',styleUrl:'./restaurant-info.scss'})
export class RestaurantInfo {
  readonly ctx=inject(RestaurantContext);readonly intent=inject(FulfillmentIntent);readonly brand=inject(CONFIG).name;private dialog=inject(MatDialog);
  readonly failed=signal<string|null>(null);readonly days=['Sunday','Monday','Tuesday','Wednesday','Thursday','Friday','Saturday'];readonly week=[1,2,3,4,5,6,0];
  readonly showHours=signal(false);
  readonly address=computed(()=>{const a=this.ctx.info()?.address;return a?[a.addressLine1,a.addressLine2,a.city,a.county,a.postcode,a.countryCode].filter(Boolean).join(', '):'';});
  readonly zoned=computed(()=>{try{return new Intl.DateTimeFormat('en-GB',{weekday:'short',hour:'2-digit',minute:'2-digit',timeZone:this.ctx.availability()?.timeZoneId??'UTC'});}catch{return null;}});
  instant(s:string){return this.zoned()?.format(new Date(s))??s;}
  hasDay(day:number){return this.ctx.hours()?.weekly.some(interval=>interval.dayOfWeek===day);}
  hours(row:{isClosed:boolean;openingTime:string|null;closingTime:string|null}){if(row.isClosed)return 'Closed';if(!row.openingTime||!row.closingTime)return 'Not supplied';return `${row.openingTime.slice(0,5)}–${row.closingTime.slice(0,5)}${row.closingTime<=row.openingTime?' (next day)':''}`;}
  open(){this.dialog.open(PostcodeDialog,{ariaLabel:'Check delivery postcode',width:'26rem',maxWidth:'94vw'});}
}
